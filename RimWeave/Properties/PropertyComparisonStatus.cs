namespace RimWeave.Properties;

/// <summary>Outcome of explicitly comparing two measured property values.</summary>
public enum PropertyComparisonStatus
{
    /// <summary>Both values share the same property and scale, and the left value is less than the right value.</summary>
    LessThan,

    /// <summary>Both values share the same property and scale, and their numeric values are equal.</summary>
    Equal,

    /// <summary>Both values share the same property and scale, and the left value is greater than the right value.</summary>
    GreaterThan,

    /// <summary>The two observations describe different property keys and were not compared.</summary>
    IncompatibleProperty,

    /// <summary>The two observations describe the same property key on incompatible measurement scales and were not compared.</summary>
    IncompatibleScale
}
