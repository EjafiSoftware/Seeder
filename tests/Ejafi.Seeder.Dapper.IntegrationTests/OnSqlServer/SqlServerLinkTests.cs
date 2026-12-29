namespace Ejafi.Seeder.Dapper.IntegrationTests.OnSqlServer;

public sealed class SqlServerLinkTests(SqlServer server, ITestOutputHelper output) : LinkTests(server, output);
