using System.Data;

namespace Ejafi.Seeder.Databases;

/// <summary>Handles SQL Server 2016 or later, and Azure SQL Database. Seeder uses it without being told to.</summary>
public sealed class SqlServerBackend : IDatabaseBackend
{
    private const string TablesSql = """
        SELECT s.name, t.name
        FROM sys.tables AS t
        INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        WHERE t.is_ms_shipped = 0 AND t.temporal_type <> 1;
        """;

    private static readonly SqlNames _names = new(name => $"[{name.Replace("]", "]]", StringComparison.Ordinal)}]");

    /// <inheritdoc/>
    public int MaxParameters => 2000;

    /// <inheritdoc/>
    public Task<bool> IsSupportedAsync(DatabaseSession session, CancellationToken cancellationToken) =>
        Catalog.HasSchemaAsync(session, "dbo", cancellationToken);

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
        return Catalog.ReadTablesAsync(session, new CatalogQuery(FormatDetails(filter.Format("s.name", "t.name")), filter), cancellationToken);
    }

    /// <inheritdoc/>
    public string FormatSelect(SelectCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return $"SELECT TOP (@{command.RowLimitParameter}) {_names.FormatColumns(command.Columns)} FROM {_names.FormatTable(command.Table)} {_names.FormatOrder(command.OrderBy)};";
    }

    /// <inheritdoc/>
    public string FormatInsert(InsertCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var inserts = string.Join(Environment.NewLine, command.Rows.Select((_, position) => FormatRow(command, position)));
        if (command.ReturnedColumns.Count == 0)
        {
            return inserts;
        }

        var columns = command.ReturnedColumns.Select((column, index) => $"Returned{index} {column.SqlType} NULL");
        return $"""
            DECLARE @returned TABLE ({InsertCommand.PositionColumn} int NOT NULL, {string.Join(", ", columns)});
            {inserts}
            SELECT * FROM @returned;
            """;
    }

    /// <inheritdoc/>
    public DatabaseParameter CreateParameter(DatabaseColumn column, object value) =>
        new(value, value is DateTime ? DbType.DateTime2 : null);

    private static string FormatRow(InsertCommand command, int position)
    {
        var table = _names.FormatTable(command.Table.Name);
        var values = command.Rows[position].Values;
        var output = command.ReturnedColumns.Count == 0
            ? string.Empty
            : $"OUTPUT {position}, {string.Join(", ", command.ReturnedColumns.Select(column => $"inserted.{_names.Quote(column.Name)}"))} INTO @returned";
        if (values.Count == 0)
        {
            return $"INSERT INTO {table} {output} DEFAULT VALUES;";
        }

        var names = string.Join(", ", values.Select(value => _names.Quote(value.Column.Name)));
        var parameters = string.Join(", ", values.Select(value => value.ParameterName is null ? "NULL" : $"@{value.ParameterName}"));
        var insert = $"INSERT INTO {table} ({names}) {output} VALUES ({parameters});";
        return values.Any(value => value.Column.IsIdentity)
            ? $"SET IDENTITY_INSERT {table} ON; {insert} SET IDENTITY_INSERT {table} OFF;"
            : insert;
    }

    private static string FormatDetails(string filter) => $"""
        SELECT
            s.name AS TableSchema,
            t.name AS TableName,
            c.name AS Name,
            CASE
                WHEN types.name = N'timestamp' THEN N'binary(8)'
                ELSE COALESCE(described.system_type_name, described.user_type_name)
            END AS SqlType,
            c.is_nullable AS IsNullable,
            c.is_identity AS IsIdentity,
            CAST(CASE WHEN defaults.definition LIKE N'%NEXT VALUE FOR%' THEN 1 ELSE 0 END AS bit) AS HasSequenceDefault,
            CAST(CASE WHEN c.default_object_id <> 0 THEN 1 ELSE 0 END AS bit) AS HasDefault,
            CAST(CASE
                WHEN c.is_computed = 1 OR c.generated_always_type <> 0 OR types.name = N'timestamp' THEN 1
                ELSE 0
            END AS bit) AS IsReadOnly,
            CAST(CASE
                WHEN COLUMNPROPERTY(c.object_id, c.name, 'UserDataAccess') = 1 THEN 0
                WHEN COLUMNPROPERTY(c.object_id, c.name, 'SystemDataAccess') = 1 THEN 0
                ELSE 1
            END AS bit) AS CanReturn,
            CASE
                WHEN c.max_length = -1 THEN NULL
                WHEN types.name IN (N'nchar', N'nvarchar') THEN c.max_length / 2
                WHEN types.name IN (N'char', N'varchar', N'binary', N'varbinary') THEN CAST(c.max_length AS int)
            END AS MaxLength,
            CASE
                WHEN types.name IN (N'decimal', N'numeric', N'money', N'smallmoney') THEN CAST(c.precision AS int)
            END AS Precision,
            CAST(c.scale AS int) AS Scale
        FROM sys.tables AS t
        INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        INNER JOIN sys.columns AS c ON c.object_id = t.object_id
        CROSS APPLY sys.dm_exec_describe_first_result_set(
            N'SELECT * FROM ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name), NULL, 0) AS described
        LEFT JOIN sys.types AS types ON types.user_type_id = c.system_type_id
        LEFT JOIN sys.default_constraints AS defaults ON defaults.object_id = c.default_object_id
        WHERE {filter} AND described.name COLLATE DATABASE_DEFAULT = c.name
        ORDER BY t.object_id, c.column_id;

        SELECT
            s.name AS TableSchema,
            t.name AS TableName,
            i.name AS IndexName,
            c.name AS ColumnName,
            i.is_primary_key AS IsPrimaryKey,
            CAST(CASE
                WHEN c.is_nullable = 0 OR CHARINDEX(QUOTENAME(c.name) + N' IS NOT NULL', i.filter_definition) > 0 THEN 1
                ELSE 0
            END AS bit) AS CanRepeatNull
        FROM sys.tables AS t
        INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        INNER JOIN sys.indexes AS i ON i.object_id = t.object_id
        INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE {filter} AND i.is_unique = 1 AND ic.key_ordinal > 0
        ORDER BY t.object_id, i.index_id, ic.key_ordinal;

        SELECT
            s.name AS TableSchema,
            t.name AS TableName,
            fk.name AS ForeignKeyName,
            c.name AS ColumnName,
            COALESCE(ps.name, N'') AS ParentSchema,
            COALESCE(p.name, fk.name) AS ParentTable,
            COALESCE(pc.name, N'') AS ParentColumnName
        FROM sys.tables AS t
        INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        INNER JOIN sys.foreign_keys AS fk ON fk.parent_object_id = t.object_id
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns AS c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
        LEFT JOIN sys.tables AS p ON p.object_id = fkc.referenced_object_id
        LEFT JOIN sys.schemas AS ps ON ps.schema_id = p.schema_id
        LEFT JOIN sys.columns AS pc ON pc.object_id = fkc.referenced_object_id AND pc.column_id = fkc.referenced_column_id
        WHERE {filter}
        ORDER BY fk.object_id, fkc.constraint_column_id;
        """;
}
