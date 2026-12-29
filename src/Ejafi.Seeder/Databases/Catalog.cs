using System.Data.Common;

namespace Ejafi.Seeder.Databases;

internal static class Catalog
{
    public static async Task<bool> HasSchemaAsync(DatabaseSession session, string schema, CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(session, $"SELECT SCHEMA_NAME FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = '{schema}'");
        var found = await command.ExecuteScalarAsync(cancellationToken);
        return found is not null;
    }

    public static async Task<IReadOnlyList<DatabaseTableName>> ReadTableNamesAsync(DatabaseSession session, string sql, CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(session, sql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await ReadRowsAsync(reader, row => ReadTableName(row, 0), cancellationToken);
    }

    public static async Task<IReadOnlyList<DatabaseTable>> ReadTablesAsync(DatabaseSession session, CatalogQuery query, CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(session, query.Sql);
        query.Filter.AddParameters(command);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var columns = await ReadRowsAsync(reader, ReadColumn, cancellationToken);
        await reader.NextResultAsync(cancellationToken);
        var indexColumns = await ReadRowsAsync(reader, ReadIndexColumn, cancellationToken);
        await reader.NextResultAsync(cancellationToken);
        var links = await ReadRowsAsync(reader, ReadLink, cancellationToken);
        return new CatalogRows(columns, indexColumns, links).CreateTables();
    }

    private static DbCommand CreateCommand(DatabaseSession session, string sql)
    {
        var command = session.Connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = session.Transaction;
        return command;
    }

    private static async Task<List<T>> ReadRowsAsync<T>(DbDataReader reader, Func<DbDataReader, T> readRow, CancellationToken cancellationToken)
    {
        var rows = new List<T>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(readRow(reader));
        }

        return rows;
    }

    private static DatabaseTableName ReadTableName(DbDataReader row, int ordinal) => new(row.GetString(ordinal), row.GetString(ordinal + 1));

    private static CatalogColumn ReadColumn(DbDataReader row)
    {
        var column = new DatabaseColumn(ReadText(row, "Name"), ReadText(row, "SqlType"))
        {
            IsNullable = ReadFlag(row, "IsNullable"),
            IsIdentity = ReadFlag(row, "IsIdentity"),
            HasSequenceDefault = ReadFlag(row, "HasSequenceDefault"),
            HasDefault = ReadFlag(row, "HasDefault"),
            IsReadOnly = ReadFlag(row, "IsReadOnly"),
            CanReturn = ReadFlag(row, "CanReturn"),
            MaxLength = ReadNumber(row, "MaxLength"),
            Precision = ReadNumber(row, "Precision"),
            Scale = ReadNumber(row, "Scale") ?? 0,
        };
        return new CatalogColumn(ReadTableName(row, 0), column);
    }

    private static CatalogIndexColumn ReadIndexColumn(DbDataReader row)
    {
        var columnOrdinal = row.GetOrdinal("ColumnName");
        return new CatalogIndexColumn(
            ReadTableName(row, 0),
            ReadText(row, "IndexName"),
            row.IsDBNull(columnOrdinal) ? null : row.GetString(columnOrdinal),
            ReadFlag(row, "IsPrimaryKey"),
            ReadFlag(row, "CanRepeatNull"));
    }

    private static CatalogLink ReadLink(DbDataReader row) => new(ReadTableName(row, 0), ReadText(row, "ForeignKeyName"), ReadText(row, "ColumnName"))
    {
        ParentTable = ReadTableName(row, row.GetOrdinal("ParentSchema")),
        ParentColumnName = ReadText(row, "ParentColumnName"),
    };

    private static string ReadText(DbDataReader row, string name) => row.GetString(row.GetOrdinal(name));

    private static bool ReadFlag(DbDataReader row, string name) => row.GetBoolean(row.GetOrdinal(name));

    private static int? ReadNumber(DbDataReader row, string name)
    {
        var ordinal = row.GetOrdinal(name);
        return row.IsDBNull(ordinal) ? null : row.GetInt32(ordinal);
    }
}
