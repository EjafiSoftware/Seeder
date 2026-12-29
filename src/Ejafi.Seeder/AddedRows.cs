namespace Ejafi.Seeder;

/// <summary>Holds the rows a plan added, so a test can read the keys and links they were saved with.</summary>
public sealed class AddedRows
{
    private readonly IReadOnlyList<object> _rows;

    internal AddedRows(IReadOnlyList<object> rows) => _rows = rows;

    /// <summary>Finds every added <typeparamref name="T"/>, including subtypes. Rows of the same type keep the plan's order.</summary>
    public IReadOnlyList<T> Find<T>()
        where T : class => [.. _rows.OfType<T>()];
}
