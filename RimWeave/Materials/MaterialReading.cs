namespace RimWeave.Materials;

/// <summary>Availability of the material observation as reported by its description.</summary>
public enum MaterialReadingStatus
{
    /// <summary>Quantity and provenance are available.</summary>
    Available,

    /// <summary>A source required by the description is unavailable.</summary>
    SourceUnavailable,

    /// <summary>The provider is unavailable.</summary>
    ProviderUnavailable
}

/// <summary>An immutable observation of quantity and provenance, or explicit unavailability.</summary>
public sealed class MaterialReading
{
    /// <summary>A reading indicating the description's required source is unavailable.</summary>
    public static MaterialReading SourceUnavailable { get; } =
        new(MaterialReadingStatus.SourceUnavailable, null, null);

    /// <summary>A reading indicating the provider is unavailable.</summary>
    public static MaterialReading ProviderUnavailable { get; } =
        new(MaterialReadingStatus.ProviderUnavailable, null, null);

    /// <summary>The availability reported by the provider.</summary>
    public MaterialReadingStatus Status { get; }

    /// <summary>The observed quantity when available.</summary>
    public MaterialQuantity? Quantity { get; }

    /// <summary>The provenance when available, including an explicit unknown when omitted.</summary>
    public MaterialProvenance? Provenance { get; }

    private MaterialReading(MaterialReadingStatus status, MaterialQuantity? quantity, MaterialProvenance? provenance)
    {
        Status = status;
        Quantity = quantity;
        Provenance = provenance;
    }

    /// <summary>Pairs an available quantity with its declared provenance, defaulting to unknown provenance.</summary>
    public static MaterialReading Available(MaterialQuantity quantity, MaterialProvenance? provenance = null)
    {
        ArgumentNullException.ThrowIfNull(quantity);
        return new MaterialReading(MaterialReadingStatus.Available, quantity, provenance ?? MaterialProvenance.Unknown);
    }
}
