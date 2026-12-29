using System.Data.Common;
using DotNet.Testcontainers.Containers;
using Xunit;

namespace Ejafi.Seeder.TestSupport;

/// <summary>Runs a database server in a container for the whole test run, or uses the one whose connection string is in <paramref name="variableName"/> where Docker isn't available.</summary>
public abstract class DatabaseServer(string variableName) : IAsyncLifetime
{
    private IDatabaseContainer? _container;

    public string ConnectionString { get; private set; } = string.Empty;

    public abstract string DefaultDatabase { get; }

    public async ValueTask InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(variableName) is { Length: > 0 } connectionString)
        {
            ConnectionString = connectionString;
            return;
        }

        _container = CreateContainer();
        await _container.StartAsync(TestContext.Current.CancellationToken);
        ConnectionString = _container.GetConnectionString();
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }

    public abstract DbConnection CreateConnection(string database);

    protected abstract IDatabaseContainer CreateContainer();
}
