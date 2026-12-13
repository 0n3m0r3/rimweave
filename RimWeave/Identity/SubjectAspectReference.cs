using RimWeave.Contributions;

namespace RimWeave.Identity;

/// <summary>One provider's attributed reference to information about a subject.</summary>
/// <remarks>
/// The provider retains the data and defines the key's lifetime and meaning. The reference
/// carries no copy of that information and grants no permission or gameplay role.
/// </remarks>
/// <typeparam name="TSubject">The caller's subject type.</typeparam>
public sealed class SubjectAspectReference<TSubject> : IContribution where TSubject : class
{
    /// <summary>The exact subject, aspect and optional role context.</summary>
    public SubjectAspectScope<TSubject> Scope { get; }
    /// <summary>The provider's contribution attribution and optional origin.</summary>
    public ContributionMetadata Metadata { get; }
    /// <summary>The availability reported by the provider.</summary>
    public SubjectAspectAvailability Availability { get; }
    /// <summary>The provider's opaque key, present only for an available reference.</summary>
    public string? ReferenceKey { get; }

    /// <summary>Creates a passive reference from information supplied by its provider or adapter.</summary>
    /// <param name="scope">The scope bound by the caller or provider.</param>
    /// <param name="metadata">The provider's metadata with an assigned identity or a recorded load error.</param>
    /// <param name="availability">The provider's reported availability.</param>
    /// <param name="referenceKey">A nonblank provider key with no surrounding whitespace when available, otherwise null.</param>
    /// <exception cref="ArgumentNullException">The scope, metadata or required key is null.</exception>
    /// <exception cref="ArgumentException">Metadata has neither an identity nor a load error, or the key is invalid for the availability.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The availability is undefined.</exception>
    public SubjectAspectReference(
        SubjectAspectScope<TSubject> scope,
        ContributionMetadata metadata,
        SubjectAspectAvailability availability,
        string? referenceKey = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(metadata);
        if (metadata.Identity is null && metadata.LoadError is null)
            throw new ArgumentException("A subject aspect reference must have provider attribution.", nameof(metadata));
        if (!Enum.IsDefined(availability))
            throw new ArgumentOutOfRangeException(nameof(availability), availability, "Unknown aspect availability.");
        if (availability == SubjectAspectAvailability.Available)
        {
            ArgumentNullException.ThrowIfNull(referenceKey);
            IdentifierRules.ValidatePart(referenceKey, nameof(referenceKey));
        }
        else if (referenceKey is not null)
            throw new ArgumentException("Only an available reference can have a key.", nameof(referenceKey));

        Scope = scope;
        Metadata = metadata;
        Availability = availability;
        ReferenceKey = referenceKey;
    }
}
