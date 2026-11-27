using RimWeave.Contributions;

namespace RimWeave.Properties;

/// <summary>Passively reads and explicitly compares attributed measured properties without central state or unit conversion.</summary>
/// <remarks>
/// Properties remain owned by their providers or documented through read-only adapters. Callers supply
/// the authoritative candidate collection for a scope. RimWeave keeps no central property registry,
/// installs no default values, infers no property from names or graphics, and never compares values
/// whose property keys or measurement scales differ.
/// </remarks>
public static class PropertyOperations
{
    /// <summary>Passively reads one exact measured property source after validating metadata, property key, attribution and target.</summary>
    /// <remarks>
    /// Pre-checks run in strict order: unreadable metadata, property mismatch, missing provider identity,
    /// then target reference mismatch (never provider value equality). When the source's target is null,
    /// <see cref="IMeasuredProperty{TTarget}.Read"/> is still consulted so an unavailable provider can report
    /// <see cref="PropertyReadStatus.ProviderUnavailable"/>, while any other reading collapses to
    /// <see cref="PropertyReadStatus.TargetUnavailable"/> with a null value. Provider exceptions propagate unchanged.
    /// </remarks>
    /// <typeparam name="TTarget">The domain type representing the inspected target.</typeparam>
    /// <param name="source">The exact measured property source or read-only adapter to inspect.</param>
    /// <param name="target">The exact target instance expected to match <see cref="IMeasuredProperty{TTarget}.Target"/> by reference.</param>
    /// <param name="property">The declared property key expected to match <see cref="IMeasuredProperty{TTarget}.Property"/>.</param>
    /// <returns>A snapshot describing the observed status and, only when <see cref="PropertyReadStatus.Available"/>, the attributed value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/>, <paramref name="target"/> or <paramref name="property"/> is null.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="source"/> exposes null metadata, a null property key or returns a null reading.</exception>
    public static PropertyReadResult<TTarget> Read<TTarget>(
        IMeasuredProperty<TTarget> source,
        TTarget target,
        PropertyKey property)
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(property);

        ContributionMetadata metadata = source.Metadata
            ?? throw new InvalidOperationException("A measured property must expose non-null metadata.");
        if (metadata.LoadError is not null)
        {
            return new PropertyReadResult<TTarget>(
                PropertyReadStatus.InvalidMetadata, target, property, source, null, null);
        }

        PropertyKey sourceProperty = ReadPropertyKey(source);
        if (sourceProperty != property)
        {
            return new PropertyReadResult<TTarget>(
                PropertyReadStatus.PropertyMismatch, target, property, source, null, null);
        }

        if (metadata.Identity is null)
        {
            return new PropertyReadResult<TTarget>(
                PropertyReadStatus.MissingIdentity, target, property, source, null, null);
        }

        TTarget? observedTarget = source.Target;
        if (observedTarget is not null && !ReferenceEquals(observedTarget, target))
        {
            return new PropertyReadResult<TTarget>(
                PropertyReadStatus.TargetMismatch, target, property, source, null, observedTarget);
        }

        MeasuredPropertyReading reading = source.Read()
            ?? throw new InvalidOperationException("A measured property must return a non-null reading.");

        if (reading.Status == PropertyReadingStatus.ProviderUnavailable)
        {
            return new PropertyReadResult<TTarget>(
                PropertyReadStatus.ProviderUnavailable, target, property, source, null, observedTarget);
        }

        if (reading.Status == PropertyReadingStatus.TargetUnavailable || observedTarget is null)
        {
            return new PropertyReadResult<TTarget>(
                PropertyReadStatus.TargetUnavailable, target, property, source, null, observedTarget);
        }

        if (reading.Status == PropertyReadingStatus.Unknown)
        {
            return new PropertyReadResult<TTarget>(
                PropertyReadStatus.Unknown, target, property, source, null, observedTarget);
        }

        if (reading.Status == PropertyReadingStatus.Available
            && reading.Value.HasValue
            && reading.Scale is not null)
        {
            var value = new MeasuredPropertyValue(
                sourceProperty, reading.Scale, reading.Value.Value, metadata.Identity);
            return new PropertyReadResult<TTarget>(
                PropertyReadStatus.Available, target, property, source, value, observedTarget);
        }

