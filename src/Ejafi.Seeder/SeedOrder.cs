namespace Ejafi.Seeder;

internal static class SeedOrder
{
    public static IReadOnlyList<SeedStep> Sort(IReadOnlyList<SeedStep> steps, ISeedStore store)
    {
        var waiting = steps.ToList();
        var sorted = new List<SeedStep>(waiting.Count);
        while (waiting.Count > 0)
        {
            var next = waiting.Find(step => !IsWaitingFor(GetForeignKeys(step), step, waiting))
                ?? waiting.Find(step => !IsWaitingFor(GetForeignKeys(step).Where(key => key.IsRequired), step, waiting))
                ?? throw CreateCycleException(waiting);
            waiting.Remove(next);
            sorted.Add(next);
        }

        return sorted;

        IEnumerable<SeedForeignKey> GetForeignKeys(SeedStep step) => store.GetTable(step.RowType).ForeignKeys;
    }

    private static SeedException CreateCycleException(List<SeedStep> waiting) =>
        new(waiting[0].RowType, $"{string.Join(", ", waiting.Select(step => step.RowType.Name))} each need another one's row first.");

    private static bool IsWaitingFor(IEnumerable<SeedForeignKey> foreignKeys, SeedStep step, List<SeedStep> waiting) =>
        foreignKeys.Any(foreignKey => waiting.Exists(other =>
            other.RowType != step.RowType && other.RowType.IsAssignableTo(foreignKey.ParentType)));
}
