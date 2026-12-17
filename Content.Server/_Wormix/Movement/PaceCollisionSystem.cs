// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using System.Numerics;
using Content.Shared._Wormix.Movement;
using Content.Shared.Damage.Systems;
using Content.Shared.Gravity;
using Content.Shared.Popups;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Server._Wormix.Movement;

/// <summary>
/// Running into someone at high pace: stamina damage to both, a chance for each to fall.
/// </summary>
/// <remarks>
/// Mobs don't collide in physics, so bumps are found with a lookup.
/// </remarks>
public sealed partial class PaceCollisionSystem : EntitySystem
{
    /// <summary>Minimum pace for a bump.</summary>
    private const float MinCollisionPace = 6f;

    /// <summary>Pace with the highest fall chance.</summary>
    private const float FullCollisionPace = 7f;

    /// <summary>Highest fall chance, rolled for each.</summary>
    private const float MaxFallChance = 0.5f;

    /// <summary>Stamina damage to both.</summary>
    private const float BumpStaminaDamage = 20f;

    /// <summary>Knockdown time on a fall.</summary>
    private static readonly TimeSpan FallTime = TimeSpan.FromSeconds(2);

    /// <summary>Search radius around the runner.</summary>
    private const float BumpRange = 0.4f;

    /// <summary>Min dot with the heading (~60°).</summary>
    private const float MinFrontDot = 0.5f;

    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private PaceSystem _pace = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private StandingStateSystem _standing = default!;
    [Dependency] private SharedGravitySystem _gravity = default!;

    // Reused to avoid allocations.
    private readonly HashSet<Entity<StandingStateComponent>> _nearby = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<PaceComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var pace, out var xform))
        {
            if (pace.CurrentPace < MinCollisionPace || pace.Heading == Vector2.Zero)
                continue;

            // Bumping needs both to stand on something; skip weightless drifters.
            if (_gravity.IsWeightless(uid))
                continue;

            if (FindBumped(uid, pace.Heading, xform) is not { } target)
                continue;

            Bump((uid, pace), target);
        }
    }

    private EntityUid? FindBumped(EntityUid runner, Vector2 heading, TransformComponent xform)
    {
        var runnerPos = _transform.GetWorldPosition(xform);

        _nearby.Clear();
        _lookup.GetEntitiesInRange(xform.Coordinates, BumpRange, _nearby);

        foreach (var (other, standing) in _nearby)
        {
            // Lying people are skipped.
            if (other == runner || !standing.Standing)
                continue;

            var toOther = _transform.GetWorldPosition(other) - runnerPos;
            if (toOther.LengthSquared() < 1e-6f)
                continue;

            // Only in front.
            if (Vector2.Dot(Vector2.Normalize(toOther), heading) < MinFrontDot)
                continue;

            return other;
        }

        return null;
    }

    private void Bump(Entity<PaceComponent> runner, EntityUid target)
    {
        var t = Math.Clamp((runner.Comp.CurrentPace - MinCollisionPace) / (FullCollisionPace - MinCollisionPace), 0f, 1f);
        var chance = MaxFallChance * t * t;

        _pace.ResetToWalk(runner);

        _stamina.TakeStaminaDamage(target, BumpStaminaDamage, source: runner);
        _stamina.TakeStaminaDamage(runner, BumpStaminaDamage, source: target);

        // Separate rolls.
        if (_random.Prob(chance))
            _stun.TryKnockdown(target, FallTime);

        if (_random.Prob(chance))
            _stun.TryKnockdown(runner.Owner, FallTime);

        _popup.PopupEntity(
            Loc.GetString("pace-bump-others", ("runner", runner.Owner), ("target", target)),
            target,
            Filter.PvsExcept(runner),
            true,
            PopupType.MediumCaution);

        _popup.PopupEntity(Loc.GetString("pace-bump-runner", ("target", target)), runner, runner, PopupType.MediumCaution);
    }
}
