// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT

using System.Linq;
using System.Threading;
using Content.Server._Wormix.Players;
using Content.Server.Administration;
using Content.Server.Database;
using Content.Server.Players;
using Content.Shared.Administration;
using Content.Shared.Roles;
using Robust.Server.Player;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Server._Wormix.Commands;


// Add

[AdminCommand(AdminFlags.Ban)]
public sealed partial class CharacterAddJobWhitelistCommand : LocalizedCommands
{
    [Dependency] private JobCharacterWhitelistManager _manager = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    public override string Command => "addcharacterjobwhitelist";
    public override string Description => Loc.GetString("cmd-addcharacterallow-desc");

    public override string Help => Loc.GetString("cmd-addcharacterallow-help");

    //character
    //job
    //restriction

    public override async void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 3)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number-need-specific",
                ("properAmount", 3),
                ("currentAmount", args.Length)));
            shell.WriteLine(Help);
            return;
        }

        try
        {
            var characterId = int.Parse(args[0]);
            var job = new ProtoId<JobPrototype>(args[1].Trim());
            var isRestricted = bool.Parse(args[2]);
            if (!_prototypes.TryIndex(job, out var jobPrototype))
            {
                shell.WriteError(Loc.GetString("cmd-job-does-not-exist", ("job", job.Id)));
                shell.WriteLine(Help);
                return;
            }

            if (await _manager.TrySetCharacterWhitelist(characterId, job, isRestricted))
            {
                shell.WriteLine(Loc.GetString("cmd-characterjobadded-success"));
                return;
            }
        }
        catch (Exception e)
        {
            shell.WriteError(Loc.GetString("cmd-characterjob-error-exception", ("message", e.Message)));
            return;
        }

        shell.WriteError(Loc.GetString("cmd-characterjob-error"));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {

        if (args.Length == 2)
        {
            return CompletionResult.FromHintOptions(
                _prototypes.EnumeratePrototypes<JobPrototype>().Select(p => p.ID),
                Loc.GetString("cmd-jobwhitelist-hint-job"));
        }

        if (args.Length == 3)
        {
            return CompletionResult.FromHintOptions(new[] { "true", "false" }, "");

        }

        return CompletionResult.Empty;
    }

}

// Remove

[AdminCommand(AdminFlags.Ban)]
public sealed partial class CharacterRemoveJobWhitelistCommand : LocalizedCommands
{
    [Dependency] private JobCharacterWhitelistManager _manager = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    public override string Command => "remcharacterjobwhitelist";
    public override string Description => Loc.GetString("cmd-remcharacterjoballow-desc");

    public override string Help => Loc.GetString("cmd-remcharacterjoballow-help");

    //character
    //job

    public override async void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number-need-specific",
                ("properAmount", 2),
                ("currentAmount", args.Length)));
            shell.WriteLine(Help);
            return;
        }

        var characterId = int.Parse(args[0]);
        var job = new ProtoId<JobPrototype>(args[1].Trim());
        if (!_prototypes.TryIndex(job, out var jobPrototype))
        {
            shell.WriteError(Loc.GetString("cmd-jobwhitelist-job-does-not-exist", ("job", job.Id)));
            shell.WriteLine(Help);
            return;
        }

        if (await _manager.TrySetCharacterWhitelist(characterId, job, null))
        {
            shell.WriteLine(Loc.GetString("cmd-characterjobremoved-success"));

            return;
        }

        shell.WriteError(Loc.GetString("cmd-jobwhitelist-player-not-found", ("player", characterId)));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 2)
        {
            return CompletionResult.FromHintOptions(
                _prototypes.EnumeratePrototypes<JobPrototype>().Select(p => p.ID),
                Loc.GetString("cmd-jobwhitelist-hint-job"));
        }

        return CompletionResult.Empty;
    }

}

// Show lists

[AdminCommand(AdminFlags.Ban)]
public sealed partial class CharacterShowJobWhitelistCommand : LocalizedCommands
{
    [Dependency] private IServerDbManager _db = default!;

    public override string Command => "lscharacterjobwhitelist";
    public override string Description => Loc.GetString("cmd-lscharacterjobwhitelist-desc");

    public override string Help => Loc.GetString("cmd-lscharacterjobwhitelist-help");

    //character

    public override async void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number-need-specific",
                ("properAmount", 1),
                ("currentAmount", args.Length)));
            shell.WriteLine(Help);
            return;
        }

        var characterId = int.Parse(args[0]);

        var restrictions = await _db.GetJobCharacterWhitelistAll(characterId, CancellationToken.None);

        if (restrictions.Any())
        {
            foreach (var restriction in restrictions)
            {
                shell.WriteLine($"ID: {characterId} JOB: {restriction.RoleId} ISFORBIDEN: {restriction.IsRestricted}");
            }
        }
        else
        {
            shell.WriteError(Loc.GetString("cmd-lscharacterjobwhitelist-none-found"));
        }
    }


}

[AdminCommand(AdminFlags.Ban)]
public sealed partial class GetListPlayersCharacters : LocalizedCommands
{
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private IPlayerLocator _playerLocator = default!;
    [Dependency] private IPlayerManager _players = default!;

    public override string Command => "lsplayercharacters";

    public override string Description => Loc.GetString("cmd-lsplayercharacters-desc");

    public override string Help => Loc.GetString("cmd-lsplayercharacters-help");

    //player

    public override async void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number-need-specific",
                ("properAmount", 1),
                ("currentAmount", args.Length)));
            shell.WriteLine(Help);
            return;
        }

        var player = args[0].Trim();

        var data = await _playerLocator.LookupIdByNameAsync(player);
        if (data != null)
        {
            var guid = data.UserId;

            var characters = await _db.GetPlayerCharacters(guid);

            foreach (var character in characters)
            {
                shell.WriteLine($"ID: {character.Id} NAME: {character.CharacterName}");
            }


            return;
        }

        shell.WriteError(Loc.GetString("cmd-jobwhitelist-player-not-found", ("player", player)));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
        {
            return CompletionResult.FromHintOptions(
                _players.Sessions.Select(s => s.Name),
                Loc.GetString("cmd-jobwhitelist-hint-player"));
        }

        return CompletionResult.Empty;
    }

}



