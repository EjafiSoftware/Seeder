namespace Ejafi.Seeder;

/// <summary>Holds the rows that a plan's <c>Add</c> calls made, so a test can read the keys and links they were saved with. A row that a recipe attaches through a navigation isn't included, and the row it is attached to refers to it.</summary>
public sealed class AddedRows
{
    private readonly IReadOnlyList<object> _rows;

    internal AddedRows(IReadOnlyList<object> rows) => _rows = rows;

    /// <summary>Finds every added <typeparamref name="T"/>, including subtypes. Rows of the same type keep the plan's order.</summary>
    public IReadOnlyList<T> Find<T>()
        where T : class => [.. _rows.OfType<T>()];
}
