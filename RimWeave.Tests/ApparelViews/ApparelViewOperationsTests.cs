using RimWeave.ApparelViews;
using RimWeave.Contributions;
using Xunit;
using View = RimWeave.ApparelViews.ApparelViewContribution<object, object>;
using Scope = RimWeave.ApparelViews.ApparelViewScope<object, object>;

namespace RimWeave.Tests.ApparelViews;

public sealed class ApparelViewOperationsTests
{
    private static readonly ContributionId FirstSource = new("example.fieldgear", "display");
    private static readonly ContributionId SecondSource = new("example.clinic", "display");

    [Fact]
    public void ADeclaredHiddenGarmentCanRemainWornAndProtective()
    {
        var garment = new object();
        var wornApparel = new List<object> { garment };
        var scope = new Scope(wornApparel.Single(), new object(), "medical-display", "left-hand");
        var view = new View(FirstSource, scope, visible: false, covers: true, protects: true);

        var result = ApparelViewOperations.Read([view], scope);

        Assert.Same(scope, result.Scope);
        Assert.Same(garment, Assert.Single(wornApparel));
        Assert.Equal(ApparelViewStatus.No, result.Visibility);
        Assert.Equal(ApparelViewStatus.Yes, result.Coverage);
        Assert.Equal(ApparelViewStatus.Yes, result.Protection);
        Assert.Same(view, Assert.Single(result.Contributions));
        Assert.Equal(FirstSource, ((IContribution)view).Metadata.Identity);
    }

    [Fact]
    public void EmptyAndUnspecifiedDeclarationsLeaveEveryDimensionOpen()
    {
        var scope = NewScope();
        var unspecified = new View(FirstSource, scope);

        var empty = ApparelViewOperations.Read([], scope);
        var attributed = ApparelViewOperations.Read([unspecified], scope);

        Assert.Empty(empty.Contributions);
        Assert.Same(unspecified, Assert.Single(attributed.Contributions));
        foreach (var result in new[] { empty, attributed })
        {
            Assert.Equal(ApparelViewStatus.Unspecified, result.Visibility);
            Assert.Equal(ApparelViewStatus.Unspecified, result.Coverage);
            Assert.Equal(ApparelViewStatus.Unspecified, result.Protection);
        }
    }

    [Fact]
    public void PartialDeclarationsPreserveExplicitNegatives()
    {
        var scope = NewScope();
        var coverage = new View(FirstSource, scope, covers: false);
        var protection = new View(SecondSource, scope, protects: false);

        var result = ApparelViewOperations.Read([coverage, protection], scope);

        Assert.Equal(ApparelViewStatus.Unspecified, result.Visibility);
        Assert.Equal(ApparelViewStatus.No, result.Coverage);
        Assert.Equal(ApparelViewStatus.No, result.Protection);
    }

