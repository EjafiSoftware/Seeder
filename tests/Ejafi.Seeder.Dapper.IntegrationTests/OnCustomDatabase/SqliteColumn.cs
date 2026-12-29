namespace Ejafi.Seeder.Dapper.IntegrationTests.OnCustomDatabase;

internal sealed class SqliteColumn
{
    public required string TableName { get; set; }

    public required string Name { get; set; }

    public required string SqlType { get; set; }

    public bool IsNullable { get; set; }

    public bool IsKey { get; set; }

    public bool IsRowId { get; set; }
}
