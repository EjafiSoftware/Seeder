using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Time.Testing;

[assembly: AssemblyFixture(typeof(Ejafi.Seeder.Dapper.IntegrationTests.SqlServer))]

namespace Ejafi.Seeder.Dapper.IntegrationTests;

/// <summary>Gives each test its own shop database, so test classes can run in parallel.</summary>
public abstract class ShopTests(SqlServer server, ITestOutputHelper output) : IAsyncLifetime
{
    private const string CollationUnlikeServer = "Latin1_General_100_CS_AS";

    private readonly int _seed = new TestSeed(output).Value;
    private readonly string _database = $"seed_{Guid.NewGuid():N}";

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected SqlConnection Connection { get; private set; } = new();

    public async ValueTask InitializeAsync()
    {
        await RunOnServerAsync($"CREATE DATABASE {_database} COLLATE {CollationUnlikeServer};");
        var connectionString = new SqlConnectionStringBuilder(server.ConnectionString) { InitialCatalog = _database, Pooling = false };
        Connection = new SqlConnection(connectionString.ConnectionString);
        await Connection.OpenAsync(CancellationToken);
        await Connection.ExecuteAsync(ShopSchema.TablesSql);
        await Connection.ExecuteAsync(ShopSchema.FunctionSql);
        await Connection.ExecuteAsync(ShopSchema.ProductSql);
        await Connection.ExecuteAsync(ShopSchema.TriggerSql);
    }

    public async ValueTask DisposeAsync()
    {
        await Connection.DisposeAsync();
        await RunOnServerAsync($"DROP DATABASE {_database};");
        GC.SuppressFinalize(this);
    }

    protected Fake CreateFake() => new(new FakeTimeProvider(new DateTimeOffset(2025, 6, 15, 0, 0, 0, TimeSpan.Zero)), _seed);

    protected Task<AddedRows> SeedAsync(SeedPlan plan) => plan.SeedAsync(Connection, CreateFake(), CancellationToken);

    protected async Task<int> CountAsync(string source) =>
        await Connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {source};");

    private async Task RunOnServerAsync(string sql)
    {
        await using var connection = new SqlConnection(server.ConnectionString);
        await connection.ExecuteAsync(sql);
    }
}
