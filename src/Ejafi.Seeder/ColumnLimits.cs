namespace Ejafi.Seeder;

internal static class ColumnLimits
{
    private const int NumberBase = 10;
    private const int MaxDecimalDigits = 28;

    public static object? Fit(object? value, SeedColumn column) => value switch
    {
        string text when text.Length > column.MaxLength => text[..column.MaxLength.Value].TrimEnd(),
        byte[] bytes when bytes.Length > column.MaxLength => bytes[..column.MaxLength.Value],
        decimal number when column.Precision is { } precision => FitNumber(number, precision, column.Scale),
        _ => value,
    };

    private static decimal FitNumber(decimal number, int precision, int scale)
    {
        var wholeDigits = precision - scale;
        if (wholeDigits < -MaxDecimalDigits || scale < -MaxDecimalDigits)
        {
            return 0;
        }

        if (wholeDigits <= MaxDecimalDigits)
        {
            number = ShrinkBelow(number, CreatePowerOfTen(wholeDigits));
        }

        return scale < 0
            ? number - (number % CreatePowerOfTen(-scale))
            : Math.Round(number, Math.Min(scale, MaxDecimalDigits), MidpointRounding.ToZero);
    }

    private static decimal ShrinkBelow(decimal number, decimal limit)
    {
        while (Math.Abs(number) >= limit)
        {
            number /= NumberBase;
        }

        return number;
    }

    private static decimal CreatePowerOfTen(int exponent) => (decimal)Math.Pow(NumberBase, exponent);
}
