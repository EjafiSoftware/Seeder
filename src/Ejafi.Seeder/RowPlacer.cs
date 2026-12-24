using Ejafi.Lookalike;

namespace Ejafi.Seeder;

internal sealed class RowPlacer
{
    private readonly ISeedStore _store;
    private readonly SeededRows _rows;
    private readonly SeedColumn[] _databaseFilled;
    private readonly SeedColumn[] _generated;
    private readonly TakenValues[] _uniqueValues;
    private readonly TakenValues[] _uniqueValuesWithoutLinks;
    private readonly ParentLinker _linker;

    public RowPlacer(SeedTable table, RuledMembers ruledMembers, ISeedStore store, SeededRows rows)
    {
        _store = store;
        _rows = rows;
        var unruled = table.Columns.Where(column => !ruledMembers.Includes(column.Member)).ToList();
        _databaseFilled = [.. unruled.Where(column => column.IsFilledByDatabase)];
        _generated = [.. unruled.Where(column => column is { IsFilledByDatabase: false, Member: not null })];
        _uniqueValues = Array.FindAll(rows.FindTakenValues(table), values => !values.IsAssignedByDatabase(ruledMembers));
        var links = ParentLink.FindAll(table, _uniqueValues, ruledMembers);
        _uniqueValuesWithoutLinks = Array.FindAll(
            _uniqueValues,
            values => !Array.Exists(links, link => values.Includes(link.ForeignKey)));
        _linker = new ParentLinker(links, rows);
    }

    public bool TryPlace(object instance, Fake fake)
    {
        var row = _store.Wrap(instance);
        foreach (var column in _databaseFilled)
        {
            row.LeaveToDatabase(column);
        }

        foreach (var column in _generated)
        {
            var value = row.GetValue(column);
            var fitted = ColumnLimits.Fit(value, column);
            if (!Equals(value, fitted))
            {
                row.SetValue(column, fitted);
            }
        }

        if (Array.Exists(_uniqueValuesWithoutLinks, values => values.IsTaken(row)) || !_linker.TryLink(instance.GetType(), row, fake))
        {
            return false;
        }

        foreach (var values in _uniqueValues)
        {
            values.Take(row);
        }

        _store.Add(row);
        _rows.Record(instance.GetType(), row);
        return true;
    }
}
