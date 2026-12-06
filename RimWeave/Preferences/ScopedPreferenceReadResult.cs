using RimWeave.Contributions;

namespace RimWeave.Preferences;

/// <summary>The lookup and passive read outcome for a caller-supplied preference scope.</summary>
/// <typeparam name="TTarget">The type of the bound target instance.</typeparam>
/// <typeparam name="TContext">The type of the context data supplied by the caller.</typeparam>
/// <typeparam name="TValue">The type of preference value exposed by the provider.</typeparam>
public sealed class ScopedPreferenceReadResult<TTarget, TContext, TValue>
    where TTarget : class
{
    /// <summary>The lookup snapshot retaining references to original candidates.</summary>
    public ContributionLookupResult<IPreference<TTarget, TContext, TValue>> Lookup { get; }

    /// <summary>The read outcome when the lookup found exactly one match, or null otherwise.</summary>
    public PreferenceReadResult<TTarget, TContext, TValue>? Reading { get; }

    internal ScopedPreferenceReadResult(
        ContributionLookupResult<IPreference<TTarget, TContext, TValue>> lookup,
        PreferenceReadResult<TTarget, TContext, TValue>? reading)
    {
        Lookup = lookup;
        Reading = reading;
    }
}
