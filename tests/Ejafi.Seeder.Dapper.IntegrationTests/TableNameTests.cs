using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests;

public sealed class TableNameTests(SqlServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_UsesNamedTable_WhenTypeHasTableAttribute()
    {
        var plan = new SeedPlan().Add<ArchivedInvoice>(2);

        await SeedAsync(plan);

        var invoices = await CountAsync("archive.Invoice");
        invoices.Should().Be(2);
    }

    [Fact]
    public async Task SeedAsync_ThrowsForType_WhenTwoTablesMatch()
    {
        var seed = () => SeedAsync(new SeedPlan().Add<InvoiceEntity>(1));

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<InvoiceEntity>();
    }

    [Fact]
    public async Task SeedAsync_ThrowsForType_WhenNoTableMatches()
    {
        var seed = () => SeedAsync(new SeedPlan().Add<VoucherEntity>(1));

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<VoucherEntity>();
    }

    [Fact]
    public async Task SeedAsync_ThrowsForSecondType_WhenTwoTypesMatchOneTable()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1)
            .Add<Customer>(1);

        var seed = () => SeedAsync(plan);

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<Customer>();
    }

    [Fact]
    public async Task SeedAsync_ThrowsForChild_WhenPlanLeavesOutRequiredParent()
    {
        var seed = () => SeedAsync(new SeedPlan().Add<OrderEntity>(1));

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<OrderEntity>();
    }

    [Fact]
    public async Task SeedAsync_UsesCurrentTable_WhenHistoryTableHasSameName()
    {
        await SeedAsync(new SeedPlan().Add<ShelfEntity>(2));

        var shelves = await CountAsync("sales.Shelf");
        shelves.Should().Be(2);
    }

    [Fact]
    public async Task SeedAsync_ThrowsForType_WhenTypeIsCalledEntity()
    {
        var seed = () => SeedAsync(new SeedPlan().Add<Entity>(1));

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<Entity>();
    }
}
