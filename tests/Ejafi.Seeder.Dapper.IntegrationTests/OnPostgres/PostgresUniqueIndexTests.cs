using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnPostgres;

public sealed class PostgresUniqueIndexTests(PostgresServer server, ITestOutputHelper output) : UniqueIndexTests(server, output)
{
    [Fact]
    public async Task SeedAsync_LeavesOneLinkNull_WhenUniqueColumnCannotRepeatNull()
    {
        await Connection.ExecuteAsync("""
            CREATE TABLE sales.Seat
            (
                Id int GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                CustomerId int NULL UNIQUE NULLS NOT DISTINCT REFERENCES sales.Customer
            );
            """);
        var plan = new SeedPlan()
            .Add<CustomerEntity>(20)
            .Add<SeatEntity>(21);

        await SeedAsync(plan);

        var unlinked = await CountAsync("sales.Seat WHERE CustomerId IS NULL");
        unlinked.Should().Be(1);
    }
}
