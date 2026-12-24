namespace Ejafi.Seeder.Tests.Shop;

internal sealed class Order
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public int? CouponId { get; set; }
}
