// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Content.Client._Wormix.Alerts;
using Content.Shared._Wormix.Movement;
using Content.Shared.Alert;
using Robust.Shared.Prototypes;

namespace Content.Client._Wormix.Movement;

/// <summary>
/// Shows the pace values in the pace alert tooltip.
/// </summary>
public sealed partial class PaceAlertSystem : EntitySystem
{
    private static readonly ProtoId<AlertPrototype> PaceAlert = "Pace";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PaceComponent, GetAlertDescriptionEvent>(OnGetAlertDescription);
    }

    private void OnGetAlertDescription(Entity<PaceComponent> ent, ref GetAlertDescriptionEvent args)
    {
        if (args.Alert != PaceAlert)
            return;

        args.Description = Loc.GetString("alerts-pace-desc", ("target", ent.Comp.TargetPace.ToString("0.0")));
    }
}
