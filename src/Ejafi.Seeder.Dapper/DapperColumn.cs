using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder.Dapper;

internal sealed record DapperColumn(DatabaseColumn Definition, SeedColumn Description)
{
    public bool IsReturned { get; init; }

    public string? Alias { get; init; }
}
