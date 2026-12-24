namespace Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

internal sealed class ContactEntity
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public decimal CreditLimit { get; set; }

    public required AddressValue Address { get; set; }
}
