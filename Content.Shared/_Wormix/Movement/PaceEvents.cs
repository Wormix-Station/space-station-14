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
