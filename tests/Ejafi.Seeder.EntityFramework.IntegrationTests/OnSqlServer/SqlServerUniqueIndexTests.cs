namespace Ejafi.Seeder.EntityFramework.IntegrationTests.OnSqlServer;

public sealed class SqlServerUniqueIndexTests(SqlServer server, ITestOutputHelper output) : UniqueIndexTests(server, output);
