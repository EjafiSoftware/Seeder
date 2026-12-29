using Ejafi.Lookalike;

namespace Ejafi.Seeder;

/// <summary>Describes the rows a test or demo database needs, so the same plan can fill it with linked, realistic data on every run.</summary>
public sealed class SeedPlan
{
    private Func<ISeedStore, SeededRows, CancellationToken, Task>[] _loaders = [];
    private SeedStep[] _steps = [];

    /// <summary>Adds <paramref name="count"/> rows whose values suit each column's name.</summary>
    public SeedPlan Add<T>(int count)
        where T : class =>
        Add(new Fake<T>(), count);

    /// <summary>Adds <paramref name="count"/> rows that follow <paramref name="recipe"/>, which takes precedence wherever it sets a key or a navigation.</summary>
    public SeedPlan Add<T>(Fake<T> recipe, int count)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return new SeedPlan { _loaders = _loaders, _steps = [.. _steps, new AddStep<T>(recipe, count)] };
    }

    /// <summary>Links new rows to the <typeparamref name="T"/> rows the database already has, such as countries that a migration inserted.</summary>
    public SeedPlan UseExisting<T>()
        where T : class =>
        new() { _loaders = [.. _loaders, ExistingRows.LoadAsync<T>], _steps = _steps };

    /// <summary>Fills the database behind <paramref name="store"/>, parents first, in whatever order the plan lists them, and returns the rows it added. Tests call the extension method in their ORM's package instead.</summary>
    /// <exception cref="SeedException">The model needs a row that the plan can't supply.</exception>
    public async Task<AddedRows> SeedAsync(ISeedStore store, Fake fake, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(fake);
        var rows = new SeededRows();
        foreach (var loadAsync in _loaders)
        {
            await loadAsync(store, rows, cancellationToken);
        }

        foreach (var step in SeedOrder.Sort(_steps, store))
        {
            step.AddRows(store, fake, rows);
        }

        await store.SaveAsync(cancellationToken);
        return new AddedRows(rows.Added);
    }
}
