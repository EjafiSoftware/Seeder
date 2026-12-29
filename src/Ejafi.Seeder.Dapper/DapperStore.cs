using System.Data.Common;
using Dapper;

namespace Ejafi.Seeder.Dapper;

internal sealed class DapperStore(DbConnection connection, DapperTables tables) : ISeedStore
{
    private readonly List<DapperRow> _queue = [];

    public SeedTable GetTable(Type rowType) => tables.GetTable(rowType).Description;

    public async Task<IReadOnlyList<ISeedRow>> LoadAsync<T>(int maxRows, CancellationToken cancellationToken)
        where T : class
    {
        var rows = await connection.QueryAsync<T>(
            new CommandDefinition(FormatSelect(tables.GetTable(typeof(T))), new { maxRows }, cancellationToken: cancellationToken));
        return [.. rows.Select(Wrap)];
    }

    public ISeedRow Wrap(object row) => new DapperRow(row, tables.GetTable(row.GetType()));

    public void Add(ISeedRow row) => _queue.Add((DapperRow)row);

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (_queue.Count == 0)
        {
            return;
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var batch = new InsertBatch(_queue[0].Table);
        foreach (var row in _queue)
        {
            if (!batch.CanAdd(row))
            {
                await batch.ExecuteAsync(connection, transaction, cancellationToken);
                batch = new InsertBatch(row.Table);
            }

            batch.Add(row);
        }

        await batch.ExecuteAsync(connection, transaction, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static string FormatSelect(DapperTable table)
    {
        var columns = table.Columns.Where(column => column.Description.Member is not null);
        var order = table.KeyColumns.Count == 0 ? string.Empty : $"ORDER BY {FormatNames(table.KeyColumns)}";
        return $"SELECT TOP (@maxRows) {FormatNames(columns)} FROM {table.QuotedName} {order};";
    }

    private static string FormatNames(IEnumerable<DapperColumn> columns) =>
        string.Join(", ", columns.Select(column => column.Definition.QuotedName));
}
