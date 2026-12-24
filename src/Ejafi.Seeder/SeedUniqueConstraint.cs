namespace Ejafi.Seeder;

/// <summary>Describes a key or unique index, whose columns can't repeat a combination of values.</summary>
public sealed class SeedUniqueConstraint(IReadOnlyList<SeedColumn> columns)
{
    /// <summary>The columns whose combined values are unique.</summary>
    public IReadOnlyList<SeedColumn> Columns { get; } = columns;
}
