namespace RimWeave.Identity;

/// <summary>Identifies one aspect of an exact subject instance and, for roles, one context instance.</summary>
/// <typeparam name="TSubject">The caller's subject type.</typeparam>
public sealed class SubjectAspectScope<TSubject> where TSubject : class
{
    /// <summary>The subject selected by the caller.</summary>
    public TSubject Subject { get; }
    /// <summary>The independently supplied aspect being inspected.</summary>
    public SubjectAspect Aspect { get; }
    /// <summary>The activity or other caller-owned context token, present only for roles.</summary>
    public object? RoleContext { get; }

    /// <summary>Creates a scope. Subject and role context are matched by reference.</summary>
    /// <param name="subject">The exact subject instance.</param>
    /// <param name="aspect">The requested kind of information.</param>
    /// <param name="roleContext">The exact context instance. Required for roles and forbidden for other aspects.</param>
    /// <exception cref="ArgumentNullException">The subject or required role context is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The aspect is undefined.</exception>
    /// <exception cref="ArgumentException">A context is supplied for an aspect other than a role.</exception>
    public SubjectAspectScope(TSubject subject, SubjectAspect aspect, object? roleContext = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        if (!Enum.IsDefined(aspect))
            throw new ArgumentOutOfRangeException(nameof(aspect), aspect, "Unknown subject aspect.");
        if (aspect == SubjectAspect.Role)
            ArgumentNullException.ThrowIfNull(roleContext);
        else if (roleContext is not null)
            throw new ArgumentException("Only a role can have a role context.", nameof(roleContext));

        Subject = subject;
        Aspect = aspect;
        RoleContext = roleContext;
    }

    internal bool Matches(SubjectAspectScope<TSubject> other) =>
        Aspect == other.Aspect
        && ReferenceEquals(Subject, other.Subject)
        && ReferenceEquals(RoleContext, other.RoleContext);
}
