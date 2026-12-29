namespace Ejafi.Seeder.Dapper.IntegrationTests.Shop;

internal sealed class DocumentEntity
{
    public int Id { get; set; }

    public byte[]? Content { get; set; }

    public DateOnly PublishedOn { get; set; }

    public TimeOnly OpensAt { get; set; }

    public DateTimeOffset SentAt { get; set; }

    public bool IsPublic { get; set; }

    public DocumentKind Kind { get; set; }
}
