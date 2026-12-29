using System.Reflection;

namespace Ejafi.Seeder;

/// <summary>Describes how a row links to its parent, so the core can pick one.</summary>
public sealed class SeedForeignKey
{
    /// <summary>The parent's row type, or null when the plan doesn't use the parent's table and the store can't tell its type.</summary>
    public required Type? ParentType { get; init; }

    /// <summary>What a missing parent is called in the failure a plan's author reads, such as its type or its table.</summary>
    public required string ParentName { get; init; }

    /// <summary>The child's columns, in the order of <see cref="ParentColumns"/>.</summary>
    public required IReadOnlyList<SeedColumn> Columns { get; init; }

    /// <summary>The parent's key columns that <see cref="Columns"/> copy.</summary>
    public required IReadOnlyList<SeedColumn> ParentColumns { get; init; }

    /// <summary>Whether every child needs a parent.</summary>
    public required bool IsRequired { get; init; }

    /// <summary>The child's property that refers to the parent object, when the row type has one.</summary>
    public PropertyInfo? Navigation { get; init; }
}
