// SPDX-License-Identifier: AGPL-3.0-or-later
// Wormix: ported from Goob Station (Content.Goobstation.Common.Atmos) via ADT; namespace adjusted to fork layout

namespace Content.Shared.ADT.Atmos;

/// <summary>
///     Used to ensure that PressureImmunityComponent is not overriden.
/// </summary>
[RegisterComponent]
public sealed partial class SpecialPressureImmunityComponent : Component
{
    public override bool SessionSpecific => true;
}
