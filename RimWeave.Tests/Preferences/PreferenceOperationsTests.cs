using RimWeave.Contributions;
using RimWeave.Preferences;
using Xunit;

namespace RimWeave.Tests.Preferences;

public sealed class PreferenceOperationsTests
{
    private static readonly PreferenceKey Activity = new("example.vocabulary", "Activity");
    private static readonly PreferenceContextKey Season = new("example.vocabulary", "Season");
    private static readonly ContributionId First = new("example.provider-a", "activity");
    private static readonly ContributionId Second = new("example.provider-b", "activity");
    private static readonly Context Summer = new("Summer");
    private static readonly Context Winter = new("Winter");

    [Fact]
    public void Read_PreservesAttributionContextAndProviderReadingAcrossConsumers()
    {
        var target = new Target("Subject");
        var summerReading = PreferenceReading<bool>.Available(true);
        var winterReading = PreferenceReading<bool>.Available(false);
        var provider = new Source(target, WithIdentity(First), context =>
            ReferenceEquals(context, Summer) ? summerReading : winterReading);

        var exact = PreferenceOperations.Read(provider, target, Activity, Season, Summer);
        var scoped = PreferenceOperations.Read(new[] { provider }, target,
            new PreferenceKey("EXAMPLE.VOCABULARY", "Activity"),
            new PreferenceContextKey("EXAMPLE.VOCABULARY", "Season"), Summer, First);
        var winter = PreferenceOperations.Read(provider, target, Activity, Season, Winter);

        Assert.Equal(PreferenceReadStatus.Available, exact.Status);
        Assert.Same(provider, exact.Source);
        Assert.Same(provider.Metadata, exact.Metadata);
        Assert.Equal(First, exact.Metadata.Identity);
        Assert.Same(target, exact.Target);
        Assert.Equal(Activity, exact.Preference);
        Assert.Equal(Season, exact.ContextKey);
        Assert.Same(Summer, exact.Context);
        Assert.Same(summerReading, exact.Reading);
        Assert.True(exact.Reading!.TryGetValue(out bool summerValue));
        Assert.True(summerValue);

        Assert.Equal(ContributionLookupStatus.Found, scoped.Lookup.Status);
        Assert.NotNull(scoped.Reading);
        Assert.Same(exact.Metadata, scoped.Reading.Metadata);
        Assert.Equal(exact.Preference, scoped.Reading.Preference);
        Assert.Equal(exact.ContextKey, scoped.Reading.ContextKey);
        Assert.Same(exact.Context, scoped.Reading.Context);
        Assert.Same(exact.Reading, scoped.Reading.Reading);

        Assert.Same(winterReading, winter.Reading);
        Assert.True(winter.Reading!.TryGetValue(out bool winterValue));
        Assert.False(winterValue);
        Assert.Collection(provider.ReadContexts,
            context => Assert.Same(Summer, context),
            context => Assert.Same(Summer, context),
            context => Assert.Same(Winter, context));
    }

    [Theory]
    [InlineData(PreferenceReadingStatus.Unknown, PreferenceReadStatus.Unknown)]
    [InlineData(PreferenceReadingStatus.ProviderUnavailable, PreferenceReadStatus.ProviderUnavailable)]
    [InlineData(PreferenceReadingStatus.Invalid, PreferenceReadStatus.Invalid)]
    public void Read_PropagatesNonAvailableProviderReadingWithoutExposingAValue(
        PreferenceReadingStatus status, PreferenceReadStatus expected)
    {
        var target = new Target("Subject");
        PreferenceReading<bool> reading = status switch
        {
            PreferenceReadingStatus.Unknown => PreferenceReading<bool>.Unknown,
            PreferenceReadingStatus.ProviderUnavailable => PreferenceReading<bool>.ProviderUnavailable,
            PreferenceReadingStatus.Invalid => PreferenceReading<bool>.Invalid,
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
        var provider = new Source(target, WithIdentity(First), _ => reading);

        var result = PreferenceOperations.Read(new[] { provider }, target, Activity, Season, Summer);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Reading);
        Assert.Equal(expected, result.Reading.Status);
        Assert.Same(reading, result.Reading.Reading);
        Assert.Equal(status, reading.Status);
        Assert.False(reading.TryGetValue(out _));
        Assert.Single(provider.ReadContexts);
    }

