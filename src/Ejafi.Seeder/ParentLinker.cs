using Ejafi.Lookalike;

namespace Ejafi.Seeder;

internal sealed class ParentLinker(Type rowType, ParentLink[] links, SeededRows rows)
{
    private const double UnlinkedProbability = 0.2;

    public bool TryLink(ISeedRow row, Fake fake)
    {
        if (Array.Find(links, IsMissingParent) is { } link)
        {
            throw CreateMissingParentException(link.ForeignKey);
        }

        return TryLinkFrom(0, row, fake);
    }

    private SeedException CreateMissingParentException(SeedForeignKey foreignKey) =>
        new(rowType, $"Every {rowType.Name} needs a {foreignKey.ParentName}. Add some to the plan.") { MissingParentType = foreignKey.ParentType };

    private bool IsMissingParent(ParentLink link) =>
        link.ForeignKey.IsRequired && rows.Find(link.ForeignKey.ParentType).Count == 0;

    private bool TryLinkFrom(int position, ISeedRow row, Fake fake)
    {
        if (position == links.Length)
        {
            return true;
        }

        var foreignKey = links[position].ForeignKey;
        var parents = rows.Find(foreignKey.ParentType);
        if (!foreignKey.IsRequired && fake.Random.Chance(UnlinkedProbability))
        {
            return TryLeaveUnlinked(position, row, fake);
        }

        var start = parents.Count == 0 ? 0 : fake.Random.Int(0, parents.Count - 1);
        for (var i = 0; i < parents.Count; i++)
        {
            if (links[position].TryLink(row, parents[(start + i) % parents.Count]) && TryLinkFrom(position + 1, row, fake))
            {
                return true;
            }
        }

        return !foreignKey.IsRequired && TryLeaveUnlinked(position, row, fake);
    }

    private bool TryLeaveUnlinked(int position, ISeedRow row, Fake fake) =>
        links[position].TryLeaveUnlinked(row) && TryLinkFrom(position + 1, row, fake);
}
