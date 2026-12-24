namespace Ejafi.Seeder;

internal sealed record KeyPart(SeedColumn Column, SeedColumn ParentColumn, bool IsSettled);
