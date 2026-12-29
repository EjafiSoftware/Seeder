namespace Ejafi.Seeder.Dapper.IntegrationTests.OnSqlServer;

public sealed class SqlServerTransactionTests(SqlServer server, ITestOutputHelper output) : TransactionTests(server, output);
