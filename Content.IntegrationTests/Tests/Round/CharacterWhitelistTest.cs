// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: MIT
#nullable enable
using Content.Client.Players.PlayTimeTracking;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Pair;
using Content.Server.Database;
using Content.Server.GameTicking;
using Content.Server.Mind;
using Content.Server.Players.PlayTimeTracking;
using Content.Server.Roles;
using Content.Server.Roles.Jobs;
using Content.Shared._WL.CCVars;
using Content.Server.Station.Systems;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Maps;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Content.Shared.Station.Components;
using Content.Server._Wormix.Players; // Wormix
using Content.Server.Preferences.Managers; // Wormix
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Content.IntegrationTests.Tests.Round;

[TestFixture]
public sealed class CharacterWhitelistTest : GameTest
{
    private static readonly ProtoId<JobPrototype> Passenger = "Passenger";
    // Wormix: const string, not ProtoId — the test prototype is declared in [TestPrototypes]
    // and is invisible to YAMLLinter's static field validation (ProtoId converts from string implicitly).
    private const string DummyJob = "TWhitelistDummy";
    private const string WhitelistMap = "CharacterWhitelistTestMap";

    [TestPrototypes]
    private static readonly string CharacterWhitelistPrototypes = @$"
- type: playTimeTracker
  id: PlayTimeDummyWhitelist

- type: job
  id: {DummyJob}
  playTimeTracker: PlayTimeDummyWhitelist

- type: gameMap
  id: {WhitelistMap}
  mapName: {WhitelistMap}
  mapPath: /Maps/Test/empty.yml
  minPlayers: 0
  stations:
    Empty:
      stationProto: StandardNanotrasenStation
      components:
        - type: StationNameSetup
          mapNameTemplate: ""Empty""
        - type: StationJobs
          availableJobs:
            {Passenger}: [ -1, -1 ]
            {DummyJob}: [ -1, -1 ]
";

    public override PoolSettings PoolSettings => new()
    {
        DummyTicker = false,
        Connected = true,
        InLobby = true
    };

    private void AssertJob(TestPair pair, ProtoId<JobPrototype> job, NetUserId? user = null, bool isAntag = false)
    {
        var jobSys = pair.Server.System<SharedJobSystem>();
        var mindSys = pair.Server.System<MindSystem>();
        var roleSys = pair.Server.System<RoleSystem>();
        var playTimeTrackerSys = pair.Server.System<PlayTimeTrackingSystem>();
        var ticker = pair.Server.System<ServerGameTicker>();

        user ??= pair.Client.User!.Value;

        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
        Assert.That(ticker.PlayerGameStatuses[user.Value], Is.EqualTo(PlayerGameStatus.JoinedGame));

        var uid = pair.Server.PlayerMan.SessionsDict.GetValueOrDefault(user.Value)?.AttachedEntity;
        Assert.That(pair.Server.EntMan.EntityExists(uid));
        var mind = mindSys.GetMind(uid!.Value);
        Assert.That(pair.Server.EntMan.EntityExists(mind));
        Assert.That(jobSys.MindTryGetJobId(mind, out var actualJob));
        Assert.That(actualJob, Is.EqualTo(job));

        Assert.That(roleSys.MindIsAntagonist(mind), Is.EqualTo(isAntag));
    }

    private async Task<(ICommonSession Session, int CharacterId, string CharacterName)> SetupCharacter(TestPair pair)
    {
        var session = pair.Server.PlayerMan.Sessions.Single();
        var db = pair.Server.Resolve<IServerDbManager>();
        var prefsMan = pair.Server.Resolve<IServerPreferencesManager>();
        var character = prefsMan.GetPreferences(session.UserId).SelectedCharacter;
        var characters = await db.GetPlayerCharacters(session.UserId, CancellationToken.None);
        var row = characters.Find(x => x.CharacterName == character.Name);
        Assert.That(row, Is.Not.Null);
        return (session, row!.Id, character.Name);
    }

