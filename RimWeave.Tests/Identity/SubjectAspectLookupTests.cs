using RimWeave.Contributions;
using RimWeave.Identity;
using Xunit;

namespace RimWeave.Tests.Identity;

public sealed class SubjectAspectLookupTests
{
    [Fact]
    public void Resolve_KeepsKnownIdentityWhenAnatomyIsAbsent()
    {
        var subject = new object();
        var identityScope = new SubjectAspectScope<object>(subject, SubjectAspect.Identity);
        var anatomyScope = new SubjectAspectScope<object>(subject, SubjectAspect.Anatomy);
        var origin = new ContributionOrigin(new ContributionOriginType("example.profiles", "native"), "Profile/42");
        ContributionMetadata metadata = AttributedTo("EXAMPLE.PROFILES");
        metadata.DescribeOrigin(origin);
        var identity = new SubjectAspectReference<object>(
            identityScope, metadata, SubjectAspectAvailability.Available, "Profile/42");
        var anatomy = new SubjectAspectReference<object>(
            anatomyScope, AttributedTo("example.anatomy"), SubjectAspectAvailability.Absent);

        var identityResult = SubjectAspectLookup.Resolve([anatomy, identity], identityScope);
        var absentResult = SubjectAspectLookup.Resolve([anatomy, identity], anatomyScope);
        var missingResult = SubjectAspectLookup.Resolve([identity], anatomyScope);

        Assert.Equal(ContributionLookupStatus.Found, identityResult.Status);
        var match = Assert.Single(identityResult.Matches);
        Assert.Same(identity, match);
        Assert.Same(subject, match.Scope.Subject);
        Assert.Same(metadata, match.Metadata);
        Assert.Equal(new ContributionId("example.profiles", "reference"), match.Metadata.Identity);
        Assert.Same(origin, match.Metadata.Origin);
        Assert.Equal(SubjectAspectAvailability.Available, match.Availability);
        Assert.Equal("Profile/42", match.ReferenceKey);
        Assert.Equal(ContributionLookupStatus.Found, absentResult.Status);
        Assert.Equal(SubjectAspectAvailability.Absent, Assert.Single(absentResult.Matches).Availability);
        Assert.Null(anatomy.ReferenceKey);
        Assert.Equal(ContributionLookupStatus.NotPresent, missingResult.Status);
        Assert.Empty(missingResult.Matches);
    }

    [Fact]
    public void Resolve_RoleCanVaryByExactContextWithoutChangingSubjectIdentity()
    {
        var subject = new object();
        var firstActivity = new ScopeToken("fieldwork");
        var secondActivity = new ScopeToken("fieldwork");
        var identityScope = new SubjectAspectScope<object>(subject, SubjectAspect.Identity);
        var firstRole = new SubjectAspectScope<object>(subject, SubjectAspect.Role, firstActivity);
        var secondRole = new SubjectAspectScope<object>(subject, SubjectAspect.Role, secondActivity);
        var identity = Available(identityScope, "example.profiles", "Profile/42");
        var guide = Available(firstRole, "example.activities", "Slot/Guide");
        var observer = Available(secondRole, "example.activities", "Slot/Observer");
        SubjectAspectReference<object>[] candidates = [observer, identity, guide];

        Assert.Equal(firstActivity, secondActivity);
        Assert.NotSame(firstActivity, secondActivity);
        var firstQuery = new SubjectAspectScope<object>(subject, SubjectAspect.Role, firstActivity);
        Assert.Same(guide, Assert.Single(SubjectAspectLookup.Resolve(candidates, firstQuery).Matches));
        Assert.Same(observer, Assert.Single(SubjectAspectLookup.Resolve(candidates, secondRole).Matches));
        Assert.Same(identity, Assert.Single(SubjectAspectLookup.Resolve(candidates, identityScope).Matches));
        Assert.Same(firstActivity, guide.Scope.RoleContext);
        Assert.Null(identity.Scope.RoleContext);
    }

