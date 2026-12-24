namespace Ejafi.Seeder;

internal sealed class TakenValues(SeedUniqueConstraint constraint)
{
    private readonly HashSet<object[]> _taken = new(new UniqueValuesComparer());

    public bool IsAssignedByDatabase(RuledMembers ruledMembers) =>
        constraint.Columns.Any(column => column.IsFilledByDatabase && !ruledMembers.HasRuleFor(column.Member));

    public bool HasColumnOf(SeedForeignKey foreignKey) => foreignKey.Columns.Any(constraint.Columns.Contains);

    public bool IsTaken(ISeedRow row) => FindValues(row) is { } values && _taken.Contains(values);

    public void Take(ISeedRow row)
    {
        if (FindValues(row) is { } values)
        {
            _taken.Add(values);
        }
    }

    private object[]? FindValues(ISeedRow row)
    {
        object[] values =
        [
            .. constraint.Columns
                .Select(row.GetValue)
                .OfType<object>(),
        ];
        return values.Length == constraint.Columns.Count ? values : null;
    }
}
