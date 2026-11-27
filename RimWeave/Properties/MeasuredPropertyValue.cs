using RimWeave.Contributions;

namespace RimWeave.Properties;

/// <summary>An immutable, attributed snapshot of a finite measured property value on a declared scale.</summary>
/// <remarks>
/// A measured value is an observation retained at the time of reading; later changes in provider storage
/// do not mutate this snapshot. To prevent silent cross-scale or cross-property comparisons, this type
/// intentionally does not implement <see cref="IComparable"/> or ordering operators; use
/// <see cref="PropertyOperations.Compare"/> instead.
/// </remarks>
public sealed record MeasuredPropertyValue
{
    /// <summary>The declared property key identifying what this value measures.</summary>
    public PropertyKey Property { get; }

    /// <summary>The declared measurement scale or unit for <see cref="Value"/>.</summary>
    public MeasurementScale Scale { get; }

    /// <summary>The finite numeric observation, with negative zero normalized to positive zero.</summary>
    public double Value { get; }

    /// <summary>The attributed provider identity that declared or adapted this observation.</summary>
    public ContributionId Provider { get; }

    /// <summary>Creates an immutable measured value observation.</summary>
    /// <param name="property">The declared property key.</param>
    /// <param name="scale">The declared unit or scale.</param>
    /// <param name="value">A finite numeric value.</param>
    /// <param name="provider">The attributed provider identity.</param>
    /// <exception cref="ArgumentNullException">Any reference argument is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is NaN or infinite.</exception>
    public MeasuredPropertyValue(
        PropertyKey property,
        MeasurementScale scale,
        double value,
        ContributionId provider)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(scale);
        ArgumentNullException.ThrowIfNull(provider);
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, "Measured values must be finite.");

        Property = property;
        Scale = scale;
        Value = value == 0d ? 0d : value;
        Provider = provider;
    }
}
