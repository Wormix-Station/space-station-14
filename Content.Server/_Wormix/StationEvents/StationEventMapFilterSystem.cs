using Content.Server.GameTicking;
using Content.Shared.Maps;
using Content.Shared.Station.Components;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._Wormix.StationEvents;

/// <summary>
/// Checks <see cref="StationEventMapFilterComponent"/> against the maps of the current stations.
/// </summary>
public sealed partial class StationEventMapFilterSystem : EntitySystem
{
    [Dependency] private SharedMapSystem _map = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PostGameMapLoad>(OnGameMapLoad);
    }

    private void OnGameMapLoad(PostGameMapLoad args)
    {
        if (_map.TryGetMap(args.Map, out var map))
            EnsureComp<LoadedGameMapComponent>(map.Value).GameMaps.Add(args.GameMap.ID);
    }

    /// <summary>
    /// Can this event run on the current maps? Events without a filter always can.
    /// </summary>
    public bool CanRun(EntityPrototype prototype)
    {
        if (!prototype.TryComp<StationEventMapFilterComponent>(out var filter, EntityManager.ComponentFactory))
            return true;

        return IsAllowed(filter, GetStationGameMaps());
    }

    /// <summary>
    /// Does the filter allow this set of game maps? The blacklist wins over the whitelist.
    /// </summary>
    public bool IsAllowed(StationEventMapFilterComponent filter, HashSet<ProtoId<GameMapPrototype>> gameMaps)
    {
        if (filter.Blacklist.Overlaps(gameMaps))
            return false;

        return filter.Whitelist.Count == 0 || filter.Whitelist.Overlaps(gameMaps);
    }

    /// <summary>
    /// Game maps of all stations that can have random events.
    /// </summary>
    private HashSet<ProtoId<GameMapPrototype>> GetStationGameMaps()
    {
        var gameMaps = new HashSet<ProtoId<GameMapPrototype>>();

        var query = EntityQueryEnumerator<StationEventEligibleComponent, StationDataComponent>();
        while (query.MoveNext(out _, out _, out var station))
        {
            foreach (var grid in station.Grids)
            {
                if (TryComp<LoadedGameMapComponent>(Transform(grid).MapUid, out var loaded))
                    gameMaps.UnionWith(loaded.GameMaps);
            }
        }

        return gameMaps;
    }
}
