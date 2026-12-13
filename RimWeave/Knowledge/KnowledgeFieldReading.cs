namespace RimWeave.Knowledge;

/// <summary>The quality and agreement of the evidence for a field in one observer's view.</summary>
public enum KnowledgeFieldStatus
{
    /// <summary>Metadata is readable throughout the supplied scope and no observation reports the field.</summary>
    Unknown,

    /// <summary>Metadata is readable throughout the supplied scope and the observations that report the field agree on one value.</summary>
    Known,

    /// <summary>Metadata is readable throughout the supplied scope and observations report different values for the field.</summary>
    Conflicting,

    /// <summary>Some scoped observations have unreadable metadata, so the evidence is incomplete.</summary>
    InvalidMetadata
}

/// <summary>A passive reading of one field in an observer's view.</summary>
public sealed class KnowledgeFieldReading
{
    /// <summary>Distinct, ordinally sorted values from the usable reports, even when evidence is incomplete.</summary>
    public IReadOnlyList<string> ReportedValues { get; }

    /// <summary>Unreadable metadata takes precedence over agreement, conflict or absence.</summary>
    public KnowledgeFieldStatus Status { get; }

    /// <summary>The reported value when <see cref="Status"/> is <see cref="KnowledgeFieldStatus.Known"/>.</summary>
    public string? Value => Status == KnowledgeFieldStatus.Known ? ReportedValues[0] : null;

    internal KnowledgeFieldReading(string[] reportedValues, bool hasInvalidMetadata)
    {
        ReportedValues = Array.AsReadOnly(reportedValues);
        Status = hasInvalidMetadata
            ? KnowledgeFieldStatus.InvalidMetadata
            : reportedValues.Length switch
            {
                0 => KnowledgeFieldStatus.Unknown,
                1 => KnowledgeFieldStatus.Known,
                _ => KnowledgeFieldStatus.Conflicting
            };
    }
}
