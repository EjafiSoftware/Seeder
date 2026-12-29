using Dapper;

namespace Ejafi.Seeder.Dapper;

internal sealed class DapperStore(DapperSession session, DapperTables tables) : ISeedStore
{
    private readonly List<DapperRow> _queue = [];

    public SeedTable GetTable(Type rowType) => tables.GetTable(rowType).Description;

    public async Task<IReadOnlyList<ISeedRow>> LoadAsync<T>(int maxRows, CancellationToken cancellationToken)
        where T : class
    {
        var sql = session.Backend.FormatSelect(DapperSelect.Create(tables.GetTable(typeof(T))));
        var parameters = new DynamicParameters();
        parameters.Add(DapperSelect.RowLimitParameter, maxRows);
        var rows = await session.Database.Connection.QueryAsync<T>(session.CreateCommand(sql, parameters, cancellationToken));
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

        var batch = new InsertBatch(_queue[0].Table, session.Backend);
        foreach (var row in _queue)
        {
            if (!batch.CanAdd(row))
            {
                await batch.ExecuteAsync(session, cancellationToken);
                batch = new InsertBatch(row.Table, session.Backend);
            }

            batch.Add(row);
        }

        await batch.ExecuteAsync(session, cancellationToken);
    }
}
