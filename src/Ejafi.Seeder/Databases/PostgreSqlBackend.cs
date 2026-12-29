using System.Data;

namespace Ejafi.Seeder.Databases;

/// <summary>Handles PostgreSQL 13 or later. Seeder uses it without being told to.</summary>
public sealed class PostgreSqlBackend : IDatabaseBackend
{
    private const string TimestampWithTimeZone = "timestamp with time zone";

    private const string TablesSql = """
        SELECT n.nspname::text, c.relname::text
        FROM pg_catalog.pg_class AS c
        INNER JOIN pg_catalog.pg_namespace AS n ON n.oid = c.relnamespace
        WHERE c.relkind IN ('r', 'p')
            AND NOT c.relispartition
            AND n.nspname <> 'information_schema'
            AND n.nspname NOT LIKE 'pg\_%';
        """;

    private static readonly SqlNames _names = new(name => $"\"{name.Replace("\"", "\"\"", StringComparison.Ordinal)}\"");

    /// <inheritdoc/>
    public int MaxParameters => 2000;

    /// <inheritdoc/>
    public Task<bool> IsSupportedAsync(DatabaseSession session, CancellationToken cancellationToken) =>
        Catalog.HasSchemaAsync(session, "pg_catalog", cancellationToken);

    /// <inheritdoc/>
    public Task<IReadOnlyList<DatabaseTableName>> ReadTableNamesAsync(DatabaseSession session, CancellationToken cancellationToken) =>
        Catalog.ReadTableNamesAsync(session, TablesSql, cancellationToken);

    /// <inheritdoc/>
    public Task<IReadOnlyList<DatabaseTable>> ReadTablesAsync(
        DatabaseSession session,
        IReadOnlyList<DatabaseTableName> names,
        CancellationToken cancellationToken)
    {
        var filter = new TableFilter(names);
        return Catalog.ReadTablesAsync(session, new CatalogQuery(FormatDetails(filter.Format("n.nspname", "t.relname")), filter), cancellationToken);
    }

    /// <inheritdoc/>
    public string FormatSelect(SelectCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return $"SELECT {_names.FormatColumns(command.Columns)} FROM {_names.FormatTable(command.Table)} {_names.FormatOrder(command.OrderBy)} LIMIT @{command.RowLimitParameter};";
    }

    /// <inheritdoc/>
    public string FormatInsert(InsertCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return string.Join(Environment.NewLine, command.Rows.Select((_, position) => FormatRow(command, position)));
    }

    /// <inheritdoc/>
    public DatabaseParameter CreateParameter(DatabaseColumn column, object value)
    {
        ArgumentNullException.ThrowIfNull(column);
        return value switch
        {
            DateTime time when column.SqlType == TimestampWithTimeZone => new(ConvertToUtc(time)),
            DateTime time => CreateClockTime(time),
            DateTimeOffset time when column.SqlType == TimestampWithTimeZone => new(time.ToUniversalTime()),
            DateTimeOffset time => CreateClockTime(time.UtcDateTime),
            _ => new(value),
        };
    }

    private static DateTime ConvertToUtc(DateTime time) =>
        time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : DateTime.SpecifyKind(time, DateTimeKind.Utc);

    private static DatabaseParameter CreateClockTime(DateTime time) =>
        new(DateTime.SpecifyKind(time, DateTimeKind.Unspecified), DbType.DateTime2);

    private static string FormatRow(InsertCommand command, int position)
    {
        var table = _names.FormatTable(command.Table.Name);
        var values = command.Rows[position].Values;
        var returning = command.ReturnedColumns.Count == 0
            ? string.Empty
            : $" RETURNING {position} AS {_names.Quote(InsertCommand.PositionColumn)}, {string.Join(", ", command.ReturnedColumns.Select(column => _names.Quote(column.Name)))}";
        if (values.Count == 0)
        {
            return $"INSERT INTO {table} DEFAULT VALUES{returning};";
        }

        var names = string.Join(", ", values.Select(value => _names.Quote(value.Column.Name)));
        var overriding = values.Any(value => value.Column.IsIdentity) ? "OVERRIDING SYSTEM VALUE " : string.Empty;
        return $"INSERT INTO {table} ({names}) {overriding}VALUES ({string.Join(", ", values.Select(FormatValue))}){returning};";
    }

    private static string FormatValue(InsertValue value) =>
        value.ParameterName is null ? "NULL" : $"CAST(@{value.ParameterName} AS {value.Column.SqlType})";

    private static string FormatDetails(string filter) => $"""
        SELECT
            n.nspname::text AS "TableSchema",
            t.relname::text AS "TableName",
            a.attname::text AS "Name",
            pg_catalog.format_type(base.oid, -1) AS "SqlType",
            described.is_nullable = 'YES' AS "IsNullable",
            a.attidentity <> '' AS "IsIdentity",
            COALESCE(described.column_default LIKE 'nextval(%', false) AS "HasSequenceDefault",
            a.atthasdef AND a.attgenerated = '' AS "HasDefault",
            a.attgenerated <> '' AS "IsReadOnly",
            true AS "CanReturn",
            described.character_maximum_length::int AS "MaxLength",
            CASE WHEN described.data_type = 'numeric' THEN described.numeric_precision::int END AS "Precision",
            CASE
                WHEN described.data_type = 'numeric' THEN (described.numeric_scale::int # 1024) - 1024
            END AS "Scale"
        FROM pg_catalog.pg_class AS t
        INNER JOIN pg_catalog.pg_namespace AS n ON n.oid = t.relnamespace
        INNER JOIN pg_catalog.pg_attribute AS a ON a.attrelid = t.oid AND a.attnum > 0 AND NOT a.attisdropped
        CROSS JOIN LATERAL
        (
            WITH RECURSIVE types AS
            (
                SELECT oid, typtype, typbasetype FROM pg_catalog.pg_type WHERE oid = a.atttypid
                UNION ALL
                SELECT parent.oid, parent.typtype, parent.typbasetype
                FROM types
                INNER JOIN pg_catalog.pg_type AS parent ON parent.oid = types.typbasetype
                WHERE types.typtype = 'd'
            )
            SELECT oid FROM types WHERE typtype <> 'd'
        ) AS base
        INNER JOIN information_schema.columns AS described
            ON described.table_schema = n.nspname AND described.table_name = t.relname AND described.column_name = a.attname
        WHERE {filter}
        ORDER BY t.oid, a.attnum;

        SELECT
            n.nspname::text AS "TableSchema",
            t.relname::text AS "TableName",
            index_class.relname::text AS "IndexName",
            a.attname::text AS "ColumnName",
            i.indisprimary AS "IsPrimaryKey",
            NOT COALESCE((to_jsonb(i) ->> 'indnullsnotdistinct')::boolean, false) AS "CanRepeatNull"
        FROM pg_catalog.pg_class AS t
        INNER JOIN pg_catalog.pg_namespace AS n ON n.oid = t.relnamespace
        INNER JOIN pg_catalog.pg_index AS i ON i.indrelid = t.oid
        INNER JOIN pg_catalog.pg_class AS index_class ON index_class.oid = i.indexrelid
        CROSS JOIN LATERAL unnest(i.indkey::int2[]) WITH ORDINALITY AS keys (attnum, position)
        LEFT JOIN pg_catalog.pg_attribute AS a ON a.attrelid = t.oid AND a.attnum = keys.attnum AND a.attnum > 0
        WHERE {filter} AND i.indisunique AND keys.position <= i.indnkeyatts
        ORDER BY t.oid, i.indexrelid, keys.position;

        SELECT
            n.nspname::text AS "TableSchema",
            t.relname::text AS "TableName",
            fk.conname::text AS "ForeignKeyName",
            a.attname::text AS "ColumnName",
            pn.nspname::text AS "ParentSchema",
            p.relname::text AS "ParentTable",
            pa.attname::text AS "ParentColumnName"
        FROM pg_catalog.pg_class AS t
        INNER JOIN pg_catalog.pg_namespace AS n ON n.oid = t.relnamespace
        INNER JOIN pg_catalog.pg_constraint AS fk ON fk.conrelid = t.oid AND fk.contype = 'f' AND fk.conparentid = 0
        CROSS JOIN LATERAL unnest(fk.conkey, fk.confkey) WITH ORDINALITY AS keys (attnum, parent_attnum, position)
        INNER JOIN pg_catalog.pg_attribute AS a ON a.attrelid = t.oid AND a.attnum = keys.attnum
        INNER JOIN pg_catalog.pg_class AS p ON p.oid = fk.confrelid
        INNER JOIN pg_catalog.pg_namespace AS pn ON pn.oid = p.relnamespace
        INNER JOIN pg_catalog.pg_attribute AS pa ON pa.attrelid = p.oid AND pa.attnum = keys.parent_attnum
        WHERE {filter}
        ORDER BY fk.oid, keys.position;
        """;
}