    /// <summary>
    /// Check that a character-level job deny forces the roundstart assignment to fall back
    /// to the player's next preferred job.
    /// </summary>
    [Test]
    public async Task RoundstartCharacterDenyTest()
    {
        var pair = Pair;
        pair.Server.CfgMan.SetCVar(CCVars.GameMap, WhitelistMap);
        var ticker = pair.Server.System<ServerGameTicker>();
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PreRoundLobby));

        // Player prefers DummyJob (High) over Passenger (Medium). Without a deny they get DummyJob.
        await pair.SetJobPriorities((Passenger, JobPriority.Medium), (DummyJob, JobPriority.High));

        var (session, characterId, characterName) = await SetupCharacter(pair);
        var wl = pair.Server.Resolve<JobCharacterWhitelistManager>();

        // Deny the character's DummyJob -> roundstart assignment must fall back to Passenger.
        await wl.AddCharacterWhitelist(session.UserId, characterId, characterName, DummyJob, isRestricted: true);

        Assert.That(wl.IsJobDenied(session.UserId, characterName, DummyJob), Is.True);
        Assert.That(wl.IsJobAllowed(session.UserId, characterName, DummyJob), Is.False);

        ticker.ToggleReadyAll(true);
        await pair.Server.WaitPost(() => ticker.StartRound());
        await pair.RunTicksSync(10);

        // Spawning is async (whitelist DB queries in SpawnPlayers), so wait deterministically.
        for (var i = 0; i < 300; i++)
        {
            if (ticker.PlayerGameStatuses[session.UserId] == PlayerGameStatus.JoinedGame)
                break;
            await pair.RunTicksSync(1);
        }

        AssertJob(pair, Passenger);

        await pair.Server.WaitPost(() => ticker.RestartRound());
    }

    /// <summary>
    /// Check that a character-level job deny blocks a latejoin into the denied job,
    /// and that flipping the entry to allow lets the join through.
    /// </summary>
    [Test]
    public async Task LatejoinCharacterDenyTest()
    {
        var pair = Pair;
        pair.Server.CfgMan.SetCVar(CCVars.GameMap, WhitelistMap);
        var ticker = pair.Server.System<ServerGameTicker>();

        await pair.SetJobPriorities((Passenger, JobPriority.Medium), (DummyJob, JobPriority.High));
        var (session, characterId, characterName) = await SetupCharacter(pair);
        var wl = pair.Server.Resolve<JobCharacterWhitelistManager>();

        // Start the round WITHOUT readying anyone -> nobody spawns, player stays in lobby.
        await pair.Server.WaitPost(() => ticker.StartRound());
        await pair.RunTicksSync(10);
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
        var station = pair.Server.EntMan.EntityQuery<StationDataComponent>().Single().Owner;

        // Latejoin into the denied job -> spawn must be blocked.
        await wl.AddCharacterWhitelist(session.UserId, characterId, characterName, DummyJob, isRestricted: true);
        // Wormix: the spawn path touches IoC (Loc and events), call only on the server's main thread.
        await pair.Server.WaitPost(() => ticker.MakeJoinGame(session, station, DummyJob));
        for (var i = 0; i < 300; i++)
        {
            if (ticker.PlayerGameStatuses[session.UserId] == PlayerGameStatus.JoinedGame)
                break;
            await pair.RunTicksSync(1);
        }
        Assert.That(ticker.PlayerGameStatuses[session.UserId], Is.Not.EqualTo(PlayerGameStatus.JoinedGame));
        Assert.That(session.AttachedEntity, Is.Null);

        // Flip deny -> allow: proves the join path works and the allow-bypass branch reaches spawn.
        await wl.AddCharacterWhitelist(session.UserId, characterId, characterName, DummyJob, isRestricted: false);
        Assert.That(wl.IsJobDenied(session.UserId, characterName, DummyJob), Is.False);
        Assert.That(wl.IsJobAllowed(session.UserId, characterName, DummyJob), Is.True);

        await pair.Server.WaitPost(() => ticker.MakeJoinGame(session, station, DummyJob));
        for (var i = 0; i < 300; i++)
        {
            if (ticker.PlayerGameStatuses[session.UserId] == PlayerGameStatus.JoinedGame)
                break;
            await pair.RunTicksSync(1);
        }
        AssertJob(pair, DummyJob);

        await pair.Server.WaitPost(() => ticker.RestartRound());
    }

    private async Task WaitUntilJoined(TestPair pair, ServerGameTicker ticker, ICommonSession session)
    {
        // Spawning is async (whitelist DB queries in SpawnPlayers), so wait deterministically.
        for (var i = 0; i < 300; i++)
        {
            if (ticker.PlayerGameStatuses[session.UserId] == PlayerGameStatus.JoinedGame)
                break;
            await pair.RunTicksSync(1);
        }
    }

    /// <summary>
    /// Check that a character-level restriction/allow lands ONLY on the character it was assigned to:
    /// the player's other character keeps default job access.
    /// </summary>
    [Test]
    public async Task RestrictionTargetsOnlyAssignedCharacterTest()
    {
        var pair = Pair;
        pair.Server.CfgMan.SetCVar(CCVars.GameMap, WhitelistMap);
        var ticker = pair.Server.System<ServerGameTicker>();
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PreRoundLobby));

        var wl = pair.Server.Resolve<JobCharacterWhitelistManager>();
        var prefsMan = pair.Server.Resolve<IServerPreferencesManager>();
        var db = pair.Server.Resolve<IServerDbManager>();
        var clientJobs = pair.Client.ResolveDependency<JobRequirementsManager>();

        var alpha = (HumanoidCharacterProfile)prefsMan.GetPreferences(pair.Client.User!.Value).SelectedCharacter;
        var (session, _, alphaName) = await SetupCharacter(pair);
        var userId = session.UserId;

        // Second character in slot 1, then re-select slot 0 (SetProfile switches the selection to the slot).
        await pair.Server.WaitPost(() => prefsMan.SetProfile(userId, 1, alpha.WithName("BetaWhitelistTarget")).Wait());
        await pair.Server.WaitPost(() => prefsMan.SetProfile(userId, 0, alpha).Wait());

        var characters = await db.GetPlayerCharacters(userId, CancellationToken.None);
        var alphaId = characters.Find(x => x.CharacterName == alphaName)!.Id;
        var betaId = characters.Find(x => x.CharacterName == "BetaWhitelistTarget")!.Id;

        // Phase A: Beta's deny must not affect the selected Alpha.
        await wl.AddCharacterWhitelist(userId, betaId, "BetaWhitelistTarget", DummyJob, true);

        await pair.RunTicksSync(10);
        Assert.That(clientJobs.IsListDenied(DummyJob), Is.False);
        Assert.That(clientJobs.IsListAllowed(DummyJob), Is.False);

        await pair.SetJobPriorities((Passenger, JobPriority.Medium), (DummyJob, JobPriority.High));
        ticker.ToggleReadyAll(true);
        await pair.Server.WaitPost(() => ticker.StartRound());
        await pair.RunTicksSync(10);
        await WaitUntilJoined(pair, ticker, session);

        AssertJob(pair, DummyJob);

        await pair.Server.WaitPost(() => ticker.RestartRound());
        await pair.RunTicksSync(10);
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PreRoundLobby));

        // Phase B: deny Alpha + allow Beta -> Alpha is still denied and falls back to Passenger.
        await wl.AddCharacterWhitelist(userId, alphaId, alphaName, DummyJob, true);
        await wl.AddCharacterWhitelist(userId, betaId, "BetaWhitelistTarget", DummyJob, false);

        await pair.RunTicksSync(10);
        Assert.That(clientJobs.IsListDenied(DummyJob), Is.True);
        Assert.That(clientJobs.IsListAllowed(DummyJob), Is.False);

        ticker.ToggleReadyAll(true);
        await pair.Server.WaitPost(() => ticker.StartRound());
        await pair.RunTicksSync(10);
        await WaitUntilJoined(pair, ticker, session);

        AssertJob(pair, Passenger);

        await pair.Server.WaitPost(() => ticker.RestartRound());
    }
}
