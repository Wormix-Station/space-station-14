using Content.Shared._Wormix.Players; // Wormix
using Content.Shared.Roles;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server.Station.Events;

[ByRefEvent]
public readonly record struct StationJobsGetCandidatesEvent(NetUserId Player, List<ProtoId<JobPrototype>> Jobs, List<CharacterWhitelistRoleWithUser> ProfilesRestrictions); // Wormix
