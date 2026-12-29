namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal sealed class CustomerEntity
{
    public int Id { get; set; }

    public required string Email { get; set; }

    public string? Nickname { get; set; }

    public decimal CreditLimit { get; set; }

    public byte[] Version { get; set; } = [];
}
