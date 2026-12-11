//SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using Robust.Shared.Serialization;

namespace Content.Shared._Wormix;

[Serializable, NetSerializable]
public record SharedCharacter(int ? Id, string Name);