    [Fact]
    public void AgreementRetainsDistinctSourcesInASnapshot()
    {
        var scope = NewScope();
        var first = new View(FirstSource, scope, visible: true);
        var second = new View(SecondSource, scope, visible: true);
        var candidates = new List<View> { first, second, first };
        int enumerations = 0;
        IEnumerable<View> Enumerate()
        {
            enumerations++;
            foreach (var candidate in candidates)
                yield return candidate;
        }

        var result = ApparelViewOperations.Read(Enumerate(), scope);
        candidates.Clear();

        Assert.Equal(1, enumerations);
        Assert.Equal(ApparelViewStatus.Yes, result.Visibility);
        Assert.Equal(new[] { FirstSource, SecondSource }, result.Contributions.Select(view => view.Metadata.Identity));
        Assert.Throws<NotSupportedException>(() => ((IList<View>)result.Contributions).Clear());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ContradictionsAffectOnlyTheirDimensionRegardlessOfCandidateOrder(bool reverse)
    {
        var scope = NewScope();
        var first = new View(FirstSource, scope, visible: false, protects: true);
        var second = new View(SecondSource, scope, visible: true, covers: false, protects: true);
        var third = new View(SecondSource, scope, visible: true);
        View[] candidates = reverse ? [second, first, third] : [first, second, third];

        var result = ApparelViewOperations.Read(candidates, scope);

        Assert.Equal(ApparelViewStatus.Conflict, result.Visibility);
        Assert.Equal(ApparelViewStatus.No, result.Coverage);
        Assert.Equal(ApparelViewStatus.Yes, result.Protection);
        Assert.Equal(candidates, result.Contributions);
    }

    [Fact]
    public void EqualLookingGarmentsInDifferentLayersRemainIndependent()
    {
        var target = new object();
        var inner = new Scope(new Entity("sleeve"), target, "medical-display", "left-hand");
        var outer = new Scope(new Entity("sleeve"), target, "medical-display", "left-hand");
        var innerView = new View(FirstSource, inner, visible: false, protects: true);
        var outerView = new View(FirstSource, outer, visible: true, protects: false);
        View[] candidates = [innerView, outerView];

        var innerResult = ApparelViewOperations.Read(candidates, inner);
        var outerResult = ApparelViewOperations.Read(candidates, outer);

        Assert.Same(innerView, Assert.Single(innerResult.Contributions));
        Assert.Equal(ApparelViewStatus.No, innerResult.Visibility);
        Assert.Equal(ApparelViewStatus.Yes, innerResult.Protection);
        Assert.Same(outerView, Assert.Single(outerResult.Contributions));
        Assert.Equal(ApparelViewStatus.Yes, outerResult.Visibility);
        Assert.Equal(ApparelViewStatus.No, outerResult.Protection);
    }

    [Fact]
    public void TargetContextAndZoneMatchingAreExact()
    {
        var garment = new object();
        var target = new Entity("wearer");
        var scope = new Scope(garment, target, "medical-display", "left-hand");
        var expected = new View(FirstSource, new Scope(garment, target, "medical-display", "left-hand"), covers: true);
        View[] candidates =
        [
            new View(SecondSource, new Scope(garment, new Entity("wearer"), "medical-display", "left-hand"), covers: false),
            new View(SecondSource, new Scope(garment, target, "Medical-Display", "left-hand"), covers: false),
            new View(SecondSource, new Scope(garment, target, "medical-display", "Left-Hand"), covers: false),
            new View(SecondSource, new Scope(garment, target, "medical-display", "right-hand"), covers: false),
            expected
        ];

        var result = ApparelViewOperations.Read(candidates, scope);

        Assert.Same(expected, Assert.Single(result.Contributions));
        Assert.Equal(ApparelViewStatus.Yes, result.Coverage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" padded ")]
    public void ScopeRejectsInvalidContextAndZoneKeys(string? invalidKey)
    {
        Assert.Equal("context", Assert.ThrowsAny<ArgumentException>(() => new Scope(new object(), new object(), invalidKey!, "zone")).ParamName);
        Assert.Equal("zone", Assert.ThrowsAny<ArgumentException>(() => new Scope(new object(), new object(), "context", invalidKey!)).ParamName);
    }

    [Fact]
    public void RejectsNullInstancesAtContractBoundaries()
    {
        var scope = NewScope();

        Assert.Throws<ArgumentNullException>("apparel", () => new Scope(null!, new object(), "context", "zone"));
        Assert.Throws<ArgumentNullException>("target", () => new Scope(new object(), null!, "context", "zone"));
        Assert.Throws<ArgumentNullException>("source", () => new View(null!, scope));
        Assert.Throws<ArgumentNullException>("scope", () => new View(FirstSource, null!));
        Assert.Throws<ArgumentNullException>("candidates", () => ApparelViewOperations.Read(null!, scope));
        Assert.Throws<ArgumentNullException>("scope", () => ApparelViewOperations.Read<object, object>([], null!));
        Assert.Throws<ArgumentException>("candidates", () => ApparelViewOperations.Read([null!], scope));
    }

    private static Scope NewScope() => new(new object(), new object(), "medical-display", "left-hand");

    private sealed record Entity(string Name);
}
