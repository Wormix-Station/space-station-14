// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Content.Shared.Alert;
using Robust.Shared.Prototypes;

namespace Content.Client._Wormix.Alerts;

[ByRefEvent]
public record struct GetAlertDescriptionEvent(ProtoId<AlertPrototype> Alert, string? Description = null);
