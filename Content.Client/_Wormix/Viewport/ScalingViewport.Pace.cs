// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Content.Client._Wormix.Movement;
using Robust.Client.UserInterface;

namespace Content.Client.Viewport;

// Wormix: mouse wheel over the game world changes pace.
public sealed partial class ScalingViewport
{
    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);

        if (args.Handled)
            return;

        if (_entityManager.System<PaceInputSystem>().TryAdjustPace(args.Delta.Y))
            args.Handle();
    }
}
