namespace Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

internal sealed class OrderEntity
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public CustomerEntity? Customer { get; set; }

    public Guid? CouponId { get; set; }

    public CouponEntity? Coupon { get; set; }

    public DateTime PlacedAt { get; set; }
}
