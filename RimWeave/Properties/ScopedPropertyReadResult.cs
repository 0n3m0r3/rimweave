using RimWeave.Contributions;

namespace RimWeave.Properties;

/// <summary>Result of resolving and reading a measured property within a caller-supplied scope.</summary>
/// <typeparam name="TSource">The provider's measured property type in the supplied scope.</typeparam>
/// <typeparam name="TTarget">The domain type representing the inspected target.</typeparam>
public sealed class ScopedPropertyReadResult<TSource, TTarget>
    where TSource : class, IMeasuredProperty<TTarget>
    where TTarget : class
{
    /// <summary>The lookup snapshot produced by resolving the candidate scope.</summary>
    public ContributionLookupResult<TSource> Lookup { get; }

    /// <summary>The read outcome when <see cref="Lookup"/> has status <see cref="ContributionLookupStatus.Found"/>; otherwise null.</summary>
    public PropertyReadResult<TTarget>? Reading { get; }

    /// <summary>The observed measured value when both lookup and reading succeeded; otherwise null.</summary>
    public MeasuredPropertyValue? Value => Reading?.Value;

    internal ScopedPropertyReadResult(
        ContributionLookupResult<TSource> lookup,
        PropertyReadResult<TTarget>? reading)
    {
        Lookup = lookup;
        Reading = reading;
    }
}
