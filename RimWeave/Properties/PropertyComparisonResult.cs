namespace RimWeave.Properties;

/// <summary>Outcome of comparing two <see cref="MeasuredPropertyValue"/> observations without silent cross-scale comparison.</summary>
public sealed class PropertyComparisonResult
{
    /// <summary>The comparison outcome.</summary>
    public PropertyComparisonStatus Status { get; }

    /// <summary>The left-hand observation passed to the comparison.</summary>
    public MeasuredPropertyValue Left { get; }

    /// <summary>The right-hand observation passed to the comparison.</summary>
    public MeasuredPropertyValue Right { get; }

    /// <summary>True when both observations shared the same property key and measurement scale; otherwise false.</summary>
    public bool IsComparable => Ordering.HasValue;

    /// <summary>Ordering result (-1, 0 or 1) when comparable; null when properties or scales are incompatible.</summary>
    public int? Ordering { get; }

    internal PropertyComparisonResult(
        PropertyComparisonStatus status,
        MeasuredPropertyValue left,
        MeasuredPropertyValue right,
        int? ordering)
    {
        Status = status;
        Left = left;
        Right = right;
        Ordering = ordering;
    }
}
