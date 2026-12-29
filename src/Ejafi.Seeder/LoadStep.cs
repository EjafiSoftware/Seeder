namespace Ejafi.Seeder;

internal sealed record LoadStep(Type RowType, Func<ISeedStore, SeededRows, CancellationToken, Task> LoadAsync);
