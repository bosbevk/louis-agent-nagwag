using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights.MotionAlone;

/// <summary>
/// With only the motion sensor to go by, an Eye that watches writes down as much as one that stays in Fault: on two
/// hundred made-up hours, always the same ones, in which nothing goes wrong.
/// </summary>
/// <remarks>
/// The Eye in Fault is the same code, read under a failure that never ends, so no second set of rules is kept here to
/// compare with. It opens an event for all it is told, so it shows what there was to write down.
/// </remarks>
public sealed class WatchingAndFaultTests
{
    /// <summary>How many made-up hours there are, each made from its number.</summary>
    private const int Count = 200;

    /// <summary>The most events an hour can have with the radar out and no board: one every two minutes.</summary>
    private const int MostInAnHour = 30;

    /// <summary>
    /// Both open their events at the very same readings, though the one that watches is often busy with a visit: with
    /// no board, and with one that answers every event of either Eye alike.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public void BothEyes_OpenTheirEventsAtTheSameReadings(bool boardAnswers)
    {
        var noted = 0;
        var busy = 0;
        var differences = new List<string>();
        for (var number = 0; number < Count; number++)
        {
            var night = RandomNight.ReadingsWithMotionAloneOf(number);
            var watching = MomentsOf(night, number, boardAnswers);
            var opened = OpenedIn(watching);
            var openedInFault = OpenedIn(MomentsOf(InFault(night), number, boardAnswers));

            noted += openedInFault.Count;
            busy += opened.Count(at => IsBusy(watching[at].Ticket.State));
            differences.AddRange(openedInFault.Except(opened).Select(at => Told(number, at, "only in Fault")));
            differences.AddRange(opened.Except(openedInFault).Select(at => Told(number, at, "only while it watches")));
        }

        Assert.Multiple(() =>
        {
            Assert.That(noted, Is.GreaterThan(3000), "The nights hold too few events to tell.");
            Assert.That(busy, Is.GreaterThan(2000), "Too few of them come while the Eye is busy.");
            Assert.That(differences, Is.Empty, "The two Eyes wrote down something else.");
        });
    }

    /// <summary>
    /// An hour with a movement every ten seconds, the closest together that can still be new visits, is thirty events
    /// in either Eye and not one more.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public void AnHourOfMovements_IsThirtyEvents(bool isInFault)
    {
        IReadOnlyList<NightReading> hour =
        [
            .. Enumerable.Range(0, 7200).Select(at => new NightReading(
                new PresenceReply(null, new HeatReading(at % 20 == 0), [], [], []), HasFailed: false, TimeSpan.Zero))
        ];

        var opened = OpenedIn(NightRun.MomentsOf(isInFault ? InFault(hour) : hour));

        Assert.That(opened, Has.Count.EqualTo(MostInAnHour));
    }

    /// <summary>What came of each reading of the night with this number, with a board that answers or none.</summary>
    private static IReadOnlyList<NightMoment> MomentsOf(
        IReadOnlyList<NightReading> night, int number, bool boardAnswers) =>
        boardAnswers ? NightRun.MomentsWithABoardOf(night, number, notesWhileBusy: true) : NightRun.MomentsOf(night);

    /// <summary>The same night for an Eye that has failed all along.</summary>
    private static IReadOnlyList<NightReading> InFault(IReadOnlyList<NightReading> night) =>
        [.. night.Select(reading => reading with { HasFailed = true })];

    /// <summary>Whether an Eye in this state is busy with a visit, so whoever comes has an event that waits.</summary>
    private static bool IsBusy(OperatingState state) =>
        state is not (OperatingState.Watching or OperatingState.Recovery);

    /// <summary>The readings that opened an event, by their place in the night.</summary>
    private static List<int> OpenedIn(IReadOnlyList<NightMoment> moments) =>
        [.. moments.Index().Where(moment => moment.Item.HasOpened).Select(moment => moment.Index)];

    /// <summary>A moment as a person looks it up: the number that makes the night, how far into it, and what.</summary>
    private static string Told(int number, int at, string what) => $"night {number}, {at / 2.0} s in, {what}";
}
