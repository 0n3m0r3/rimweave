using RimWeave.Contributions;

namespace RimWeave.ApparelPresentation;

/// <summary>Describes a provider's temporary visual request for an apparel item during one activity instance.</summary>
/// <remarks>
/// The consumer supplies and interprets the case-sensitive activity, wearer, apparel and effect identifiers.
/// Use a distinct activity identifier for each instance within the owner, including across wearers.
/// Effect identifiers can describe hiding an item, using a graphic variant or depicting it on the ground.
/// Creating a request performs no lookup, rendering or equipment mutation.
/// </remarks>
public sealed class ApparelPresentationRequest
{
    /// <summary>The provider's owner-qualified contribution identity.</summary>
    public ContributionId Identity { get; }

    /// <summary>The provider's identifier for one activity instance.</summary>
    public string ActivityId { get; }

    /// <summary>The consumer's identifier for the wearer associated with the request.</summary>
    public string WearerId { get; }

    /// <summary>The consumer's identifier for the specific apparel item.</summary>
    public string ApparelId { get; }

    /// <summary>The identifier of the requested visual effect, interpreted by the consumer.</summary>
    public string EffectId { get; }

    /// <summary>Creates an attributed presentation request without applying it.</summary>
    /// <param name="identity">The identity declared by the provider.</param>
    /// <param name="activityId">The provider's activity instance identifier.</param>
    /// <param name="wearerId">The associated wearer's identifier.</param>
    /// <param name="apparelId">The specific apparel item's identifier.</param>
    /// <param name="effectId">An identifier from the consumer's presentation vocabulary.</param>
    /// <exception cref="ArgumentException">An argument is null, or a string is blank or has surrounding whitespace.</exception>
    public ApparelPresentationRequest(
        ContributionId identity, string activityId, string wearerId, string apparelId, string effectId)
    {
        ArgumentNullException.ThrowIfNull(identity);
        Identity = identity;
        ActivityId = IdentifierRules.ValidatePart(activityId, nameof(activityId));
        WearerId = IdentifierRules.ValidatePart(wearerId, nameof(wearerId));
        ApparelId = IdentifierRules.ValidatePart(apparelId, nameof(apparelId));
        EffectId = IdentifierRules.ValidatePart(effectId, nameof(effectId));
    }
}
