using RimWeave.Contributions;

namespace RimWeave.Preferences;

/// <summary>Consults attributed preference sources supplied by the caller.</summary>
/// <remarks>Read on the owning domain's thread. Provider exceptions propagate unchanged.</remarks>
public static class PreferenceOperations
{
    /// <summary>Passively reads one exact source after checking attribution, keys and target identity.</summary>
    /// <param name="source">The exact provider instance to inspect.</param>
    /// <param name="target">The target instance expected to match by reference.</param>
    /// <param name="preference">The expected preference key.</param>
    /// <param name="contextKey">The expected application context key.</param>
    /// <param name="context">Context data passed unchanged to the provider after validation.</param>
    /// <returns>The read outcome with the original provider reading when validation succeeds.</returns>
    /// <exception cref="ArgumentNullException">The source, target or either key is null.</exception>
    /// <exception cref="InvalidOperationException">The source exposes null metadata, a null key or a null reading.</exception>
    public static PreferenceReadResult<TTarget, TContext, TValue> Read<TTarget, TContext, TValue>(
        IPreference<TTarget, TContext, TValue> source,
        TTarget target,
        PreferenceKey preference,
        PreferenceContextKey contextKey,
        TContext context)
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(preference);
        ArgumentNullException.ThrowIfNull(contextKey);

        ContributionMetadata metadata = source.Metadata
            ?? throw new InvalidOperationException("A preference source must expose non-null metadata.");

        if (metadata.LoadError is not null)
            return Result(PreferenceReadStatus.InvalidMetadata);

        if (ReadPreferenceKey(source) != preference)
            return Result(PreferenceReadStatus.PreferenceMismatch);

        if (ReadContextKey(source) != contextKey)
            return Result(PreferenceReadStatus.ContextMismatch);

        if (metadata.Identity is null)
            return Result(PreferenceReadStatus.MissingIdentity);

        TTarget? observedTarget = source.Target;
        if (observedTarget is null)
            return Result(PreferenceReadStatus.TargetUnavailable);

        if (!ReferenceEquals(observedTarget, target))
            return Result(PreferenceReadStatus.TargetMismatch);

        PreferenceReading<TValue> reading = source.Read(context)
            ?? throw new InvalidOperationException("A preference source must return a non-null reading.");

        PreferenceReadStatus status = reading.Status switch
        {
            PreferenceReadingStatus.Available => PreferenceReadStatus.Available,
            PreferenceReadingStatus.Unknown => PreferenceReadStatus.Unknown,
            PreferenceReadingStatus.ProviderUnavailable => PreferenceReadStatus.ProviderUnavailable,
            PreferenceReadingStatus.Invalid => PreferenceReadStatus.Invalid,
            _ => throw new InvalidOperationException("A preference source returned an invalid reading state.")
        };
        return Result(status, reading);

        PreferenceReadResult<TTarget, TContext, TValue> Result(
            PreferenceReadStatus status,
            PreferenceReading<TValue>? reading = null) =>
            new(status, target, preference, contextKey, context, source, metadata, reading);
    }

    /// <summary>Resolves and passively reads a unique preference source in a caller-supplied scope.</summary>
    /// <remarks>
    /// The scope is enumerated once. Repeated references count once, and distinct matches remain
    /// ambiguous. Any unreadable metadata in the scope takes precedence over matches. Only a
    /// unique match is read. A source must bind the supplied target by reference to match.
    /// </remarks>
    /// <param name="candidates">The authoritative preference sources in the caller's scope.</param>
    /// <param name="target">The target instance to match by reference.</param>
    /// <param name="preference">The preference key to resolve.</param>
    /// <param name="contextKey">The application context key to resolve.</param>
    /// <param name="context">Context data passed unchanged to the selected provider.</param>
    /// <param name="contributionId">An optional identity selecting a particular attributed contribution.</param>
    /// <returns>The lookup snapshot and the outcome of reading a unique match, when present.</returns>
    /// <exception cref="ArgumentNullException">The scope, target or either key is null.</exception>
    /// <exception cref="ArgumentException">The scope contains a null candidate.</exception>
    /// <exception cref="InvalidOperationException">A candidate exposes null metadata, a null key or a null reading.</exception>
    public static ScopedPreferenceReadResult<TTarget, TContext, TValue> Read<TTarget, TContext, TValue>(
        IEnumerable<IPreference<TTarget, TContext, TValue>> candidates,
        TTarget target,
        PreferenceKey preference,
        PreferenceContextKey contextKey,
        TContext context,
        ContributionId? contributionId = null)
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(preference);
        ArgumentNullException.ThrowIfNull(contextKey);

        ContributionLookupResult<IPreference<TTarget, TContext, TValue>> lookup = ContributionResolver.ResolveWhere(
            candidates,
            static candidate => candidate.Metadata,
            (candidate, metadata) => (contributionId is null || metadata.Identity == contributionId)
                && ReferenceEquals(candidate.Target, target)
                && ReadPreferenceKey(candidate) == preference
                && ReadContextKey(candidate) == contextKey);

        if (lookup.Status != ContributionLookupStatus.Found)
            return new ScopedPreferenceReadResult<TTarget, TContext, TValue>(lookup, null);

        return new ScopedPreferenceReadResult<TTarget, TContext, TValue>(
            lookup,
            Read(lookup.Matches[0], target, preference, contextKey, context));
    }

    private static PreferenceKey ReadPreferenceKey<TTarget, TContext, TValue>(
        IPreference<TTarget, TContext, TValue> source)
        where TTarget : class =>
        source.Preference ?? throw new InvalidOperationException("A preference source must expose a non-null preference key.");

    private static PreferenceContextKey ReadContextKey<TTarget, TContext, TValue>(
        IPreference<TTarget, TContext, TValue> source)
        where TTarget : class =>
        source.ContextKey ?? throw new InvalidOperationException("A preference source must expose a non-null context key.");
}
