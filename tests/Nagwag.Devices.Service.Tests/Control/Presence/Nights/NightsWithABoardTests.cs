namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights;

/// <summary>
/// Nobody is lost while a board answers: on four hundred made-up nights, always the same ones, an event opens at every
/// reading where an Eye that notes people only in Watching and Recovery opens one.
/// </summary>
/// <remarks>
/// The other Eye is the same code, told of somebody sensed only in those two states, so no second set of rules is kept
/// here to compare with. The board answers an event by its night and its reading alone, so both Eyes hear the same of
/// it.
/// </remarks>
public sealed class NightsWithABoardTests
{
    /// <summary>How many nights there are of each kind.</summary>
    private const int Count = 200;

    /// <summary>Nights packed with faults and people, none of them near the door.</summary>
    [Test]
    public void PackedNights_LoseNobody() => AssertNobodyIsLost(RandomNight.ReadingsOf, atLeast: 800);

    /// <summary>Nights of visitors who leave the door with somebody else soon behind them.</summary>
    [Test]
    public void NightsAtTheDoor_LoseNobody() => AssertNobodyIsLost(RandomNight.ReadingsAtTheDoorOf, atLeast: 1500);

    /// <summary>
    /// Runs these nights through both Eyes: each event of the other's is one of the first's too, and the other's are
    /// enough to tell.
    /// </summary>
    private static void AssertNobodyIsLost(Func<int, IReadOnlyList<NightReading>> readingsOf, int atLeast)
    {
        var noted = 0;
        var lost = new List<string>();
        for (var number = 0; number < Count; number++)
        {
            var night = readingsOf(number);
            var opened = OpenedIn(NightRun.MomentsWithABoardOf(night, number, notesWhileBusy: true));
            var openedByTheOther = OpenedIn(NightRun.MomentsWithABoardOf(night, number, notesWhileBusy: false));

            noted += openedByTheOther.Count;
            lost.AddRange(openedByTheOther.Except(opened).Select(at => $"night {number}, {at / 2.0} s in"));
        }

        Assert.Multiple(() =>
        {
            Assert.That(noted, Is.GreaterThan(atLeast), "The nights hold too few events to tell.");
            Assert.That(lost, Is.Empty, "Somebody was lost.");
        });
    }

    /// <summary>The readings that opened an event, by their place in the night.</summary>
    private static List<int> OpenedIn(IReadOnlyList<NightMoment> moments) =>
        [.. moments.Index().Where(moment => moment.Item.HasOpened).Select(moment => moment.Index)];
}
