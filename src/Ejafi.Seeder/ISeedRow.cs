namespace Ejafi.Seeder;

/// <summary>Reads and writes one row's columns for the core, in whatever form an ORM's package holds the row.</summary>
public interface ISeedRow
{
    /// <summary>Reads a column. A key the database hasn't assigned yet reads as a placeholder that equals only itself.</summary>
    object? GetValue(SeedColumn column);

    /// <summary>Sets a column.</summary>
    void SetValue(SeedColumn column, object? value);

    /// <summary>Copies a parent's key into a column, including a placeholder that becomes the real key on save.</summary>
    void CopyKey(SeedColumn column, ISeedRow parent, SeedColumn parentColumn);

    /// <summary>Discards a generated value so the database supplies one.</summary>
    void LeaveToDatabase(SeedColumn column);
}
