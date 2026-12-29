using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnSqlServer;

public sealed class SqlServerColumnTests(SqlServer server, ITestOutputHelper output) : ColumnTests(server, output)
{
    [Fact]
    public async Task SeedAsync_LeavesPropertyAtDefault_WhenDatabaseCannotReturnColumn()
    {
        var plan = new SeedPlan().Add<ProductEntity>(2);

        var added = await SeedAsync(plan);

        added.Find<ProductEntity>().Select(product => product.TenantCount).Should().Equal(0, 0);
    }

    [Fact]
    public async Task SeedAsync_KeepsExactTime_WhenDateIsBeforeDateTimeRange()
    {
        var placedAt = new DateTime(1600, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddTicks(1234567);
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1)
            .Add(new Fake<OrderEntity>().With(order => order.PlacedAt, placedAt), 1);

        await SeedAsync(plan);

        var saved = await Connection.ExecuteScalarAsync<DateTime>("SELECT PlacedAt FROM sales.Orders;");
        saved.Should().Be(placedAt);
    }
}
