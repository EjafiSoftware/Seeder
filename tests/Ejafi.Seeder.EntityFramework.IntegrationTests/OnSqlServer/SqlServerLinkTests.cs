namespace Ejafi.Seeder.EntityFramework.IntegrationTests.OnSqlServer;

public sealed class SqlServerLinkTests(SqlServer server, ITestOutputHelper output) : LinkTests(server, output);
