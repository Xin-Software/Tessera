using System;

namespace Tessera.Core;

public readonly struct Optional<T>
{
    public bool HasValue { get; }
    private readonly T _value;

    public T Value => HasValue ? _value : throw new InvalidOperationException("Optional has no value.");

    public T GetValueOr(T fallback) => HasValue ? _value : fallback;

    private Optional(bool hasValue, T value)
    {
        HasValue = hasValue;
        _value = value;
    }

    public static Optional<T> Unset => default;
    public static Optional<T> From(T value) => new(true, value);

    public static implicit operator Optional<T>(T value) => From(value);
}
