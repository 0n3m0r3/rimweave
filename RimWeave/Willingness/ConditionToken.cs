namespace RimWeave.Willingness;

/// <summary>An opaque condition or revision marker supplied by the owning extension.</summary>
/// <remarks>
/// Tokens compare by their exact, case-sensitive value. The extension can advance the marker to
/// distinguish a new revision even when the subject, participant membership, activity and role are the same.
/// </remarks>
public sealed record ConditionToken
{
    /// <summary>The marker value, preserved verbatim.</summary>
    public string Value { get; }

    /// <summary>Creates a token from an opaque, non-null marker.</summary>
    /// <param name="value">The marker supplied by the extension.</param>
    public ConditionToken(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }
}
