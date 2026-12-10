using System.Reflection;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class CompactBuffSchedulerProductionTests
{
    [Fact]
    public void AuthorityProductionStatusWriteSchedulesAndConsumesOnlyDueKind()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 64, 32, 64, 20, 64);
        using var host = new CompactBuffSchedulerHost(options);
        BuffSchedulerBridge.Install(host);
        try
        {
            var actor = new AnimalObject();
            int start = HUtil32.GetTickCount();
            actor.SetStatusTime(Grobal2.POISON_STONE, 2);

            host.Advance(unchecked(start + 1002));
            Assert.True(host.TryTakeAuthorityDue(actor, unchecked(start + 1002), out uint due));
            Assert.NotEqual(0u, due & (1u << Grobal2.POISON_STONE));

            MethodInfo process = typeof(TBaseObject).GetMethod(
                "ProcessAuthorityBuffDue",
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            process.Invoke(actor, new object[] { due, unchecked(start + 1002) });

            Assert.Equal((ushort)1, actor.m_wStatusTimeArr[Grobal2.POISON_STONE]);
            Assert.Equal(1, host.Metrics.ActiveEntries);
            Assert.Equal(BuffSchedulerRolloutMode.Authority, host.EffectiveMode);
        }
        finally
        {
            BuffSchedulerBridge.Uninstall(host);
        }
    }

    [Fact]
    public void AuthorityInactiveActorHydratesOnceAndNeverEntersWheelScan()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 64, 32, 64, 20, 64);
        using var host = new CompactBuffSchedulerHost(options);
        var actor = new AnimalObject();
        int start = HUtil32.GetTickCount();

        Assert.True(host.TryTakeAuthorityDue(actor, start, out uint due));
        Assert.Equal(0u, due);
        long inspectedBefore = host.Metrics.EntriesInspected;
        host.Advance(unchecked(start + 20));
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 2; index <= 1_001; index++) host.Advance(unchecked(start + index * 20));
        long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        BuffSchedulerMetrics metrics = host.Metrics;
        Assert.Equal(0, allocated);
        Assert.Equal(inspectedBefore, metrics.EntriesInspected);
        Assert.Equal(0, metrics.ActiveEntries);
        Assert.Equal(1, metrics.ActorsHydrated);
    }

    [Fact]
    public void CapacityFailureFallsBackToLegacyWithoutChangingArrayFacade()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 1, 8, 16, 20, 8);
        using var host = new CompactBuffSchedulerHost(options);
        BuffSchedulerBridge.Install(host);
        try
        {
            var first = new AnimalObject();
            var second = new AnimalObject();
            first.SetStatusTime(Grobal2.POISON_STONE, 10);
            second.SetStatusTime(Grobal2.STATE_TRANSPARENT, 10);

            Assert.Equal(BuffSchedulerRolloutMode.Disabled, host.EffectiveMode);
            Assert.Equal((ushort)10, first.m_wStatusTimeArr[Grobal2.POISON_STONE]);
            Assert.Equal((ushort)10, second.m_wStatusTimeArr[Grobal2.STATE_TRANSPARENT]);
            Assert.Equal("entry-capacity-or-clock", host.Metrics.FallbackReason);
        }
        finally
        {
            BuffSchedulerBridge.Uninstall(host);
        }
    }

    [Fact]
    public void AuthorityTemporaryAbilityExpiresThroughScheduledKind()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 64, 32, 64, 20, 64);
        using var host = new CompactBuffSchedulerHost(options);
        BuffSchedulerBridge.Install(host);
        try
        {
            var actor = new AnimalObject();
            int start = HUtil32.GetTickCount();
            actor.SetTemporaryAbilityStatus(0, 7, unchecked(start + 1000));

            host.Advance(unchecked(start + 1002));
            Assert.True(host.TryTakeAuthorityDue(actor, unchecked(start + 1002), out uint due));
            Assert.NotEqual(0u, due & (1u << CompactBuffSchedulerHost.AbilityKindOffset));

            InvokeAuthority(actor, due, unchecked(start + 1002));

            Assert.Equal((ushort)0, actor.m_wStatusArrValue[0]);
            Assert.Equal(0, host.Metrics.ActiveEntries);
        }
        finally
        {
            BuffSchedulerBridge.Uninstall(host);
        }
    }

    [Fact]
    public void PermanentStatusSlotsDoNotOccupyTimerWheelEntries()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 64, 32, 64, 20, 64);
        using var host = new CompactBuffSchedulerHost(options);
        BuffSchedulerBridge.Install(host);
        try
        {
            var actor = new AnimalObject();
            actor.SetStatusTime(Grobal2.POISON_STONE, 60_000);
            actor.SetStatusTime(Grobal2.STATE_TRANSPARENT, ushort.MaxValue);

            Assert.Equal(0, host.Metrics.ActiveEntries);
            Assert.Equal(1, host.Metrics.TrackedActors);
        }
        finally
        {
            BuffSchedulerBridge.Uninstall(host);
        }
    }

    [Fact]
    public void ResetActorCancelsEntriesAndAllowsOwnerSlotReuse()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 64, 1, 64, 20, 64);
        using var host = new CompactBuffSchedulerHost(options);
        BuffSchedulerBridge.Install(host);
        try
        {
            var first = new AnimalObject();
            first.SetStatusTime(Grobal2.POISON_STONE, 2);
            Assert.Equal(1, host.Metrics.ActiveEntries);
            Assert.Equal(1, host.Metrics.TrackedActors);

            first.ResetBuffSchedulerTracking();
            Assert.Equal(0, host.Metrics.ActiveEntries);
            Assert.Equal(0, host.Metrics.TrackedActors);

            var second = new AnimalObject();
            int start = HUtil32.GetTickCount();
            second.SetStatusTime(Grobal2.STATE_TRANSPARENT, 1);
            host.Advance(unchecked(start + 1002));

            Assert.Equal(BuffSchedulerRolloutMode.Authority, host.EffectiveMode);
            Assert.True(host.TryTakeAuthorityDue(second, unchecked(start + 1002), out uint due));
            Assert.NotEqual(0u, due & (1u << Grobal2.STATE_TRANSPARENT));
        }
        finally
        {
            BuffSchedulerBridge.Uninstall(host);
        }
    }

    [Fact]
    public void GreenPoisonCreatesCountdownAndPulseEntriesOnlyWhileActive()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 64, 32, 64, 20, 64);
        using var host = new CompactBuffSchedulerHost(options);
        BuffSchedulerBridge.Install(host);
        try
        {
            var actor = new AnimalObject();
            actor.SetStatusTime(Grobal2.POISON_DECHEALTH, 3);
            Assert.Equal(2, host.Metrics.ActiveEntries);

            actor.SetStatusTime(Grobal2.POISON_DECHEALTH, 0);
            Assert.Equal(0, host.Metrics.ActiveEntries);
        }
        finally
        {
            BuffSchedulerBridge.Uninstall(host);
        }
    }

    [Fact]
    public void AuthorityStateHydratesBeforeInputsAndCommitsTickFacadeChanges()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 64, 32, 64, 20, 64);
        using var host = new CompactBuffSchedulerHost(options);
        BuffSchedulerBridge.Install(host);
        try
        {
            var actor = new AnimalObject();
            int start = HUtil32.GetTickCount();
            Assert.True(actor.MakePosion(Grobal2.POISON_DECHEALTH, 5, 7));
            actor.SetTemporaryAbilityStatus(2, 9, unchecked(start + 5_000));
            host.CompleteAuthorityTick(start);
            ulong firstHash = host.AuthorityStateHash;

            actor.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] = 0;
            actor.m_dwStatusArrTick[Grobal2.POISON_DECHEALTH] = 0;
            actor.m_wStatusArrValue[2] = 0;
            actor.m_dwStatusArrTimeOutTick[2] = 0;
            actor.m_dwPoisoningTick = 0;
            actor.BuffSchedulerGreenPoisoningPoint = 0;

            host.Advance(unchecked(start + 20));
            Assert.Equal((ushort)5, actor.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH]);
            Assert.NotEqual(0, actor.m_dwStatusArrTick[Grobal2.POISON_DECHEALTH]);
            Assert.Equal((ushort)9, actor.m_wStatusArrValue[2]);
            Assert.Equal(unchecked(start + 5_000), actor.m_dwStatusArrTimeOutTick[2]);
            Assert.Equal(7, actor.BuffSchedulerGreenPoisoningPoint);
            Assert.Equal(firstHash, host.AuthorityStateHash);

            actor.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] = 3;
            actor.m_wStatusArrValue[2] = 4;
            actor.BuffSchedulerGreenPoisoningPoint = 2;
            host.CompleteAuthorityTick(unchecked(start + 20));
            ulong secondHash = host.AuthorityStateHash;
            Assert.NotEqual(firstHash, secondHash);

            actor.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] = 0;
            actor.m_wStatusArrValue[2] = 0;
            actor.BuffSchedulerGreenPoisoningPoint = 0;
            host.Advance(unchecked(start + 40));
            Assert.Equal((ushort)3, actor.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH]);
            Assert.Equal((ushort)4, actor.m_wStatusArrValue[2]);
            Assert.Equal(2, actor.BuffSchedulerGreenPoisoningPoint);
        }
        finally
        {
            BuffSchedulerBridge.Uninstall(host);
        }
    }

    [Fact]
    public void AuthorityHydrationPreflightRejectsInvalidFacadeWithoutPartialWrites()
    {
        var options = new BuffSchedulerOptions(BuffSchedulerRolloutMode.Authority, 64, 32, 64, 20, 64);
        using var host = new CompactBuffSchedulerHost(options);
        BuffSchedulerBridge.Install(host);
        try
        {
            var first = new AnimalObject();
            var invalid = new AnimalObject();
            int start = HUtil32.GetTickCount();
            first.SetStatusTime(Grobal2.POISON_STONE, 5);
            invalid.SetStatusTime(Grobal2.STATE_TRANSPARENT, 6);
            host.CompleteAuthorityTick(start);

            first.m_wStatusTimeArr[Grobal2.POISON_STONE] = 1;
            invalid.m_wStatusTimeArr = new ushort[1];
            host.Advance(unchecked(start + 20));

            Assert.Equal(BuffSchedulerRolloutMode.Disabled, host.EffectiveMode);
            Assert.Equal("state-hydration-identity", host.Metrics.FallbackReason);
            Assert.Equal((ushort)1, first.m_wStatusTimeArr[Grobal2.POISON_STONE]);
        }
        finally
        {
            BuffSchedulerBridge.Uninstall(host);
        }
    }

    private static void InvokeAuthority(TBaseObject actor, uint due, int currentTick)
    {
        MethodInfo process = typeof(TBaseObject).GetMethod(
            "ProcessAuthorityBuffDue",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        process.Invoke(actor, new object[] { due, currentTick });
    }

    [Fact]
    public void EnvironmentBoundariesAndUnknownModeAreSafe()
    {
        string? oldMode = Environment.GetEnvironmentVariable("LYOMIR_BUFF_SCHEDULER_MODE");
        string? oldCapacity = Environment.GetEnvironmentVariable("LYOMIR_BUFF_SCHEDULER_CAPACITY");
        try
        {
            Environment.SetEnvironmentVariable("LYOMIR_BUFF_SCHEDULER_MODE", "unexpected");
            Environment.SetEnvironmentVariable("LYOMIR_BUFF_SCHEDULER_CAPACITY", "1");
            BuffSchedulerOptions options = BuffSchedulerOptions.FromEnvironment();

            Assert.Equal(BuffSchedulerRolloutMode.Disabled, options.Mode);
            Assert.Equal(262_144, options.Capacity);
        }
        finally
        {
            Environment.SetEnvironmentVariable("LYOMIR_BUFF_SCHEDULER_MODE", oldMode);
            Environment.SetEnvironmentVariable("LYOMIR_BUFF_SCHEDULER_CAPACITY", oldCapacity);
        }
    }
}
