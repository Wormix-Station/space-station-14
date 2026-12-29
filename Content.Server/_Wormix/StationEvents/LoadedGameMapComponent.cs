using Content.Shared.Maps;
using Robust.Shared.Prototypes;

namespace Content.Server._Wormix.StationEvents;

/// <summary>
/// Remembers which game maps were loaded onto this map. Added automatically.
/// </summary>
[RegisterComponent, Access(typeof(StationEventMapFilterSystem))]
public sealed partial class LoadedGameMapComponent : Component
{
    [DataField]
    public HashSet<ProtoId<GameMapPrototype>> GameMaps = new();
}
