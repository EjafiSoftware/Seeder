namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal sealed class ProductEntity
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? Label { get; set; }

    public int TenantCount { get; set; }

    public byte[] Checksum { get; set; } = [];

    public byte[] Version { get; set; } = [];
}
