using Testcontainers.PostgreSql;

namespace Ejafi.Seeder.EntityFramework.IntegrationTests;

/// <summary>Runs PostgreSQL in a container for the whole test run, or uses the server in <c>SEEDER_POSTGRES</c> where Docker isn't available.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
    private const string VariableName = "SEEDER_POSTGRES";
    private const string Image = "postgres:18-alpine";

    private PostgreSqlContainer? _container;

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(VariableName) is { Length: > 0 } connectionString)
        {
            ConnectionString = connectionString;
            return;
        }

        _container = new PostgreSqlBuilder(Image).Build();
        await _container.StartAsync(TestContext.Current.CancellationToken);
        ConnectionString = _container.GetConnectionString();
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}
