using RimWeave.Contributions;

namespace RimWeave.Materials;

/// <summary>Snapshot of the outcome of reading one material description.</summary>
/// <typeparam name="TSource">The type of the source object, container or component.</typeparam>
public sealed class MaterialReadResult<TSource>
    where TSource : class
{
    /// <summary>The observed read outcome.</summary>
    public MaterialReadStatus Status { get; }

    /// <summary>The requested material key.</summary>
    public MaterialKey RequestedMaterial { get; }

    /// <summary>The expected source instance, or null when no source match was requested.</summary>
    public TSource? RequestedSource { get; }

    /// <summary>The source instance observed on the description, if any.</summary>
    public TSource? ObservedSource { get; }

    /// <summary>The exact provider-owned description inspected.</summary>
    public IMaterialDescription<TSource> Description { get; }

    /// <summary>The provider identity attributing the available observation.</summary>
    public ContributionId? Provider { get; }

    /// <summary>The observed quantity when available.</summary>
    public MaterialQuantity? Quantity { get; }

    /// <summary>The observed provenance when available.</summary>
    public MaterialProvenance? Provenance { get; }

    internal MaterialReadResult(
        MaterialReadStatus status,
        MaterialKey requestedMaterial,
        TSource? requestedSource,
        TSource? observedSource,
        IMaterialDescription<TSource> description,
        ContributionId? provider,
        MaterialReading? observation)
    {
        Status = status;
        RequestedMaterial = requestedMaterial;
        RequestedSource = requestedSource;
        ObservedSource = observedSource;
        Description = description;
        Provider = provider;
        Quantity = observation?.Quantity;
        Provenance = observation?.Provenance;
    }
}
