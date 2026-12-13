using RimWeave.Contributions;
using RimWeave.PresentationFallbacks;
using Xunit;

namespace RimWeave.Tests.PresentationFallbacks;

public sealed class PresentationFallbackEvaluatorTests
{
    [Fact]
    public void UsableExactMatchRanksAboveUsableDeclaredFallback()
    {
        var fallback = Candidate("a.pack", "plain", ["plain-texture"], ["winter"]);
        var exact = Candidate("z.pack", "winter", ["winter-texture"]);

        var result = PresentationFallbackEvaluator.Evaluate("winter", [fallback, exact],
            new PresentationAvailability(["plain-texture", "winter-texture"]));

        Assert.Equal(PresentationMatch.Exact, result.BestMatch);
        Assert.Equal(exact.Metadata.Identity, Assert.Single(result.BestMatches).Identity);
        Assert.False(result.IsAmbiguous);
        Assert.Collection(result.Candidates,
            candidate =>
            {
                Assert.Equal(PresentationMatch.DeclaredFallback, candidate.DeclaredMatch);
                Assert.True(candidate.IsUsable);
            },
            candidate => Assert.True(candidate.IsUsable));
    }

    [Fact]
    public void IncompletePackLeavesExactMatchUnusableAndReportsMissingKeys()
    {
        var exact = Candidate("winter.pack", "winter", ["texture", "shadows", "mask", "shadows"]);
        var fallback = Candidate("plain.pack", "plain", ["plain-texture"], ["winter"]);

        var result = PresentationFallbackEvaluator.Evaluate("winter", [exact, fallback],
            new PresentationAvailability(["texture", "Mask", "plain-texture"]));

        Assert.Equal(PresentationMatch.DeclaredFallback, result.BestMatch);
        Assert.Equal(fallback.Metadata.Identity, Assert.Single(result.BestMatches).Identity);
        var incomplete = Assert.Single(result.Candidates, candidate => candidate.Identity == exact.Metadata.Identity);
        Assert.Equal(PresentationMatch.Exact, incomplete.DeclaredMatch);
        Assert.Equal(["mask", "shadows"], incomplete.MissingResources);
        Assert.False(incomplete.IsUsable);
    }

    [Fact]
    public void AbsentContentDoesNotInferACaseInsensitiveOrTransitiveFallback()
    {
        var exact = Candidate("winter.pack", "winter", ["winter-texture"]);
        var fallback = Candidate("plain.pack", "plain", ["plain-texture"], ["winter"]);
        var unrelated = Candidate("other.pack", "default", [], ["plain", "Winter"]);

        var result = PresentationFallbackEvaluator.Evaluate("winter", [exact, fallback, unrelated],
            new PresentationAvailability([]));

        Assert.Equal(PresentationMatch.None, result.BestMatch);
        Assert.Empty(result.BestMatches);
        Assert.False(result.IsAmbiguous);
        Assert.All(result.Candidates, candidate => Assert.False(candidate.IsUsable));
        Assert.Equal(PresentationMatch.None,
            Assert.Single(result.Candidates, candidate => candidate.Identity == unrelated.Metadata.Identity).DeclaredMatch);

        var empty = PresentationFallbackEvaluator.Evaluate("winter", [], new PresentationAvailability(["winter-texture"]));
        Assert.Equal(PresentationMatch.None, empty.BestMatch);
        Assert.Empty(empty.Candidates);
    }

    [Fact]
    public void WithdrawalReevaluatesTheCurrentSourcesEvenWhenTheirResourcesAreStillListed()
    {
        var exact = Candidate("winter.pack", "winter", ["winter-texture"]);
        var fallback = Candidate("plain.pack", "plain", [], ["winter"]);
        var candidates = new List<PresentationCandidate> { exact, fallback };
        var availability = new PresentationAvailability(["winter-texture"]);
        var before = PresentationFallbackEvaluator.Evaluate("winter", candidates, availability);

        candidates.Remove(exact);
        var after = PresentationFallbackEvaluator.Evaluate("winter", candidates, availability);

        Assert.Equal(PresentationMatch.Exact, before.BestMatch);
        Assert.Equal(2, before.Candidates.Count);
        Assert.Equal(PresentationMatch.DeclaredFallback, after.BestMatch);
        Assert.Equal(fallback.Metadata.Identity, Assert.Single(after.Candidates).Identity);
    }

