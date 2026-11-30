using Tessera.Core.Values;

namespace Tessera.Css.Models;

public static class GridTemplateColumns
{
    public abstract record GridTrack;

    public sealed record FixedTrack(int Cells) : GridTrack;

    public sealed record LengthTrack(LengthValue Length) : GridTrack;

    public sealed record FractionTrack(double Fraction) : GridTrack;

    public sealed record AutoTrack() : GridTrack;

    public sealed record RepeatTrack(int Count, IReadOnlyList<GridTrack> Pattern) : GridTrack;
}