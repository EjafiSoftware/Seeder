namespace Ejafi.Seeder.EntityFramework.IntegrationTests.OnPostgres;

public sealed class PostgresRecipeTests(PostgresServer server, ITestOutputHelper output) : RecipeTests(server, output);
