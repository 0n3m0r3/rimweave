using RimWeave.Contributions;
using RimWeave.Locks;
using Xunit;

namespace RimWeave.Tests.Locks;

public sealed class LockOperationsTests
{
    private static readonly ContributionId KeyLockId = new("example.mod-a", "key-lock");
    private static readonly ContributionId TimerLockId = new("example.mod-b", "timer-lock");
    private static readonly LockReleaseMeansType KeyMeansType = new("example.mod-a", "brass-key");
    private static readonly LockReleaseMeansType CutterMeansType = new("example.tools", "bolt-cutter");

    [Fact]
    public void ScopedRelease_AcceptingOneLockPreservesIndependentPeerLock()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var keyMeans = new LockReleaseMeans(KeyMeansType, "key-42");

        var lockA = new EquipmentLock(garment, KeyLockId, acceptedMeans: keyMeans);
        var lockB = new EquipmentLock(garment, TimerLockId, acceptedMeans: new LockReleaseMeans(CutterMeansType));
        var scope = new[] { lockA, lockB };

        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, keyMeans);
        ScopedLockReleaseResult<EquipmentLock, EquipmentItem, Actor> result =
            LockOperations.RequestRelease(scope, request);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.Same(lockA, Assert.Single(result.Lookup.Matches));
        Assert.NotNull(result.Release);
        Assert.Equal(LockReleaseStatus.Released, result.Release!.Status);
        Assert.Equal(LockReleaseDecision.Released, result.Release.ProviderDecision);
        Assert.Equal(LockState.Unlocked, result.Release.ObservedState);
        Assert.Same(garment, result.Release.ObservedTarget);
        Assert.Same(request, result.Release.Request);
        Assert.Same(lockA, result.Release.Lock);

        Assert.Equal(1, lockA.TryReleaseCalls);
        Assert.Equal(LockState.Unlocked, lockA.State);
        Assert.Equal(0, lockB.TryReleaseCalls);
        Assert.Equal(LockState.Locked, lockB.State);
    }

    [Fact]
    public void ScopedRelease_DeniedRequestPreservesPeerAndConsumesNoResourceAutomatically()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var rightKey = new LockReleaseMeans(KeyMeansType, "key-42");
        var wrongKey = new LockReleaseMeans(KeyMeansType, "key-99");
        int consumedKeys = 0;

        var lockA = new EquipmentLock(
            garment,
            KeyLockId,
            handler: req =>
            {
                if (req.Means == rightKey)
                {
                    consumedKeys++;
                    return LockReleaseDecision.Released;
                }

                return LockReleaseDecision.Denied;
            });
        var lockB = new EquipmentLock(garment, TimerLockId);

        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, wrongKey);
        var result = LockOperations.RequestRelease(new[] { lockA, lockB }, request);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Release);
        Assert.Equal(LockReleaseStatus.Denied, result.Release!.Status);
        Assert.Equal(LockReleaseDecision.Denied, result.Release.ProviderDecision);
        Assert.Equal(LockState.Locked, result.Release.ObservedState);
        Assert.Equal(0, consumedKeys);
        Assert.Equal(1, lockA.TryReleaseCalls);
        Assert.Equal(LockState.Locked, lockA.State);
        Assert.Equal(0, lockB.TryReleaseCalls);
        Assert.Equal(LockState.Locked, lockB.State);
    }

    [Fact]
    public void ScopedRelease_ReportsUnsupportedMeansWithoutAlteringAnyLock()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var unsupported = new LockReleaseMeans(CutterMeansType, "tool-1");

        var lockA = new EquipmentLock(garment, KeyLockId, acceptedMeans: new LockReleaseMeans(KeyMeansType, "key-42"));
        var lockB = new EquipmentLock(garment, TimerLockId);

        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, unsupported);
        var result = LockOperations.RequestRelease(new[] { lockA, lockB }, request);

        Assert.NotNull(result.Release);
        Assert.Equal(LockReleaseStatus.UnsupportedMeans, result.Release!.Status);
        Assert.Equal(LockReleaseDecision.UnsupportedMeans, result.Release.ProviderDecision);
        Assert.Equal(LockState.Locked, result.Release.ObservedState);
        Assert.Equal(LockState.Locked, lockA.State);
        Assert.Equal(0, lockB.TryReleaseCalls);
    }

    [Fact]
    public void ScopedRelease_WorksWithAnIndependentAttachmentDomainWithoutGameTypes()
    {
        var anchor = new SupportAttachment("post-1");
        var actor = new ParticipantActor("operator");
        var releaseTool = new LockReleaseMeans(new LockReleaseMeansType("example.attachments", "latch-release"));
        var primaryId = new ContributionId("example.attachments", "primary-latch");
        var secondaryId = new ContributionId("example.security", "secondary-shackle");

        var primary = new AttachmentLock(anchor, primaryId, releaseTool);
        var secondary = new AttachmentLock(anchor, secondaryId, new LockReleaseMeans(KeyMeansType, "master"));

        var request = new LockReleaseRequest<SupportAttachment, ParticipantActor>(anchor, primaryId, actor, releaseTool);
        var result = LockOperations.RequestRelease(new[] { primary, secondary }, request);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Release);
        Assert.Equal(LockReleaseStatus.Released, result.Release!.Status);
        Assert.Equal(LockState.Unlocked, primary.State);
        Assert.Equal(LockState.Locked, secondary.State);
        Assert.Equal(0, secondary.TryReleaseCalls);
    }

    [Fact]
    public void ScopedRelease_DoesNotInvokeProvidersWhenLookupIsNotPresentOrAmbiguous()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);

        var other = new EquipmentLock(garment, TimerLockId);
        var missing = LockOperations.RequestRelease(new[] { other }, request);
        Assert.Equal(ContributionLookupStatus.NotPresent, missing.Lookup.Status);
        Assert.Null(missing.Release);
        Assert.Equal(0, other.TryReleaseCalls);

        var first = new EquipmentLock(garment, KeyLockId, acceptedMeans: means);
        var second = new EquipmentLock(garment, KeyLockId, acceptedMeans: means);
        var ambiguous = LockOperations.RequestRelease(new[] { first, second }, request);
        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguous.Lookup.Status);
        Assert.Equal(2, ambiguous.Lookup.Matches.Count);
        Assert.Null(ambiguous.Release);
        Assert.Equal(0, first.TryReleaseCalls);
        Assert.Equal(0, second.TryReleaseCalls);
    }

    [Fact]
    public void ScopedRelease_EnumeratesSourceOnceAndDisposesOnEnumerationFailure()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var lockA = new EquipmentLock(garment, KeyLockId, acceptedMeans: means);
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);

        int enumerations = 0;
        IEnumerable<EquipmentLock> RepeatingCandidates()
        {
            enumerations++;
            yield return lockA;
            yield return lockA;
        }

        var result = LockOperations.RequestRelease(RepeatingCandidates(), request);
        Assert.Equal(1, enumerations);
        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.Same(lockA, Assert.Single(result.Lookup.Matches));
        Assert.NotNull(result.Release);
        Assert.Equal(LockReleaseStatus.Released, result.Release!.Status);
        Assert.Equal(1, lockA.TryReleaseCalls);

        var untouched = new EquipmentLock(garment, KeyLockId, acceptedMeans: means);
        var failure = new InvalidOperationException("Scope enumeration failed.");
        bool disposed = false;
        IEnumerable<EquipmentLock> FailingCandidates()
        {
            try
            {
                yield return untouched;
                throw failure;
            }
            finally
            {
                disposed = true;
            }
        }

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() =>
            LockOperations.RequestRelease(FailingCandidates(), request)));
        Assert.True(disposed);
        Assert.Equal(0, untouched.TryReleaseCalls);
    }

    [Fact]
    public void ScopedRelease_RefusesToInvokeAnyProviderWhenScopedMetadataIsUnreadable()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var validMatch = new EquipmentLock(garment, KeyLockId, acceptedMeans: means);
        var unreadable = new EquipmentLock(garment, ContributionMetadata.Unavailable("Corrupted saved lock metadata."));
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);

        var result = LockOperations.RequestRelease(new[] { validMatch, unreadable }, request);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, result.Lookup.Status);
        Assert.Same(unreadable, Assert.Single(result.Lookup.InvalidCandidates));
        Assert.Same(validMatch, Assert.Single(result.Lookup.Matches));
        Assert.Null(result.Release);
        Assert.Equal(0, validMatch.TryReleaseCalls);
        Assert.Equal(0, unreadable.TryReleaseCalls);
    }

    [Fact]
    public void ExactRelease_RefusesUnavailableMetadataAndIdentityMismatchWithoutInvokingProvider()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);

        var unreadable = new EquipmentLock(garment, ContributionMetadata.Unavailable("Unsupported schema."));
        var unreadableResult = LockOperations.RequestRelease(unreadable, request);
        Assert.Equal(LockReleaseStatus.InvalidMetadata, unreadableResult.Status);
        Assert.Null(unreadableResult.ProviderDecision);
        Assert.Null(unreadableResult.ObservedState);
        Assert.Null(unreadableResult.ObservedTarget);
        Assert.Equal(0, unreadable.TryReleaseCalls);

        var unattributed = new EquipmentLock(garment, new ContributionMetadata());
        var unattributedResult = LockOperations.RequestRelease(unattributed, request);
        Assert.Equal(LockReleaseStatus.IdentityMismatch, unattributedResult.Status);
        Assert.Null(unattributedResult.ProviderDecision);
        Assert.Equal(0, unattributed.TryReleaseCalls);

        var otherLock = new EquipmentLock(garment, TimerLockId);
        var mismatchResult = LockOperations.RequestRelease(otherLock, request);
        Assert.Equal(LockReleaseStatus.IdentityMismatch, mismatchResult.Status);
        Assert.Null(mismatchResult.ProviderDecision);
        Assert.Equal(0, otherLock.TryReleaseCalls);
    }

    [Fact]
    public void ExactRelease_UsesReferenceIdentityForTargetsEvenWhenTargetsCompareValueEqual()
    {
        var requestedGarment = new EquipmentItem("same-label");
        var differentGarment = new EquipmentItem("same-label");
        Assert.Equal(requestedGarment, differentGarment);

        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var lockOnOther = new EquipmentLock(differentGarment, KeyLockId, acceptedMeans: means);
        var request = new LockReleaseRequest<EquipmentItem, Actor>(requestedGarment, KeyLockId, actor, means);

        var result = LockOperations.RequestRelease(lockOnOther, request);

        Assert.Equal(LockReleaseStatus.TargetMismatch, result.Status);
        Assert.Null(result.ProviderDecision);
        Assert.Equal(LockState.Locked, result.ObservedState);
        Assert.Same(differentGarment, result.ObservedTarget);
        Assert.Equal(0, lockOnOther.TryReleaseCalls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExactRelease_ReportsAlreadyUnlockedWithoutInvokingProvider(bool retainTargetAfterUnlock)
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var lockInstance = new EquipmentLock(retainTargetAfterUnlock ? garment : null, KeyLockId, initialState: LockState.Unlocked);
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);

        var result = LockOperations.RequestRelease(lockInstance, request);

        Assert.Equal(LockReleaseStatus.AlreadyUnlocked, result.Status);
        Assert.Null(result.ProviderDecision);
        Assert.Equal(LockState.Unlocked, result.ObservedState);
        Assert.Equal(0, lockInstance.TryReleaseCalls);
    }

    [Fact]
    public void ExactRelease_SignalsMissingSupportOrProviderWithoutInventingReleasePermission()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);

        var destroyedTargetLock = new EquipmentLock(null, KeyLockId, initialState: LockState.TargetUnavailable);
        var destroyedResult = LockOperations.RequestRelease(destroyedTargetLock, request);
        Assert.Equal(LockReleaseStatus.TargetUnavailable, destroyedResult.Status);
        Assert.Null(destroyedResult.ProviderDecision);
        Assert.Equal(LockState.TargetUnavailable, destroyedResult.ObservedState);
        Assert.Equal(0, destroyedTargetLock.TryReleaseCalls);

        // Even if a provider still claims Locked after losing its target, RimWeave refuses active release.
        var orphanedLocked = new EquipmentLock(null, KeyLockId, initialState: LockState.Locked);
        var orphanedResult = LockOperations.RequestRelease(orphanedLocked, request);
        Assert.Equal(LockReleaseStatus.TargetUnavailable, orphanedResult.Status);
        Assert.Null(orphanedResult.ProviderDecision);
        Assert.Equal(LockState.Locked, orphanedResult.ObservedState);
        Assert.Null(orphanedResult.ObservedTarget);
        Assert.Equal(0, orphanedLocked.TryReleaseCalls);

        var missingProviderLock = new EquipmentLock(garment, KeyLockId, initialState: LockState.ProviderUnavailable);
        var missingProviderResult = LockOperations.RequestRelease(missingProviderLock, request);
        Assert.Equal(LockReleaseStatus.ProviderUnavailable, missingProviderResult.Status);
        Assert.Null(missingProviderResult.ProviderDecision);
        Assert.Equal(LockState.ProviderUnavailable, missingProviderResult.ObservedState);
        Assert.Equal(0, missingProviderLock.TryReleaseCalls);
    }

    [Fact]
    public void ExactRelease_AllowsProviderToClearTargetUponSuccessfulUnlock()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        EquipmentLock? lockRef = null;
        lockRef = new EquipmentLock(garment, KeyLockId, handler: _ =>
        {
            lockRef!.SetState(LockState.Unlocked);
            lockRef.SetTarget(null);
            return LockReleaseDecision.Released;
        });

        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);
        var result = LockOperations.RequestRelease(lockRef, request);

        Assert.Equal(LockReleaseStatus.Released, result.Status);
        Assert.Equal(LockReleaseDecision.Released, result.ProviderDecision);
        Assert.Equal(LockState.Unlocked, result.ObservedState);
        Assert.Null(result.ObservedTarget);
    }

    [Fact]
    public void ExactRelease_ObservesActualStateAfterProviderClaimsReleased()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);

        var stillLocked = new EquipmentLock(garment, KeyLockId, handler: _ => LockReleaseDecision.Released);
        var stillLockedResult = LockOperations.RequestRelease(stillLocked, request);
        Assert.Equal(LockReleaseStatus.StillLocked, stillLockedResult.Status);
        Assert.Equal(LockReleaseDecision.Released, stillLockedResult.ProviderDecision);
        Assert.Equal(LockState.Locked, stillLockedResult.ObservedState);

        EquipmentLock? vanished = null;
        vanished = new EquipmentLock(garment, KeyLockId, handler: _ =>
        {
            vanished!.SetState(LockState.TargetUnavailable);
            vanished.SetTarget(null);
            return LockReleaseDecision.Released;
        });
        var vanishedResult = LockOperations.RequestRelease(vanished, request);
        Assert.Equal(LockReleaseStatus.TargetUnavailable, vanishedResult.Status);
        Assert.Equal(LockReleaseDecision.Released, vanishedResult.ProviderDecision);
        Assert.Equal(LockState.TargetUnavailable, vanishedResult.ObservedState);

        EquipmentLock? providerLost = null;
        providerLost = new EquipmentLock(garment, KeyLockId, handler: _ =>
        {
            providerLost!.SetState(LockState.ProviderUnavailable);
            return LockReleaseDecision.Released;
        });
        var providerLostResult = LockOperations.RequestRelease(providerLost, request);
        Assert.Equal(LockReleaseStatus.ProviderUnavailable, providerLostResult.Status);
        Assert.Equal(LockReleaseDecision.Released, providerLostResult.ProviderDecision);
        Assert.Equal(LockState.ProviderUnavailable, providerLostResult.ObservedState);
    }

    [Theory]
    [InlineData(LockReleaseDecision.TargetUnavailable, LockReleaseStatus.TargetUnavailable)]
    [InlineData(LockReleaseDecision.ProviderUnavailable, LockReleaseStatus.ProviderUnavailable)]
    public void ExactRelease_PropagatesProviderUnavailableDecisions(
        LockReleaseDecision decision, LockReleaseStatus expectedStatus)
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);
        var lockInstance = new EquipmentLock(garment, KeyLockId, handler: _ => decision);

        var result = LockOperations.RequestRelease(lockInstance, request);

        Assert.Equal(expectedStatus, result.Status);
        Assert.Equal(decision, result.ProviderDecision);
    }

    [Fact]
    public void Reentrancy_PreventsNestedReleaseOfSameInstanceWhileAllowingIndependentPeer()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var requestA = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);
        var requestB = new LockReleaseRequest<EquipmentItem, Actor>(garment, TimerLockId, actor, means);

        LockReleaseResult<EquipmentItem, Actor>? nestedExact = null;
        ScopedLockReleaseResult<EquipmentLock, EquipmentItem, Actor>? nestedScoped = null;
        LockReleaseResult<EquipmentItem, Actor>? nestedPeer = null;

        var lockB = new EquipmentLock(garment, TimerLockId, acceptedMeans: means);
        EquipmentLock? lockA = null;
        lockA = new EquipmentLock(garment, KeyLockId, handler: req =>
        {
            nestedExact = LockOperations.RequestRelease(lockA!, req);
            nestedScoped = LockOperations.RequestRelease(new[] { lockA!, lockB }, req);
            nestedPeer = LockOperations.RequestRelease(lockB, requestB);
            lockA!.SetState(LockState.Unlocked);
            return LockReleaseDecision.Released;
        });

        var outer = LockOperations.RequestRelease(lockA, requestA);

        Assert.Equal(LockReleaseStatus.Released, outer.Status);
        Assert.Equal(1, lockA.TryReleaseCalls);

        Assert.NotNull(nestedExact);
        Assert.Equal(LockReleaseStatus.AlreadyReleasing, nestedExact!.Status);
        Assert.Null(nestedExact.ProviderDecision);

        Assert.NotNull(nestedScoped);
        Assert.Equal(ContributionLookupStatus.Found, nestedScoped!.Lookup.Status);
        Assert.NotNull(nestedScoped.Release);
        Assert.Equal(LockReleaseStatus.AlreadyReleasing, nestedScoped.Release!.Status);
        Assert.Null(nestedScoped.Release.ProviderDecision);

        Assert.NotNull(nestedPeer);
        Assert.Equal(LockReleaseStatus.Released, nestedPeer!.Status);
        Assert.Equal(1, lockB.TryReleaseCalls);
        Assert.Equal(LockState.Unlocked, lockB.State);
    }

    [Fact]
    public void Reentrancy_UsesReferenceIdentityWithoutInvokingProviderEqualityOrHashing()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var requestA = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);
        var requestB = new LockReleaseRequest<EquipmentItem, Actor>(garment, TimerLockId, actor, means);

        LockReleaseResult<EquipmentItem, Actor>? nestedSame = null;
        LockReleaseResult<EquipmentItem, Actor>? nestedPeer = null;

        var peer = new ValueEqualLock(garment, TimerLockId, _ => LockReleaseDecision.Released);
        ValueEqualLock? primary = null;
        primary = new ValueEqualLock(garment, KeyLockId, req =>
        {
            nestedSame = LockOperations.RequestRelease(primary!, req);
            nestedPeer = LockOperations.RequestRelease(peer, requestB);
            return LockReleaseDecision.Released;
        });
        Assert.Equal(primary, peer);

        var outer = LockOperations.RequestRelease(primary, requestA);

        Assert.Equal(LockReleaseStatus.Released, outer.Status);
        Assert.NotNull(nestedSame);
        Assert.Equal(LockReleaseStatus.AlreadyReleasing, nestedSame!.Status);
        Assert.NotNull(nestedPeer);
        Assert.Equal(LockReleaseStatus.Released, nestedPeer!.Status);
        Assert.Equal(LockState.Unlocked, peer.State);
    }

    [Fact]
    public void ExactRelease_PropagatesProviderExceptionAndReleasesGuardForLaterAttempt()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);
        var failure = new InvalidOperationException("Provider failed mid-release.");
        bool shouldThrow = true;

        EquipmentLock? lockInstance = null;
        lockInstance = new EquipmentLock(garment, KeyLockId, handler: _ =>
        {
            if (shouldThrow)
                throw failure;
            lockInstance!.SetState(LockState.Unlocked);
            return LockReleaseDecision.Released;
        });

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() =>
            LockOperations.RequestRelease(lockInstance, request)));

        shouldThrow = false;
        var retry = LockOperations.RequestRelease(lockInstance, request);
        Assert.Equal(LockReleaseStatus.Released, retry.Status);
        Assert.Equal(2, lockInstance.TryReleaseCalls);
    }

    [Fact]
    public void Operations_RejectNullArgumentsAndInvalidProviderResponses()
    {
        var garment = new EquipmentItem("garment");
        var actor = new Actor("handler");
        var means = new LockReleaseMeans(KeyMeansType, "key-42");
        var request = new LockReleaseRequest<EquipmentItem, Actor>(garment, KeyLockId, actor, means);
        var validLock = new EquipmentLock(garment, KeyLockId);

        Assert.Equal("lockInstance", Assert.Throws<ArgumentNullException>(() =>
            LockOperations.RequestRelease((ILock<EquipmentItem, Actor>)null!, request)).ParamName);
        Assert.Equal("request", Assert.Throws<ArgumentNullException>(() =>
            LockOperations.RequestRelease(validLock, null!)).ParamName);
        Assert.Equal("candidates", Assert.Throws<ArgumentNullException>(() =>
            LockOperations.RequestRelease<EquipmentLock, EquipmentItem, Actor>(null!, request)).ParamName);
        Assert.Equal("request", Assert.Throws<ArgumentNullException>(() =>
            LockOperations.RequestRelease<EquipmentLock, EquipmentItem, Actor>(new[] { validLock }, null!)).ParamName);
        Assert.Throws<ArgumentException>(() =>
            LockOperations.RequestRelease(new EquipmentLock[] { null! }, request));

        Assert.Throws<InvalidOperationException>(() =>
            LockOperations.RequestRelease(new NullMetadataLock(garment), request));

        var badStateLock = new EquipmentLock(garment, KeyLockId, initialState: (LockState)999);
        Assert.Throws<InvalidOperationException>(() =>
            LockOperations.RequestRelease(badStateLock, request));

        var badDecisionLock = new EquipmentLock(garment, KeyLockId, handler: _ => (LockReleaseDecision)999);
        Assert.Throws<InvalidOperationException>(() =>
            LockOperations.RequestRelease(badDecisionLock, request));

        // Guard must have been released after an invalid decision exception.
        var secondAttempt = Assert.Throws<InvalidOperationException>(() =>
            LockOperations.RequestRelease(badDecisionLock, request));
        Assert.Contains("LockReleaseDecision", secondAttempt.Message);
        Assert.Equal(2, badDecisionLock.TryReleaseCalls);

        // Guard must also be released if the lock enters an invalid state during TryRelease.
        EquipmentLock? corruptAfterLock = null;
        corruptAfterLock = new EquipmentLock(garment, KeyLockId, handler: _ =>
        {
            corruptAfterLock!.SetState((LockState)999);
            return LockReleaseDecision.Released;
        });
        var badAfterState = Assert.Throws<InvalidOperationException>(() =>
            LockOperations.RequestRelease(corruptAfterLock, request));
        Assert.Contains("LockState", badAfterState.Message);

        corruptAfterLock.SetState(LockState.Locked);
        var recoveredAttempt = Assert.Throws<InvalidOperationException>(() =>
            LockOperations.RequestRelease(corruptAfterLock, request));
        Assert.Contains("LockState", recoveredAttempt.Message);
        Assert.Equal(2, corruptAfterLock.TryReleaseCalls);
    }

    private sealed class EquipmentItem(string label)
    {
        public string Label { get; } = label;
        public override bool Equals(object? obj) => obj is EquipmentItem other && other.Label == Label;
        public override int GetHashCode() => Label.GetHashCode(StringComparison.Ordinal);
    }

    private sealed class Actor(string name)
    {
        public string Name { get; } = name;
    }

    private sealed class EquipmentLock : ILock<EquipmentItem, Actor>
    {
        private readonly Func<LockReleaseRequest<EquipmentItem, Actor>, LockReleaseDecision>? _handler;
        private readonly LockReleaseMeans? _acceptedMeans;

        public ContributionMetadata Metadata { get; }
        public EquipmentItem? Target { get; private set; }
        public LockState State { get; private set; }
        public int TryReleaseCalls { get; private set; }

        public EquipmentLock(
            EquipmentItem? target,
            ContributionId identity,
            LockReleaseMeans? acceptedMeans = null,
            LockState initialState = LockState.Locked,
            Func<LockReleaseRequest<EquipmentItem, Actor>, LockReleaseDecision>? handler = null)
        {
            Metadata = new ContributionMetadata();
            Metadata.AssignIdentity(identity);
            Target = target;
            State = initialState;
            _acceptedMeans = acceptedMeans;
            _handler = handler;
        }

        public EquipmentLock(EquipmentItem? target, ContributionMetadata metadata, LockState initialState = LockState.Locked)
        {
            Metadata = metadata;
            Target = target;
            State = initialState;
        }

        public void SetState(LockState state) => State = state;
        public void SetTarget(EquipmentItem? target) => Target = target;

        public LockReleaseDecision TryRelease(LockReleaseRequest<EquipmentItem, Actor> request)
        {
            TryReleaseCalls++;
            if (_handler is not null)
                return _handler(request);
            if (_acceptedMeans is null || request.Means.Type != _acceptedMeans.Type)
                return LockReleaseDecision.UnsupportedMeans;
            if (request.Means != _acceptedMeans)
                return LockReleaseDecision.Denied;

            State = LockState.Unlocked;
            return LockReleaseDecision.Released;
        }
    }

    private sealed class SupportAttachment(string id)
    {
        public string Id { get; } = id;
    }

    private sealed class ParticipantActor(string id)
    {
        public string Id { get; } = id;
    }

    private sealed class AttachmentLock : ILock<SupportAttachment, ParticipantActor>
    {
        private readonly LockReleaseMeans _acceptedMeans;

        public ContributionMetadata Metadata { get; } = new();
        public SupportAttachment? Target { get; }
        public LockState State { get; private set; } = LockState.Locked;
        public int TryReleaseCalls { get; private set; }

        public AttachmentLock(SupportAttachment target, ContributionId identity, LockReleaseMeans acceptedMeans)
        {
            Metadata.AssignIdentity(identity);
            Target = target;
            _acceptedMeans = acceptedMeans;
        }

        public LockReleaseDecision TryRelease(LockReleaseRequest<SupportAttachment, ParticipantActor> request)
        {
            TryReleaseCalls++;
            if (request.Means != _acceptedMeans)
                return LockReleaseDecision.Denied;
            State = LockState.Unlocked;
            return LockReleaseDecision.Released;
        }
    }

    private sealed class ValueEqualLock : ILock<EquipmentItem, Actor>
    {
        private readonly Func<LockReleaseRequest<EquipmentItem, Actor>, LockReleaseDecision> _handler;

        public ContributionMetadata Metadata { get; } = new();
        public EquipmentItem? Target { get; }
        public LockState State { get; private set; } = LockState.Locked;

        public ValueEqualLock(
            EquipmentItem target,
            ContributionId identity,
            Func<LockReleaseRequest<EquipmentItem, Actor>, LockReleaseDecision> handler)
        {
            Metadata.AssignIdentity(identity);
            Target = target;
            _handler = handler;
        }

        public LockReleaseDecision TryRelease(LockReleaseRequest<EquipmentItem, Actor> request)
        {
            LockReleaseDecision decision = _handler(request);
            if (decision == LockReleaseDecision.Released)
                State = LockState.Unlocked;
            return decision;
        }

        public override bool Equals(object? obj) => obj is ValueEqualLock;
        public override int GetHashCode() => throw new InvalidOperationException("Provider hashing must not be used.");
    }

    private sealed class NullMetadataLock(EquipmentItem target) : ILock<EquipmentItem, Actor>
    {
        public ContributionMetadata Metadata => null!;
        public EquipmentItem? Target => target;
        public LockState State => LockState.Locked;
        public LockReleaseDecision TryRelease(LockReleaseRequest<EquipmentItem, Actor> request) =>
            LockReleaseDecision.Denied;
    }
}
