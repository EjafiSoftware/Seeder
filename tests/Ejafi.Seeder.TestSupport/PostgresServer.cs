using System.Data.Common;
using DotNet.Testcontainers.Containers;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Ejafi.Seeder.TestSupport;

public sealed class PostgresServer() : DatabaseServer("SEEDER_POSTGRES")
{
    private const string Image = "postgres:18-alpine";

    public override string DefaultDatabase => "postgres";

    public override DbConnection CreateConnection(string database) =>
        new NpgsqlConnection(new NpgsqlConnectionStringBuilder(ConnectionString) { Database = database, Pooling = false }.ConnectionString);

    protected override IDatabaseContainer CreateContainer() => new PostgreSqlBuilder(Image).Build();
}
