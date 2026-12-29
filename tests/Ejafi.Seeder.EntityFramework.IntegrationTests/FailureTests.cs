using Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

namespace Ejafi.Seeder.EntityFramework.IntegrationTests;

public abstract class FailureTests(DatabaseServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_ThrowsForChild_WhenUniqueParentsRunOut()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(3)
            .Add<ProfileEntity>(4);

        var seed = () => SeedAsync(plan);

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.RowType.Should().Be<ProfileEntity>();
    }

    [Fact]
    public async Task SeedAsync_ReportsMissingParent_WhenPlanLeavesOutRequiredParent()
    {
        var plan = new SeedPlan().Add<OrderEntity>(1);

        var seed = () => SeedAsync(plan);

        var failure = await seed.Should().ThrowAsync<SeedException>();
        failure.Which.MissingParentType.Should().Be<CustomerEntity>();
    }

    [Fact]
    public async Task SeedAsync_ThrowsSeedException_WhenRequiredParentsFormCycle()
    {
        var plan = new SeedPlan()
            .Add<ChickenEntity>(1)
            .Add<EggEntity>(1);

        var seed = () => SeedAsync(plan);

        await seed.Should().ThrowAsync<SeedException>();
    }
}
