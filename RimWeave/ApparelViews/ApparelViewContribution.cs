using RimWeave.Contributions;

namespace RimWeave.ApparelViews;

/// <summary>A provider's passive declaration about one garment in an exact scope.</summary>
/// <typeparam name="TApparel">The caller's garment type.</typeparam>
/// <typeparam name="TTarget">The caller's target type.</typeparam>
public sealed class ApparelViewContribution<TApparel, TTarget> : IContribution
    where TApparel : class
    where TTarget : class
{
    /// <summary>The declaration's metadata, including its assigned source identity.</summary>
    public ContributionMetadata Metadata { get; } = new();

    /// <summary>The garment, target, context and zone to which the declaration applies.</summary>
    public ApparelViewScope<TApparel, TTarget> Scope { get; }

    /// <summary>Whether the garment is declared visible, or null when unspecified.</summary>
    public bool? Visible { get; }

    /// <summary>Whether the garment is declared to cover the zone, or null when unspecified.</summary>
    public bool? Covers { get; }

    /// <summary>Whether the garment is declared to protect the zone in this context, or null when unspecified.</summary>
    public bool? Protects { get; }

    /// <summary>Creates an attributed declaration with independent, optional values.</summary>
    /// <remarks>
    /// The provider defines the meaning of its declaration within the agreed context.
    /// A declaration requires no native equipment or rendering calls.
    /// </remarks>
    /// <param name="source">The identity of the provider's contribution.</param>
    /// <param name="scope">The exact scope of the declaration.</param>
    /// <param name="visible">The visibility claim, with false explicitly declaring a hidden garment.</param>
    /// <param name="covers">The coverage claim, with false explicitly declaring no coverage.</param>
    /// <param name="protects">The protection claim, with false explicitly declaring no protection.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="scope"/> is null.</exception>
    public ApparelViewContribution(
        ContributionId source,
        ApparelViewScope<TApparel, TTarget> scope,
        bool? visible = null,
        bool? covers = null,
        bool? protects = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(scope);

        Metadata.AssignIdentity(source);
        Scope = scope;
        Visible = visible;
        Covers = covers;
        Protects = protects;
    }
}
