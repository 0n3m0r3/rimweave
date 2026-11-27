namespace RimWeave.Properties;

/// <summary>Snapshot describing the outcome of reading one measured property source.</summary>
/// <typeparam name="TTarget">The domain type representing the inspected target.</typeparam>
public sealed class PropertyReadResult<TTarget>
    where TTarget : class
{
    /// <summary>The observed read outcome.</summary>
    public PropertyReadStatus Status { get; }

    /// <summary>The target instance requested by the caller.</summary>
    public TTarget RequestedTarget { get; }

    /// <summary>The property key requested by the caller.</summary>
    public PropertyKey RequestedProperty { get; }

    /// <summary>The exact measured property source inspected.</summary>
    public IMeasuredProperty<TTarget> Source { get; }

    /// <summary>The observed measured value when <see cref="Status"/> is <see cref="PropertyReadStatus.Available"/>; otherwise null.</summary>
    public MeasuredPropertyValue? Value { get; }

    /// <summary>The target instance observed on <see cref="Source"/>, or null when stopped before reading target or when detached.</summary>
    public TTarget? ObservedTarget { get; }

    internal PropertyReadResult(
        PropertyReadStatus status,
        TTarget requestedTarget,
        PropertyKey requestedProperty,
        IMeasuredProperty<TTarget> source,
        MeasuredPropertyValue? value,
        TTarget? observedTarget)
    {
        Status = status;
        RequestedTarget = requestedTarget;
        RequestedProperty = requestedProperty;
        Source = source;
        Value = value;
        ObservedTarget = observedTarget;
    }
}
