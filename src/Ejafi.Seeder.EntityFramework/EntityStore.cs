using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ejafi.Seeder.EntityFramework;

internal sealed class EntityStore(DbContext context) : ISeedStore
{
    private readonly EntityTables _tables = new(context.Model);

    public SeedTable GetTable(Type rowType) => _tables.GetTable(rowType);

    public async Task<IReadOnlyList<ISeedRow>> LoadAsync<T>(int maxRows, CancellationToken cancellationToken)
        where T : class
    {
        var rows = await OrderByKey(context.Set<T>(), _tables.GetEntityType(typeof(T)))
            .Take(maxRows)
            .ToListAsync(cancellationToken);
        return [.. rows.Select(Wrap)];
    }

    public ISeedRow Wrap(object row) => new EntityRow(context.Entry(row), _tables);

    public void Add(ISeedRow row) => context.Add(((EntityRow)row).Entry.Entity);

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    private static IQueryable<T> OrderByKey<T>(IQueryable<T> rows, IEntityType entityType)
        where T : class
    {
        IReadOnlyList<IProperty> keyProperties = entityType.FindPrimaryKey()?.Properties ?? [];
        return keyProperties.Aggregate(
            rows.OrderBy(row => 0),
            (ordered, property) => ordered.ThenBy(row => EF.Property<object>(row, property.Name)));
    }
}