        throw new InvalidOperationException("A measured property returned an invalid reading state.");
    }

    /// <summary>Resolves the unique source declaring the requested property in a caller-supplied scope and reads it passively.</summary>
    /// <remarks>
    /// Reuses <see cref="ContributionResolver"/> rules: the sequence is enumerated once, repeated references
    /// are counted once, distinct sources for the same property remain ambiguous without picking by order,
    /// and any unreadable metadata in the scope stops the lookup with <see cref="ContributionLookupStatus.InvalidMetadata"/>.
    /// When lookup status is not <see cref="ContributionLookupStatus.Found"/>, no provider's
    /// <see cref="IMeasuredProperty{TTarget}.Read"/> method is invoked.
    /// </remarks>
    /// <typeparam name="TSource">The provider's measured property type in the supplied scope.</typeparam>
    /// <typeparam name="TTarget">The domain type representing the inspected target.</typeparam>
    /// <param name="candidates">The authoritative property sources in a scope selected by the caller.</param>
    /// <param name="target">The exact target instance expected to match by reference.</param>
    /// <param name="property">The declared property key to resolve and read.</param>
    /// <returns>The lookup snapshot and, when unique and readable, the passive read outcome.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="candidates"/>, <paramref name="target"/> or <paramref name="property"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="candidates"/> contains a null source.</exception>
    /// <exception cref="InvalidOperationException">A candidate exposes null metadata, a null property key or returns a null reading.</exception>
    public static ScopedPropertyReadResult<TSource, TTarget> Read<TSource, TTarget>(
        IEnumerable<TSource> candidates,
        TTarget target,
        PropertyKey property)
        where TSource : class, IMeasuredProperty<TTarget>
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(property);

        ContributionLookupResult<TSource> lookup = ContributionResolver.ResolveWhere(
            candidates,
            static candidate => candidate.Metadata,
            (candidate, _) => ReadPropertyKey(candidate) == property);

        if (lookup.Status != ContributionLookupStatus.Found)
            return new ScopedPropertyReadResult<TSource, TTarget>(lookup, null);

        return new ScopedPropertyReadResult<TSource, TTarget>(
            lookup,
            Read(lookup.Matches[0], target, property));
    }

    /// <summary>Resolves one provider's attributed source in a caller-supplied scope and reads the requested property passively.</summary>
    /// <remarks>
    /// Uses <see cref="ContributionResolver.Resolve{T}(IEnumerable{T}, ContributionId)"/> to select one
    /// attributed contribution when multiple providers publish the same property key in the same scope.
    /// Other providers in the scope are never read.
    /// </remarks>
    /// <typeparam name="TSource">The provider's measured property type in the supplied scope.</typeparam>
    /// <typeparam name="TTarget">The domain type representing the inspected target.</typeparam>
    /// <param name="candidates">The authoritative property sources in a scope selected by the caller.</param>
    /// <param name="target">The exact target instance expected to match by reference.</param>
    /// <param name="property">The declared property key expected on the resolved source.</param>
    /// <param name="contributionId">The attributed provider identity to resolve within <paramref name="candidates"/>.</param>
    /// <returns>The lookup snapshot and, when unique and readable, the passive read outcome.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="candidates"/>, <paramref name="target"/>, <paramref name="property"/> or <paramref name="contributionId"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="candidates"/> contains a null source.</exception>
    /// <exception cref="InvalidOperationException">A candidate exposes null metadata, the matched source exposes a null property key or returns a null reading.</exception>
    public static ScopedPropertyReadResult<TSource, TTarget> Read<TSource, TTarget>(
        IEnumerable<TSource> candidates,
        TTarget target,
        PropertyKey property,
        ContributionId contributionId)
        where TSource : class, IMeasuredProperty<TTarget>
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(contributionId);

        ContributionLookupResult<TSource> lookup = ContributionResolver.Resolve(candidates, contributionId);
        if (lookup.Status != ContributionLookupStatus.Found)
            return new ScopedPropertyReadResult<TSource, TTarget>(lookup, null);

        return new ScopedPropertyReadResult<TSource, TTarget>(
            lookup,
            Read(lookup.Matches[0], target, property));
    }

    /// <summary>Compares two measured property observations only when they share both property key and measurement scale.</summary>
    /// <remarks>
    /// Observations from different providers remain comparable when both their <see cref="MeasuredPropertyValue.Property"/>
    /// and <see cref="MeasuredPropertyValue.Scale"/> match. When both differ,
    /// <see cref="PropertyComparisonStatus.IncompatibleProperty"/> is reported. No unit conversion is performed.
    /// </remarks>
    /// <param name="left">The left-hand measured observation.</param>
    /// <param name="right">The right-hand measured observation.</param>
    /// <returns>An explicit comparison outcome reporting either ordering or incompatibility.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="left"/> or <paramref name="right"/> is null.</exception>
    public static PropertyComparisonResult Compare(MeasuredPropertyValue left, MeasuredPropertyValue right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Property != right.Property)
        {
            return new PropertyComparisonResult(
                PropertyComparisonStatus.IncompatibleProperty, left, right, null);
        }

        if (left.Scale != right.Scale)
        {
            return new PropertyComparisonResult(
                PropertyComparisonStatus.IncompatibleScale, left, right, null);
        }

        if (left.Value < right.Value)
            return new PropertyComparisonResult(PropertyComparisonStatus.LessThan, left, right, -1);

        if (left.Value > right.Value)
            return new PropertyComparisonResult(PropertyComparisonStatus.GreaterThan, left, right, 1);

        return new PropertyComparisonResult(PropertyComparisonStatus.Equal, left, right, 0);
    }

    private static PropertyKey ReadPropertyKey<TTarget>(IMeasuredProperty<TTarget> source)
        where TTarget : class =>
        source.Property ?? throw new InvalidOperationException("A measured property must expose a non-null property key.");
}
