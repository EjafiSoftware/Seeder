namespace Ejafi.Seeder.Tests;

/// <summary>Stands in for an ORM's package, recording the objects a plan saves to the tables a test describes.</summary>
internal sealed class FakeSeedStore(params SeedTable[] tables) : ISeedStore
{
    private readonly List<object> _queued = [];
    private object[] _saved = [];

    public IReadOnlyList<object> Existing { get; init; } = [];

    public IReadOnlyList<T> FindSaved<T>() => [.. _saved.OfType<T>()];

    public SeedTable GetTable(Type rowType) =>
        Array.Find(tables, table => table.RowType == rowType)
        ?? throw new SeedException(rowType, $"The test doesn't describe a table for {rowType.Name}.");

    public Task<IReadOnlyList<ISeedRow>> LoadAsync<T>(int maxRows, CancellationToken cancellationToken)
        where T : class
    {
        IReadOnlyList<ISeedRow> rows =
        [
            .. Existing
                .OfType<T>()
                .Take(maxRows)
                .Select(Wrap),
        ];
        return Task.FromResult(rows);
    }

    public ISeedRow Wrap(object row) => new FakeSeedRow(row);

    public void Add(ISeedRow row) => _queued.Add(((FakeSeedRow)row).Instance);

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        _saved = [.. _queued];
        return Task.CompletedTask;
    }
}
