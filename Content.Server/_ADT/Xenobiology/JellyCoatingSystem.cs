using Content.Shared.ADT.Xenobiology.Components;
using Content.Shared.Humanoid;
using Content.Shared.Interaction;
using Content.Shared.Mech.Components;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.Server.ADT.Xenobiology;

[Virtual]
public partial class JellyCoatingSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private MovementSpeedModifierSystem _movementSpeedModifier = default!;
    [Dependency] private IEntityManager _entityManager = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    private TimeSpan _nextCheck;
    private readonly List<EntityUid> _expired = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<JellyCoatingComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<SpeedBoostedComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
        SubscribeLocalEvent<SpeedBoostedComponent, ComponentRemove>(OnBoostRemoved);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextCheck)
            return;

        _nextCheck = _timing.CurTime + CheckInterval;

        _expired.Clear();
        var query = EntityQueryEnumerator<SpeedBoostedComponent>();
        while (query.MoveNext(out var uid, out var boosted))
        {
            if (_timing.CurTime >= boosted.EndTime)
                _expired.Add(uid);
        }

        foreach (var uid in _expired)
        {
            RemComp<SpeedBoostedComponent>(uid);
            _popup.PopupEntity(Loc.GetString("jelly-coating-expired", ("target", uid)), uid);
        }
    }

    private void OnAfterInteract(Entity<JellyCoatingComponent> ent, ref AfterInteractEvent args)
    {
        if (!args.Target.HasValue)
            return;

        var target = args.Target.Value;

        if (HasComp<HumanoidProfileComponent>(target))
            return;

        if (!TryComp<MovementSpeedModifierComponent>(target, out var _))
            return;

        var boosted = EnsureComp<SpeedBoostedComponent>(target);
        boosted.SpeedMultiplier = ent.Comp.SpeedMultiplier;
        boosted.EndTime = _timing.CurTime + ent.Comp.Duration;

        _popup.PopupEntity(Loc.GetString("jelly-coating-success",
            ("target", target),
            ("source", ent.Owner),
            ("minutes", (int) ent.Comp.Duration.TotalMinutes)), target);

        Dirty(target, boosted);
        RefreshSpeed(target);

        _entityManager.PredictedQueueDeleteEntity(ent.Owner);
        args.Handled = true;
    }

    private void OnBoostRemoved(Entity<SpeedBoostedComponent> ent, ref ComponentRemove args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        ent.Comp.SpeedMultiplier = 1f;
        RefreshSpeed(ent);
    }

    private void RefreshSpeed(EntityUid target)
    {
        _movementSpeedModifier.RefreshMovementSpeedModifiers(target);
    }

    private void OnRefreshSpeed(EntityUid uid, SpeedBoostedComponent component, ref RefreshMovementSpeedModifiersEvent args)
    {
        args.ModifySpeed(component.SpeedMultiplier);
    }

}
