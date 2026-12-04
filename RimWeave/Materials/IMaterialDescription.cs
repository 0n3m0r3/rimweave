using RimWeave.Contributions;

namespace RimWeave.Materials;

/// <summary>Passively describes a material attributed to a provider and optionally linked to an existing source.</summary>
/// <remarks>
/// The provider owns the meaning of the material and any properties or gameplay effects it explicitly declares.
/// Reading metadata, material, source or quantity must leave the source, underlying storage and simulation unchanged.
/// </remarks>
/// <typeparam name="TSource">The type of an existing source object, container or component.</typeparam>
public interface IMaterialDescription<TSource> : IContribution
    where TSource : class
{
    /// <summary>The material this provider describes.</summary>
    MaterialKey Material { get; }

    /// <summary>The bound source instance, or null when the description has no source reference.</summary>
    TSource? Source { get; }

    /// <summary>Passively observes the current quantity and provenance or reports unavailability.</summary>
    /// <returns>A non-null reading. A description that requires a missing source reports source unavailability.</returns>
    MaterialReading Read();
}
