using System.Globalization;

namespace Ejafi.Seeder.Dapper;

internal sealed class DapperRow(object instance, DapperTable table) : ISeedRow
{
    private readonly Dictionary<SeedColumn, object?> _values = [];

    public DapperTable Table { get; } = table;

    public bool IsWaitingForParent => _values.Values.Any(value => value is GeneratedValue { IsAssigned: false } key && key.Row != this);

    public IEnumerable<DapperColumn> SuppliedColumns =>
        Table.Columns.Where(column => !column.Definition.IsReadOnly && !IsLeftToDatabase(column.Description) && HasValue(column.Description));

    public object? GetValue(SeedColumn column) =>
        _values.TryGetValue(column, out var value) ? value : column.Member?.GetValue(instance);

    public void SetValue(SeedColumn column, object? value)
    {
        _values[column] = value;
        if (column.Member is { } member)
        {
            member.SetValue(instance, value is GeneratedValue ? null : ConvertTo(member.PropertyType, value));
        }
    }

    public void CopyKey(SeedColumn column, ISeedRow parent, SeedColumn parentColumn)
    {
        var parentRow = (DapperRow)parent;
        if (!parentRow.HasValue(parentColumn))
        {
            var parentType = parentRow.Table.Description.RowType;
            throw new SeedException(parentType, $"{parentType.Name} needs a property for each key column that {Table.Definition.Name} links to.");
        }

        SetValue(column, parent.GetValue(parentColumn));
    }

    public void LeaveToDatabase(SeedColumn column) => SetValue(column, new GeneratedValue(this));

    public void CopyParentKeys()
    {
        foreach (var (column, value) in _values.ToList())
        {
            if (value is GeneratedValue key && key.Row != this)
            {
                SetValue(column, key.Value);
            }
        }
    }

    public void AcceptGeneratedValue(SeedColumn column, object? value)
    {
        if (GetValue(column) is GeneratedValue generated)
        {
            generated.Assign(value);
        }

        SetValue(column, value);
    }

    private static object? ConvertTo(Type memberType, object? value)
    {
        var type = Nullable.GetUnderlyingType(memberType) ?? memberType;
        if (value is null || type.IsInstanceOfType(value))
        {
            return value;
        }

        return type.IsEnum ? Enum.ToObject(type, value) : Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
    }

    private bool IsLeftToDatabase(SeedColumn column) => GetValue(column) is GeneratedValue;

    private bool HasValue(SeedColumn column) => column.Member is not null || _values.ContainsKey(column);
}
