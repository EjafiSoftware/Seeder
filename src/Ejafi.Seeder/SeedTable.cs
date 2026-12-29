using System.Reflection;

namespace Ejafi.Seeder;

/// <summary>Describes what the database requires of one row type.</summary>
public sealed record SeedTable
{
    /// <summary>The type whose objects are the table's rows.</summary>
    public required Type RowType { get; init; }

    /// <summary>Every column the core may fill or link.</summary>
    public required IReadOnlyList<SeedColumn> Columns { get; init; }

    /// <summary>The links to parent rows.</summary>
    public required IReadOnlyList<SeedForeignKey> ForeignKeys { get; init; }

    /// <summary>The keys and unique indexes.</summary>
    public required IReadOnlyList<SeedUniqueConstraint> UniqueConstraints { get; init; }

    /// <summary>The properties that stay empty unless a recipe sets them, such as those that refer to other rows.</summary>
    public IReadOnlyList<PropertyInfo> Navigations { get; init; } = [];
}
