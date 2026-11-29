using RimWeave.Contributions;

namespace RimWeave.Materials;

/// <summary>Result of resolving and reading a material description in a caller-supplied scope.</summary>
/// <typeparam name="TDescription">The description type in the supplied scope.</typeparam>
/// <typeparam name="TSource">The type of the source object, container or component.</typeparam>
public sealed class ScopedMaterialReadResult<TDescription, TSource>
    where TDescription : class, IMaterialDescription<TSource>
    where TSource : class
{
    /// <summary>The lookup snapshot produced by resolving the candidate scope.</summary>
    public ContributionLookupResult<TDescription> Lookup { get; }

    /// <summary>The read outcome when the lookup found exactly one match.</summary>
    public MaterialReadResult<TSource>? Reading { get; }

    internal ScopedMaterialReadResult(
        ContributionLookupResult<TDescription> lookup,
        MaterialReadResult<TSource>? reading)
    {
        Lookup = lookup;
        Reading = reading;
    }
}
