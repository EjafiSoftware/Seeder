using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnSqlServer;

public sealed class SqlServerUniqueIndexTests(SqlServer server, ITestOutputHelper output) : UniqueIndexTests(server, output)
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
