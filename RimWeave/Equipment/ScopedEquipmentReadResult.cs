using RimWeave.Contributions;

namespace RimWeave.Equipment;

/// <summary>A lookup and the individual observations for a caller-supplied equipment scope.</summary>
public sealed class ScopedEquipmentReadResult<TSource, TTarget>
    where TSource : class, IEquipmentActionContribution<TTarget>
    where TTarget : class
{
    /// <summary>
    /// The key lookup, including any candidates with unreadable metadata. An ambiguous lookup
    /// reports multiple distinct sources for the key and all of them are read.
    /// </summary>
    public ContributionLookupResult<TSource> Lookup { get; }

    /// <summary>One observation per matching source. Empty when the lookup has invalid metadata or no matches.</summary>
    public IReadOnlyList<EquipmentReadResult<TTarget>> Readings { get; }

    internal ScopedEquipmentReadResult(
        ContributionLookupResult<TSource> lookup,
        IReadOnlyList<EquipmentReadResult<TTarget>> readings)
    {
        Lookup = lookup;
        Readings = readings;
    }
}
