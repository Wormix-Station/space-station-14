//SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using Content.Client.Eui;
using Content.Shared._Wormix.PlayerCharactersList;
using Content.Shared.Eui;
using JetBrains.Annotations;

namespace Content.Client._Wormix.Administration.CharacterWhitelist;

[UsedImplicitly]
public sealed class PlayerCharacterListEui : BaseEui
{
    private UI.PlayersCharactersListWindow CharactersWindow { get; }

    public PlayerCharacterListEui()
    {
        CharactersWindow = new UI.PlayersCharactersListWindow();
        CharactersWindow.CharacterSelected += characterId =>
            SendMessage(new OpenCharacterWhitelistMessage(characterId));
        // Wormix-Edit-Start
        CharactersWindow.SpecializationsReset += characterId =>
            SendMessage(new ResetCharacterSpecializationsMessage(characterId));
        // Wormix-Edit-End
        CharactersWindow.OnClose += OnClosed;
    }

    private void OnClosed()
    {
        SendMessage(new CloseEuiMessage());
    }

    public override void HandleState(EuiStateBase state)
    {
        if (state is not PlayerCharactersListEuiState s)
            return;

        CharactersWindow.SetTitlePlayer(s.PlayerNameCharacterList);
        CharactersWindow.SetCharacters(s.PlayerCharacters, s.ModerationCounts);

        // Open on the first state so the empty list doesn't flash.
        if (!CharactersWindow.IsOpen)
            CharactersWindow.OpenCentered();
    }

    public override void Closed()
    {
        base.Closed();
        CharactersWindow.Close();
    }

    public override void Opened()
    {
        // Window opening is deferred until the state arrives (see HandleState).
    }
}
