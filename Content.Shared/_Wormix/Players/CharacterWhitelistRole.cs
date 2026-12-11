//SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using Robust.Shared.Network;

namespace Content.Shared._Wormix.Players;

public sealed record CharacterWhitelistRole(string characterName, string job, bool isRestricted);

public sealed record CharacterWhitelistRoleWithUser(NetUserId player, string job, bool isRestricted);
