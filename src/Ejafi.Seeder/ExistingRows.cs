namespace Ejafi.Seeder;

internal static class ExistingRows
{
    private const int MaxRows = 1000;

    public static async Task LoadAsync<T>(ISeedStore store, SeededRows rows, CancellationToken cancellationToken)
        where T : class
    {
        var taken = rows.FindTakenValues(store.GetTable(typeof(T)));
        foreach (var row in await store.LoadAsync<T>(MaxRows, cancellationToken))
        {
            rows.Record(typeof(T), row);
            foreach (var values in taken)
            {
                values.Take(row);
            }
        }
    }
}
