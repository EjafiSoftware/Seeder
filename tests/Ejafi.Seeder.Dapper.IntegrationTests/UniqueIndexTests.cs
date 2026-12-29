using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests;

public sealed class UniqueIndexTests(SqlServer server, ITestOutputHelper output) : ShopTests(server, output)
{
    [Fact]
    public async Task SeedAsync_LeavesOneLinkNull_WhenUniqueColumnCannotRepeatNull()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(20)
            .Add<SeatEntity>(21);

        await SeedAsync(plan);

        var unlinked = await CountAsync("sales.Seat WHERE CustomerId IS NULL");
        unlinked.Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_LeavesManyLinksNull_WhenUniqueIndexFiltersNulls()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1)
            .Add<LockerEntity>(10);

        await SeedAsync(plan);

        var unlinked = await CountAsync("sales.Locker WHERE CustomerId IS NULL");
        unlinked.Should().BeInRange(9, 10);
    }

    [Fact]
    public async Task SeedAsync_DrawsRowAgain_WhenUniqueValueRepeats()
    {
        var plan = new SeedPlan().Add(
            new Fake<CustomerEntity>().With(customer => customer.Email, fake => $"{fake.Random.Int(1, 30)}@example.com"),
            25);

        await SeedAsync(plan);

        var customers = await CountAsync("sales.Customer");
        customers.Should().Be(25);
    }

    [Fact]
    public async Task SeedAsync_LeavesOneLinkNull_WhenUniqueIndexFiltersAnotherColumn()
    {
        var plan = new SeedPlan()
            .Add<CustomerEntity>(30)
            .Add(new Fake<BadgeEntity>().With(badge => badge.IsDeleted, false), 31);

        await SeedAsync(plan);

        var unlinked = await CountAsync("sales.Badge WHERE CustomerId IS NULL");
        unlinked.Should().Be(1);
    }
}
