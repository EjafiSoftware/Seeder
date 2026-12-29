using System.Data.Common;
using DotNet.Testcontainers.Containers;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Ejafi.Seeder.TestSupport;

public sealed class SqlServer() : DatabaseServer("SEEDER_SQLSERVER")
{
    private const string Image = "mcr.microsoft.com/mssql/server:2025-latest";

    public override string DefaultDatabase => "master";

    public override DbConnection CreateConnection(string database) =>
        new SqlConnection(new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = database, Pooling = false }.ConnectionString);

    protected override IDatabaseContainer CreateContainer() => new MsSqlBuilder(Image).Build();
}
