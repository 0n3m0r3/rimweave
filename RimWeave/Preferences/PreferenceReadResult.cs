using RimWeave.Contributions;

namespace RimWeave.Preferences;

/// <summary>The outcome of reading one attributed preference source.</summary>
public enum PreferenceReadStatus
{
    /// <summary>The preference is unknown or undeclared in the supplied context.</summary>
    Unknown = 0,

    /// <summary>The provider explicitly exposed a value.</summary>
    Available,

    /// <summary>The provider or its underlying data is unavailable.</summary>
    ProviderUnavailable,

    /// <summary>The provider reported invalid context or preference data.</summary>
    Invalid,

    /// <summary>The source's saved metadata is unavailable due to a load error.</summary>
    InvalidMetadata,

    /// <summary>The source has no assigned contribution identity.</summary>
    MissingIdentity,

    /// <summary>The source declares a different preference key.</summary>
    PreferenceMismatch,

    /// <summary>The source declares a different context key.</summary>
    ContextMismatch,

    /// <summary>The source is bound to a different target instance.</summary>
    TargetMismatch,

    /// <summary>The source has no available target.</summary>
    TargetUnavailable
}

/// <summary>A passive read outcome retaining the request, attribution and original provider reading.</summary>
/// <typeparam name="TTarget">The type of the bound target instance.</typeparam>
/// <typeparam name="TContext">The type of the context data supplied by the caller.</typeparam>
/// <typeparam name="TValue">The type of preference value exposed by the provider.</typeparam>
public sealed class PreferenceReadResult<TTarget, TContext, TValue>
    where TTarget : class
{
    /// <summary>The outcome of validating the request and observing the preference.</summary>
    public PreferenceReadStatus Status { get; }

    /// <summary>The requested target instance.</summary>
    public TTarget Target { get; }

    /// <summary>The requested preference key.</summary>
    public PreferenceKey Preference { get; }

    /// <summary>The requested context key.</summary>
    public PreferenceContextKey ContextKey { get; }

    /// <summary>The context data supplied by the caller.</summary>
    public TContext Context { get; }

    /// <summary>The exact provider instance inspected.</summary>
    public IPreference<TTarget, TContext, TValue> Source { get; }

    /// <summary>The provider's contribution metadata.</summary>
    public ContributionMetadata Metadata { get; }

    /// <summary>The original provider reading, or null when validation prevented a read.</summary>
    public PreferenceReading<TValue>? Reading { get; }

    internal PreferenceReadResult(
        PreferenceReadStatus status,
        TTarget target,
        PreferenceKey preference,
        PreferenceContextKey contextKey,
        TContext context,
        IPreference<TTarget, TContext, TValue> source,
        ContributionMetadata metadata,
        PreferenceReading<TValue>? reading)
    {
        Status = status;
        Target = target;
        Preference = preference;
        ContextKey = contextKey;
        Context = context;
        Source = source;
        Metadata = metadata;
        Reading = reading;
    }
}
