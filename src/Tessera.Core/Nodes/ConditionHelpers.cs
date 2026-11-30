using System;
using System.Collections.Generic;

namespace Tessera.Core.Nodes;

/// <summary>
/// Convenience factories for building property conditions that key off node or ambient state.
/// </summary>
public static class ConditionHelpers
{
    /// <summary>
    /// Matches when the requested state is present and the predicate returns true.
    /// </summary>
    public static ICondition ForState<TState>(Func<TState, bool> predicate)
    {
        if (predicate is null) throw new ArgumentNullException(nameof(predicate));
        return new PredicateCondition<TState>(predicate);
    }

    /// <summary>
    /// Matches when the requested state is present and equals the expected value.
    /// </summary>
    public static ICondition StateEquals<TState>(TState expected)
    {
        return new PredicateCondition<TState>(value => EqualityComparer<TState>.Default.Equals(value, expected));
    }

    /// <summary>
    /// Matches when the requested state is present (regardless of its value).
    /// </summary>
    public static ICondition HasState<TState>()
    {
        return new PredicateCondition<TState>(_ => true);
    }

    private sealed class PredicateCondition<TState> : ICondition
    {
        private readonly Func<TState, bool> _predicate;

        public PredicateCondition(Func<TState, bool> predicate)
        {
            _predicate = predicate;
        }

        public bool Matches(IPropertyContext context)
        {
            if (context.TryGet<TState>(out var state))
                return _predicate(state);

            return false;
        }
    }
}
