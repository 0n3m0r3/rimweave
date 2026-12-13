using RimWeave.Properties;

namespace RimWeave.Materials;

/// <summary>An immutable quantity of a declared material on an explicit scale.</summary>
/// <remarks>Use <see cref="MaterialOperations.Compare"/> for ordering quantities on matching keys and scales.</remarks>
public sealed record MaterialQuantity
{
    /// <summary>The material being quantified.</summary>
    public MaterialKey Material { get; }

    /// <summary>The declared measurement scale or unit.</summary>
    public MeasurementScale Scale { get; }

    /// <summary>The finite nonnegative observation, with negative zero normalized to positive zero.</summary>
    public double Value { get; }

    /// <summary>Creates a quantity from a declared material, scale and finite nonnegative value.</summary>
    /// <exception cref="ArgumentNullException">The material or scale is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative, NaN or infinite.</exception>
    public MaterialQuantity(MaterialKey material, MeasurementScale scale, double value)
    {
        ArgumentNullException.ThrowIfNull(material);
        ArgumentNullException.ThrowIfNull(scale);
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(nameof(value), value, "Material quantities must be finite and nonnegative.");

        Material = material;
        Scale = scale;
        Value = value == 0d ? 0d : value;
    }
}
