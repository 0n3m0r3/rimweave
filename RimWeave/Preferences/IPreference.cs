using RimWeave.Contributions;

namespace RimWeave.Preferences;

/// <summary>A provider-owned source of one declared preference for a target and context vocabulary.</summary>
/// <remarks>
/// All members are passive. Implementations observe owner data without changing it or consuming
/// simulation randomness. The provider defines how the context is interpreted and remains the
/// reference for its reading. Consumers decide how to use that reading.
/// </remarks>
/// <typeparam name="TTarget">The type of the bound target instance.</typeparam>
/// <typeparam name="TContext">The type of the context data supplied by the caller.</typeparam>
/// <typeparam name="TValue">The type of preference value exposed by the provider.</typeparam>
public interface IPreference<TTarget, in TContext, TValue> : IContribution
    where TTarget : class
{
    /// <summary>The target instance, or null when the target is unavailable.</summary>
    TTarget? Target { get; }

    /// <summary>The vocabulary key of the preference being exposed.</summary>
    PreferenceKey Preference { get; }

    /// <summary>The vocabulary key declaring how to interpret the supplied context.</summary>
    PreferenceContextKey ContextKey { get; }

    /// <summary>Passively observes the provider's preference in the supplied context.</summary>
    /// <returns>A non-null reading with a value only when the preference is explicitly exposed.</returns>
    /// <remarks>
    /// Return the same reading instance for repeated reads of unchanged data in the same context.
    /// Report unknown, unavailable or invalid data explicitly.
    /// </remarks>
    PreferenceReading<TValue> Read(TContext context);
}
