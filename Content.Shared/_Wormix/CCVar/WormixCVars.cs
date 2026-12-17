// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Robust.Shared.Configuration;

namespace Content.Shared._Wormix.CCVar;

[CVarDefs]
public sealed class WormixCVars
{
    /// <summary>Pace change per mouse wheel notch.</summary>
    public static readonly CVarDef<float> PaceScrollStep =
        CVarDef.Create("wormix.pace_scroll_step", 0.1f, CVar.CLIENTONLY | CVar.ARCHIVE);}
