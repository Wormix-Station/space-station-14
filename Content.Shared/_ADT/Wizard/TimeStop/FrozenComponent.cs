using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Physics.Components;

namespace Content.Shared.ADT.Wizard.TimeStop;

// fork: YAML name "ADTFrozen" — "Frozen" is taken by Content.Server._WL.Destructible.Components.FrozenComponent
[RegisterComponent, NetworkedComponent]
[ComponentProtoName("ADTFrozen")]
public sealed partial class FrozenComponent : Component
{
    [ViewVariables(VVAccess.ReadOnly)]
    public float FreezeTime = 10f;

    [ViewVariables(VVAccess.ReadOnly)]
    public Vector2 OldLinearVelocity = Vector2.Zero;

    [ViewVariables(VVAccess.ReadOnly)]
    public float OldAngularVelocity;

    [ViewVariables(VVAccess.ReadOnly)]
    public bool HadCollisionWake;
}