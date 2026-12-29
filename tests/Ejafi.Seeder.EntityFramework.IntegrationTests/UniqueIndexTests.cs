using Ejafi.Lookalike;
using Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

namespace Ejafi.Seeder.EntityFramework.IntegrationTests;

public abstract class UniqueIndexTests(DatabaseServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_DrawsRowAgain_WhenUniqueValueRepeats()
    {
        var plan = new SeedPlan().Add(
            new Fake<CustomerEntity>().With(customer => customer.Email, fake => $"{fake.Random.Int(1, 30)}@example.com"),
            25);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var customers = await context.Customers.CountAsync(CancellationToken);
        customers.Should().Be(25);
    }

    [Fact]
    public async Task SeedAsync_GivesEachParentOneChild_WhenRelationshipIsOneToOne()
    {
        const int Pairs = 300;
        var plan = new SeedPlan()
            .Add(new Fake<CustomerEntity>().With(customer => customer.Email, fake => $"{fake.Index}@example.com"), Pairs)
            .Add(new Fake<ProfileEntity>().With(profile => profile.Views, fake => FailAfter(fake.Index, Pairs)), Pairs);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var parents = await context.Profiles
            .Select(profile => profile.CustomerId)
            .Distinct()
            .CountAsync(CancellationToken);
        parents.Should().Be(Pairs);
    }

    [Fact]
    public async Task SeedAsync_FillsEveryPair_WhenJoinTableKeyHasTwoParents()
    {
        var plan = new SeedPlan()
            .Add<CouponGrantEntity>(24)
            .Add<CustomerEntity>(4)
            .Add<CouponEntity>(6);

        await SeedAsync(plan);

        await using var context = OpenDatabase();
        var grants = await context.CouponGrants.CountAsync(CancellationToken);
        grants.Should().Be(24);
    }

    private static int FailAfter(int index, int count) =>
        index < count ? 0 : throw new InvalidOperationException("The plan drew a row again although an unused parent was left.");
}
