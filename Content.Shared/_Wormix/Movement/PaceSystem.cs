// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using System.Numerics;
using Content.Shared.Alert;
using Content.Shared.Movement.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Shared._Wormix.Movement;

/// <summary>
/// Pace: smooth player-chosen speed instead of the walk/run toggle.
/// </summary>
/// <remarks>
/// The player sets the target pace; the current pace catches up to it while moving.
/// </remarks>
public sealed partial class PaceSystem : EntitySystem
{
    private const float ReferenceWalkSpeed = MovementSpeedModifierComponent.DefaultBaseWalkSpeed;
    private const float ReferenceSprintSpeed = MovementSpeedModifierComponent.DefaultBaseSprintSpeed;

    /// <summary>Pace you get instantly when stepping off.</summary>
    private const float StartPace = 2.5f;

    /// <summary>Acceleration at zero pace.</summary>
    private const float AccelA = 4f;

    /// <summary>Minimum acceleration, at any pace.</summary>
    private const float AccelFloor = 0.2f;

    /// <summary>Pace lost per second when slowing to a lower target.</summary>
    private const float Decel = 6f;

    /// <summary>Pace lost per second while standing still.</summary>
    private const float StopDecel = 10f;

    /// <summary>Heading smoothing time, in seconds.</summary>
    private const float HeadingSmoothingTime = 0.15f;

    /// <summary>
    /// Calibration rate for the per-tick turn penalty: the integral of t*t over an instant 90 degree
    /// turn arc is ~0.05, so this factor restores parity with the old one-shot penalty (~0.25).
    /// </summary>
    private const float TurnPenaltyRate = 5f;

    /// <summary>
    /// Per-tick cap on the turn penalty as a fraction of the pace excess. Sharp turns would otherwise
    /// dump up to ~55% of the excess in a single frame and feel like a rubber-band kickback.
    /// </summary>
    private const float MaxTurnPenaltyRatePerSecond = 1.5f;

    /// <summary>Turns up to this angle are free.</summary>
    private const float FreeTurnAngle = 45f;

    /// <summary>Turns of this angle or more drop pace to a walk.</summary>
    private const float FullPenaltyTurnAngle = 135f;

    /// <summary>Kept speed share at or above which a bump is free.</summary>
    private const float FreeCollisionKeptSpeed = 0.65f;

    /// <summary>Kept speed share at or below which pace drops to a walk.</summary>
    private const float FullCollisionKeptSpeed = 0.2f;

    private const float MinCollisionCheckSpeed = 0.5f;

    private static readonly ProtoId<AlertPrototype> PaceAlert = "Pace";

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private EntityQuery<PaceComponent> _paceQuery = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PaceComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<PaceComponent, ComponentShutdown>(OnShutdown);

