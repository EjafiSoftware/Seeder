using System.Data;
using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;
using Microsoft.Data.SqlClient;

namespace Ejafi.Seeder.Dapper.IntegrationTests;

public sealed class TransactionTests(SqlServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_SavesEveryRow_WhenRowsExceedParameterLimit()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1500)
            .Add<OrderEntity>(3000)
            .Add(new Fake<OrderLineEntity>().With(line => line.LineNumber, fake => fake.Index), 100);

        await SeedAsync(plan);

        var orders = await CountAsync("sales.Orders");
        orders.Should().Be(3000);
        var lines = await CountAsync("sales.Order_Lines");
        lines.Should().Be(100);
    }

    [Fact]
    public async Task SeedAsync_SavesNothing_WhenDatabaseRejectsRow()
    {
        var plan = new SeedPlan()
            .Add(new Fake<RefundEntity>().With(refund => refund.Amount, 1), 5)
            .Add(new Fake<RefundEntity>().With(refund => refund.Amount, 100), 1);

        var seed = () => SeedAsync(plan);

        await seed.Should().ThrowAsync<SqlException>();
        var refunds = await CountAsync("sales.Refund");
        refunds.Should().Be(0);
    }

    [Fact]
    public async Task SeedAsync_ClosesConnection_WhenConnectionWasClosed()
    {
        await Connection.CloseAsync();

        await SeedAsync(new SeedPlan().Add<TenantEntity>(3));

        Connection.State.Should().Be(ConnectionState.Closed);
        var tenants = await CountAsync("sales.Tenant");
        tenants.Should().Be(3);
    }
}
