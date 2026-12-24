using Ejafi.Lookalike;
using Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

namespace Ejafi.Seeder.EntityFramework.IntegrationTests;

public sealed class RecipeTests(PostgresServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_KeepsForeignKey_WhenRecipeSetsIt()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(3)
            .Add<CouponEntity>(3)
            .Add(new Fake<OrderEntity>().With(order => order.CouponId, (Guid?)null), 40);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var unlinked = await context.Orders.CountAsync(order => order.CouponId == null, CancellationToken);
        unlinked.Should().Be(40);
    }

    [Fact]
    public async Task SeedAsync_KeepsNavigation_WhenRecipeSetsIt()
    {
        var customer = new CustomerEntity { Email = CreateFake().Internet.Email() };
        var plan = new SeedPlan().Add(new Fake<OrderEntity>().With(order => order.Customer, customer), 10);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var owned = await context.Orders.CountAsync(order => order.Customer != null && order.Customer.Email == customer.Email, CancellationToken);
        owned.Should().Be(10);
    }

    [Fact]
    public async Task SeedAsync_RepeatsGuidKeys_WhenSeedIsRepeated()
    {
        var plan = new SeedPlan().Add<CouponEntity>(5);
        await using var first = OpenDatabase();
        await plan.SeedAsync(first, CreateFake(), CancellationToken);
        var firstIds = first.Coupons.Local
            .Select(coupon => coupon.Id)
            .ToList();
        await first.Coupons.ExecuteDeleteAsync(CancellationToken);

        await using var second = OpenDatabase();
        await plan.SeedAsync(second, CreateFake(), CancellationToken);

        second.Coupons.Local.Select(coupon => coupon.Id).Should().BeEquivalentTo(firstIds);
    }
}
