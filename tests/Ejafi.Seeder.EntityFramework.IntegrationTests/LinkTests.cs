using Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

namespace Ejafi.Seeder.EntityFramework.IntegrationTests;

public abstract class LinkTests(DatabaseServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_LinksEveryChildToASeededParent_WhenChildIsAddedFirst()
    {
        var plan = new SeedPlan()
            .Add<OrderEntity>(20)
            .Add<CustomerEntity>(5);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var linked = await context.Orders.CountAsync(order => order.Customer != null, CancellationToken);
        linked.Should().Be(20);
        var customers = await context.Customers.CountAsync(CancellationToken);
        customers.Should().Be(5);
    }

    [Fact]
    public async Task SeedAsync_LeavesSomeLinksNull_WhenRelationshipIsOptional()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(5)
            .Add<CouponEntity>(5)
            .Add<OrderEntity>(200);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var unlinked = await context.Orders.CountAsync(order => order.CouponId == null, CancellationToken);
        unlinked.Should().BeInRange(1, 199);
    }

    [Fact]
    public async Task SeedAsync_LinksRequiredSide_WhenCycleHasOptionalSide()
    {
        var plan = new SeedPlan()
            .Add<EmployeeEntity>(10)
            .Add<DepartmentEntity>(2);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var employees = await context.Employees.CountAsync(CancellationToken);
        employees.Should().Be(10);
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

        await using var context = OpenDatabase();
        var tickets = await context.Tickets.CountAsync(CancellationToken);
        tickets.Should().Be(50);
    }

    [Fact]
    public async Task SeedAsync_BuildsTree_WhenParentIsSameType()
    {
        var plan = new SeedPlan().Add<CategoryEntity>(50);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var nested = await context.Categories.CountAsync(category => category.Parent != null, CancellationToken);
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

        await using var context = OpenDatabase();
        var orders = await context.Orders.CountAsync(CancellationToken);
        orders.Should().Be(10);
        var customers = await context.Customers.CountAsync(CancellationToken);
        customers.Should().Be(3);
    }
}
