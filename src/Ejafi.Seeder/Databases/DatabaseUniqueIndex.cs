namespace Ejafi.Seeder.Databases;

/// <summary>Describes a primary key or a unique index.</summary>
public sealed record DatabaseUniqueIndex(IReadOnlyList<string> ColumnNames)
{
    /// <summary>Whether this is the table's primary key.</summary>
    public bool IsPrimaryKey { get; init; }

    /// <summary>Whether several rows can hold null in the index's columns.</summary>
    public bool CanRepeatNull { get; init; }
}
