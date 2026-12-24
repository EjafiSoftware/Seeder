using Ejafi.Lookalike;

namespace Ejafi.Seeder;

internal abstract class SeedStep(Type rowType)
{
    public Type RowType { get; } = rowType;

    public abstract void AddRows(ISeedStore store, Fake fake, SeededRows rows);
}
