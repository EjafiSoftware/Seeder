namespace Ejafi.Seeder.Dapper;

internal sealed record CatalogDetails(
    ILookup<int, CatalogColumn> Columns,
    ILookup<int, CatalogUniqueColumn> UniqueColumns,
    ILookup<int, CatalogForeignKeyColumn> ForeignKeyColumns);
