using Ejafi.Lookalike;
using Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;
using Microsoft.Extensions.Time.Testing;

[assembly: AssemblyFixture(typeof(SqlServer))]
[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace Ejafi.Seeder.EntityFramework.IntegrationTests;

/// <summary>Gives each test its own shop database, so test classes can run in parallel.</summary>
public abstract class ShopTests(DatabaseServer server, ITestOutputHelper output) : IAsyncLifetime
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

    private static DbContextOptions<ShopContext> CreateOptions(DatabaseServer server)
    {
        var builder = new DbContextOptionsBuilder<ShopContext>();
        using var connection = server.CreateConnection($"seed_{Guid.NewGuid():N}");
        return server switch
        {
            SqlServer => builder.UseSqlServer(connection.ConnectionString).Options,
            PostgresServer => builder.UseNpgsql(connection.ConnectionString).Options,
            _ => throw new ArgumentOutOfRangeException(nameof(server), server, "The shop doesn't have a provider for this server."),
        };
    }

    private protected ShopContext OpenDatabase() => new(_options);

    protected Fake CreateFake() => new(new FakeTimeProvider(new DateTimeOffset(2025, 6, 15, 0, 0, 0, TimeSpan.Zero)), _seed);

    protected async Task SeedAsync(SeedPlan plan)
    {
        await using var context = OpenDatabase();
        await plan.SeedAsync(context, CreateFake(), CancellationToken);
    }
}
