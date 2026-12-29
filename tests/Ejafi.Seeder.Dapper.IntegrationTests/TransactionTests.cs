using System.Data;
using System.Transactions;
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

    [Fact]
    public async Task SeedAsync_LeavesCommitToCaller_WhenCallerPassesTransaction()
    {
        await using var transaction = await Connection.BeginTransactionAsync(CancellationToken);
        await new SeedPlan()
            .Add<CustomerEntity>(3)
            .SeedAsync(transaction, CreateFake(), CancellationToken);
        var plan = new SeedPlan()
            .UseExisting<CustomerEntity>()
            .Add<OrderEntity>(4);

        var added = await plan.SeedAsync(transaction, CreateFake(), CancellationToken);

        added.Find<OrderEntity>().Should().HaveCount(4);
        await transaction.RollbackAsync(CancellationToken);
        var customers = await CountAsync("sales.Customer");
        customers.Should().Be(0);
    }

    [Fact]
    public async Task SeedAsync_ThrowsArgumentException_WhenTransactionHasEnded()
    {
        await using var transaction = await Connection.BeginTransactionAsync(CancellationToken);
        await transaction.RollbackAsync(CancellationToken);

        var seed = () => new SeedPlan().Add<TenantEntity>(1).SeedAsync(transaction, CreateFake(), CancellationToken);

        await seed.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task SeedAsync_LeavesCommitToCaller_WhenTransactionScopeIsOpen()
    {
        await Connection.CloseAsync();
        using (new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            await SeedAsync(new SeedPlan().Add<TenantEntity>(3));
        }

        var tenants = await CountAsync("sales.Tenant");
        tenants.Should().Be(0);
    }
}
