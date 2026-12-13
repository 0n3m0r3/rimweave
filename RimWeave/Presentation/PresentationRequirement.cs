using RimWeave.Contributions;

namespace RimWeave.Presentation;

/// <summary>A required or optional role, anchor, support or accessory for a visual variant.</summary>
public sealed record PresentationRequirement
{
    /// <summary>The exact case-sensitive identifier agreed upon by the consumer and provider.</summary>
    public string Id { get; }

    /// <summary>Whether this entry is required to present this visual variant.</summary>
    /// <remarks>The consumer checks availability using its own presentation context.</remarks>
    public bool IsRequired { get; }

    /// <summary>Declares a presentation requirement without resolving the referenced entity.</summary>
    /// <param name="id">A nonblank external identifier with no surrounding whitespace.</param>
    /// <param name="isRequired">True for a required entry, false for an optional one.</param>
    /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
    /// <exception cref="ArgumentException">The identifier is empty, whitespace only or has surrounding whitespace.</exception>
    public PresentationRequirement(string id, bool isRequired)
    {
        Id = IdentifierRules.ValidatePart(id, nameof(id));
        IsRequired = isRequired;
    }
}
