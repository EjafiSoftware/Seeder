namespace Ejafi.Seeder;

internal sealed class ParentLink(
    SeedForeignKey foreignKey,
    IReadOnlyList<SeedColumn> settledColumns,
    IReadOnlyList<TakenValues> completedValues)
{
    private readonly KeyPart[] _keyParts =
    [
        .. foreignKey.Columns.Zip(
            foreignKey.ParentColumns,
            (column, parentColumn) => new KeyPart(column, parentColumn, settledColumns.Contains(column))),
    ];

    public SeedForeignKey ForeignKey { get; } = foreignKey;

    public static ParentLink[] FindAll(SeedTable table, IReadOnlyList<TakenValues> uniqueValues, RuledMembers ruledMembers)
    {
        SeedForeignKey[] foreignKeys =
        [
            .. table.ForeignKeys
                .Where(foreignKey => !ruledMembers.HasLinkFor(foreignKey))
                .OrderBy(foreignKey => foreignKey.Columns.Count),
        ];
        return
        [
            .. foreignKeys.Select((foreignKey, position) => new ParentLink(
                foreignKey,
                [
                    .. foreignKeys[..position].SelectMany(earlier => earlier.Columns),
                    .. foreignKey.Columns.Where(column => ruledMembers.HasRuleFor(column.Member)),
                ],
                [.. uniqueValues.Where(values => Array.FindLast(foreignKeys, values.HasColumnOf) == foreignKey)])),
        ];
    }

    public bool TryLink(ISeedRow row, ISeedRow parent)
    {
        if (Array.Exists(_keyParts, part => part.IsSettled && !Equals(parent.GetValue(part.ParentColumn), row.GetValue(part.Column))))
        {
            return false;
        }

        foreach (var part in _keyParts)
        {
            row.CopyKey(part.Column, parent, part.ParentColumn);
        }

        return HasFreeValues(row);
    }

    public bool TryLeaveUnlinked(ISeedRow row)
    {
        foreach (var part in _keyParts.Where(part => part.Column.IsNullable && !part.IsSettled))
        {
            row.SetValue(part.Column, null);
        }

        return HasFreeValues(row);
    }

    private bool HasFreeValues(ISeedRow row) => !completedValues.Any(values => values.IsTaken(row));
}
