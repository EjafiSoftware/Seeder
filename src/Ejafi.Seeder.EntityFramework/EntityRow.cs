using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ejafi.Seeder.EntityFramework;

internal sealed class EntityRow(EntityEntry entry, EntityTables tables) : ISeedRow
{
    public EntityEntry Entry { get; } = entry;

    public object? GetValue(SeedColumn column) => Find(column)?.CurrentValue;

    public void SetValue(SeedColumn column, object? value)
    {
        if (Find(column) is { } property)
        {
            property.CurrentValue = value;
        }
    }

    public void CopyKey(SeedColumn column, ISeedRow parent, SeedColumn parentColumn)
    {
        var key = ((EntityRow)parent).Entry.Property(tables.GetProperty(parentColumn));
        var value = Entry.Property(tables.GetProperty(column));
        value.CurrentValue = key.CurrentValue;
        value.IsTemporary = key.IsTemporary;
    }

    public void LeaveToDatabase(SeedColumn column) => SetValue(column, tables.GetProperty(column).Sentinel);

    private PropertyEntry? Find(SeedColumn column)
    {
        var property = tables.GetProperty(column);
        return property.DeclaringType is IComplexType complexType
            ? FindComplex(complexType.ComplexProperty)?.Property(property)
            : Entry.Property(property);
    }

    private ComplexPropertyEntry? FindComplex(IComplexProperty complex)
    {
        var entry = complex.DeclaringType is IComplexType outer
            ? FindComplex(outer.ComplexProperty)?.ComplexProperty(complex)
            : Entry.ComplexProperty(complex);
        return entry?.CurrentValue is null ? null : entry;
    }
}
