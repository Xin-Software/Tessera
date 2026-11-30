using Tessera.Core.Values;

namespace Tessera.Core.Layout.Grid;

/// <summary>
/// Represents the size specification for a grid track (row or column).
/// Can be auto-sized, fixed to a specific length, or fractional (fr units).
/// </summary>
public readonly record struct GridTrackSize
{
    private enum Kind
    {
        Auto,
        Length,
        Fraction
    }

    private readonly Kind _kind;
    private readonly LengthValue _lengthValue;
    private readonly double _size;
    

    private GridTrackSize(Kind kind, LengthValue lengthValue, double size)
    {
        _kind = kind;
        _lengthValue = lengthValue;
        _size = size;
    }

    public static GridTrackSize Auto()
        => new GridTrackSize(Kind.Auto, LengthValue.None, 0);

    public static GridTrackSize Length(LengthValue length)
    {
        if (length.IsAuto)
            throw new ArgumentException("LengthValue cannot be auto for Length GridTrackSize.", nameof(length));

        return new GridTrackSize(Kind.Length, length, 0);
    }

    public static GridTrackSize Fraction(double fraction)
    {
        if (fraction <= 0)
            throw new ArgumentException("Fraction must be positive for Fraction GridTrackSize.", nameof(fraction));

        return new GridTrackSize(Kind.Fraction, LengthValue.None, fraction);
    }

    public bool IsAuto => _kind == Kind.Auto;
    public bool IsLength => _kind == Kind.Length;
    public bool IsFraction => _kind == Kind.Fraction;

    public TResult Match<TResult>(
        Func<TResult> onAuto,
        Func<LengthValue, TResult> onLength,
        Func<double, TResult> onFraction)
    {
        return _kind switch
        {
            Kind.Auto => onAuto(),
            Kind.Length => onLength(_lengthValue),
            Kind.Fraction => onFraction(_size),
            _ => throw new InvalidOperationException("Unsupported GridTrackSize kind.")
        };
    }

    public override string ToString()
        => Match(
            onAuto: () => "auto",
            onLength: lv => lv.ToString(),
            onFraction: fr => $"{fr}fr"
        );
}