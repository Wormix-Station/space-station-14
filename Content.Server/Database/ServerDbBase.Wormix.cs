// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Shared.Roles;
using Microsoft.EntityFrameworkCore;
using Robust.Shared.Prototypes;

namespace Content.Server.Database;

public abstract partial class ServerDbBase
{
    //Wormix start

    #region Job Character Whitelists

    public async Task<bool> AddJobCharacterWhitelist(
        int profile,
        ProtoId<JobPrototype> jobId,
        bool isRestricted,
        CancellationToken cancel)
    {
        await using var db = await GetDb(cancel);

        var exists = await db.DbContext.CharacterWhitelists
            .AnyAsync(
                w => w.ProfileId == profile
                     && w.RoleId == jobId.Id,
                cancel);

        if (exists)
            return false;

        var whitelist = new CharacterWhitelist
        {
            ProfileId = profile,
            RoleId = jobId.Id,
            IsRestricted = isRestricted,
        };

        db.DbContext.CharacterWhitelists.Add(whitelist);
        await db.DbContext.SaveChangesAsync(cancel);

        return true;
    }

    public async Task<List<CharacterWhitelist>> GetJobCharacterWhitelistAll(int profile, CancellationToken cancel)
    {
        await using var db = await GetDb(cancel);

        return await db.DbContext.CharacterWhitelists
            .AsNoTracking()
            .Where(w => w.ProfileId == profile)
            .ToListAsync(cancel);
    }

    public async Task<string> FindPlayerByCharacter(int characterId, CancellationToken cancel)
    {
        await using var db = await GetDb(cancel);

        var profile = db.DbContext.Profile.FirstOrDefault(x => x.Id == characterId)!;

        var preference = db.DbContext.Preference.FirstOrDefault(x => x.Id == profile.PreferenceId)!;

        var player = db.DbContext.Player.FirstOrDefault(x => x.UserId == preference.UserId)!;

        return player.LastSeenUserName;
    }

    public async Task<bool> RemoveJobCharacterWhitelist(
        int profile,
        ProtoId<JobPrototype> jobId,
        CancellationToken cancel)
    {
        await using var db = await GetDb(cancel);

        var entry = await db.DbContext.CharacterWhitelists
            .SingleOrDefaultAsync(
                w => w.ProfileId == profile
                     && w.RoleId == jobId.Id,
                cancel);

        if (entry == null)
            return false;

        db.DbContext.CharacterWhitelists.Remove(entry);
        await db.DbContext.SaveChangesAsync(cancel);

        return true;
    }

    public async Task<List<Profile>> GetPlayerCharacters(Guid player)
    {
        await using var db = await GetDb();

        var preference = db.DbContext.Preference.SingleOrDefault(x => x.UserId == player);

        if(preference == null)
            return new List<Profile>();

        var characters = db.DbContext.Profile.Where(x => x.PreferenceId == preference.Id);

        return characters.ToList();
    }

    /// <summary>
    /// Clears both specialization columns of a character. Returns false if the
    /// character does not exist.
    /// </summary>
    public async Task<bool> ResetCharacterSpecializations(int characterId, CancellationToken cancel)
    {
        await using var db = await GetDb(cancel);

        var profile = await db.DbContext.Profile.SingleOrDefaultAsync(p => p.Id == characterId, cancel);
        if (profile == null)
            return false;

        if (profile.MainSpecialization == null && profile.AdditionalSpecialization == null)
            return true;

        profile.MainSpecialization = null;
        profile.AdditionalSpecialization = null;
        await db.DbContext.SaveChangesAsync(cancel);
        return true;
    }
    // shortcut: не трогает кэш настроек онлайн-игрока; пока он не перезайдёт, сохранение из редактора вернёт старые значения

    #endregion

    //Wormix end
}
