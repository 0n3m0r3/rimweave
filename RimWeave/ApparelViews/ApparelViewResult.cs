namespace RimWeave.ApparelViews;

/// <summary>The combined declarations for one dimension of an apparel view.</summary>
public enum ApparelViewStatus
{
    /// <summary>No contribution supplies an explicit value.</summary>
    Unspecified,

    /// <summary>At least one contribution declares false and none declare true.</summary>
    No,

    /// <summary>At least one contribution declares true and none declare false.</summary>
    Yes,

    /// <summary>Both true and false were explicitly declared in the same scope.</summary>
    Conflict
}

/// <summary>A passive snapshot of declarations and per-dimension outcomes in one exact scope.</summary>
/// <typeparam name="TApparel">The caller's garment type.</typeparam>
/// <typeparam name="TTarget">The caller's target type.</typeparam>
public sealed class ApparelViewResult<TApparel, TTarget>
    where TApparel : class
    where TTarget : class
{
    /// <summary>The scope requested by the caller.</summary>
    public ApparelViewScope<TApparel, TTarget> Scope { get; }

    /// <summary>The read-only membership snapshot of matching contributions, including their source metadata.</summary>
    public IReadOnlyList<ApparelViewContribution<TApparel, TTarget>> Contributions { get; }

    /// <summary>The outcome for visibility.</summary>
    public ApparelViewStatus Visibility { get; }

    /// <summary>The outcome for coverage.</summary>
    public ApparelViewStatus Coverage { get; }

    /// <summary>The outcome for protection.</summary>
    public ApparelViewStatus Protection { get; }

    internal ApparelViewResult(
        ApparelViewScope<TApparel, TTarget> scope,
        List<ApparelViewContribution<TApparel, TTarget>> contributions,
        ApparelViewStatus visibility,
        ApparelViewStatus coverage,
        ApparelViewStatus protection)
    {
        Scope = scope;
        Contributions = contributions.AsReadOnly();
        Visibility = visibility;
        Coverage = coverage;
        Protection = protection;
    }
}
