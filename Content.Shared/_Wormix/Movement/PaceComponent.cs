// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared._Wormix.Movement;

/// <summary>
/// Smooth movement pace instead of the walk/run toggle. Values are in baseline humanoid speed.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class PaceComponent : Component
{
    // Only the controlling player predicts pace; others see movement through the transform.
    public override bool SendOnlyToOwner => true;

    /// <summary>Pace the entity is moving at now.</summary>
    [ViewVariables, AutoNetworkedField]
    public float CurrentPace = 0f;

    /// <summary>When the current pace was last updated.</summary>
    [ViewVariables, AutoNetworkedField]
    public TimeSpan LastPaceUpdate = TimeSpan.Zero;

    /// <summary>Smoothed movement direction. Zero when stopped.</summary>
    [ViewVariables, AutoNetworkedField]
    public Vector2 Heading = Vector2.Zero;

    /// <summary>Speed the mover set on the last step.</summary>
    [ViewVariables, AutoNetworkedField]
    public float LastMoveSpeed;

    [DataField, AutoNetworkedField]
    public float TargetPace = 3f;

    /// <summary>Slowest selectable pace.</summary>
    [DataField, AutoNetworkedField]
    public float MinPace = 1.5f;

    /// <summary>Fastest selectable pace.</summary>
    [DataField, AutoNetworkedField]
    public float MaxPace = 7f;

    /// <summary>Acceleration multiplier.</summary>
    [DataField, AutoNetworkedField]
    public float AccelerationMultiplier = 1f;

    /// <summary>Multiplier for the sharp-turn pace penalty (per-race tuning).</summary>
    [DataField]
    public float TurnPenaltyMultiplier = 1f;
}