    [Theory]
    [InlineData("winter", PresentationMatch.Exact)]
    [InlineData("autumn", PresentationMatch.DeclaredFallback)]
    public void EqualBestMatchesRemainAmbiguousWithoutAnExclusiveClaim(string request, PresentationMatch expected)
    {
        var first = Candidate("first.pack", "winter", [], ["autumn"]);
        var second = Candidate("second.pack", "winter", [], ["autumn"]);

        var result = PresentationFallbackEvaluator.Evaluate(request, [second, first], new PresentationAvailability([]));

        Assert.Equal(expected, result.BestMatch);
        Assert.True(result.IsAmbiguous);
        Assert.Equal([first.Metadata.Identity, second.Metadata.Identity], result.BestMatches.Select(candidate => candidate.Identity));
        Assert.Empty(result.DuplicateIdentities);
        Assert.Empty(result.ConflictingExclusiveResponsibilities);
    }

    [Fact]
    public void ConflictsAndCandidateDiagnosticsAreStableAcrossPermutations()
    {
        var exact = Candidate("shared.pack", "winter", []);
        var firstIncomplete = Candidate("Shared.Pack", "winter", ["mask"]);
        var secondIncomplete = Candidate("SHARED.PACK", "winter", ["shadows"]);
        var fallback = Candidate("plain.pack", "plain", [], ["winter"]);
        var unrelated = Candidate("other.pack", "summer", []);
        foreach (var candidate in new[] { exact, fallback, firstIncomplete, secondIncomplete, unrelated })
            candidate.Metadata.ClaimExclusiveResponsibility("overlay");
        var availability = new PresentationAvailability([]);

        var expected = PresentationFallbackEvaluator.Evaluate("winter",
            [exact, firstIncomplete, secondIncomplete, fallback, unrelated], availability);

        Assert.Equal(PresentationMatch.Exact, expected.BestMatch);
        Assert.False(expected.IsAmbiguous);
        Assert.Equal(exact.Metadata.Identity, Assert.Single(expected.DuplicateIdentities));
        Assert.Equal("overlay", Assert.Single(expected.ConflictingExclusiveResponsibilities));
        Assert.Equal(exact.Metadata.Identity, Assert.Single(expected.BestMatches).Identity);
        Assert.Equal(5, expected.Candidates.Count);
        Assert.Empty(PresentationFallbackEvaluator.Evaluate("winter", [exact, firstIncomplete, unrelated], availability)
            .ConflictingExclusiveResponsibilities);

        foreach (var candidates in Permutations([exact, firstIncomplete, secondIncomplete, fallback, unrelated]))
        {
            var actual = PresentationFallbackEvaluator.Evaluate("winter", candidates, availability);
            Assert.Equal(expected.BestMatch, actual.BestMatch);
            Assert.Equal(expected.DuplicateIdentities, actual.DuplicateIdentities);
            Assert.Equal(expected.ConflictingExclusiveResponsibilities, actual.ConflictingExclusiveResponsibilities);
            Assert.Equal(expected.Candidates.Count, actual.Candidates.Count);
            foreach (var (left, right) in expected.Candidates.Zip(actual.Candidates))
            {
                Assert.Equal(left.Identity, right.Identity);
                Assert.Equal(left.Variant, right.Variant);
                Assert.Equal(left.DeclaredMatch, right.DeclaredMatch);
                Assert.Equal(left.ExclusiveResponsibility, right.ExclusiveResponsibility);
                Assert.Equal(left.MissingResources, right.MissingResources);
            }
        }
    }

