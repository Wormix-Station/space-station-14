using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Shared._ADT.Decals;
using Content.Shared.Administration;
using Content.Shared.Database;
using Content.Shared.Decals;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Server._ADT.Decals;

/// <summary>
///     Handles single decal removal requests from clients with admin permissions.
/// </summary>
public sealed partial class ADTDecalSystem : EntitySystem
{
    [Dependency] private IAdminManager _adminManager = default!;
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private Server.Decals.DecalSystem _decalSystem = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<RequestSingleDecalRemovalEvent>(OnSingleDecalRemovalRequest);
    }

    private void OnSingleDecalRemovalRequest(RequestSingleDecalRemovalEvent ev, EntitySessionEventArgs eventArgs)
    {
        if (eventArgs.SenderSession is not { } session)
            return;

        if (!_adminManager.HasAdminFlag(session, AdminFlags.Spawn))
            return;

        var coordinates = GetCoordinates(ev.Coordinates);

        if (!coordinates.IsValid(EntityManager))
            return;

        var gridId = _transform.GetGrid(coordinates);

        if (gridId == null)
            return;

        foreach (var (decalId, decal) in _decalSystem.GetDecalsInRange(gridId.Value, ev.Coordinates.Position))
        {
            if (decal.Id != ev.DecalId)
                continue;

            if (eventArgs.SenderSession.AttachedEntity != null &&
                TryComp(eventArgs.SenderSession.AttachedEntity.Value, out MetaDataComponent? meta))
            {
                _adminLogger.Add(LogType.CrayonDraw, LogImpact.Low,
                    $"{ToPrettyString(eventArgs.SenderSession.AttachedEntity.Value):actor} removed a single {decal.Color} {decal.Id} at {ev.Coordinates}");
            }
            else
            {
                _adminLogger.Add(LogType.CrayonDraw, LogImpact.Low,
                    $"{eventArgs.SenderSession.Name} removed a single {decal.Color} {decal.Id} at {ev.Coordinates}");
            }

            _decalSystem.RemoveDecal(gridId.Value, decalId);
            break;
        }
    }
}
