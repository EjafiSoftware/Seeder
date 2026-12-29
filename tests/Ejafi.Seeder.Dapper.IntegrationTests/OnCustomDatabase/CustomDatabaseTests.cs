using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Time.Testing;

namespace Ejafi.Seeder.Dapper.IntegrationTests.OnCustomDatabase;

public sealed class CustomDatabaseTests(ITestOutputHelper output) : IAsyncLifetime
{
    private const string TablesSql = """
        CREATE TABLE warehouse_bin (warehouse_bin_id INTEGER PRIMARY KEY, shelf_label TEXT NOT NULL);
        CREATE TABLE stock_item
        (
            stock_item_id INTEGER PRIMARY KEY,
            warehouse_bin_id INTEGER NOT NULL REFERENCES warehouse_bin (warehouse_bin_id)
        );
        """;

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Fake _fake = new(new FakeTimeProvider(new DateTimeOffset(2025, 6, 15, 0, 0, 0, TimeSpan.Zero)), new TestSeed(output).Value);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(CancellationToken);
        await _connection.ExecuteAsync(TablesSql);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    [Fact]
    public async Task SeedAsync_ReturnsSavedKeysAndLinks_WhenPlanUsesOwnBackend()
    {
        var plan = new SeedPlan()
            .UseBackend(new SqliteBackend())
            .Add<StockItem>(6)
            .Add<WarehouseBin>(2);

        var added = await plan.SeedAsync(_connection, _fake, CancellationToken);

        added.Find<StockItem>().Select(item => item.StockItemId).Should().Equal(1, 2, 3, 4, 5, 6);
        added.Find<StockItem>().Should().AllSatisfy(item => item.WarehouseBinId.Should().BeInRange(1, 2));
        var linked = await _connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM stock_item INNER JOIN warehouse_bin USING (warehouse_bin_id);");
        linked.Should().Be(6);
    }

    [Fact]
    public async Task SeedAsync_ThrowsNotSupportedException_WhenNoBackendHandlesDatabase()
    {
        var plan = new SeedPlan().Add<WarehouseBin>(1);

        var seed = () => plan.SeedAsync(_connection, _fake, CancellationToken);

        await seed.Should().ThrowAsync<NotSupportedException>();
    }
}
