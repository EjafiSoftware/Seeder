namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal sealed class OrderEntity
{
    public long Id { get; set; }

    public int CustomerId { get; set; }

    public CustomerEntity? Customer { get; set; }

    public Guid? CouponId { get; set; }

    public DateTime PlacedAt { get; set; }

    public int PlacedYear { get; set; }
}
