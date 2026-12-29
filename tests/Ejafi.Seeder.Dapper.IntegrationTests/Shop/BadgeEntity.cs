namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal sealed class BadgeEntity
{
    public int Id { get; set; }

    public int? CustomerId { get; set; }

    public bool IsDeleted { get; set; }
}
