using RimWeave.Contributions;

namespace RimWeave.Properties;

/// <summary>Represents a passive, attributed source for one declared measured property on a target.</summary>
/// <remarks>
/// An extension may implement this contract for its own stored dimension or capability, or as a read-only
/// adapter documenting the declared meaning and scale of an existing value without modifying owner storage
/// or reinterpreting it for other game systems. Reading <see cref="IContribution.Metadata"/>,
/// <see cref="Property"/>, <see cref="Target"/> and <see cref="Read"/> must remain passive and must not
/// mutate the target, underlying storage or simulation randomness.
/// </remarks>
/// <typeparam name="TTarget">The domain type representing the body, part, implant or attachment being inspected.</typeparam>
public interface IMeasuredProperty<TTarget> : IContribution
    where TTarget : class
{
    /// <summary>The declared property key identifying what this source measures.</summary>
    PropertyKey Property { get; }

    /// <summary>The bound target instance, or null when no target is currently attached or available.</summary>
    TTarget? Target { get; }

    /// <summary>Passively observes the current value and scale without modifying underlying storage.</summary>
    /// <returns>A non-null reading reporting either a finite value with its scale, or an explicit unknown/unavailable status.</returns>
    MeasuredPropertyReading Read();
}
