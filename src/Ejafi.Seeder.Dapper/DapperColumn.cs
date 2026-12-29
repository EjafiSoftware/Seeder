namespace Ejafi.Seeder.Dapper;

internal sealed record DapperColumn(CatalogColumn Definition, SeedColumn Description, bool IsReadBack);
