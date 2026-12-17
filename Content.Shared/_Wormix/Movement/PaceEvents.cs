// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Wormix
using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.Movement;

[Serializable, NetSerializable]
public sealed class RequestPaceChangeEvent : EntityEventArgs
{
    public readonly float TargetPace;

    public RequestPaceChangeEvent(float targetPace)
    {
        TargetPace = targetPace;
    }
}
