namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal static class ShopScripts
{
    private const string CollationUnlikeServer = "Latin1_General_100_CS_AS";

    public static string FormatCreateDatabase(DatabaseServer server, string database) =>
        server switch
        {
            SqlServer => $"CREATE DATABASE {database} COLLATE {CollationUnlikeServer};",
            PostgresServer => $"CREATE DATABASE {database};",
            _ => throw CreateUnknownServer(server),
        };

    public static IReadOnlyList<string> GetTables(DatabaseServer server) =>
        server switch
        {
            SqlServer => SqlServerSchema.Scripts,
            PostgresServer => PostgresSchema.Scripts,
            _ => throw CreateUnknownServer(server),
        };

    private static ArgumentOutOfRangeException CreateUnknownServer(DatabaseServer server) =>
        new(nameof(server), server, "The shop doesn't have scripts for this server.");
}
