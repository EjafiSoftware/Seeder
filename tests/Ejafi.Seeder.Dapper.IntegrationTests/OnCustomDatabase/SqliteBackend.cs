using Ejafi.Seeder.Databases;
using Microsoft.Data.Sqlite;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnCustomDatabase;

/// <summary>Stands in for a backend that someone writes outside Seeder, so it uses the public contract alone.</summary>
internal sealed class SqliteBackend : IDatabaseBackend
{
    private const string Schema = "main";
    private const string TablesSql = "SELECT name FROM sqlite_schema WHERE type = 'table';";

    private const string ColumnsSql = """
        SELECT t.name AS TableName, c.name AS Name, c.type AS SqlType, c."notnull" = 0 AS IsNullable, c.pk > 0 AS IsKey,
            c.pk > 0 AND c.type = 'INTEGER' AND (SELECT COUNT(*) FROM pragma_table_info(t.name) WHERE pk > 0) = 1 AS IsRowId
        FROM sqlite_schema AS t
        INNER JOIN pragma_table_info(t.name) AS c
        WHERE t.type = 'table'
        ORDER BY t.name, c.cid;
        """;

    private const string LinksSql = """
        SELECT t.name AS TableName, fk.id AS LinkId, fk."from" AS ColumnName, fk."table" AS ParentTable, fk."to" AS ParentColumnName
        FROM sqlite_schema AS t
        INNER JOIN pragma_foreign_key_list(t.name) AS fk
        WHERE t.type = 'table'
        ORDER BY t.name, fk.id, fk.seq;
        """;

    public int MaxParameters { get; init; } = 500;

    public bool CanReturnKeys { get; init; } = true;

    public Task<bool> IsSupportedAsync(DatabaseSession session, CancellationToken cancellationToken) =>
        Task.FromResult(session.Connection is SqliteConnection);

    public async Task<IReadOnlyList<DatabaseTableName>> ReadTableNamesAsync(DatabaseSession session, CancellationToken cancellationToken)
    {
        var names = await QueryAsync<string>(session, TablesSql, cancellationToken);
        return [.. names.Select(CreateName)];
    }

    public async Task<IReadOnlyList<DatabaseTable>> ReadTablesAsync(
        DatabaseSession session,
        IReadOnlyList<DatabaseTableName> names,
        CancellationToken cancellationToken)
    {
        var columns = await QueryAsync<SqliteColumn>(session, ColumnsSql, cancellationToken);
        var links = await QueryAsync<SqliteLink>(session, LinksSql, cancellationToken);
        return [.. names.Select(name => CreateTable(name, columns, links))];
    }

    public string FormatSelect(SelectCommand command)
    {
        var columns = command.Columns.Select(column => $"{Quote(column.Name)} AS {Quote(column.Alias ?? column.Name)}");
        var order = command.OrderBy.Count == 0 ? string.Empty : $"ORDER BY {string.Join(", ", command.OrderBy.Select(Quote))}";
        return $"SELECT {string.Join(", ", columns)} FROM {Quote(command.Table.Name)} {order} LIMIT @{command.RowLimitParameter};";
    }

    public string FormatInsert(InsertCommand command) =>
        string.Join(Environment.NewLine, command.Rows.Select((row, position) => FormatRow(command, row, position)));

    public DatabaseParameter CreateParameter(DatabaseColumn column, object value) => new(value);

    private static DatabaseTableName CreateName(string table) => new(Schema, table);

    private static string Quote(string name) => $"\"{name.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private static string FormatRow(InsertCommand command, InsertRow row, int position)
    {
        var returned = string.Concat(command.ReturnedColumns.Select(column => $", {Quote(column.Name)}"));
        return $"INSERT INTO {Quote(command.Table.Name.Name)} {FormatValues(row)} RETURNING {position} AS {InsertCommand.PositionColumn}{returned};";
    }

    private static string FormatValues(InsertRow row)
    {
        if (row.Values.Count == 0)
        {
            return "DEFAULT VALUES";
        }

        var names = string.Join(", ", row.Values.Select(value => Quote(value.Column.Name)));
        var parameters = string.Join(", ", row.Values.Select(value => value.ParameterName is null ? "NULL" : $"@{value.ParameterName}"));
        return $"({names}) VALUES ({parameters})";
    }

    private static DatabaseUniqueIndex CreateKey(IEnumerable<SqliteColumn> columns) =>
        new([.. columns.Where(column => column.IsKey).Select(column => column.Name)]) { IsPrimaryKey = true };

    private static DatabaseForeignKey CreateForeignKey(IEnumerable<SqliteLink> links)
    {
        SqliteLink[] keys = [.. links];
        return new DatabaseForeignKey(
            [.. keys.Select(key => key.ColumnName)],
            CreateName(keys[0].ParentTable),
            [.. keys.Select(key => key.ParentColumnName)]);
    }

    private static async Task<IReadOnlyList<T>> QueryAsync<T>(DatabaseSession session, string sql, CancellationToken cancellationToken)
    {
        var rows = await session.Connection.QueryAsync<T>(new CommandDefinition(sql, null, session.Transaction, cancellationToken: cancellationToken));
        return [.. rows];
    }

    private DatabaseTable CreateTable(DatabaseTableName name, IReadOnlyList<SqliteColumn> columns, IReadOnlyList<SqliteLink> links) => new(name)
    {
        Columns = [.. columns.Where(column => column.TableName == name.Name).Select(CreateColumn)],
        UniqueIndexes = [CreateKey(columns.Where(column => column.TableName == name.Name))],
        ForeignKeys = [.. links.Where(link => link.TableName == name.Name).GroupBy(link => link.LinkId).Select(CreateForeignKey)],
    };

    private DatabaseColumn CreateColumn(SqliteColumn column) => new(column.Name, column.SqlType)
    {
        IsNullable = column.IsNullable,
        IsIdentity = column.IsRowId,
        CanReturn = CanReturnKeys || !column.IsKey,
    };
}
