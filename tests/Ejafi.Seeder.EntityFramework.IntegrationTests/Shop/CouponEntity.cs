namespace Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

internal sealed class CouponEntity
{
    public Guid Id { get; set; }

    public required string Code { get; set; }

    public int UseCount { get; set; }
}
