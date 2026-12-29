using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests;

public abstract class LinkTests(DatabaseServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_ReturnsSavedKeysAndLinks_WhenChildIsAddedFirst()
    {
        var plan = new SeedPlan()
            .Add<OrderEntity>(20)
            .Add<CustomerEntity>(5);

        var added = await SeedAsync(plan);

        var customerIds = await Connection.QueryAsync<int>("SELECT Id FROM sales.Customer;");
        added.Find<CustomerEntity>().Select(customer => customer.Id).Should().HaveCount(5).And.BeEquivalentTo(customerIds);
        var orders = await Connection.QueryAsync<OrderEntity>("SELECT Id, CustomerId FROM sales.Orders;");
        added.Find<OrderEntity>().Should().HaveCount(20).And.BeEquivalentTo(
            orders,
            options => options.Including(order => order.Id).Including(order => order.CustomerId));
    }

    [Fact]
    public async Task SeedAsync_LeavesSomeLinksNull_WhenRelationshipIsOptional()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(5)
            .Add<CouponEntity>(5)
            .Add<OrderEntity>(200);

        await SeedAsync(plan);

        var unlinked = await CountAsync("sales.Orders WHERE CouponId IS NULL");
        unlinked.Should().BeInRange(1, 199);
    }

    [Fact]
    public async Task SeedAsync_LinksToAssignedKeys_WhenKeyHasDatabaseDefault()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(4)
            .Add<CouponEntity>(6)
            .Add<CouponGrantEntity>(24);

        await SeedAsync(plan);

        var grants = await CountAsync("sales.CouponGrant");
        grants.Should().Be(24);
    }

    [Fact]
    public async Task SeedAsync_PicksParentsFromOneTenant_WhenForeignKeysShareTenantColumn()
    {
        var plan = new SeedPlan()
            .Add<TicketEntity>(50)
            .Add<ProjectEntity>(9)
            .Add<MemberEntity>(9)
            .Add<TenantEntity>(3);

        await SeedAsync(plan);

        var tickets = await CountAsync("sales.Ticket");
        tickets.Should().Be(50);
    }

    [Fact]
    public async Task SeedAsync_BuildsTree_WhenParentIsSameType()
    {
        var plan = new SeedPlan().Add<CategoryEntity>(50);

        await SeedAsync(plan);

        var nested = await CountAsync("sales.Categories WHERE ParentId IS NOT NULL");
        nested.Should().BeInRange(1, 49);
    }

    [Fact]
    public async Task SeedAsync_LinksToSavedRows_WhenPlanUsesExisting()
    {
        await SeedAsync(new SeedPlan().Add<CustomerEntity>(3));
        var plan = new SeedPlan()
            .Add<OrderEntity>(10)
            .UseExisting<CustomerEntity>();

        await SeedAsync(plan);

        var orders = await CountAsync("sales.Orders");
        orders.Should().Be(10);
        var customers = await CountAsync("sales.Customer");
        customers.Should().Be(3);
    }

    [Fact]
    public async Task SeedAsync_LinksToSavedRecords_WhenRowTypeHasConstructor()
    {
        await SeedAsync(new SeedPlan().Add<TenantEntity>(2).Add<MemberEntity>(20).Add<ProjectRecord>(20));
        var plan = new SeedPlan()
            .UseExisting<TenantEntity>()
            .UseExisting<MemberEntity>()
            .UseExisting<ProjectRecord>()
            .Add<TicketEntity>(10);

        await SeedAsync(plan);

        var tickets = await CountAsync("sales.Ticket");
        tickets.Should().Be(10);
    }

    [Fact]
    public async Task SeedAsync_ConvertsKeys_WhenPropertyTypesDifferFromColumns()
    {
        var plan = new SeedPlan()
            .Add<ShipmentStatusEntity>(1)
            .Add<ShipmentEntity>(3);

        var added = await SeedAsync(plan);

        added.Find<ShipmentStatusEntity>().Select(status => status.Id).Should().Equal(1L);
        added.Find<ShipmentEntity>().Should().HaveCount(3).And.AllSatisfy(shipment => shipment.StatusId.Should().Be(ShipmentStatus.Sent));
    }

    [Fact]
    public async Task SeedAsync_LeavesLinkNull_WhenPlanLeavesOutOptionalParent()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1)
            .Add<OrderEntity>(10);

        await SeedAsync(plan);

        var unlinked = await CountAsync("sales.Orders WHERE CouponId IS NULL");
        unlinked.Should().Be(10);
    }

    [Fact]
    public async Task SeedAsync_KeepsForeignKey_WhenPlanLeavesOutParent()
    {
        var customers = await SeedAsync(new SeedPlan().Add<CustomerEntity>(3));
        var customerId = customers.Find<CustomerEntity>()[1].Id;
        var plan = new SeedPlan().Add(new Fake<OrderEntity>().With(order => order.CustomerId, customerId), 4);

        var added = await SeedAsync(plan);

        added.Find<OrderEntity>().Select(order => order.CustomerId).Should().HaveCount(4).And.AllBeEquivalentTo(customerId);
    }

    [Fact]
    public async Task SeedAsync_LinksToSavedRecords_WhenColumnOrderDiffersFromConstructor()
    {
        await SeedAsync(new SeedPlan().Add<CountryRecord>(3));
        var plan = new SeedPlan()
            .UseExisting<CountryRecord>()
            .Add<CityEntity>(5);

        await SeedAsync(plan);

        var cities = await CountAsync("sales.City");
        cities.Should().Be(5);
    }

    [Fact]
    public async Task SeedAsync_ThrowsForParent_WhenSavedParentHasNoKeyProperty()
    {
        await SeedAsync(new SeedPlan().Add<CustomerEntity>(1));
        var plan = new SeedPlan()
            .UseExisting<CustomerWithoutKey>()
            .Add<OrderEntity>(1);

        var seed = () => SeedAsync(plan);

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<CustomerWithoutKey>();
    }
}
