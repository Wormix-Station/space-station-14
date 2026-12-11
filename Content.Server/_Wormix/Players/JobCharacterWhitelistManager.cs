// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Administration;
using Content.Server.Database;
using Content.Shared._Wormix.Players;
using Content.Shared.Roles;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Wormix.Players;

public sealed partial class JobCharacterWhitelistManager: IPostInjectInit
{
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPlayerLocator _locator = default!;
    [Dependency] private UserDbDataManager _userDb = default!;

    // Character restrictions: key — user, value — list keyed by CHARACTER NAME.
    private readonly Dictionary<NetUserId, List<CharacterWhitelistRole>> _whitelists = new();


    public void Initialize()
    {
        _net.RegisterNetMessage<MsgJobCharacterWhitelist>();
    }

    private async Task LoadData(ICommonSession session, CancellationToken cancel)
    {
        var restrictions = new List<CharacterWhitelistRole>();

        var characters = await _db.GetPlayerCharacters(session.UserId, CancellationToken.None);

        foreach (var character in characters)
        {
            var characterRestrictions = await _db.GetJobCharacterWhitelistAll(character.Id, CancellationToken.None);

            foreach (var restriction in characterRestrictions)
            {
                restrictions.Add(new CharacterWhitelistRole(character.CharacterName, restriction.RoleId, restriction.IsRestricted));
            }
        }

        cancel.ThrowIfCancellationRequested();
        _whitelists[session.UserId] = restrictions;
    }

    private void FinishLoad(ICommonSession session)
    {
        SendJobCharacterWhitelist(session);
    }

    private void ClientDisconnected(ICommonSession session)
    {
        _whitelists.Remove(session.UserId);
    }

    public async Task<string> GetCharacterName(int characterId)
    {

        var username = await _db.FindPlayerByCharacter(characterId);

        _player.TryGetPlayerDataByUsername(username, out var data);

        if (data != null)
        {
            var playerCharacters = await _db.GetPlayerCharacters(data.UserId, CancellationToken.None);

            return playerCharacters.Find(x => x.Id == characterId)!.CharacterName;
        }

        return string.Empty;
    }


    // Sets the character role state: null removes the entry, true/false — deny/allow.
    public async Task<bool> TrySetCharacterWhitelist(int characterId, ProtoId<JobPrototype> jobId, bool? isRestricted)
    {
        var username = await _db.FindPlayerByCharacter(characterId, CancellationToken.None);
        if (string.IsNullOrWhiteSpace(username))
            return false;

        var owner = await _locator.LookupIdByNameAsync(username);
        if (owner is null)
            return false;

        var characters = await _db.GetPlayerCharacters(owner.UserId, CancellationToken.None);
        var character = characters.Find(x => x.Id == characterId);
        if (character is null)
            return false;

        if (isRestricted is { } restricted)
            await AddCharacterWhitelist(owner.UserId, characterId, character.CharacterName, jobId, restricted);
        else
            await RemoveWhitelist(owner.UserId, characterId, character.CharacterName, jobId);

        return true;
    }

    // Memory and client first (synchronously, before the first await), then sequential DB writes.
    public async Task AddCharacterWhitelist(NetUserId player, int characterId, string characterName, ProtoId<JobPrototype> jobId, bool isRestricted)
    {
        var list = _whitelists.GetValueOrDefault(player);
        if (list != null)
        {
            list.RemoveAll(x => x.characterName == characterName && x.job == jobId.Id);
            list.Add(new CharacterWhitelistRole(characterName, jobId.Id, isRestricted));

            if (_player.TryGetSessionById(player, out var session))
                SendJobCharacterWhitelist(session);
        }

        await _db.RemoveJobCharacterWhitelist(characterId, jobId, CancellationToken.None);
        await _db.AddJobCharacterWhitelist(characterId, jobId, isRestricted, CancellationToken.None);
    }

    public async Task RemoveWhitelist(NetUserId player, int characterId, string characterName, ProtoId<JobPrototype> jobId)
    {
        var list = _whitelists.GetValueOrDefault(player);
        if (list != null)
        {
            list.RemoveAll(x => x.characterName == characterName && x.job == jobId.Id);

            if (_player.TryGetSessionById(player, out var session))
                SendJobCharacterWhitelist(session);
        }

        await _db.RemoveJobCharacterWhitelist(characterId, jobId, CancellationToken.None);
    }

    public bool IsJobDenied(NetUserId player, string characterName, string jobId)
    {
        var list = _whitelists.GetValueOrDefault(player);
        if (list == null)
            return false;

        return list.Exists(x => x.characterName == characterName && x.job == jobId && x.isRestricted);
    }

    public bool IsJobAllowed(NetUserId player, string characterName, string jobId)
    {
        var list = _whitelists.GetValueOrDefault(player);
        if (list == null)
            return false;

        return list.Exists(x => x.characterName == characterName && x.job == jobId && !x.isRestricted);
    }

    public List<CharacterWhitelistRole> GetCharacterRestrictions(NetUserId player, string characterName)
    {
        var list = _whitelists.GetValueOrDefault(player);
        if (list == null)
            return new();

        return list.Where(x => x.characterName == characterName).ToList();
    }

    public List<CharacterWhitelistRole> GetAllCharacterRestrictions(string characterName)
    {
        // shortcut: name collisions across players possible, only connected players have data
        var restrictions = new List<CharacterWhitelistRole>();

        foreach (var list in _whitelists.Values)
        {
            restrictions.AddRange(list.Where(x => x.characterName == characterName));
        }

        return restrictions;
    }

    private void SendJobCharacterWhitelist(ICommonSession player)
    {
        var msg = new MsgJobCharacterWhitelist
        {
            CharactersWhitelist = _whitelists.GetValueOrDefault(player.UserId) ?? new List<CharacterWhitelistRole>(),
        };

        _net.ServerSendMessage(msg, player.Channel);
    }

    void IPostInjectInit.PostInject()
    {
        _userDb.AddOnLoadPlayer(LoadData);
        _userDb.AddOnFinishLoad(FinishLoad);
        _userDb.AddOnPlayerDisconnect(ClientDisconnected);
    }
}
