using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

internal sealed record DapperTable(DatabaseTable Definition, IReadOnlyList<DapperColumn> Columns, SeedTable Description);
