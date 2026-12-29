using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnSqlServer;

public sealed class SqlServerTableNameTests(SqlServer server, ITestOutputHelper output) : TableNameTests(server, output)
{
    [Fact]
    public async Task SeedAsync_UsesCurrentTable_WhenHistoryTableHasSameName()
    {
        await SeedAsync(new SeedPlan().Add<ShelfEntity>(2));

        var shelves = await CountAsync("sales.Shelf");
        shelves.Should().Be(2);
    }

    [Fact]
    public async Task SeedAsync_LeavesLinkNull_WhenLoginCannotSeeOptionalParent()
    {
        await Connection.ExecuteAsync("""
            CREATE TABLE sales.Note (Id int IDENTITY PRIMARY KEY, CustomerId int NULL REFERENCES sales.Customer);
            CREATE USER clerk WITHOUT LOGIN;
            GRANT SELECT, INSERT ON sales.Note TO clerk;
            EXECUTE AS USER = 'clerk';
            """);

        await SeedAsync(new SeedPlan().Add<NoteEntity>(5));

        var unlinked = await CountAsync("sales.Note WHERE CustomerId IS NULL");
        unlinked.Should().Be(5);
    }
}
