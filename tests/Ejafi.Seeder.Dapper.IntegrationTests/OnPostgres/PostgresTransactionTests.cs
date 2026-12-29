namespace Ejafi.Seeder.Dapper.IntegrationTests.OnPostgres;

public sealed class PostgresTransactionTests(PostgresServer server, ITestOutputHelper output) : TransactionTests(server, output);
