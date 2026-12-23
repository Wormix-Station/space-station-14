//SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using Content.Server.Administration;
using Content.Server.Administration.Managers;
using Content.Server.Database;
using Content.Server.EUI;
using Content.Shared._Wormix;
using Content.Shared._Wormix.PlayerCharactersList;
using Content.Shared.Administration;
using Content.Shared.Eui;
using Robust.Shared.Network;

namespace Content.Server._Wormix.PlayerCharacterList;

public sealed partial class PlayerCharacterListEui : BaseEui
{
    [Dependency] private ILogManager _log = default!;
    [Dependency] private IAdminManager _admins = default!;
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private EuiManager _euis = default!;


    private readonly ISawmill _sawmill;

    private NetUserId PlayerId { get; set; }
    private string PlayerName { get; set; } = string.Empty;

    private List<SharedCharacter> playerCharacters { get; set; } = new List<SharedCharacter>();

    private List<CharacterModerationCounts> moderationCounts { get; set; } = new();


    public PlayerCharacterListEui()
    {
        IoCManager.InjectDependencies(this);

        _sawmill = _log.GetSawmill("admin.player_characters_eui");
    }

    public override EuiStateBase GetNewState()
    {
        return new PlayerCharactersListEuiState(PlayerName, playerCharacters, moderationCounts);
    }

    private async Task LoadFromDb()
    {
        playerCharacters.Clear();
        moderationCounts.Clear();

        var dbChars = await _db.GetPlayerCharacters(PlayerId, CancellationToken.None);

        foreach (var character in dbChars)
        {
            playerCharacters.Add(new SharedCharacter(character.Id, character.CharacterName));

            var allowed = 0;
            var denied = 0;

            var restrictions = await _db.GetJobCharacterWhitelistAll(character.Id, CancellationToken.None);

            foreach (var restriction in restrictions)
            {
                if (restriction.IsRestricted)
                    denied++;
                else
                    allowed++;
            }

            moderationCounts.Add(new CharacterModerationCounts(character.Id, allowed, denied));
        }

        StateDirty();
    }


    public async void SetPlayer(NetUserId playerId, string playerName)
    {
        PlayerId = playerId;
        PlayerName = playerName;

        await LoadFromDb();
    }

    public override async void Opened()
    {
        base.Opened();
        _admins.OnPermsChanged += OnPermsChanged;
    }

    public override void Closed()
    {
        base.Closed();
        _admins.OnPermsChanged -= OnPermsChanged;
    }

    private void OnPermsChanged(AdminPermsChangedEventArgs args)
    {
        if (args.Player != Player)
        {
            return;
        }

        StateDirty();
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        // Wormix-Edit-Start
        if (msg is ResetCharacterSpecializationsMessage reset)
        {
            if (!_admins.HasAdminFlag(Player, AdminFlags.Ban))
                return;

            if (playerCharacters.All(x => x.Id != reset.CharacterId))
                return;

            _ = _db.ResetCharacterSpecializations(reset.CharacterId);
            return;
        }
        // Wormix-Edit-End

        if (msg is not OpenCharacterWhitelistMessage message)
        {
            return;
        }

        if (!_admins.HasAdminFlag(Player, AdminFlags.Ban))
            return;

        var character = playerCharacters.Find(x => x.Id == message.CharacterId);
        if (character is null)
            return;

        _euis.OpenEui(new CharacterWhitelistEui(character), Player);
    }

}
