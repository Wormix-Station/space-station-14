// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.Movement;

/// <summary>
/// Hidden breath resource: spent by running, recovered by walking or resting.
/// </summary>
/// <remarks>
/// Only <see cref="Stage"/> is networked.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BreathComponent : Component
{
    /// <summary>Current breath, 0 to <see cref="BreathSystem.MaxBreath"/>.</summary>
    [ViewVariables]
    public float Breath = BreathSystem.MaxBreath;

    /// <summary>How out of breath the entity is.</summary>
    [ViewVariables, AutoNetworkedField]
    public BreathStage Stage = BreathStage.Normal;

    /// <summary>Seconds of recovering without a break. Server only.</summary>
    [ViewVariables]
    public float RecoveringTime;

    /// <summary>Overexertion stamina damage waiting to be dealt. Server only.</summary>
    [ViewVariables]
    public float PendingOverexertion;

    /// <summary>Seconds since overexertion damage started accumulating. Server only.</summary>
    [ViewVariables]
    public float OverexertionTimer;

    /// <summary>Breath drain multiplier.</summary>
    [DataField]
    public float DrainMultiplier = 1f;

    /// <summary>Breath recovery multiplier.</summary>
    [DataField]
    public float RecoveryMultiplier = 1f;

    /// <summary>Sound set used when the voice isn't in any set.</summary>
    [DataField]
    public ProtoId<BreathSoundsPrototype>? DefaultSounds = "BreathDefault";

    /// <summary>Sound set picked by voice.</summary>
    [ViewVariables, AutoNetworkedField]
    public ProtoId<BreathSoundsPrototype>? Sounds;

    // Client only, not networked.

    /// <summary>Stage the client last played sounds for.</summary>
    [ViewVariables]
    public BreathStage LastPlayedStage = BreathStage.Normal;

    /// <summary>When the next breath sound plays.</summary>
    [ViewVariables]
    public TimeSpan NextBreathSound;

    /// <summary>When the next heartbeat plays.</summary>
    [ViewVariables]
    public TimeSpan NextHeartbeat;
}

/// <summary>
/// How an entity is breathing.
/// </summary>
[Serializable, NetSerializable]
public enum BreathStage : byte
{
    /// <summary>Normal breathing, no sound.</summary>
    Normal,

    /// <summary>Running, spending breath.</summary>
    Quickened,

    /// <summary>Stopped, catching breath.</summary>
    Heavy,

    /// <summary>Running with almost no breath left.</summary>
    Wheezing,
}

/// <summary>
/// Raised when the <see cref="BreathStage"/> changes.
/// </summary>
[ByRefEvent]
public readonly record struct BreathStageChangedEvent(BreathStage OldStage, BreathStage NewStage);
