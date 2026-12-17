// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Content.Shared._Wormix.CCVar;
using Content.Shared._Wormix.Input;
using Content.Shared._Wormix.Movement;
using Robust.Client.GameObjects;
using Robust.Client.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Timing;

namespace Content.Client._Wormix.Movement;

/// <summary>
/// Changes pace with the mouse wheel while <see cref="WormixKeyFunctions.PaceModifier"/> is held.
/// Double-tap the walk key toggles walking: sharp reset to walk pace and back.
/// </summary>
public sealed partial class PaceInputSystem : EntitySystem
{
    private static readonly TimeSpan StreakWindow = TimeSpan.FromSeconds(0.15);

    private const float StreakGrowth = 0.5f;

    private const float MaxStepMultiplier = 5f;

    private static readonly TimeSpan WalkTapWindow = TimeSpan.FromSeconds(0.3);

    private const float WalkPace = 1.5f;

    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private InputSystem _input = default!;
    [Dependency] private EntityQuery<PaceComponent> _paceQuery = default!;

    private float _baseStep;

    private TimeSpan _lastNotchTime;
    private int _streak;
    private int _lastDirection;

    private TimeSpan? _lastWalkTapTime;
    private BoundKeyState? _walkPrevState;
    private EntityUid? _lastLocalEntity;
    private bool _walkMode;
    private float _savedTargetPace;

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_cfg, WormixCVars.PaceScrollStep, value => _baseStep = value, true);
    }

    public bool TryAdjustPace(float delta)
    {
        if (_input.CmdStates.GetState(WormixKeyFunctions.PaceModifier) != BoundKeyState.Down)
            return false;

        if (delta == 0f)
            return false;

        if (_player.LocalEntity is not { } uid || !_paceQuery.TryComp(uid, out var pace))
            return false;

        var step = _baseStep * GetStepMultiplier(Math.Sign(delta));

        RaisePredictiveEvent(new RequestPaceChangeEvent(pace.TargetPace + step * delta));
        return true;
    }

    // Double-tap the walk key toggles walking: sharp reset to walk pace and back.
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Fresh life: forget walk mode, the saved pace belongs to the previous body.
        if (_player.LocalEntity != _lastLocalEntity)
        {
            _lastLocalEntity = _player.LocalEntity;
            _walkMode = false;
            _lastWalkTapTime = null;
        }

        // Replayed prediction ticks re-run old input; raising new events there hits a debug assert.
        if (!_timing.IsFirstTimePredicted)
            return;

        var state = _input.CmdStates.GetState(EngineKeyFunctions.Walk);
        var pressed = (state == BoundKeyState.Down) && (_walkPrevState is null or BoundKeyState.Up);
        _walkPrevState = state;

        if (!pressed)
            return;

        var now = _timing.RealTime;

        if (_lastWalkTapTime is { } prev && now - prev <= WalkTapWindow)
        {
            ToggleWalkPace();
            _lastWalkTapTime = null;
        }
        else
        {
            _lastWalkTapTime = now;
        }
    }

    private void ToggleWalkPace()
    {
        if (_player.LocalEntity is not { } uid || !_paceQuery.TryComp(uid, out var pace))
            return;

        if (!_walkMode)
        {
            _savedTargetPace = pace.TargetPace;
            _walkMode = true;
            RaisePredictiveEvent(new RequestPaceChangeEvent(WalkPace));
        }
        else
        {
            _walkMode = false;
            RaisePredictiveEvent(new RequestPaceChangeEvent(_savedTargetPace));
        }
    }

    private float GetStepMultiplier(int direction)
    {
        var now = _timing.RealTime;

        if (now - _lastNotchTime <= StreakWindow && direction == _lastDirection)
            _streak++;
        else
            _streak = 0;

        _lastNotchTime = now;
        _lastDirection = direction;

        return Math.Min(1f + StreakGrowth * _streak, MaxStepMultiplier);
    }
}
