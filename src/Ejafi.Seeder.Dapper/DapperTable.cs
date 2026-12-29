namespace Ejafi.Seeder.Dapper;

internal sealed record DapperTable(string QuotedName, IReadOnlyList<DapperColumn> Columns, SeedTable Description)
{
    public required IReadOnlyList<DapperColumn> KeyColumns { get; init; }
}
