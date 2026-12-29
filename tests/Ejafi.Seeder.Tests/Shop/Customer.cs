namespace Ejafi.Seeder.Tests.Shop;

internal sealed class Customer
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public byte[] Photo { get; set; } = [];

    public decimal Balance { get; set; }
}
