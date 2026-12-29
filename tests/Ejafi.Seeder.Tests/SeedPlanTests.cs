using Ejafi.Lookalike;
using Ejafi.Seeder.Tests.Shop;
using Microsoft.Extensions.Time.Testing;

namespace Ejafi.Seeder.Tests;

public sealed class SeedPlanTests(ITestOutputHelper output)
{
    private readonly Fake _fake = new(new FakeTimeProvider(new DateTimeOffset(2025, 6, 15, 0, 0, 0, TimeSpan.Zero)), new TestSeed(output).Value);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SeedAsync_LinksEveryChildToAnAddedParent_WhenChildIsAddedFirst()
    {
        var store = new FakeSeedStore(ShopTables.Customers, ShopTables.Coupons, ShopTables.Orders);
        var plan = new SeedPlan()
            .Add<Order>(20)
            .Add<Customer>(5);

        await plan.SeedAsync(store, _fake, CancellationToken);

        var customerIds = store.FindSaved<Customer>().Select(customer => customer.Id);
        store.FindSaved<Order>().Select(order => order.CustomerId).Should().HaveCount(20).And.BeSubsetOf(customerIds);
    }

    [Fact]
    public async Task SeedAsync_LinksToExistingRows_WhenPlanUsesExisting()
    {
        var customer = _fake.Make<Customer>();
        var store = new FakeSeedStore(ShopTables.Customers, ShopTables.Coupons, ShopTables.Orders) { Existing = [customer] };
        var plan = new SeedPlan()
            .Add<Order>(1)
            .UseExisting<Customer>();

        await plan.SeedAsync(store, _fake, CancellationToken);

        store.FindSaved<Order>().Select(order => order.CustomerId).Should().Equal(customer.Id);
    }

    [Fact]
    public async Task SeedAsync_LeavesSomeLinksNull_WhenRelationshipIsOptional()
    {
        var store = new FakeSeedStore(ShopTables.Customers, ShopTables.Coupons, ShopTables.Orders);
        var plan = new SeedPlan()
            .Add<Customer>(5)
            .Add<Coupon>(5)
            .Add<Order>(200);

        await plan.SeedAsync(store, _fake, CancellationToken);

        store.FindSaved<Order>().Count(order => order.CouponId is null).Should().BeInRange(1, 199);
    }

    [Fact]
    public async Task SeedAsync_KeepsForeignKey_WhenRecipeSetsIt()
    {
        var customerId = _fake.Random.Int(1, int.MaxValue);
        var store = new FakeSeedStore(ShopTables.Customers, ShopTables.Coupons, ShopTables.Orders);
        var plan = new SeedPlan()
            .Add<Customer>(5)
            .Add(new Fake<Order>().With(order => order.CustomerId, customerId), 1);

        await plan.SeedAsync(store, _fake, CancellationToken);

        store.FindSaved<Order>().Select(order => order.CustomerId).Should().Equal(customerId);
    }

    [Fact]
    public async Task SeedAsync_PicksParentsFromOneTenant_WhenForeignKeysShareTenantColumn()
    {
        var store = new FakeSeedStore(ShopTables.Projects, ShopTables.Members, ShopTables.Tickets);
        var plan = new SeedPlan()
            .Add(new Fake<Project>().With(project => project.TenantId, 1), 1)
            .Add(new Fake<Member>().With(member => member.TenantId, fake => fake.Index), 10)
            .Add<Ticket>(5);

        await plan.SeedAsync(store, _fake, CancellationToken);

        var member = store.FindSaved<Member>().Single(member => member.TenantId == 1);
        store.FindSaved<Ticket>().Select(ticket => ticket.MemberId).Should().HaveCount(5).And.AllBeEquivalentTo(member.Id);
    }

    [Fact]
    public async Task SeedAsync_GivesEachParentOneChild_WhenForeignKeyIsUnique()
    {
        var store = new FakeSeedStore(ShopTables.Customers, ShopTables.Profiles);
        var plan = new SeedPlan()
            .Add<Customer>(50)
            .Add<Profile>(50);

        await plan.SeedAsync(store, _fake, CancellationToken);

        var customerIds = store.FindSaved<Customer>().Select(customer => customer.Id);
        store.FindSaved<Profile>().Select(profile => profile.CustomerId).Should().BeEquivalentTo(customerIds);
    }

    [Fact]
    public async Task SeedAsync_ThrowsForChild_WhenUniqueParentsRunOut()
    {
        var store = new FakeSeedStore(ShopTables.Customers, ShopTables.Profiles);
        var plan = new SeedPlan()
            .Add<Customer>(3)
            .Add<Profile>(4);

        var seed = () => plan.SeedAsync(store, _fake, CancellationToken);

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<Profile>();
    }

