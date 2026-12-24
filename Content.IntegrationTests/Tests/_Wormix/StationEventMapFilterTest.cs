using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Utility;
using Content.Server._Wormix.StationEvents;
using Content.Server.StationEvents;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Wormix;

[TestFixture]
[TestOf(typeof(StationEventMapFilterSystem))]
public sealed partial class StationEventMapFilterTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Dirty = true,
        DummyTicker = false,
        Connected = true,
        Map = PoolManager.TestStation,
    };

    // TestMap is the map this test runs on, Empty is any other map.
    [TestPrototypes]
    private const string Prototypes = @"
- type: entity
  id: WormixTestFilterThisMap
  components:
  - type: StationEventMapFilter
    whitelist:
    - TestMap

- type: entity
  id: WormixTestFilterOtherMap
  components:
  - type: StationEventMapFilter
    whitelist:
    - Empty

- type: entity
  id: WormixTestFilterNotThisMap
  components:
  - type: StationEventMapFilter
    blacklist:
    - TestMap

- type: entity
  id: WormixTestFilterNotOtherMap
  components:
  - type: StationEventMapFilter
    blacklist:
    - Empty
";

    [SidedDependency(Side.Server)] private StationEventMapFilterSystem _filter = default!;
    [SidedDependency(Side.Server)] private EventManagerSystem _eventMan = default!;

    /// <summary>
    /// The filter must recognize the map that is really loaded.
    /// </summary>
    [Test]
    [RunOnSide(Side.Server)]
    [TestCase("WormixTestFilterThisMap", true)]
    [TestCase("WormixTestFilterOtherMap", false)]
    [TestCase("WormixTestFilterNotThisMap", false)]
    [TestCase("WormixTestFilterNotOtherMap", true)]
    public void FilterSeesLoadedMap(string id, bool expected)
    {
        Assert.That(_filter.CanRun(SProtoMan.Index<EntityPrototype>(id)), Is.EqualTo(expected));
    }

    /// <summary>
    /// Checks every prototype with a map filter, so new filters are covered automatically.
    /// </summary>
    [Test]
    [RunOnSide(Side.Server)]
    public void AllFiltersMakeSense()
    {
        Assert.Multiple(() =>
        {
            foreach (var proto in SProtoMan.EnumeratePrototypes<EntityPrototype>())
            {
                if (!proto.TryComp<StationEventMapFilterComponent>(out var filter, SEntMan.ComponentFactory))
                    continue;

                Assert.That(filter.Whitelist.Count + filter.Blacklist.Count, Is.GreaterThan(0),
                    $"{proto.ID} has an empty map filter!");

                foreach (var map in filter.Whitelist)
                {
                    Assert.That(_filter.IsAllowed(filter, [map]), Is.True,
                        $"{proto.ID} is blocked on {map} from its whitelist!");
                }

                foreach (var map in filter.Blacklist)
                {
                    Assert.That(_filter.IsAllowed(filter, [map]), Is.False,
                        $"{proto.ID} is allowed on {map} from its blacklist!");
                }
            }
        });
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void EventsWithoutFilterAreNotBlocked()
    {
        var checkedEvents = 0;

        Assert.Multiple(() =>
        {
            foreach (var proto in _eventMan.AllEvents().Keys)
            {
                if (proto.HasComp<StationEventMapFilterComponent>(SEntMan.ComponentFactory))
                    continue;

                checkedEvents++;
                Assert.That(_eventMan.TryBuildLimitedEvents(new EntProtoId[] { proto.ID }, out _, TimeSpan.FromHours(10), 1000),
                    $"{proto.ID} can't be picked on a normal station!");
            }
        });

        // Vanilla has dozens of events, so a small number means the check is broken.
        Assert.That(checkedEvents, Is.GreaterThan(30));
    }
}
