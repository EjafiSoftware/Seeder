namespace Ejafi.Seeder;

internal sealed class SeededRows
{
    private readonly Dictionary<Type, List<ISeedRow>> _rowsByType = [];
    private readonly Dictionary<SeedUniqueConstraint, TakenValues> _takenValues = [];
    private readonly List<object> _added = [];

    public IReadOnlyList<object> Added => _added;

    public TakenValues[] FindTakenValues(SeedTable table) =>
        [.. table.UniqueConstraints.Select(FindTakenValues)];

    public IReadOnlyList<ISeedRow> Find(Type? rowType) =>
        rowType is null ? [] : _rowsByType.GetValueOrDefault(rowType, []);

    public void RecordAdded(object instance) => _added.Add(instance);

    public void Record(Type rowType, ISeedRow row)
    {
        for (var type = rowType; type is not null; type = type.BaseType)
        {
            if (!_rowsByType.TryGetValue(type, out var rows))
            {
                rows = [];
                _rowsByType.Add(type, rows);
            }

            rows.Add(row);
        }
    }

    private TakenValues FindTakenValues(SeedUniqueConstraint constraint)
    {
        if (!_takenValues.TryGetValue(constraint, out var taken))
        {
            taken = new TakenValues(constraint);
            _takenValues.Add(constraint, taken);
        }

        return taken;
    }
}
