using RimWeave.Contributions;

namespace RimWeave.Observations;

/// <summary>A provider's report of an observer's presence, line of sight and perception at one moment.</summary>
/// <remarks>
/// The provider supplies every value. References are opaque and interpreted within a caller-defined scope.
/// A null value means no information was supplied. Presence, line of sight and perception are independent.
/// Construction performs no sensing, tracking or gameplay action.
/// </remarks>
public sealed class Observation : IContribution
{
    /// <summary>The provider's attribution and optional provenance, including the source reference.</summary>
    public ContributionMetadata Metadata { get; }
    /// <summary>The observer's reference, when known.</summary>
    public string? ObserverReference { get; }
    /// <summary>The reference of the event, fact or subject being observed, when known.</summary>
    public string? SubjectReference { get; }
    /// <summary>The local context reference, when supplied.</summary>
    public string? ContextReference { get; }
    /// <summary>The observed moment on a clock agreed by the caller and provider, when known.</summary>
    public long? Tick { get; }
    /// <summary>Whether the observer was present in the context being evaluated, when known.</summary>
    public bool? IsPresent { get; }
    /// <summary>Whether the observer had a clear line of sight to the subject, when known.</summary>
    public bool? HasLineOfSight { get; }
    /// <summary>Whether the observer perceived the subject through any means reported by the provider, when known.</summary>
    public bool? HasPerceived { get; }

    /// <summary>Creates a report from separately supplied values.</summary>
    /// <param name="metadata">The contribution metadata. Use its origin to describe how the information was obtained.</param>
    /// <param name="observerReference">An optional opaque reference to the observer.</param>
    /// <param name="subjectReference">An optional opaque reference to the fact or subject.</param>
    /// <param name="contextReference">An optional opaque reference to the local context.</param>
    /// <param name="tick">An optional tick in the provider and caller's agreed clock.</param>
    /// <param name="isPresent">Whether the observer was present in the evaluated context, or null if unknown.</param>
    /// <param name="hasLineOfSight">Whether the observer had a clear line of sight, or null if unknown.</param>
    /// <param name="hasPerceived">Whether the observer perceived the subject, or null if unknown.</param>
    /// <exception cref="ArgumentNullException"><paramref name="metadata"/> is null.</exception>
    /// <exception cref="ArgumentException">A supplied reference is blank or has surrounding whitespace.</exception>
    public Observation(
        ContributionMetadata metadata,
        string? observerReference = null,
        string? subjectReference = null,
        string? contextReference = null,
        long? tick = null,
        bool? isPresent = null,
        bool? hasLineOfSight = null,
        bool? hasPerceived = null)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        Metadata = metadata;
        ObserverReference = observerReference is null
            ? null
            : IdentifierRules.ValidatePart(observerReference, nameof(observerReference));
        SubjectReference = subjectReference is null
            ? null
            : IdentifierRules.ValidatePart(subjectReference, nameof(subjectReference));
        ContextReference = contextReference is null
            ? null
            : IdentifierRules.ValidatePart(contextReference, nameof(contextReference));
        Tick = tick;
        IsPresent = isPresent;
        HasLineOfSight = hasLineOfSight;
        HasPerceived = hasPerceived;
    }
}
