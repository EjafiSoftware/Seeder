using System.Reflection;

namespace Ejafi.Seeder;

/// <summary>Describes one column the core fills or links, as an ORM's package read it from the schema.</summary>
public sealed class SeedColumn
{
    /// <summary>The property on the row type that holds the value, or holds the complex value it is part of, and null when the row type doesn't have one.</summary>
    public PropertyInfo? Member { get; init; }

    /// <summary>Whether an optional link can leave the column null.</summary>
    public bool IsNullable { get; init; }

    /// <summary>Whether the database supplies the value, such as an identity key, unless a recipe sets it.</summary>
    public bool IsFilledByDatabase { get; init; }

    /// <summary>The longest text or binary value the column holds, or null when it has no limit.</summary>
    public int? MaxLength { get; init; }

    /// <summary>The total digits a decimal column holds, or null when it has no limit.</summary>
    public int? Precision { get; init; }

    /// <summary>The digits after the decimal point. A negative scale rounds to tens, hundreds, and so on.</summary>
    public int Scale { get; init; }
}
