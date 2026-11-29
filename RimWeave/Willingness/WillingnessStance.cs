namespace RimWeave.Willingness;

/// <summary>The stance declared by the extension for a specific context.</summary>
public enum WillingnessStance
{
    /// <summary>The extension reports no known stance.</summary>
    Unknown,
    /// <summary>The extension reports acceptance.</summary>
    Accepted,
    /// <summary>The extension reports refusal.</summary>
    Refused,
    /// <summary>The extension reports a stance subject to declared boundaries.</summary>
    Bounded
}
