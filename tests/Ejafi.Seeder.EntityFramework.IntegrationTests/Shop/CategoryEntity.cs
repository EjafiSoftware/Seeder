namespace Ejafi.Seeder.EntityFramework.IntegrationTests.Shop;

internal sealed class CategoryEntity
{
    public int Id { get; set; }

    public int? ParentId { get; set; }

    public CategoryEntity? Parent { get; set; }
}
