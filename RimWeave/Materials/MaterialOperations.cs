using RimWeave.Contributions;

namespace RimWeave.Materials;

/// <summary>Passively reads attributed material descriptions and explicitly compares quantities.</summary>
/// <remarks>
/// Descriptions and their source storage remain provider-owned. Material keys and source objects carry
/// no implied nutrition, fertility, toxicity, contagion or price.
/// </remarks>
public static class MaterialOperations
{
    /// <summary>Passively reads one exact description after checking metadata, material, identity and source.</summary>
    /// <remarks>
    /// An expected source is checked by reference. Passing null imposes no source constraint and permits
    /// source-free descriptions. If an expected source is absent, an explicit provider-unavailable reading
    /// takes precedence over source unavailability. Provider exceptions propagate.
    /// </remarks>
    public static MaterialReadResult<TSource> Read<TSource>(
        IMaterialDescription<TSource> description, TSource? source, MaterialKey material)
        where TSource : class
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(material);

        ContributionMetadata metadata = description.Metadata
            ?? throw new InvalidOperationException("A material description must expose non-null metadata.");
        if (metadata.LoadError is not null)
            return Result(MaterialReadStatus.InvalidMetadata);
        if (ReadMaterialKey(description) != material)
            return Result(MaterialReadStatus.MaterialMismatch);
        if (metadata.Identity is not { } provider)
            return Result(MaterialReadStatus.MissingIdentity);

        TSource? observedSource = description.Source;
        if (source is not null && observedSource is not null && !ReferenceEquals(source, observedSource))
            return Result(MaterialReadStatus.SourceMismatch, observedSource);

        MaterialReading reading = description.Read()
            ?? throw new InvalidOperationException("A material description must return a non-null reading.");
        if (reading.Status == MaterialReadingStatus.ProviderUnavailable)
            return Result(MaterialReadStatus.ProviderUnavailable, observedSource);
        if (reading.Status == MaterialReadingStatus.SourceUnavailable || (source is not null && observedSource is null))
            return Result(MaterialReadStatus.SourceUnavailable, observedSource);
        if (reading.Quantity?.Material != material)
            return Result(MaterialReadStatus.MaterialMismatch, observedSource);

        return Result(MaterialReadStatus.Available, observedSource, provider, reading);

        MaterialReadResult<TSource> Result(
            MaterialReadStatus status, TSource? observed = null,
            ContributionId? identity = null, MaterialReading? observation = null) =>
            new(status, material, source, observed, description, identity, observation);
    }

    /// <summary>Resolves a unique description by material key in the caller's scope and reads it passively.</summary>
    /// <remarks>
    /// The caller selects the authoritative scope and any expected source is checked on the unique match.
    /// The resolver enumerates once, counts each reference once and reports invalid metadata anywhere in the
    /// scope before match count. Only a unique match can invoke the description's read method.
    /// </remarks>
    public static ScopedMaterialReadResult<TDescription, TSource> Read<TDescription, TSource>(
        IEnumerable<TDescription> candidates, TSource? source, MaterialKey material)
        where TDescription : class, IMaterialDescription<TSource>
        where TSource : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(material);

        ContributionLookupResult<TDescription> lookup = ContributionResolver.ResolveWhere(
            candidates,
            static candidate => candidate.Metadata,
            (candidate, _) => ReadMaterialKey(candidate) == material);

        return ReadMatch(lookup, source, material);
    }

    /// <summary>Resolves a unique description by contribution identity in the caller's scope and reads it passively.</summary>
    /// <remarks>Material and source checks apply to the selected contribution, without reading peer descriptions.</remarks>
    public static ScopedMaterialReadResult<TDescription, TSource> Read<TDescription, TSource>(
        IEnumerable<TDescription> candidates, TSource? source, MaterialKey material, ContributionId contributionId)
        where TDescription : class, IMaterialDescription<TSource>
        where TSource : class
    {
        ArgumentNullException.ThrowIfNull(material);
        ContributionLookupResult<TDescription> lookup = ContributionResolver.Resolve(candidates, contributionId);
        return ReadMatch(lookup, source, material);
    }

    /// <summary>Compares numeric values only when both material keys and both scales match.</summary>
    /// <remarks>Material incompatibility takes precedence over scale incompatibility. No conversion is performed.</remarks>
    public static MaterialComparisonStatus Compare(MaterialQuantity left, MaterialQuantity right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Material != right.Material)
            return MaterialComparisonStatus.IncompatibleMaterial;
        if (left.Scale != right.Scale)
            return MaterialComparisonStatus.IncompatibleScale;
        if (left.Value < right.Value)
            return MaterialComparisonStatus.LessThan;
        if (left.Value > right.Value)
            return MaterialComparisonStatus.GreaterThan;

        return MaterialComparisonStatus.Equal;
    }

    private static ScopedMaterialReadResult<TDescription, TSource> ReadMatch<TDescription, TSource>(
        ContributionLookupResult<TDescription> lookup, TSource? source, MaterialKey material)
        where TDescription : class, IMaterialDescription<TSource>
        where TSource : class =>
        new(lookup, lookup.Status == ContributionLookupStatus.Found
            ? Read(lookup.Matches[0], source, material)
            : null);

    private static MaterialKey ReadMaterialKey<TSource>(IMaterialDescription<TSource> description)
        where TSource : class =>
        description.Material ?? throw new InvalidOperationException("A material description must expose a non-null material key.");
}
