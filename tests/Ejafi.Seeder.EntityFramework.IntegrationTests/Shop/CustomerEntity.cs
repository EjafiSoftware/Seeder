namespace Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

internal sealed class CustomerEntity
{
    public int Id { get; set; }

    public required string Email { get; set; }

    public List<OrderEntity> Orders { get; set; } = [];
}
