using System.Linq.Expressions;
using System.Reflection;
using Ejafi.Lookalike;

namespace Ejafi.Seeder;

internal sealed class AddStep<T>(Fake<T> recipe, int count) : SeedStep(typeof(T))
    where T : class
{
    private const int MaxAttempts = 100;

    public override void AddRows(ISeedStore store, Fake fake, SeededRows rows)
    {
        var table = store.GetTable(RowType);
        var ruledMembers = RuledMembers.Find(recipe);
        var placer = new RowPlacer(table, ruledMembers, rows);
        var isPlaced = false;
        var placingRecipe = LeaveOutNavigations(table, ruledMembers).Then((source, instance) =>
        {
            var row = store.Wrap(instance);
            isPlaced = placer.TryPlace(row, source);
            if (isPlaced)
            {
                store.Add(row);
                rows.RecordAdded(instance);
            }
        });
        for (var i = 0; i < count; i++)
        {
            for (var attempt = 0; attempt < MaxAttempts && !isPlaced; attempt++)
            {
                placingRecipe.Make(fake);
            }

            if (!isPlaced)
            {
                throw new SeedException(
                    RowType,
                    $"Cannot add row {i + 1} of {count} to {RowType.Name} because {MaxAttempts} attempts all repeated a unique value. Add fewer rows, or more of its parents.");
            }

            isPlaced = false;
        }
    }

    private Fake<T> LeaveOutNavigations(SeedTable table, RuledMembers ruledMembers) =>
        table.Navigations
            .Where(navigation => !ruledMembers.HasRuleFor(navigation))
            .Aggregate(recipe, (current, member) => current.Without(SelectMember(member)));

    private static Expression<Func<T, object?>> SelectMember(PropertyInfo member)
    {
        var row = Expression.Parameter(typeof(T));
        return Expression.Lambda<Func<T, object?>>(Expression.Convert(Expression.Property(row, member), typeof(object)), row);
    }
}
