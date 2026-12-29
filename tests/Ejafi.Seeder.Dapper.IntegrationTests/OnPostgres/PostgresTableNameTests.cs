namespace Ejafi.Seeder.Dapper.IntegrationTests.OnPostgres;

public sealed class PostgresTableNameTests(PostgresServer server, ITestOutputHelper output) : TableNameTests(server, output);
