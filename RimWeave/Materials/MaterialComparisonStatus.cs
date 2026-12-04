namespace RimWeave.Materials;

/// <summary>Outcome of explicitly comparing two quantities of material.</summary>
public enum MaterialComparisonStatus
{
    /// <summary>The quantities share a material and scale, and the left value is smaller.</summary>
    LessThan,

    /// <summary>The quantities share a material and scale, and their values are equal.</summary>
    Equal,

    /// <summary>The quantities share a material and scale, and the left value is larger.</summary>
    GreaterThan,

    /// <summary>The two material keys differ, so the values were not compared.</summary>
    IncompatibleMaterial,

    /// <summary>The scales for the same material differ, so the values were not compared.</summary>
    IncompatibleScale
}
