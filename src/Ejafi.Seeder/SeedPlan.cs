using System.Data.Common;
using Ejafi.Lookalike;
using Ejafi.Seeder.Databases;

namespace Ejafi.Seeder;

/// <summary>Describes the rows a test or demo database needs, so the same plan can fill it with linked, realistic data on every run.</summary>
public sealed class SeedPlan
{
    private static readonly IDatabaseBackend[] _includedBackends = [new PostgreSqlBackend(), new SqlServerBackend()];

    private IDatabaseBackend[] _addedBackends = [];
    private LoadStep[] _loadSteps = [];
    private SeedStep[] _steps = [];

    /// <summary>Every row type the plan adds or links to, once each, so a store can read only the tables it needs.</summary>
    public IReadOnlyList<Type> RowTypes =>
        [
            .. _loadSteps
                .Select(step => step.RowType)
                .Concat(_steps.Select(step => step.RowType))
                .Distinct(),
        ];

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
        return new SeedPlan { _addedBackends = _addedBackends, _loadSteps = _loadSteps, _steps = [.. _steps, new AddStep<T>(recipe, count)] };
    }

    /// <summary>Links new rows to the <typeparamref name="T"/> rows the database already has, such as countries that a migration inserted.</summary>
    public SeedPlan UseExisting<T>()
        where T : class =>
        new() { _addedBackends = _addedBackends, _loadSteps = [.. _loadSteps, new LoadStep(typeof(T), ExistingRows.LoadAsync<T>)], _steps = _steps };

    /// <summary>Lets the plan run on the kind of database that <paramref name="backend"/> handles. An added backend is tried before the ones Seeder includes. Entity Framework doesn't need one, because its own provider does the work.</summary>
    public SeedPlan UseBackend(IDatabaseBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        return new SeedPlan { _addedBackends = [.. _addedBackends, backend], _loadSteps = _loadSteps, _steps = _steps };
    }

    /// <summary>Finds the backend for the session's database, for an ORM's package that reads the schema from the database.</summary>
    /// <exception cref="NotSupportedException">None of the backends handle the database.</exception>
    public async Task<IDatabaseBackend> FindBackendAsync(DatabaseSession session, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        var added = await FindSupportedAsync(_addedBackends, session, cancellationToken);
        if (added is not null)
        {
            return added;
        }

        const string Message = "Seeder includes backends for SQL Server and PostgreSQL. Add one for this database with UseBackend.";
        try
        {
            return await FindSupportedAsync(_includedBackends, session, cancellationToken) ?? throw new NotSupportedException(Message);
        }
        catch (DbException exception)
        {
            throw new NotSupportedException($"{Message} Looking for a known database failed with: {exception.Message}", exception);
        }
    }

    /// <summary>Fills the database behind <paramref name="store"/>, parents first, in whatever order the plan lists them, and returns the rows it added. Tests call the extension method in their ORM's package instead.</summary>
    /// <exception cref="SeedException">The model needs a row that the plan can't supply.</exception>
    public async Task<AddedRows> SeedAsync(ISeedStore store, Fake fake, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(fake);
        var rows = new SeededRows();
        foreach (var step in _loadSteps)
        {
            await step.LoadAsync(store, rows, cancellationToken);
        }

        foreach (var step in SeedOrder.Sort(_steps, store))
        {
            step.AddRows(store, fake, rows);
        }

        await store.SaveAsync(cancellationToken);
        return new AddedRows(rows.Added);
    }

    private static async Task<IDatabaseBackend?> FindSupportedAsync(
        IDatabaseBackend[] backends,
        DatabaseSession session,
        CancellationToken cancellationToken)
    {
        foreach (var backend in backends)
        {
            if (await backend.IsSupportedAsync(session, cancellationToken))
            {
                return backend;
            }
        }

        return null;
    }
}
