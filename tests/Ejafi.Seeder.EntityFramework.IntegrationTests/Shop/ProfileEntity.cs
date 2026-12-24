namespace Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

internal sealed class ProfileEntity
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public CustomerEntity? Customer { get; set; }

    public int Views { get; set; }
}
