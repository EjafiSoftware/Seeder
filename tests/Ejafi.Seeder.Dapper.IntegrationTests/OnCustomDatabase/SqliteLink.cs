namespace Ejafi.Seeder.Dapper.IntegrationTests.OnCustomDatabase;

internal sealed class SqliteLink
{
    public required string TableName { get; set; }

    public int LinkId { get; set; }

    public required string ColumnName { get; set; }

    public required string ParentTable { get; set; }

    public required string ParentColumnName { get; set; }
}
