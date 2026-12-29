namespace Ejafi.Seeder;

/// <summary>Describes a key or unique index, whose columns can't repeat a combination of values.</summary>
public sealed class SeedUniqueConstraint(IReadOnlyList<SeedColumn> columns)
{
    /// <summary>The columns whose combined values are unique.</summary>
    public IReadOnlyList<SeedColumn> Columns { get; } = columns;

    /// <summary>Whether several rows can leave a column null. SQL Server allows one such row unless the index filters nulls out.</summary>
    public bool CanRepeatNull { get; init; } = true;
}