    [Fact]
    public async Task SeedAsync_ReportsMissingParent_WhenPlanLeavesOutRequiredParent()
    {
        var store = new FakeSeedStore(ShopTables.Customers, ShopTables.Profiles);
        var plan = new SeedPlan().Add<Profile>(1);

        var seed = () => plan.SeedAsync(store, _fake, CancellationToken);

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.MissingParentType.Should().Be<Customer>();
    }

    [Fact]
    public async Task SeedAsync_LeavesLinkNull_WhenOptionalParentTypeIsUnknown()
    {
        var customerId = _fake.Random.Int(1, int.MaxValue);
        var store = new FakeSeedStore(ShopTables.OrdersWithoutParentTypes);
        var plan = new SeedPlan().Add(new Fake<Order>().With(order => order.CustomerId, customerId), 5);

        await plan.SeedAsync(store, _fake, CancellationToken);

        store.FindSaved<Order>().Select(order => order.CouponId).Should().HaveCount(5).And.AllSatisfy(couponId => couponId.Should().BeNull());
    }

    [Fact]
    public async Task SeedAsync_ThrowsSeedException_WhenUniqueColumnCannotRepeatNull()
    {
        var customerId = _fake.Random.Int(1, int.MaxValue);
        var store = new FakeSeedStore(ShopTables.OrdersWithOneNullCoupon);
        var plan = new SeedPlan().Add(new Fake<Order>().With(order => order.CustomerId, customerId), 2);

        var seed = () => plan.SeedAsync(store, _fake, CancellationToken);

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<Order>();
    }

    [Fact]
    public void RowTypes_ListsEachTypeOnce_WhenPlanRepeatsType()
    {
        var plan = new SeedPlan()
            .Add<Order>(1)
            .Add<Order>(1)
            .Add<Customer>(1)
            .UseExisting<Customer>()
            .UseExisting<Coupon>();

        plan.RowTypes.Should().BeEquivalentTo([typeof(Order), typeof(Customer), typeof(Coupon)]);
    }

    [Fact]
    public async Task SeedAsync_ThrowsSeedException_WhenRequiredParentsFormCycle()
    {
        var store = new FakeSeedStore(ShopTables.Chickens, ShopTables.Eggs);
        var plan = new SeedPlan()
            .Add<Chicken>(1)
            .Add<Egg>(1);

        var seed = () => plan.SeedAsync(store, _fake, CancellationToken);

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.MissingParentType.Should().BeNull();
    }

    [Fact]
    public async Task SeedAsync_ShortensText_WhenColumnHasMaxLength()
    {
        var store = new FakeSeedStore(ShopTables.Customers);
        var plan = new SeedPlan().Add<Customer>(20);

        await plan.SeedAsync(store, _fake, CancellationToken);

        store.FindSaved<Customer>().Max(customer => customer.Name.Length).Should().Be(3);
    }

    [Fact]
    public async Task SeedAsync_ShortensBytes_WhenColumnHasMaxLength()
    {
        var store = new FakeSeedStore(ShopTables.Customers);
        var plan = new SeedPlan().Add<Customer>(20);

        await plan.SeedAsync(store, _fake, CancellationToken);

        store.FindSaved<Customer>().Max(customer => customer.Photo.Length).Should().Be(2);
    }

    [Fact]
    public async Task SeedAsync_ScalesNumbersDown_WhenColumnHasPrecision()
    {
        var store = new FakeSeedStore(ShopTables.Customers);
        var plan = new SeedPlan().Add<Customer>(20);

        await plan.SeedAsync(store, _fake, CancellationToken);

        store.FindSaved<Customer>().Max(customer => customer.Balance).Should().BeInRange(0.01m, 99.99m);
    }

    [Fact]
    public async Task SeedAsync_ReturnsOnlyAddedRows_WhenPlanUsesExisting()
    {
        var customer = _fake.Make<Customer>();
        var store = new FakeSeedStore(ShopTables.Customers, ShopTables.Coupons, ShopTables.Orders) { Existing = [customer] };
        var plan = new SeedPlan()
            .Add<Order>(3)
            .UseExisting<Customer>();

        var added = await plan.SeedAsync(store, _fake, CancellationToken);

        added.Find<Order>().Should().HaveCount(3).And.Equal(store.FindSaved<Order>());
        added.Find<Customer>().Should().BeEmpty();
    }

    [Theory]
    [InlineData(30, 0)]
    [InlineData(38, 30)]
    [InlineData(5, -2)]
    [InlineData(2, 40)]
    public async Task SeedAsync_SavesEveryRow_WhenColumnScaleIsUnusual(int precision, int scale)
    {
        var balance = new SeedColumn { Member = typeof(Customer).GetProperty(nameof(Customer.Balance)), Precision = precision, Scale = scale };
        var store = new FakeSeedStore(ShopTables.Customers with { Columns = [balance], UniqueConstraints = [] });
        var plan = new SeedPlan().Add<Customer>(5);

        await plan.SeedAsync(store, _fake, CancellationToken);

        store.FindSaved<Customer>().Should().HaveCount(5);
    }
}