    [Fact]
    public void Read_RejectsAMismatchedTargetByReferenceAndChecksBothKeys()
    {
        var target = new Target("Subject");
        var other = new Target(target.Name);
        Assert.Equal(target, other);
        var provider = new Source(target, WithIdentity(First), UnexpectedRead);
        var detached = new Source(null, WithIdentity(First), UnexpectedRead);

        var targetMismatch = PreferenceOperations.Read(provider, other, Activity, Season, Summer);
        var preferenceMismatch = PreferenceOperations.Read(
            provider, target, new PreferenceKey(Activity.NamespaceId, "activity"), Season, Summer);
        var contextMismatch = PreferenceOperations.Read(
            provider, target, Activity, new PreferenceContextKey(Season.NamespaceId, "season"), Summer);
        var targetUnavailable = PreferenceOperations.Read(detached, target, Activity, Season, Summer);

        Assert.Equal(PreferenceReadStatus.TargetMismatch, targetMismatch.Status);
        Assert.Null(targetMismatch.Reading);
        Assert.Equal(PreferenceReadStatus.PreferenceMismatch, preferenceMismatch.Status);
        Assert.Null(preferenceMismatch.Reading);
        Assert.Equal(PreferenceReadStatus.ContextMismatch, contextMismatch.Status);
        Assert.Null(contextMismatch.Reading);
        Assert.Equal(PreferenceReadStatus.TargetUnavailable, targetUnavailable.Status);
        Assert.Null(targetUnavailable.Reading);
    }

    [Fact]
    public void Read_ReportsMissingIdentityForAnUnattributedMatch()
    {
        var target = new Target("Subject");
        var provider = new Source(target, new ContributionMetadata(), UnexpectedRead);

        var exact = PreferenceOperations.Read(provider, target, Activity, Season, Summer);
        var scoped = PreferenceOperations.Read(new[] { provider }, target, Activity, Season, Summer);

        Assert.Equal(PreferenceReadStatus.MissingIdentity, exact.Status);
        Assert.Same(provider.Metadata, exact.Metadata);
        Assert.Null(exact.Reading);
        Assert.Equal(ContributionLookupStatus.Found, scoped.Lookup.Status);
        Assert.NotNull(scoped.Reading);
        Assert.Equal(PreferenceReadStatus.MissingIdentity, scoped.Reading.Status);
        Assert.Null(scoped.Reading.Reading);
    }

    [Fact]
    public void ScopedRead_MatchesReferenceAndBothKeysAndEnumeratesOnlyOnce()
    {
        var target = new Target("Subject");
        var chosen = new Source(target, WithIdentity(First), _ => PreferenceReading<bool>.Available(true));
        var wrongTarget = new Source(new Target(target.Name), WithIdentity(First), UnexpectedRead);
        var wrongPreference = new Source(target, WithIdentity(First), UnexpectedRead)
        {
            Preference = new PreferenceKey(Activity.NamespaceId, "activity")
        };
        var wrongContext = new Source(target, WithIdentity(First), UnexpectedRead)
        {
            ContextKey = new PreferenceContextKey(Season.NamespaceId, "season")
        };
        int enumerations = 0;

        var result = PreferenceOperations.Read(Candidates(), target, Activity, Season, Summer, First);

        Assert.Equal(1, enumerations);
        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.Same(chosen, Assert.Single(result.Lookup.Matches));
        Assert.Equal(PreferenceReadStatus.Available, result.Reading?.Status);
        Assert.Single(chosen.ReadContexts);

        IEnumerable<Source> Candidates()
        {
            enumerations++;
            yield return wrongTarget;
            yield return wrongPreference;
            yield return wrongContext;
            yield return chosen;
            yield return chosen;
        }
    }

