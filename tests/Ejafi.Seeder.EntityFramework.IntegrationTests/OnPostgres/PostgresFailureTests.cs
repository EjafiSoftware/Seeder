namespace Ejafi.Seeder.EntityFramework.IntegrationTests.OnPostgres;

public sealed class PostgresFailureTests(PostgresServer server, ITestOutputHelper output) : FailureTests(server, output);
