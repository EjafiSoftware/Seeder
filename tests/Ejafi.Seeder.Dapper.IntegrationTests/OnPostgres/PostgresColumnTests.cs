using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnPostgres;

public sealed class PostgresColumnTests(PostgresServer server, ITestOutputHelper output) : ColumnTests(server, output)
{
    [Fact]
    public async Task SeedAsync_KeepsClockTime_WhenColumnHasNoTimeZone()
    {
        await Connection.ExecuteAsync("SET TIME ZONE 'America/New_York';");
        var placedAt = new DateTime(1600, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddTicks(1234560);
        var plan = new SeedPlan()
            .Add<CustomerEntity>(1)
            .Add(new Fake<OrderEntity>().With(order => order.PlacedAt, placedAt), 1);

        await SeedAsync(plan);

        var saved = await Connection.ExecuteScalarAsync<DateTime>("SELECT PlacedAt FROM sales.Orders;");
        saved.Should().Be(placedAt);
    }

    [Fact]
    public async Task SeedAsync_KeepsInstant_WhenTimeHasOffset()
    {
        var sentAt = new DateTimeOffset(2024, 5, 1, 12, 0, 0, TimeSpan.FromHours(5));
        var plan = new SeedPlan().Add(new Fake<DocumentEntity>().With(document => document.SentAt, sentAt), 1);

        await SeedAsync(plan);

        var saved = await CountAsync("sales.Document WHERE SentAt = '2024-05-01 07:00:00+00'");
        saved.Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_ReturnsSavedKeysAndLinks_WhenNamesUseUnderscores()
    {
        await Connection.ExecuteAsync("""
            CREATE TABLE sales.warehouse_bin (warehouse_bin_id serial PRIMARY KEY, shelf_label varchar(12) NOT NULL);
            CREATE TABLE sales.stock_item
            (
                stock_item_id serial PRIMARY KEY,
                warehouse_bin_id int NOT NULL REFERENCES sales.warehouse_bin
            );
            """);
        await SeedAsync(new SeedPlan().Add<WarehouseBin>(2));
        var plan = new SeedPlan()
            .UseExisting<WarehouseBin>()
            .Add<StockItem>(6);

        var added = await SeedAsync(plan);

        added.Find<StockItem>().Select(item => item.StockItemId).Should().Equal(1, 2, 3, 4, 5, 6);
        added.Find<StockItem>().Should().AllSatisfy(item => item.WarehouseBinId.Should().BeInRange(1, 2));
    }

    [Fact]
    public async Task SeedAsync_SavesJson_WhenColumnIsJsonb()
    {
        await Connection.ExecuteAsync("CREATE TABLE sales.Preference (Id serial PRIMARY KEY, Settings jsonb NOT NULL);");
        var plan = new SeedPlan().Add(new Fake<PreferenceEntity>().With(preference => preference.Settings, """{"theme":"dark"}"""), 1);

        await SeedAsync(plan);

        var dark = await CountAsync("sales.Preference WHERE Settings ->> 'theme' = 'dark'");
        dark.Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_SavesRow_WhenColumnTypeIsDomain()
    {
        await Connection.ExecuteAsync("""
            CREATE DOMAIN sales.short_code AS varchar(4);
            CREATE TABLE sales.Label (Id serial PRIMARY KEY, Code sales.short_code NOT NULL);
            """);
        var plan = new SeedPlan().Add<LabelEntity>(3);

        await SeedAsync(plan);

        var labels = await CountAsync("sales.Label");
        labels.Should().Be(3);
    }
}
