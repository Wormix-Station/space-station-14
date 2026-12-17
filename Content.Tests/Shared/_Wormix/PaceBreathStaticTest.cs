// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Content.Shared.Movement.Components;
using Content.Shared._Wormix.Movement;
using NUnit.Framework;
using static Content.Shared._Wormix.Movement.PaceSystem;
using static Content.Shared._Wormix.Movement.BreathSystem;

namespace Content.Tests.Shared._Wormix;

public sealed class PaceBreathStaticTest
{
    private const float Within = 0.0001f;

    // GetSpeed

    [Test]
    public void GetSpeedZeroPaceIsZero()
    {
        Assert.That(GetSpeed(0f, null), Is.EqualTo(0f).Within(Within));
    }

    [Test]
    public void GetSpeedWithoutModifierPassesPaceThrough()
    {
        Assert.That(GetSpeed(3.7f, null), Is.EqualTo(3.7f).Within(Within));
    }

    [Test]
    public void GetSpeedIsMonotonicInPace()
    {
        var modifier = MakeModifier(walkMod: 0.5f, sprintMod: 2f);

        Assert.That(GetSpeed(2.5f, modifier), Is.LessThan(GetSpeed(4.5f, modifier)));
        Assert.That(GetSpeed(4.5f, modifier), Is.LessThan(GetSpeed(7f, modifier)));
    }

    [Test]
    public void GetSpeedInterpolatesWalkAndSprintScales()
    {
        // Reference speeds are 2.5 walk / 4.5 sprint, so the interpolation spans that range.
        // Unit scales pass the pace through unchanged.
        Assert.That(GetSpeed(3.5f, MakeModifier(walkMod: 1f, sprintMod: 1f)), Is.EqualTo(3.5f).Within(Within));

        // walkScale = 0.5 * 2.5 / 2.5 = 0.5, sprintScale = 2 * 4.5 / 4.5 = 2,
        // sprintFraction = (3.5 - 2.5) / (4.5 - 2.5) = 0.5
        // -> lerp(0.5, 2, 0.5) = 1.25 -> 3.5 * 1.25 = 4.375
        var modifier = MakeModifier(walkMod: 0.5f, sprintMod: 2f);

        Assert.That(GetSpeed(3.5f, modifier), Is.EqualTo(4.375f).Within(Within));

        // Past ReferenceSprintSpeed the fraction is clamped to the sprint scale.
        Assert.That(GetSpeed(7f, modifier), Is.EqualTo(14f).Within(Within));
    }

    private static MovementSpeedModifierComponent MakeModifier(float walkMod, float sprintMod)
    {
        var modifier = new MovementSpeedModifierComponent();

        // Walk/sprint modifiers are write-locked to MovementSpeedModifierSystem by [Access] (RS2008),
        // so tests set them through reflection, like other repo tests do for locked members.
        // shortcut: reflection write, replace with a system-driven test if Access rules change
        var type = typeof(MovementSpeedModifierComponent);
        var walkField = type.GetField(nameof(MovementSpeedModifierComponent.WalkSpeedModifier));
        var sprintField = type.GetField(nameof(MovementSpeedModifierComponent.SprintSpeedModifier));

        Assert.That(walkField, Is.Not.Null);
        Assert.That(sprintField, Is.Not.Null);

        walkField.SetValue(modifier, walkMod);
        sprintField.SetValue(modifier, sprintMod);

        return modifier;
    }

    // GetAlertSeverity

    [Test]
    public void GetAlertSeveritySpansFullRange()
    {
        Assert.That(GetAlertSeverity(0f), Is.EqualTo((short) 1));
        Assert.That(GetAlertSeverity(7f), Is.EqualTo((short) 5));
    }

