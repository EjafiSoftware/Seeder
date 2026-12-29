namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal sealed class OrderLineEntity
{
    public long OrderId { get; set; }

    public int LineNumber { get; set; }

    public int Quantity { get; set; }
}
