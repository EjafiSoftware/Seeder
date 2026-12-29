using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnPostgres;

public sealed class PostgresTableNameTests(PostgresServer server, ITestOutputHelper output) : TableNameTests(server, output)
{
    [Fact]
    public async Task SeedAsync_UsesExactName_WhenTablesDifferOnlyByCase()
    {
        await Connection.ExecuteAsync("""
            CREATE TABLE sales."Crate" (Id serial PRIMARY KEY);
            CREATE TABLE sales.crate (Id serial PRIMARY KEY);
            """);

        await SeedAsync(new SeedPlan().Add<CrateEntity>(2));

        var crates = await CountAsync("sales.\"Crate\"");
        crates.Should().Be(2);
    }

    [Fact]
    public async Task SeedAsync_ThrowsForType_WhenLoginCannotReadTable()
    {
        await Connection.ExecuteAsync("SET ROLE pg_read_all_stats;");

        var seed = () => SeedAsync(new SeedPlan().Add<TenantEntity>(1));

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<TenantEntity>();
    }

    [Fact]
    public async Task SeedAsync_ThrowsForType_WhenTriggerDiscardsRow()
    {
        await Connection.ExecuteAsync("""
            CREATE FUNCTION sales.Discard() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RETURN NULL; END; $$;
            CREATE TRIGGER DiscardTenants BEFORE INSERT ON sales.Tenant FOR EACH ROW EXECUTE FUNCTION sales.Discard();
            """);

        var seed = () => SeedAsync(new SeedPlan().Add<TenantEntity>(1));

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<TenantEntity>();
    }
}
