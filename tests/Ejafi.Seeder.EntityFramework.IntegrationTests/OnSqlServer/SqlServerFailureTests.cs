namespace Ejafi.Seeder.EntityFramework.IntegrationTests.OnSqlServer;

public sealed class SqlServerFailureTests(SqlServer server, ITestOutputHelper output) : FailureTests(server, output);