    [Fact]
    public void Resolve_DoesNotUseAnatomyAsEvidenceOfARole()
    {
        var subject = new object();
        var anatomyScope = new SubjectAspectScope<object>(subject, SubjectAspect.Anatomy);
        var roleScope = new SubjectAspectScope<object>(subject, SubjectAspect.Role, new object());
        var anatomy = Available(anatomyScope, "example.anatomy", "Body/42");
        anatomy.Metadata.ClaimExclusiveResponsibility("activity-role");

        var result = SubjectAspectLookup.Resolve([anatomy], roleScope);

        Assert.Equal(ContributionLookupStatus.NotPresent, result.Status);
        Assert.Empty(result.Matches);
    }

    [Theory]
    [InlineData(false, SubjectAspectAvailability.Available)]
    [InlineData(true, SubjectAspectAvailability.Available)]
    [InlineData(false, SubjectAspectAvailability.Unsupported)]
    [InlineData(true, SubjectAspectAvailability.Unsupported)]
    public void Resolve_PreservesCompetingProvidersInEitherOrder(
        bool reverse, SubjectAspectAvailability secondAvailability)
    {
        var scope = new SubjectAspectScope<object>(new object(), SubjectAspect.Anatomy);
        var first = Available(scope, "example.anatomy", "Body/42");
        var second = new SubjectAspectReference<object>(scope, AttributedTo("example.species"), secondAvailability,
            secondAvailability == SubjectAspectAvailability.Available ? "Body/99" : null);
        SubjectAspectReference<object>[] candidates = reverse ? [second, first, second] : [first, second, first];

        var result = SubjectAspectLookup.Resolve(candidates, scope);

        Assert.Equal(ContributionLookupStatus.Ambiguous, result.Status);
        Assert.Equal(candidates.Take(2), result.Matches);
        Assert.Equal(secondAvailability, second.Availability);
        Assert.Equal("example.species", second.Metadata.Identity?.OwnerId);
        Assert.Empty(result.InvalidCandidates);
    }

    [Fact]
    public void Resolve_CountsDistinctReferencesEvenWhenTheirProviderAndKeyMatch()
    {
        var scope = new SubjectAspectScope<object>(new object(), SubjectAspect.Identity);
        var first = Available(scope, "example.profiles", "Profile/42");
        var second = new SubjectAspectReference<object>(scope, first.Metadata, first.Availability, first.ReferenceKey);

        var result = SubjectAspectLookup.Resolve([first, second, first], scope);

        Assert.Equal(ContributionLookupStatus.Ambiguous, result.Status);
        Assert.Collection(result.Matches, match => Assert.Same(first, match), match => Assert.Same(second, match));
    }

    [Fact]
    public void Resolve_KeepsInvalidMetadataWithinItsExactScope()
    {
        var subject = new ScopeToken("same-name");
        var otherSubject = new ScopeToken("same-name");
        var scope = new SubjectAspectScope<object>(subject, SubjectAspect.Identity);
        var otherScope = new SubjectAspectScope<object>(otherSubject, SubjectAspect.Identity);
        var roleScope = new SubjectAspectScope<object>(subject, SubjectAspect.Role, new object());
        var identity = Available(scope, "example.profiles", "Profile/42");
        var unreadable = new SubjectAspectReference<object>(
            otherScope, ContributionMetadata.Unavailable("Unreadable attribution"), SubjectAspectAvailability.Unavailable);
        var otherIdentity = Available(otherScope, "example.profiles", "Profile/99");
        var unreadableRole = new SubjectAspectReference<object>(
            roleScope, unreadable.Metadata, SubjectAspectAvailability.Unavailable);
        SubjectAspectReference<object>[] candidates = [otherIdentity, unreadable, identity, unreadableRole, unreadable];

        Assert.Equal(subject, otherSubject);
        var identityResult = SubjectAspectLookup.Resolve(candidates, scope);
        Assert.Equal(ContributionLookupStatus.Found, identityResult.Status);
        Assert.Same(identity, Assert.Single(identityResult.Matches));
        Assert.Empty(identityResult.InvalidCandidates);

        var otherResult = SubjectAspectLookup.Resolve(candidates, otherScope);
        Assert.Equal(ContributionLookupStatus.InvalidMetadata, otherResult.Status);
        Assert.Same(otherIdentity, Assert.Single(otherResult.Matches));
        Assert.Same(unreadable, Assert.Single(otherResult.InvalidCandidates));
    }

