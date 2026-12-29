namespace Ejafi.Seeder.Databases;

/// <summary>Describes a foreign key, whose columns are in the order of <paramref name="ParentColumnNames"/>.</summary>
public sealed record DatabaseForeignKey(
    IReadOnlyList<string> ColumnNames,
    DatabaseTableName ParentTable,
    IReadOnlyList<string> ParentColumnNames);