    [Test]
    public void GetAlertSeverityMatchesPaceBands()
    {
        Assert.That(GetAlertSeverity(2f), Is.EqualTo((short) 1));
        Assert.That(GetAlertSeverity(2.5f), Is.EqualTo((short) 2));
        Assert.That(GetAlertSeverity(3f), Is.EqualTo((short) 2));
        Assert.That(GetAlertSeverity(3.5f), Is.EqualTo((short) 3));
        Assert.That(GetAlertSeverity(4f), Is.EqualTo((short) 3));
        Assert.That(GetAlertSeverity(4.5f), Is.EqualTo((short) 4));
        Assert.That(GetAlertSeverity(5f), Is.EqualTo((short) 4));
        Assert.That(GetAlertSeverity(5.5f), Is.EqualTo((short) 5));
    }

    [Test]
    public void GetAlertSeverityNeverDecreasesWithPace()
    {
        var previous = GetAlertSeverity(0f);

        for (var pace = 0.5f; pace <= 7f; pace += 0.5f)
        {
            var severity = GetAlertSeverity(pace);

            Assert.That(severity, Is.GreaterThanOrEqualTo(previous), $"severity dropped at pace {pace}");

            previous = severity;
        }
    }

    // GetStage

    [Test]
    public void GetStageNormalWithHysteresisUpward()
    {
        // Fresh component: full breath -> normal.
        Assert.That(GetStage(new BreathComponent()), Is.EqualTo(BreathStage.Normal));

        // At exactly QuickenedThreshold (70) the stage is not normal yet...
        Assert.That(GetStage(MakeBreath(BreathStage.Normal, 70f)), Is.EqualTo(BreathStage.Quickened));

        // ...and with Quickened already set, hysteresis (+5) must be exceeded to recover.
        Assert.That(GetStage(MakeBreath(BreathStage.Quickened, 74f)), Is.EqualTo(BreathStage.Quickened));
        Assert.That(GetStage(MakeBreath(BreathStage.Quickened, 76f)), Is.EqualTo(BreathStage.Normal));
    }

    [Test]
    public void GetStageQuickenedAndWheezingWithHysteresisDownward()
    {
        // Between thresholds -> quickened.
        Assert.That(GetStage(MakeBreath(BreathStage.Normal, 50f)), Is.EqualTo(BreathStage.Quickened));

        // At WheezingThreshold (15) or below -> wheezing.
        Assert.That(GetStage(MakeBreath(BreathStage.Normal, 15f)), Is.EqualTo(BreathStage.Wheezing));
        Assert.That(GetStage(MakeBreath(BreathStage.Normal, 10f)), Is.EqualTo(BreathStage.Wheezing));

        // Wheezing holds up to WheezingThreshold + Hysteresis (20).
        Assert.That(GetStage(MakeBreath(BreathStage.Wheezing, 18f)), Is.EqualTo(BreathStage.Wheezing));
        Assert.That(GetStage(MakeBreath(BreathStage.Wheezing, 22f)), Is.EqualTo(BreathStage.Quickened));
    }

    [Test]
    public void GetStageHeavyWhileRecovering()
    {
        // Recovering for HeavyDelay (1.5s) or longer -> heavy.
        Assert.That(GetStage(MakeBreath(BreathStage.Normal, 50f, recoveringTime: 1.5f)), Is.EqualTo(BreathStage.Heavy));

        // Heavy holds while any recovery time is left.
        Assert.That(GetStage(MakeBreath(BreathStage.Heavy, 50f, recoveringTime: 0.5f)), Is.EqualTo(BreathStage.Heavy));

        // No recovery time left -> back to quickened while below the normal threshold.
        Assert.That(GetStage(MakeBreath(BreathStage.Heavy, 50f, recoveringTime: 0f)), Is.EqualTo(BreathStage.Quickened));
    }

    private static BreathComponent MakeBreath(BreathStage stage, float breath, float recoveringTime = 0f)
    {
        return new BreathComponent
        {
            Stage = stage,
            Breath = breath,
            RecoveringTime = recoveringTime,
        };
    }
}
