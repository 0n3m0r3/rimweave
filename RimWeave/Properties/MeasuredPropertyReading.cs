namespace RimWeave.Properties;

/// <summary>Result returned by an <see cref="IMeasuredProperty{TTarget}"/> during a passive read.</summary>
/// <remarks>
/// Numeric values and their scales are paired atomically when <see cref="Status"/> is
/// <see cref="PropertyReadingStatus.Available"/>. Unknown or unavailable states never expose a default number.
/// </remarks>
public sealed class MeasuredPropertyReading
{
    /// <summary>A reading indicating that the property value is unknown or undeclared.</summary>
    public static MeasuredPropertyReading Unknown { get; } =
        new(PropertyReadingStatus.Unknown, null, null);

    /// <summary>A reading indicating that the target is unavailable or detached.</summary>
    public static MeasuredPropertyReading TargetUnavailable { get; } =
        new(PropertyReadingStatus.TargetUnavailable, null, null);

    /// <summary>A reading indicating that the owning provider or adapted source is unavailable.</summary>
    public static MeasuredPropertyReading ProviderUnavailable { get; } =
        new(PropertyReadingStatus.ProviderUnavailable, null, null);

    /// <summary>The status reported by the property source.</summary>
    public PropertyReadingStatus Status { get; }

    /// <summary>The finite numeric value when <see cref="Status"/> is <see cref="PropertyReadingStatus.Available"/>; otherwise null.</summary>
    public double? Value { get; }

    /// <summary>The declared measurement scale when <see cref="Status"/> is <see cref="PropertyReadingStatus.Available"/>; otherwise null.</summary>
    public MeasurementScale? Scale { get; }

    private MeasuredPropertyReading(PropertyReadingStatus status, double? value, MeasurementScale? scale)
    {
        Status = status;
        Value = value;
        Scale = scale;
    }

    /// <summary>Creates an available reading pairing a finite numeric value with its declared scale.</summary>
    /// <param name="value">A finite numeric value; negative zero is normalized to positive zero.</param>
    /// <param name="scale">The declared unit or scale of <paramref name="value"/>.</param>
    /// <returns>An available reading carrying both value and scale.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="scale"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is NaN or infinite.</exception>
    public static MeasuredPropertyReading Available(double value, MeasurementScale scale)
    {
        ArgumentNullException.ThrowIfNull(scale);
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, "Measured values must be finite.");

        return new MeasuredPropertyReading(
            PropertyReadingStatus.Available,
            value == 0d ? 0d : value,
            scale);
    }
}
