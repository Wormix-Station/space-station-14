// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Content.Shared._Wormix.Movement;
using Robust.Client.Player;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._Wormix.Movement;

/// <summary>
/// Plays breathing of nearby entities and the local heartbeat.
/// </summary>
public sealed partial class BreathSoundSystem : EntitySystem
{
    /// <summary>Silence after each breath, in seconds.</summary>
    private static readonly Dictionary<BreathStage, float> BreathGaps = new()
    {
        [BreathStage.Quickened] = 0.1f,
        [BreathStage.Heavy] = 0.6f,
        [BreathStage.Wheezing] = 0.05f,
    };

    /// <summary>Heartbeat playback speed per stage.</summary>
    private static readonly Dictionary<BreathStage, float> HeartbeatPitch = new()
    {
        [BreathStage.Quickened] = 1.1f,
        [BreathStage.Heavy] = 1.0f,
        [BreathStage.Wheezing] = 1.3f,
    };

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        var now = _timing.RealTime;
        var local = _player.LocalEntity;

        var query = EntityQueryEnumerator<BreathComponent>();
        while (query.MoveNext(out var uid, out var breath))
        {
            if (!_proto.TryIndex(breath.Sounds, out var sounds))
                continue;

            if (breath.Stage != breath.LastPlayedStage)
                OnStageChanged((uid, breath), sounds);

            if (breath.Stage == BreathStage.Normal)
                continue;

            if (now >= breath.NextBreathSound)
                PlayBreath((uid, breath), sounds, now);

            if (uid == local && now >= breath.NextHeartbeat)
                PlayHeartbeat(breath, sounds, now);
        }
    }

    private void OnStageChanged(Entity<BreathComponent> ent, BreathSoundsPrototype sounds)
    {
        var old = ent.Comp.LastPlayedStage;
        ent.Comp.LastPlayedStage = ent.Comp.Stage;

        if (ent.Comp.Stage == BreathStage.Normal && old is BreathStage.Heavy or BreathStage.Wheezing)
            _audio.PlayEntity(sounds.Recovered, Filter.Local(), ent, false, sounds.GeneralParams);
    }

    private void PlayBreath(Entity<BreathComponent> ent, BreathSoundsPrototype sounds, TimeSpan now)
    {
        if (!sounds.Breathing.TryGetValue(ent.Comp.Stage, out var sound))
        {
            ent.Comp.NextBreathSound = now + TimeSpan.FromSeconds(1);
            return;
        }

        var resolved = _audio.ResolveSound(sound);
        var gap = TimeSpan.FromSeconds(BreathGaps[ent.Comp.Stage]);
        ent.Comp.NextBreathSound = now + _audio.GetAudioLength(resolved) + gap;

        _audio.PlayEntity(resolved, Filter.Local(), ent, false, sounds.GeneralParams ?? sound.Params);
    }

    private void PlayHeartbeat(BreathComponent breath, BreathSoundsPrototype sounds, TimeSpan now)
    {
        if (sounds.Heartbeat is not { } sound)
        {
            breath.NextHeartbeat = now + TimeSpan.FromSeconds(1);
            return;
        }

        var resolved = _audio.ResolveSound(sound);
        var pitch = HeartbeatPitch[breath.Stage];

        breath.NextHeartbeat = now + _audio.GetAudioLength(resolved) / pitch;

        _audio.PlayGlobal(resolved, Filter.Local(), false, sound.Params.WithPitchScale(pitch));
    }
}
