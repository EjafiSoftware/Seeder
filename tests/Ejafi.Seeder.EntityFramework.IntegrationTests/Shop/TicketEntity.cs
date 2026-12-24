namespace Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

internal sealed class TicketEntity
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public int ProjectId { get; set; }

    public int MemberId { get; set; }
}