    [Fact]
    public void ScopeAndLookup_RejectInvalidArguments()
    {
        var subject = new object();
        var scope = new SubjectAspectScope<object>(subject, SubjectAspect.Anatomy);

        Assert.Throws<ArgumentNullException>("subject", () =>
            new SubjectAspectScope<object>(null!, SubjectAspect.Identity));
        Assert.Throws<ArgumentOutOfRangeException>("aspect", () =>
            new SubjectAspectScope<object>(subject, (SubjectAspect)42));
        Assert.Throws<ArgumentNullException>("roleContext", () =>
            new SubjectAspectScope<object>(subject, SubjectAspect.Role));
        Assert.Throws<ArgumentException>("roleContext", () =>
            new SubjectAspectScope<object>(subject, SubjectAspect.Anatomy, new object()));
        Assert.Throws<ArgumentNullException>("scope", () => SubjectAspectLookup.Resolve<object>([], null!));
        Assert.Throws<ArgumentNullException>("candidates", () => SubjectAspectLookup.Resolve(null!, scope));
        Assert.Throws<ArgumentException>("candidates", () => SubjectAspectLookup.Resolve([null!], scope));
    }

    [Theory]
    [InlineData(SubjectAspectAvailability.Unknown)]
    [InlineData(SubjectAspectAvailability.Absent)]
    [InlineData(SubjectAspectAvailability.Unsupported)]
    [InlineData(SubjectAspectAvailability.Unavailable)]
    public void Resolve_PreservesReportedAvailabilityWithoutInventingAKey(SubjectAspectAvailability availability)
    {
        var scope = new SubjectAspectScope<object>(new object(), SubjectAspect.Anatomy);
        var reference = new SubjectAspectReference<object>(scope, AttributedTo("example.anatomy"), availability);

        var result = SubjectAspectLookup.Resolve([reference], scope);

        Assert.Equal(ContributionLookupStatus.Found, result.Status);
        var match = Assert.Single(result.Matches);
        Assert.Equal(availability, match.Availability);
        Assert.Null(match.ReferenceKey);
        Assert.Null(match.Metadata.Origin);
        Assert.Throws<ArgumentException>("referenceKey", () =>
            new SubjectAspectReference<object>(scope, reference.Metadata, availability, "Body/42"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" Body/42 ")]
    public void Reference_RejectsInvalidAvailableKeys(string? key)
    {
        var scope = new SubjectAspectScope<object>(new object(), SubjectAspect.Anatomy);

        var error = Assert.ThrowsAny<ArgumentException>(() => new SubjectAspectReference<object>(
            scope, AttributedTo("example.anatomy"), SubjectAspectAvailability.Available, key));
        Assert.Equal("referenceKey", error.ParamName);
    }

    [Fact]
    public void Reference_RequiresScopeAttributionAndRecognizedAvailability()
    {
        var scope = new SubjectAspectScope<object>(new object(), SubjectAspect.Anatomy);
        ContributionMetadata metadata = AttributedTo("example.anatomy");

        Assert.Throws<ArgumentNullException>("scope", () => new SubjectAspectReference<object>(
            null!, metadata, SubjectAspectAvailability.Absent));
        Assert.Throws<ArgumentNullException>("metadata", () => new SubjectAspectReference<object>(
            scope, null!, SubjectAspectAvailability.Absent));
        Assert.Throws<ArgumentException>("metadata", () => new SubjectAspectReference<object>(
            scope, new ContributionMetadata(), SubjectAspectAvailability.Absent));
        Assert.Throws<ArgumentOutOfRangeException>("availability", () => new SubjectAspectReference<object>(
            scope, metadata, (SubjectAspectAvailability)42));
    }

    private static SubjectAspectReference<object> Available(
        SubjectAspectScope<object> scope, string ownerId, string key) =>
        new(scope, AttributedTo(ownerId), SubjectAspectAvailability.Available, key);

    private static ContributionMetadata AttributedTo(string ownerId)
    {
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(new ContributionId(ownerId, "reference"));
        return metadata;
    }

    private sealed record ScopeToken(string Name);
}
