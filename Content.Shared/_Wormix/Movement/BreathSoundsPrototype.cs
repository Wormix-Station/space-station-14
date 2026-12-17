// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Content.Shared.Chat.Prototypes;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype.Array;

namespace Content.Shared._Wormix.Movement;

/// <summary>
/// Breathing and heartbeat sounds for a set of voices.
/// </summary>
[Prototype]
public sealed partial class BreathSoundsPrototype : IPrototype, IInheritingPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <inheritdoc/>
    [ParentDataField(typeof(AbstractPrototypeIdArraySerializer<BreathSoundsPrototype>))]
    public string[]? Parents { get; private set; }

    /// <inheritdoc/>
    [AbstractDataField, NeverPushInheritance]
    public bool Abstract { get; private set; }

    [DataField, NeverPushInheritance]
    public HashSet<ProtoId<EmoteSoundsPrototype>> Voices = new();

    [DataField, AlwaysPushInheritance]
    public Dictionary<BreathStage, SoundSpecifier> Breathing = new();

    [DataField]
    public SoundSpecifier? Heartbeat;

    [DataField]
    public SoundSpecifier? Recovered;


    [DataField("params")]
    public AudioParams? GeneralParams;
}
