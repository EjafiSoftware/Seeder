namespace Ejafi.Seeder.EntityFramework.IntegrationTests.OnPostgres;

public sealed class PostgresUniqueIndexTests(PostgresServer server, ITestOutputHelper output) : UniqueIndexTests(server, output);
