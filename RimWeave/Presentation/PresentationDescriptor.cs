using RimWeave.Contributions;

namespace RimWeave.Presentation;

/// <summary>A pack's attributed declaration of a visual variant for an externally identified activity.</summary>
/// <remarks>
/// Consumers supply the scope and interpret the external identifiers. This descriptor validates only
/// the declaration. It does not resolve resources, establish compatibility, pick a pack or affect the
/// activity. Its requirement collections are stable snapshots. The usual ownership and mutation
/// rules of <see cref="ContributionMetadata"/> still apply to <see cref="Metadata"/>.
/// </remarks>
public sealed class PresentationDescriptor : IContribution
{
    /// <summary>The provider's attribution for this variant.</summary>
    public ContributionMetadata Metadata { get; } = new();

    /// <summary>The exact case-sensitive identifier of the external activity.</summary>
    public string ActivityId { get; }

    /// <summary>The exact case-sensitive identifier of the external presentation pack.</summary>
    public string PackId { get; }

    /// <summary>The visual variant's declared participant roles.</summary>
    public IReadOnlyList<PresentationRequirement> Roles { get; }

    /// <summary>The visual variant's declared placement anchors.</summary>
    public IReadOnlyList<PresentationRequirement> Anchors { get; }

    /// <summary>The visual variant's declared supports, such as a work surface.</summary>
    public IReadOnlyList<PresentationRequirement> Supports { get; }

    /// <summary>The visual variant's declared accessories.</summary>
    public IReadOnlyList<PresentationRequirement> Accessories { get; }

    /// <summary>Creates a passive descriptor without registering the variant.</summary>
    /// <param name="identity">The contribution identity supplied by the provider for the variant.</param>
    /// <param name="activityId">A nonblank external activity identifier with no surrounding whitespace.</param>
    /// <param name="packId">A nonblank external pack identifier with no surrounding whitespace.</param>
    /// <param name="roles">The role declarations, or null for an empty list.</param>
    /// <param name="anchors">The anchor declarations, or null for an empty list.</param>
    /// <param name="supports">The support declarations, or null for an empty list.</param>
    /// <param name="accessories">The accessory declarations, or null for an empty list.</param>
    /// <remarks>
    /// Requirement identifiers are compared using ordinal, case-sensitive equality.
    /// Within each list, identical entries are retained once in first occurrence order.
    /// The same identifier can appear independently in different lists.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="identity"/>, <paramref name="activityId"/> or <paramref name="packId"/> is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// An external identifier is empty, whitespace only or has surrounding whitespace, a list
    /// contains a null entry, or entries within the same list disagree on whether an identifier
    /// is required.
    /// </exception>
    public PresentationDescriptor(ContributionId identity, string activityId, string packId,
        IEnumerable<PresentationRequirement>? roles = null,
        IEnumerable<PresentationRequirement>? anchors = null,
        IEnumerable<PresentationRequirement>? supports = null,
        IEnumerable<PresentationRequirement>? accessories = null)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ActivityId = IdentifierRules.ValidatePart(activityId, nameof(activityId));
        PackId = IdentifierRules.ValidatePart(packId, nameof(packId));
        Roles = Snapshot(roles, nameof(roles));
        Anchors = Snapshot(anchors, nameof(anchors));
        Supports = Snapshot(supports, nameof(supports));
        Accessories = Snapshot(accessories, nameof(accessories));
        Metadata.AssignIdentity(identity);
    }

    private static IReadOnlyList<PresentationRequirement> Snapshot(
        IEnumerable<PresentationRequirement>? requirements, string parameterName)
    {
        if (requirements is null)
            return Array.Empty<PresentationRequirement>();

        var requiredById = new Dictionary<string, bool>(StringComparer.Ordinal);
        var snapshot = new List<PresentationRequirement>();
        foreach (var requirement in requirements)
        {
            if (requirement is null)
                throw new ArgumentException("Requirements must not contain null entries.", parameterName);

            if (requiredById.TryAdd(requirement.Id, requirement.IsRequired))
                snapshot.Add(requirement);
            else if (requiredById[requirement.Id] != requirement.IsRequired)
                throw new ArgumentException(
                    $"Conflicting required and optional entries for '{requirement.Id}'.", parameterName);
        }

        return snapshot.AsReadOnly();
    }
}
