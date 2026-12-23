//SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.PlayerCharactersList;

[Serializable, NetSerializable]
public sealed class SetCharacterJobWhitelistMessage(string job, bool? isRestricted) : EuiMessageBase
{
    public string Job { get; } = job;

    // null removes the entry, true/false — deny/allow
    public bool? IsRestricted { get; } = isRestricted;
}

// The character ID may come from any of the list windows, so it is passed in the message.
[Serializable, NetSerializable]
public sealed class OpenCharacterWhitelistMessage(int characterId) : EuiMessageBase
{
    public int CharacterId { get; } = characterId;
}

[Serializable, NetSerializable]
public sealed class ResetCharacterSpecializationsMessage(int characterId) : EuiMessageBase
{
    public int CharacterId { get; } = characterId;
}
