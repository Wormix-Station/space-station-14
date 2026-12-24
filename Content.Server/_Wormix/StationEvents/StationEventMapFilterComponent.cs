using Content.Shared.Maps;
using Robust.Shared.Prototypes;

namespace Content.Server._Wormix.StationEvents;

/// <summary>
/// Limits on which game maps a random event can be picked.
/// </summary>
[RegisterComponent, Access(typeof(StationEventMapFilterSystem))]
public sealed partial class StationEventMapFilterComponent : Component
{
    /// <summary>
    /// Only these maps. Empty means any map.
    /// </summary>
    [DataField]
    public HashSet<ProtoId<GameMapPrototype>> Whitelist = new();

    /// <summary>
    /// Never on these maps.
    /// </summary>
    [DataField]
    public HashSet<ProtoId<GameMapPrototype>> Blacklist = new();
}
