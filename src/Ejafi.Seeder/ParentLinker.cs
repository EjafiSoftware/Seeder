using Ejafi.Lookalike;

namespace Ejafi.Seeder;

internal sealed class ParentLinker(IReadOnlyList<ParentLink> links, SeededRows rows)
{
    private const double UnlinkedProbability = 0.2;

    public bool TryLink(Type rowType, ISeedRow row, Fake fake)
    {
        if (links.FirstOrDefault(IsMissingParent) is { } link)
        {
            throw CreateMissingParentException(rowType, link.ForeignKey.ParentType);
        }

        return TryLinkFrom(0, row, fake);
    }

    private static SeedException CreateMissingParentException(Type child, Type parent) =>
        new(child, $"Every {child.Name} needs a {parent.Name}. Add some to the plan.") { MissingParentType = parent };

    private bool IsMissingParent(ParentLink link) =>
        link.ForeignKey.IsRequired && rows.Find(link.ForeignKey.ParentType).Count == 0;

    private bool TryLinkFrom(int position, ISeedRow row, Fake fake)
    {
        if (position == links.Count)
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
