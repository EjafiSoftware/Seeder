using Testcontainers.MsSql;

namespace Ejafi.Seeder.Dapper.IntegrationTests;

/// <summary>Runs SQL Server in a container for the whole test run, or uses the server in <c>SEEDER_SQLSERVER</c> where Docker isn't available.</summary>
public sealed class SqlServer : IAsyncLifetime
{
    private const string VariableName = "SEEDER_SQLSERVER";
    private const string Image = "mcr.microsoft.com/mssql/server:2025-latest";

    private MsSqlContainer? _container;

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(VariableName) is { Length: > 0 } connectionString)
        {
            ConnectionString = connectionString;
            return;
        }

        _container = new MsSqlBuilder(Image).Build();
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
