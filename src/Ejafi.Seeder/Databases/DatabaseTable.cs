namespace Ejafi.Seeder.Databases;

/// <summary>Describes a table as the database reports it, without any row type.</summary>
public sealed record DatabaseTable(DatabaseTableName Name)
{
    /// <summary>The table's columns, in order.</summary>
    public required IReadOnlyList<DatabaseColumn> Columns { get; init; }

    /// <summary>The primary key and the unique indexes, over columns in <see cref="Columns"/>.</summary>
    public required IReadOnlyList<DatabaseUniqueIndex> UniqueIndexes { get; init; }

    /// <summary>The foreign keys, over columns in <see cref="Columns"/>.</summary>
    public required IReadOnlyList<DatabaseForeignKey> ForeignKeys { get; init; }
}
