using System.Reflection;

namespace Ejafi.Seeder.Tests;

/// <summary>Reads and writes a plain object's properties, for <see cref="FakeSeedStore"/>, whose tables don't have database-filled columns.</summary>
internal sealed class FakeSeedRow(object instance) : ISeedRow
{
    public object Instance { get; } = instance;

    public object? GetValue(SeedColumn column) => GetMember(column).GetValue(Instance);

    public void SetValue(SeedColumn column, object? value) => GetMember(column).SetValue(Instance, value);

    public void CopyKey(SeedColumn column, ISeedRow parent, SeedColumn parentColumn) =>
        SetValue(column, parent.GetValue(parentColumn));

    public void LeaveToDatabase(SeedColumn column) => throw new NotSupportedException();

    private static PropertyInfo GetMember(SeedColumn column) =>
        column.Member ?? throw new InvalidOperationException("Every column in a test's table needs a property.");
}
