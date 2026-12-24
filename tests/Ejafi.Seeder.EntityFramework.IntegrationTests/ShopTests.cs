using Ejafi.Lookalike;
using Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;
using Microsoft.Extensions.Time.Testing;
using Npgsql;

[assembly: AssemblyFixture(typeof(Ejafi.Seeder.EntityFramework.IntegrationTests.PostgresServer))]

namespace Ejafi.Seeder.EntityFramework.IntegrationTests;

/// <summary>Gives each test its own shop database, so test classes can run in parallel.</summary>
public abstract class ShopTests(PostgresServer server, ITestOutputHelper output) : IAsyncLifetime
{
    private readonly int _seed = new TestSeed(output).Value;
    private readonly DbContextOptions<ShopContext> _options = CreateOptions(server);

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await using var context = OpenDatabase();
        await context.Database.EnsureCreatedAsync(CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await using var context = OpenDatabase();
        await context.Database.EnsureDeletedAsync(CancellationToken.None);
    }

    private static DbContextOptions<ShopContext> CreateOptions(PostgresServer server)
    {
        var connection = new NpgsqlConnectionStringBuilder(server.ConnectionString) { Database = $"seed_{Guid.NewGuid():N}", Pooling = false };
        return new DbContextOptionsBuilder<ShopContext>().UseNpgsql(connection.ConnectionString).Options;
    }

    private protected ShopContext OpenDatabase() => new(_options);

    protected Fake CreateFake() => new(new FakeTimeProvider(new DateTimeOffset(2025, 6, 15, 0, 0, 0, TimeSpan.Zero)), _seed);

    protected async Task SeedAsync(SeedPlan plan)
    {
        await using var context = OpenDatabase();
        await plan.SeedAsync(context, CreateFake(), CancellationToken);
    }
}
