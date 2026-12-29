using System.Data.Common;
using Ejafi.Lookalike;
using Ejafi.Seeder.Dapper.IntegrationTests.Shop;
using Microsoft.Extensions.Time.Testing;

[assembly: AssemblyFixture(typeof(SqlServer))]
[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace Ejafi.Seeder.Dapper.IntegrationTests;

/// <summary>Gives each test its own shop database, so test classes can run in parallel.</summary>
public abstract class ShopTests : IAsyncLifetime
{
    private readonly DatabaseServer _server;
    private readonly int _seed;
    private readonly string _database = $"seed_{Guid.NewGuid():N}";

    protected ShopTests(DatabaseServer server, ITestOutputHelper output)
    {
        ArgumentNullException.ThrowIfNull(server);
        _server = server;
        _seed = new TestSeed(output).Value;
        Connection = server.CreateConnection(_database);
    }

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected DbConnection Connection { get; }

    public async ValueTask InitializeAsync()
    {
        await RunOnServerAsync(ShopScripts.FormatCreateDatabase(_server, _database));
        await Connection.OpenAsync(CancellationToken);
        foreach (var script in ShopScripts.GetTables(_server))
        {
            await Connection.ExecuteAsync(script);
        }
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
        await using var connection = _server.CreateConnection(_server.DefaultDatabase);
        await connection.ExecuteAsync(sql);
    }
}
