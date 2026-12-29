namespace Ejafi.Seeder.Databases;

internal sealed record CatalogLink(DatabaseTableName Table, string ForeignKeyName, string ColumnName)
{
    public required DatabaseTableName ParentTable { get; init; }

    public required string ParentColumnName { get; init; }
}
