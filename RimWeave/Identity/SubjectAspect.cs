namespace RimWeave.Identity;

/// <summary>Identifies which independently supplied information a reference concerns.</summary>
public enum SubjectAspect
{
    /// <summary>Information about the subject's identity.</summary>
    Identity,
    /// <summary>Information about the subject's anatomy.</summary>
    Anatomy,
    /// <summary>Information about the subject's role in one explicit context.</summary>
    Role
}
