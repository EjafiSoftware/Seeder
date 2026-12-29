using Ejafi.Lookalike;

namespace Ejafi.Seeder;

/// <summary>Reports that a plan can't fill the database the way its model requires.</summary>
public sealed class SeedException : LookalikeException
{
    /// <summary>Reports that the plan can't create rows of <paramref name="rowType"/>.</summary>
    public SeedException(Type rowType, string message)
        : base(message)
    {
        RowType = rowType;
    }

    /// <summary>The row type whose rows the plan couldn't create.</summary>
    public Type RowType { get; }

    /// <summary>The required parent that the plan doesn't add, or null when the failure had another cause or the parent's type isn't known.</summary>
    public Type? MissingParentType { get; internal init; }
}