    [Fact]
    public void RepeatedReferencesCountOnceAndDistinctEqualDeclarationsRemainVisible()
    {
        var first = Candidate("example.pack", "winter", []);
        var second = Candidate("example.pack", "winter", []);
        var availability = new PresentationAvailability([]);
        var repeated = PresentationFallbackEvaluator.Evaluate("winter", [first, first], availability);

        Assert.Single(repeated.BestMatches);
        Assert.Empty(repeated.DuplicateIdentities);

        var duplicates = PresentationFallbackEvaluator.Evaluate("winter", [first, second, first], availability);

        Assert.Equal(2, duplicates.BestMatches.Count);
        Assert.True(duplicates.IsAmbiguous);
        Assert.Equal(first.Metadata.Identity, Assert.Single(duplicates.DuplicateIdentities));
    }

    [Fact]
    public void DeclarationsAvailabilityAndResultsAreSnapshots()
    {
        var requirements = new List<string> { "texture" };
        var fallbackFor = new List<string> { "winter" };
        var resources = new List<string> { "texture", "texture" };
        var candidate = Candidate("example.pack", "plain", requirements, fallbackFor);
        var availability = new PresentationAvailability(resources);
        requirements.Add("other");
        fallbackFor.Clear();
        resources.Clear();

        var before = PresentationFallbackEvaluator.Evaluate("winter", [candidate], availability);
        candidate.Metadata.ClaimExclusiveResponsibility("overlay");
        var after = PresentationFallbackEvaluator.Evaluate("winter", [candidate], availability);

        Assert.Equal(PresentationMatch.DeclaredFallback, before.BestMatch);
        Assert.Null(Assert.Single(before.BestMatches).ExclusiveResponsibility);
        Assert.Equal("overlay", Assert.Single(after.BestMatches).ExclusiveResponsibility);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" key")]
    [InlineData("key ")]
    public void InvalidKeysAreRejected(string? key)
    {
        Assert.ThrowsAny<ArgumentException>(() => Candidate("example.pack", key!, []));
        Assert.ThrowsAny<ArgumentException>(() => Candidate("example.pack", "winter", [key!]));
        Assert.ThrowsAny<ArgumentException>(() => Candidate("example.pack", "winter", [], [key!]));
        Assert.ThrowsAny<ArgumentException>(() => new PresentationAvailability([key!]));
        Assert.ThrowsAny<ArgumentException>(() =>
            PresentationFallbackEvaluator.Evaluate(key!, [], new PresentationAvailability([])));
    }

    [Fact]
    public void InvalidDeclarationsAndInputsAreRejected()
    {
        var availability = new PresentationAvailability([]);

        Assert.Throws<ArgumentNullException>(() => new PresentationCandidate(null!, "winter", []));
        Assert.Throws<ArgumentNullException>(() => Candidate("example.pack", "winter", null!));
        Assert.Throws<ArgumentException>(() => Candidate("example.pack", "winter", [], ["winter"]));
        Assert.Throws<ArgumentNullException>(() => new PresentationAvailability(null!));
        Assert.Throws<ArgumentNullException>(() => PresentationFallbackEvaluator.Evaluate("winter", null!, availability));
        Assert.Throws<ArgumentNullException>(() => PresentationFallbackEvaluator.Evaluate("winter", [], null!));
        Assert.Throws<ArgumentException>(() => PresentationFallbackEvaluator.Evaluate("winter", [null!], availability));
    }

    private static PresentationCandidate Candidate(string owner, string variant, IEnumerable<string> requirements,
        IEnumerable<string>? fallbackFor = null) =>
        new(new ContributionId(owner, variant), variant, requirements, fallbackFor);

    private static IEnumerable<PresentationCandidate[]> Permutations(PresentationCandidate[] candidates)
    {
        if (candidates.Length == 0)
        {
            yield return [];
            yield break;
        }

        foreach (var first in candidates)
        foreach (var tail in Permutations(candidates.Where(candidate => candidate != first).ToArray()))
            yield return [first, .. tail];
    }
}
