namespace Ejafi.Seeder.Databases;

/// <summary>Describes a column as the database reports it.</summary>
public sealed record DatabaseColumn(string Name, string SqlType)
{
    /// <summary>Whether the column can hold null.</summary>
    public bool IsNullable { get; init; }

    /// <summary>Whether the column is an identity, which some databases need extra SQL to set.</summary>
    public bool IsIdentity { get; init; }

    /// <summary>Whether the column's default is the next value of a sequence.</summary>
    public bool HasSequenceDefault { get; init; }

    /// <summary>Whether the column has any default.</summary>
    public bool HasDefault { get; init; }

    /// <summary>Whether an insert can't set the column, such as a computed one.</summary>
    public bool IsReadOnly { get; init; }

    /// <summary>Whether an insert can return the column's saved value. New rows can't link to a key that the database fills and can't return.</summary>
    public bool CanReturn { get; init; } = true;

    /// <summary>The longest text or binary value the column holds, or null when it has no limit.</summary>
    public int? MaxLength { get; init; }

    /// <summary>The total digits a decimal column holds, or null when it has no limit.</summary>
    public int? Precision { get; init; }

    /// <summary>The digits after the decimal point. A negative scale rounds to tens, hundreds, and so on.</summary>
    public int Scale { get; init; }
}
