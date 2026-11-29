using RimWeave.Contributions;

namespace RimWeave.Materials;

/// <summary>How much the provider can declare about the origins of a material.</summary>
public enum MaterialProvenanceKind
{
    /// <summary>Origin is unknown or was not supplied.</summary>
    Unknown,

    /// <summary>One origin is explicitly identified.</summary>
    Known,

    /// <summary>Multiple origins or a mixture are explicitly declared, even if some references are unavailable.</summary>
    Multiple
}

/// <summary>A passive declaration about material origins, independent of the current holder and provider identity.</summary>
public sealed class MaterialProvenance
{
    /// <summary>Origin was unknown or not supplied.</summary>
    public static MaterialProvenance Unknown { get; } = new(MaterialProvenanceKind.Unknown, []);

    /// <summary>The provider's declared provenance kind.</summary>
    public MaterialProvenanceKind Kind { get; }

    /// <summary>A read-only snapshot of opaque, provider-defined origin references, preserved in supplied order.</summary>
    public IReadOnlyList<string> SourceReferences { get; }

    private MaterialProvenance(MaterialProvenanceKind kind, string[] sourceReferences)
    {
        Kind = kind;
        SourceReferences = Array.AsReadOnly(sourceReferences);
    }

    /// <summary>Declares one known origin using a nonblank reference without surrounding whitespace.</summary>
    public static MaterialProvenance Known(string sourceReference) =>
        new(MaterialProvenanceKind.Known, [IdentifierRules.ValidatePart(sourceReference, nameof(sourceReference))]);

    /// <summary>Declares a mixture or multiple origins and retains any references the provider can supply.</summary>
    /// <remarks>An empty or partial list expresses limited knowledge of the explicitly declared mixture.</remarks>
    public static MaterialProvenance Multiple(params string[] sourceReferences)
    {
        ArgumentNullException.ThrowIfNull(sourceReferences);
        string[] references = (string[])sourceReferences.Clone();
        foreach (string reference in references)
            IdentifierRules.ValidatePart(reference, nameof(sourceReferences));

        return new MaterialProvenance(MaterialProvenanceKind.Multiple, references);
    }
}
