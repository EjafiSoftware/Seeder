using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnSqlServer;

public sealed class SqlServerTableNameTests(SqlServer server, ITestOutputHelper output) : TableNameTests(server, output)
{
    [Fact]
    public async Task SeedAsync_UsesCurrentTable_WhenHistoryTableHasSameName()
    {
        await SeedAsync(new SeedPlan().Add<ShelfEntity>(2));

        var shelves = await CountAsync("sales.Shelf");
        shelves.Should().Be(2);
    }
}
