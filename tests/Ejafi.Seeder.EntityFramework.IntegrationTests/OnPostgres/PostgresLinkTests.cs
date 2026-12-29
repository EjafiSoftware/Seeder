namespace Ejafi.Seeder.EntityFramework.IntegrationTests.OnPostgres;

public sealed class PostgresLinkTests(PostgresServer server, ITestOutputHelper output) : LinkTests(server, output);
