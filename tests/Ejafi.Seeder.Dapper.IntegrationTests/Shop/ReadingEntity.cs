namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal sealed class ReadingEntity
{
    public int Id { get; set; }

    public DateTimeOffset TakenAt { get; set; }

    public DateTime TakenOn { get; set; }

    public string? Words { get; set; }
}
