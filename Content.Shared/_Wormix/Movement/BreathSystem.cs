// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Content.Shared.Buckle.Components;
using Content.Shared.Chat.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Humanoid;
using Content.Shared.Movement.Components;
using Content.Shared.Standing;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Shared._Wormix.Movement;

/// <summary>
/// Spends and recovers breath by pace and sets the breath stage. Server only.
/// </summary>
public sealed partial class BreathSystem : EntitySystem
{
    public const float MaxBreath = 100f;

    /// <summary>Pace where breath neither drains nor recovers.</summary>
    private const float NeutralPace = 4.5f;

    /// <summary>Recovery per second per pace below neutral.</summary>
    private const float RecoverK = 1.5f;

    /// <summary>Recovery per second when not moving.</summary>
    private const float RestRecovery = 6f;

    /// <summary>Drain per second per squared pace above neutral.</summary>
    private const float DrainK = 1.2f;

    /// <summary>Stamina damage per second per squared pace above neutral, with no breath.</summary>
    private const float OverexertionK = 2.5f;

    /// <summary>Seconds between overexertion stamina hits.</summary>
    private const float OverexertionInterval = 1f;

    /// <summary>Rest recovery multiplier while sitting.</summary>
    private const float SittingMultiplier = 1.3f;

    /// <summary>Rest recovery multiplier while lying.</summary>
    private const float LyingMultiplier = 1.6f;

    private const float QuickenedThreshold = 70f;

    private const float WheezingThreshold = 15f;

    private const float Hysteresis = 5f;

    /// <summary>Seconds of recovering before heavy breathing.</summary>
    private const float HeavyDelay = 1.5f;

    /// <summary>Seconds between breath updates.</summary>
    private const float UpdateInterval = 0.25f;

    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private StandingStateSystem _standing = default!;
    [Dependency] private EntityQuery<InputMoverComponent> _moverQuery = default!;
    [Dependency] private EntityQuery<BuckleComponent> _buckleQuery = default!;

    [Dependency] private IPrototypeManager _proto = default!;

    private float _accumulator;

    /// <summary>Sound set for each voice.</summary>
    private readonly Dictionary<ProtoId<EmoteSoundsPrototype>, ProtoId<BreathSoundsPrototype>> _setsByVoice = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BreathComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<BreathComponent, VoiceChangedEvent>(OnVoiceChanged);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);

        BuildVoiceMap();
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<BreathSoundsPrototype>())
            BuildVoiceMap();
    }

    private void BuildVoiceMap()
    {
        _setsByVoice.Clear();

        foreach (var set in _proto.EnumeratePrototypes<BreathSoundsPrototype>())
        {
            foreach (var voice in set.Voices)
            {
                if (!_setsByVoice.TryAdd(voice, set.ID))
                    Log.Error($"Voice {voice} is listed in two breath sound sets: {_setsByVoice[voice]} and {set.ID}. Using {_setsByVoice[voice]}.");
            }
        }
    }

    private void OnMapInit(Entity<BreathComponent> ent, ref MapInitEvent args)
    {
        LoadSounds(ent, CompOrNull<HumanoidProfileComponent>(ent)?.Voice);
    }

    // Raised when the profile is applied and when the voice changes.
    private void OnVoiceChanged(Entity<BreathComponent> ent, ref VoiceChangedEvent args)
    {
        LoadSounds(ent, args.NewVoice);
    }

    private void LoadSounds(Entity<BreathComponent> ent, ProtoId<EmoteSoundsPrototype>? voice)
    {
        var sounds = voice is { } v && _setsByVoice.TryGetValue(v, out var set)
            ? set
            : ent.Comp.DefaultSounds;

        if (ent.Comp.Sounds == sounds)
            return;

        ent.Comp.Sounds = sounds;
        Dirty(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        _accumulator += frameTime;
        if (_accumulator < UpdateInterval)
            return;

        var dt = _accumulator;
        _accumulator = 0f;

        var query = EntityQueryEnumerator<BreathComponent, PaceComponent>();
        while (query.MoveNext(out var uid, out var breath, out var pace))
        {
            var rate = GetRate((uid, breath), pace.CurrentPace);
            var newBreath = breath.Breath + rate * dt;

            if (newBreath < 0f)
                Overexert(breath, pace.CurrentPace, -newBreath / -rate);

            ApplyOverexertion((uid, breath), dt);

            breath.Breath = Math.Clamp(newBreath, 0f, MaxBreath);

            UpdateStage((uid, breath), rate, dt);
        }
    }

    private static void Overexert(BreathComponent breath, float pace, float overTime)
    {
        var over = pace - NeutralPace;
        breath.PendingOverexertion += OverexertionK * over * over * overTime;
    }

    /// <summary>
    /// Deals the accumulated overexertion damage once per interval.
    /// </summary>
    private void ApplyOverexertion(Entity<BreathComponent> ent, float dt)
    {
        if (ent.Comp.PendingOverexertion <= 0f)
        {
            ent.Comp.OverexertionTimer = 0f;
            return;
        }

        ent.Comp.OverexertionTimer += dt;
        if (ent.Comp.OverexertionTimer < OverexertionInterval)
            return;

        _stamina.TakeStaminaDamage(ent, ent.Comp.PendingOverexertion, visual: false);
        ent.Comp.PendingOverexertion = 0f;
        ent.Comp.OverexertionTimer = 0f;
    }

    private float GetRate(Entity<BreathComponent> ent, float pace)
    {
        var moving = _moverQuery.TryComp(ent, out var mover) && mover.HasDirectionalMovement;

        if (!moving)
            return RestRecovery * GetPostureMultiplier(ent) * ent.Comp.RecoveryMultiplier;

        if (pace <= NeutralPace)
            return RecoverK * (NeutralPace - pace) * ent.Comp.RecoveryMultiplier;

        var over = pace - NeutralPace;
        return -DrainK * over * over * ent.Comp.DrainMultiplier;
    }

    private float GetPostureMultiplier(EntityUid uid)
    {
        if (_standing.IsDown(uid))
            return LyingMultiplier;

        if (_buckleQuery.TryComp(uid, out var buckle) && buckle.Buckled)
            return SittingMultiplier;

        return 1f;
    }

    private void UpdateStage(Entity<BreathComponent> ent, float rate, float dt)
    {
        // Any drain resets it.
        ent.Comp.RecoveringTime = rate < 0f ? 0f : ent.Comp.RecoveringTime + dt;

        var newStage = GetStage(ent.Comp);
        if (newStage == ent.Comp.Stage)
            return;

        var oldStage = ent.Comp.Stage;
        ent.Comp.Stage = newStage;
        Dirty(ent);

        var ev = new BreathStageChangedEvent(oldStage, newStage);
        RaiseLocalEvent(ent, ref ev);
    }

    /// <summary>
    /// Picks the stage from breath left and whether it's recovering.
    /// </summary>
    internal static BreathStage GetStage(BreathComponent comp)
    {
        var current = comp.Stage;

        var normalThreshold = current == BreathStage.Normal ? QuickenedThreshold : QuickenedThreshold + Hysteresis;
        if (comp.Breath > normalThreshold)
            return BreathStage.Normal;

        if (comp.RecoveringTime >= HeavyDelay)
            return BreathStage.Heavy;

        if (current == BreathStage.Heavy && comp.RecoveringTime > 0f)
            return BreathStage.Heavy;

        var wheezingThreshold = current == BreathStage.Wheezing ? WheezingThreshold + Hysteresis : WheezingThreshold;
        return comp.Breath <= wheezingThreshold ? BreathStage.Wheezing : BreathStage.Quickened;
    }
}
