namespace RimWeave.Progress;

/// <summary>The number of distinct snapshots matching an activity and participant.</summary>
public enum ParticipantProgressLookupStatus
{
    /// <summary>The supplied collection contains no matching snapshot.</summary>
    NotPresent,
    /// <summary>The supplied collection contains exactly one distinct matching snapshot.</summary>
    Found,
    /// <summary>Several distinct snapshots match the same activity and participant.</summary>
    Ambiguous
}

/// <summary>The result of inspecting caller-supplied participant snapshots.</summary>
public sealed class ParticipantProgressLookupResult
{
    /// <summary>The observed lookup outcome.</summary>
    public ParticipantProgressLookupStatus Status { get; }
    /// <summary>The unique matching snapshot when found, or null otherwise.</summary>
    public ParticipantProgressSnapshot? Snapshot { get; }

    internal ParticipantProgressLookupResult(
        ParticipantProgressLookupStatus status, ParticipantProgressSnapshot? snapshot = null)
    {
        Status = status;
        Snapshot = snapshot;
    }
}
