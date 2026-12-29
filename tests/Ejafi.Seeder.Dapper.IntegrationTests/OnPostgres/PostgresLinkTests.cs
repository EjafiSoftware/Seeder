namespace Ejafi.Seeder.Dapper.IntegrationTests.OnPostgres;

public sealed class PostgresLinkTests(PostgresServer server, ITestOutputHelper output) : LinkTests(server, output);
