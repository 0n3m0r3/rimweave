using RimWeave.Contributions;

namespace RimWeave.ApparelViews;

/// <summary>Identifies one garment, target, display context and zone for an apparel view.</summary>
/// <typeparam name="TApparel">The caller's garment type.</typeparam>
/// <typeparam name="TTarget">The caller's target type, such as a wearer.</typeparam>
public sealed class ApparelViewScope<TApparel, TTarget>
    where TApparel : class
    where TTarget : class
{
    /// <summary>The exact garment instance, independent of other layers on the target.</summary>
    public TApparel Apparel { get; }

    /// <summary>The exact target instance.</summary>
    public TTarget Target { get; }

    /// <summary>The case-sensitive key for the display context.</summary>
    public string Context { get; }

    /// <summary>The case-sensitive key for the zone within the context.</summary>
    public string Zone { get; }

    /// <summary>Creates a scope using instances and keys agreed by the caller and its providers.</summary>
    /// <remarks>
    /// Scope matching uses reference identity for instances and ordinal equality for keys.
    /// Keys do not act as wildcards.
    /// </remarks>
    /// <param name="apparel">The identified garment.</param>
    /// <param name="target">The identified target.</param>
    /// <param name="context">A nonblank context key with no surrounding whitespace.</param>
    /// <param name="zone">A nonblank zone key with no surrounding whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="apparel"/> or <paramref name="target"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="context"/> or <paramref name="zone"/> is invalid.</exception>
    public ApparelViewScope(TApparel apparel, TTarget target, string context, string zone)
    {
        ArgumentNullException.ThrowIfNull(apparel);
        ArgumentNullException.ThrowIfNull(target);

        Apparel = apparel;
        Target = target;
        Context = IdentifierRules.ValidatePart(context, nameof(context));
        Zone = IdentifierRules.ValidatePart(zone, nameof(zone));
    }

    internal bool Matches(ApparelViewScope<TApparel, TTarget> other) =>
        ReferenceEquals(Apparel, other.Apparel)
        && ReferenceEquals(Target, other.Target)
        && Context == other.Context
        && Zone == other.Zone;
}
