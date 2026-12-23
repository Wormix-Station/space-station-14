// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using System.Threading;
using System.Threading.Tasks;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server.Database;

public partial interface IServerDbManager
{
    // Wormix start

    public Task AddJobCharacterWhitelist(int profile, ProtoId<JobPrototype> jobId, bool isRestricted, CancellationToken cancel = default);

    public Task<List<CharacterWhitelist>> GetJobCharacterWhitelistAll(int profile, CancellationToken cancel = default);

    public Task<string> FindPlayerByCharacter(int profile, CancellationToken cancel = default);

    public Task<bool> RemoveJobCharacterWhitelist(int profile, ProtoId<JobPrototype> jobId, CancellationToken cancel = default);

    public Task<List<Profile>> GetPlayerCharacters(Guid player, CancellationToken cancel = default);

    public Task<bool> ResetCharacterSpecializations(int characterId, CancellationToken cancel = default);

    // Wormix end
}

public sealed partial class ServerDbManager
{
    //Wormix start

    public Task AddJobCharacterWhitelist(int profile, ProtoId<JobPrototype> jobId, bool isRestricted, CancellationToken cancel = default)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.AddJobCharacterWhitelist(profile, jobId, isRestricted, cancel));
    }

    public Task<List<CharacterWhitelist>> GetJobCharacterWhitelistAll(int profile, CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetJobCharacterWhitelistAll(profile, cancel));
    }

    public Task<string> FindPlayerByCharacter(int profile, CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.FindPlayerByCharacter(profile, cancel));
    }

    public Task<bool> RemoveJobCharacterWhitelist(int profile, ProtoId<JobPrototype> jobId, CancellationToken cancel = default)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.RemoveJobCharacterWhitelist(profile, jobId, cancel));
    }

    public Task<List<Profile>> GetPlayerCharacters(Guid player, CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetPlayerCharacters(player));
    }

    public Task<bool> ResetCharacterSpecializations(int characterId, CancellationToken cancel = default)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.ResetCharacterSpecializations(characterId, cancel));
    }

    //Wormix end
}
