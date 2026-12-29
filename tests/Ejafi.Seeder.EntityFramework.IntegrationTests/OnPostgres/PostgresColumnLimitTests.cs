namespace Ejafi.Seeder.EntityFramework.IntegrationTests.OnPostgres;

public sealed class PostgresColumnLimitTests(PostgresServer server, ITestOutputHelper output) : ColumnLimitTests(server, output);