        SubscribeAllEvent<RequestPaceChangeEvent>(OnRequestPaceChange);
    }

    private void OnRequestPaceChange(RequestPaceChangeEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } uid)
            return;

        if (!_paceQuery.TryComp(uid, out var pace))
            return;

        if (!float.IsFinite(msg.TargetPace))
            return;

        SetTargetPace((uid, pace), msg.TargetPace);
    }

    public void SetTargetPace(Entity<PaceComponent> ent, float targetPace)
    {
        var value = MathF.Round(Math.Clamp(targetPace, ent.Comp.MinPace, ent.Comp.MaxPace), 2);

        if (MathHelper.CloseTo(ent.Comp.TargetPace, value))
            return;

        ent.Comp.TargetPace = value;
        Dirty(ent);

        UpdateAlert(ent);
    }

    private void UpdateAlert(Entity<PaceComponent> ent)
    {
        _alerts.ShowAlert(ent.Owner, PaceAlert, GetAlertSeverity(ent.Comp.TargetPace));
    }

    internal static short GetAlertSeverity(float pace)
    {
        if (pace <= 2f)
            return 1;

        if (pace <= 3f)
            return 2;

        if (pace <= 4f)
            return 3;

        if (pace <= 5f)
            return 4;

        return 5;
    }

    private void OnShutdown(Entity<PaceComponent> ent, ref ComponentShutdown args)
    {
        _alerts.ClearAlert(ent.Owner, PaceAlert);
    }

    private void OnMapInit(Entity<PaceComponent> ent, ref MapInitEvent args)
    {
        var comp = ent.Comp;

        if (comp.MinPace > comp.MaxPace)
        {
            Log.Error($"{ToPrettyString(ent)} has {nameof(comp.MinPace)} ({comp.MinPace}) greater than {nameof(comp.MaxPace)} ({comp.MaxPace}), swapping them. Fix the prototype.");
            (comp.MinPace, comp.MaxPace) = (comp.MaxPace, comp.MinPace);
        }

        comp.TargetPace = MathF.Round(Math.Clamp(comp.TargetPace, comp.MinPace, comp.MaxPace), 2);
        Dirty(ent);

        UpdateAlert(ent);
    }

    public bool HasPace(EntityUid uid)
    {
        return _paceQuery.HasComp(uid);
    }

    /// <summary>True when the current pace exceeds the reference sprint speed (louder, sparser footsteps).</summary>
    public bool IsPaceSprint(EntityUid uid)
    {
        return _paceQuery.TryComp(uid, out var pace) && pace.CurrentPace > ReferenceSprintSpeed;
    }

    public bool TryUpdatePace(EntityUid uid, Vector2 moveDirection, float actualSpeed, float frameTime, MovementSpeedModifierComponent? modifier, out float speed)
    {
        if (!_paceQuery.TryComp(uid, out var pace))
        {
            speed = 0f;
            return false;
        }

        if (_timing.InSimulation)
            UpdatePace((uid, pace), moveDirection, actualSpeed, frameTime);

        speed = GetSpeed(pace.CurrentPace, modifier);
        return true;
    }

    public void ResetToWalk(Entity<PaceComponent> ent)
    {
        if (ent.Comp.CurrentPace <= StartPace)
            return;

        ent.Comp.CurrentPace = StartPace;
        // Client predicts pace locally; without this dirty it keeps sprinting after a server-side bump reset.
        Dirty(ent);
    }

    public void RecordMoveSpeed(EntityUid uid, float speed)
    {
        if (!_timing.InSimulation || !_paceQuery.TryComp(uid, out var pace))
            return;

        if (MathHelper.CloseTo(pace.LastMoveSpeed, speed))
            return;

        pace.LastMoveSpeed = speed;
        Dirty(uid, pace);
    }

    private void UpdatePace(Entity<PaceComponent> ent, Vector2 moveDirection, float actualSpeed, float frameTime)
    {
        var comp = ent.Comp;
        var moving = moveDirection != Vector2.Zero;

        if (!moving && comp.CurrentPace <= 0f)
            return;

        var now = _timing.CurTime;
        var pace = comp.CurrentPace;

        var skipped = (float) (now - comp.LastPaceUpdate - _timing.TickPeriod).TotalSeconds;
        if (skipped > 0f)
            pace = Math.Max(pace - StopDecel * skipped, 0f);

        if (!moving)
        {
            pace = Math.Max(pace - StopDecel * frameTime, 0f);

            if (pace <= 0f)
            {
                comp.Heading = Vector2.Zero;
            }
        }
        else
        {
            pace = ApplyTurn(comp, pace, moveDirection, frameTime, out var turnT);
            pace = ApplyCollision(comp, pace, actualSpeed, turnT);

            var target = comp.TargetPace;

            pace = Math.Max(pace, Math.Min(target, StartPace));

            if (pace < target)
                pace = Math.Min(pace + GetAcceleration(comp, pace) * frameTime, target);
            else if (pace > target)
                pace = Math.Max(pace - Decel * frameTime, target);
        }

        comp.CurrentPace = pace;
        comp.LastPaceUpdate = now;

        // Without this the client never rolls pace back and re-applies it on every replayed tick.
        Dirty(ent);
    }

    private static float ApplyTurn(PaceComponent comp, float pace, Vector2 moveDirection, float frameTime, out float turnT)
    {
        var dir = Vector2.Normalize(moveDirection);

        if (comp.Heading == Vector2.Zero)
        {
            comp.Heading = dir;
            turnT = 0f;
            return pace;
        }

        // Penalty follows the smoothed heading: zero while running straight, strongest on sharp turns.
        var cos = Math.Clamp(Vector2.Dot(comp.Heading, dir), -1f, 1f);
        var angle = MathHelper.RadiansToDegrees(MathF.Acos(cos));

        turnT = Math.Clamp((angle - FreeTurnAngle) / (FullPenaltyTurnAngle - FreeTurnAngle), 0f, 1f);
        var t = turnT;

        // frameTime/HeadingSmoothingTime * TurnPenaltyRate keeps the total slowdown over a turn arc close to the old one-shot penalty.
        if (pace > StartPace)
        {
            var excess = pace - StartPace;
            var penalty = excess * t * t * comp.TurnPenaltyMultiplier * TurnPenaltyRate * (frameTime / HeadingSmoothingTime);
            // Rate-based cap keeps sharp turns from dumping speed in a single frame, regardless of tick rate.
            pace -= Math.Min(penalty, excess * MaxTurnPenaltyRatePerSecond * frameTime);
        }

        var alpha = 1f - MathF.Exp(-frameTime / HeadingSmoothingTime);
        var heading = Vector2.Lerp(comp.Heading, dir, alpha);

        comp.Heading = heading.LengthSquared() > 1e-6f ? Vector2.Normalize(heading) : dir;

        return pace;
    }

    private static float ApplyCollision(PaceComponent comp, float pace, float actualSpeed, float turnT)
    {
        // While turning, the velocity dip comes from friction realigning to the new direction, not from an obstacle.
        if (turnT > 0f || comp.LastMoveSpeed < MinCollisionCheckSpeed)
            return pace;

        var kept = actualSpeed / comp.LastMoveSpeed;

        var t = Math.Clamp((FreeCollisionKeptSpeed - kept) / (FreeCollisionKeptSpeed - FullCollisionKeptSpeed), 0f, 1f);

        if (pace > StartPace)
            pace -= (pace - StartPace) * t * t;

        return pace;
    }

    private static float GetAcceleration(PaceComponent comp, float pace)
    {
        var ratio = Math.Min(pace / comp.MaxPace, 1f);
        return (AccelA * (1f - ratio * ratio) + AccelFloor) * comp.AccelerationMultiplier;
    }

    public static float GetSpeed(float pace, MovementSpeedModifierComponent? modifier)
    {
        if (modifier == null)
            return pace;

        var walkScale = modifier.CurrentWalkSpeed / ReferenceWalkSpeed;
        var sprintScale = modifier.CurrentSprintSpeed / ReferenceSprintSpeed;

        var sprintFraction = Math.Clamp(
            (pace - ReferenceWalkSpeed) / (ReferenceSprintSpeed - ReferenceWalkSpeed),
            0f,
            1f);

        return pace * MathHelper.Lerp(walkScale, sprintScale, sprintFraction);
    }
}