    [Fact]
    public void ScopedRead_DistinctProvidersStayAmbiguousUntilSelectedByIdentity()
    {
        var target = new Target("Subject");
        var first = new Source(target, WithIdentity(First), UnexpectedRead);
        var second = new Source(target, WithIdentity(Second), _ => PreferenceReading<bool>.Available(false));
        var duplicateIdentity = new Source(target, WithIdentity(Second), UnexpectedRead);

        var ambiguous = PreferenceOperations.Read(new[] { first, second }, target, Activity, Season, Summer);
        var reversed = PreferenceOperations.Read(new[] { second, first }, target, Activity, Season, Summer);
        var ambiguousIdentity = PreferenceOperations.Read(
            new[] { second, duplicateIdentity }, target, Activity, Season, Summer, Second);
        var selected = PreferenceOperations.Read(
            new[] { first, second }, target, Activity, Season, Summer, Second);

        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguous.Lookup.Status);
        Assert.Same(first, ambiguous.Lookup.Matches[0]);
        Assert.Same(second, ambiguous.Lookup.Matches[1]);
        Assert.Null(ambiguous.Reading);
        Assert.Equal(ContributionLookupStatus.Ambiguous, reversed.Lookup.Status);
        Assert.Null(reversed.Reading);
        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguousIdentity.Lookup.Status);
        Assert.Null(ambiguousIdentity.Reading);

        Assert.Equal(ContributionLookupStatus.Found, selected.Lookup.Status);
        Assert.NotNull(selected.Reading);
        Assert.Same(second, selected.Reading.Source);
        Assert.Equal(Second, selected.Reading.Metadata.Identity);
        Assert.Single(second.ReadContexts);
    }

    [Fact]
    public void ScopedRead_ReportsAbsenceWithNoProvidersOrNoMatchingProvider()
    {
        var target = new Target("Subject");
        var unrelated = new Source(new Target(target.Name), WithIdentity(First), UnexpectedRead);
        var detached = new Source(null, WithIdentity(First), UnexpectedRead);
        var otherProvider = new Source(target, WithIdentity(First), UnexpectedRead);

        var empty = PreferenceOperations.Read(Array.Empty<Source>(), target, Activity, Season, Summer);
        var unmatched = PreferenceOperations.Read(new[] { unrelated, detached }, target, Activity, Season, Summer);
        var missingProvider = PreferenceOperations.Read(new[] { otherProvider }, target, Activity, Season, Summer, Second);

        Assert.Equal(ContributionLookupStatus.NotPresent, empty.Lookup.Status);
        Assert.Null(empty.Reading);
        Assert.Equal(ContributionLookupStatus.NotPresent, unmatched.Lookup.Status);
        Assert.Null(unmatched.Reading);
        Assert.Equal(ContributionLookupStatus.NotPresent, missingProvider.Lookup.Status);
        Assert.Null(missingProvider.Reading);
    }

    [Fact]
    public void Read_PropagatesInvalidMetadataBeforeReadingProviders()
    {
        var target = new Target("Subject");
        var valid = new Source(target, WithIdentity(First), UnexpectedRead);
        var invalid = new Source(new Target("Other"), ContributionMetadata.Unavailable("Unreadable"), UnexpectedRead)
        {
            Preference = null!,
            ContextKey = null!
        };

        var exact = PreferenceOperations.Read(invalid, target, Activity, Season, Summer);
        var scoped = PreferenceOperations.Read(
            new[] { valid, invalid, invalid }, target, Activity, Season, Summer, First);

        Assert.Equal(PreferenceReadStatus.InvalidMetadata, exact.Status);
        Assert.Same(invalid.Metadata, exact.Metadata);
        Assert.Null(exact.Reading);
        Assert.Equal(ContributionLookupStatus.InvalidMetadata, scoped.Lookup.Status);
        Assert.Same(invalid, Assert.Single(scoped.Lookup.InvalidCandidates));
        Assert.Same(valid, Assert.Single(scoped.Lookup.Matches));
        Assert.Null(scoped.Reading);
    }

    [Fact]
    public void Read_RejectsNullReadingsAndPropagatesProviderExceptions()
    {
        var target = new Target("Subject");
        var error = new InvalidDataException("Provider failure");
        var nullReading = new Source(target, WithIdentity(First), _ => null!);
        var throwing = new Source(target, WithIdentity(First), _ => throw error);

        Assert.Throws<InvalidOperationException>(() =>
            PreferenceOperations.Read(nullReading, target, Activity, Season, Summer));
        Assert.Same(error, Assert.Throws<InvalidDataException>(() =>
            PreferenceOperations.Read(throwing, target, Activity, Season, Summer)));
    }

    private static ContributionMetadata WithIdentity(ContributionId identity)
    {
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(identity);
        return metadata;
    }

    private static PreferenceReading<bool> UnexpectedRead(Context _) =>
        throw new InvalidOperationException("This provider should not be read.");

    private sealed record Target(string Name);
    private sealed record Context(string Name);

    private sealed class Source(
        Target? target, ContributionMetadata metadata, Func<Context, PreferenceReading<bool>> read)
        : IPreference<Target, Context, bool>
    {
        public Target? Target { get; } = target;
        public ContributionMetadata Metadata { get; } = metadata;
        public PreferenceKey Preference { get; init; } = Activity;
        public PreferenceContextKey ContextKey { get; init; } = Season;
        public List<Context> ReadContexts { get; } = [];

        public PreferenceReading<bool> Read(Context context)
        {
            ReadContexts.Add(context);
            return read(context);
        }

        public override bool Equals(object? obj) =>
            throw new InvalidOperationException("Providers must be compared by reference.");

        public override int GetHashCode() =>
            throw new InvalidOperationException("Providers must be hashed by reference.");
    }
}
