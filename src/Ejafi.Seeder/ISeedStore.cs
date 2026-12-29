namespace Ejafi.Seeder;

/// <summary>Connects the core to one database through an ORM. Each ORM's package implements it.</summary>
public interface ISeedStore
{
    /// <summary>Describes the table that holds <paramref name="rowType"/>, returning the same instance on every call.</summary>
    /// <exception cref="SeedException">The database doesn't have a table for the type.</exception>
    SeedTable GetTable(Type rowType);

    /// <summary>Reads up to <paramref name="maxRows"/> saved rows in key order.</summary>
    Task<IReadOnlyList<ISeedRow>> LoadAsync<T>(int maxRows, CancellationToken cancellationToken)
        where T : class;

    /// <summary>Wraps a new object without adding it.</summary>
    ISeedRow Wrap(object row);

    /// <summary>Queues a finished row. Parents are queued before their children.</summary>
    void Add(ISeedRow row);

    /// <summary>Saves every queued row in one transaction, then writes the values it saved to each wrapped object, including keys the database assigned.</summary>
    Task SaveAsync(CancellationToken cancellationToken);
}
