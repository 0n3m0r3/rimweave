using RimWeave.Contributions;

namespace RimWeave.Presentation;

/// <summary>A required or optional role, anchor, support or accessory for a visual variant.</summary>
public sealed record PresentationRequirement
{
    /// <summary>The exact case-sensitive identifier agreed upon by the consumer and provider.</summary>
    public string Id { get; }

    /// <summary>Whether this entry is required by the visual variant.</summary>
    public bool IsRequired { get; }

    /// <summary>Declares a presentation requirement without resolving the referenced entity.</summary>
    /// <param name="id">A nonblank external identifier with no surrounding whitespace.</param>
    /// <param name="isRequired">True for a required entry, false for an optional one.</param>
    /// <exception cref="ArgumentException">The identifier is null, blank or has surrounding whitespace.</exception>
    public PresentationRequirement(string id, bool isRequired)
    {
        Id = IdentifierRules.ValidatePart(id, nameof(id));
        IsRequired = isRequired;
    }
}
