using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights;

/// <summary>
/// What holds of who is noticed on any night, however people come and parts fail: a thousand made-up nights, always the
/// same ones, with no board to answer.
/// </summary>
/// <remarks>
/// Property-based tests: each says what a reading must bring from what was read and noted before it, so no other rule
/// is kept here to compare with.
/// </remarks>
public sealed class RandomNightTests
{
    private const int Count = 1000;

    /// <summary>Ten seconds of readings, after which nobody seen is nobody there.</summary>
    private const int TenSeconds = 20;

    /// <summary>Two minutes of readings.</summary>
    private const int TwoMinutes = 240;

    private IReadOnlyList<Night> _nights = null!;

    /// <summary>Runs every night once, for all the tests to look at.</summary>
    [OneTimeSetUp]
    public void RunTheNights() =>
        _nights =
        [
            .. Enumerable.Range(0, Count).Select(RandomNight.ReadingsOf)
                .Select(night => new Night(night, NightRun.MomentsOf(night)))
        ];

    /// <summary>
    /// Whoever a sensor that counts senses, after ten seconds in which the radar counted and nobody was sensed, has an
    /// event at that very reading, in Fault and in Boot too, and after a clock set back.
    /// </summary>
    [Test]
    public void Somebody_AfterTenQuietSeconds_HasAnEventAtOnce()
    {
        var arrivals = Moments((night, at) => night.Readings[at].SensesSomebody && night.IsQuiet(at, TenSeconds));

        Assert.Multiple(() =>
        {
            Assert.That(arrivals, Has.Count.GreaterThan(2000), "The nights hold too few such arrivals to tell.");
            Assert.That(CountIn(OperatingState.Fault, arrivals), Is.GreaterThan(500), "Too few come in Fault.");
            Assert.That(CountIn(OperatingState.Boot, arrivals), Is.GreaterThan(10), "Too few come in Boot.");
            Assert.That(arrivals.Count(IsSoonAfterASetBack), Is.GreaterThan(20), "Too few come after a set-back.");
            Assert.That(arrivals.Where(HasNoEvent).Select(Told), Is.Empty, "Somebody was never noted.");
        });
    }

    /// <summary>
    /// Whoever is sensed after ten seconds of nobody, two minutes or more after the last event, has an event at that
    /// very reading in any state, though the radar is out and nobody could be said to be gone.
    /// </summary>
    [Test]
    public void Somebody_TwoMinutesAfterTheLastEvent_HasAnEventAtOnce()
    {
        var arrivals = Moments((night, at) =>
            night.Readings[at].SensesSomebody &&
            night.IsNobodySensed(at, TenSeconds) && !night.HasOpenedWithin(at, TwoMinutes));
        var withoutTheRadar = arrivals.Where(IsWithoutTheRadar).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(CountIn(OperatingState.Fault, withoutTheRadar), Is.GreaterThan(100),
                "Too few come in Fault with the radar out.");
            Assert.That(CountIn(OperatingState.Detection, withoutTheRadar), Is.GreaterThan(20),
                "Too few come in Detection with the radar out.");
            Assert.That(CountIn(OperatingState.Boot, arrivals), Is.GreaterThan(20), "Too few come in Boot.");
            Assert.That(arrivals.Where(HasNoEvent).Select(Told), Is.Empty, "Somebody was never noted.");
        });
    }

    /// <summary>Whoever stays in view, reading after reading in one state, has no second event for it.</summary>
    [Test]
    public void SomebodyWhoStays_HasNoSecondEvent()
    {
        var staying = Moments((night, at) =>
            night.Readings[at].SensesSomebody && night.Readings[at - 1].SensesSomebody &&
            !night.Readings[at].IsAfterASetBack && night.IsSameState(at));

        Assert.Multiple(() =>
        {
            Assert.That(staying, Has.Count.GreaterThan(20_000), "The nights hold too few people who stay to tell.");
            Assert.That(staying.Where(moment => !HasNoEvent(moment)).Select(Told), Is.Empty,
                "Somebody was noted twice.");
        });
    }

    /// <summary>Every reading this holds for, the first two minutes of each night left out.</summary>
    private List<Moment> Moments(Func<Night, int, bool> holds) =>
    [
        .. _nights.SelectMany((night, number) => Enumerable.Range(TwoMinutes, night.Readings.Count - TwoMinutes)
            .Where(at => holds(night, at)).Select(at => new Moment(number, at)))
    ];

    /// <summary>Whether this reading opened no event.</summary>
    private bool HasNoEvent(Moment moment) => !_nights[moment.Night].Results[moment.At].HasOpened;

    /// <summary>How many of these readings were taken while the camera stood in this state.</summary>
    private int CountIn(OperatingState state, IReadOnlyList<Moment> moments) =>
        moments.Count(moment => _nights[moment.Night].StateAt(moment.At) == state);

    /// <summary>Whether the radar was left out of this reading.</summary>
    private bool IsWithoutTheRadar(Moment moment) => !_nights[moment.Night].Readings[moment.At].RadarCounts;

    /// <summary>Whether the clock was set back in the ten seconds of readings before this one.</summary>
    private bool IsSoonAfterASetBack(Moment moment) =>
        Enumerable.Range(moment.At - TenSeconds, TenSeconds)
            .Any(before => _nights[moment.Night].Readings[before].IsAfterASetBack);

    /// <summary>A moment as a person looks it up: which night, how far into it, and the camera's state.</summary>
    private string Told(Moment moment) =>
        $"night {moment.Night}, {moment.At / 2.0} s in, in {_nights[moment.Night].StateAt(moment.At)}";

    /// <summary>One reading, by its night's number and its place in it.</summary>
    private sealed record Moment(int Night, int At);

    /// <summary>A night's readings, and what came of each.</summary>
    private sealed record Night(IReadOnlyList<NightReading> Readings, IReadOnlyList<NightMoment> Results)
    {
        /// <summary>The state this reading was taken in.</summary>
        public OperatingState StateAt(int at) => Results[at].Ticket.State;

        /// <summary>Whether this reading and the one before it were taken in one stay in a state.</summary>
        public bool IsSameState(int at) => Results[at].Ticket.Generation == Results[at - 1].Ticket.Generation;

        /// <summary>Whether nobody was sensed in this many readings before this one, whatever counted then.</summary>
        public bool IsNobodySensed(int at, int readings) =>
            Before(at, readings).All(before => !Readings[before].SensesSomebody);

        /// <summary>
        /// Whether the readings before this one prove that nobody was there: this many in which the radar counted and
        /// nobody was sensed. A clock set back makes them one reading longer, and no more.
        /// </summary>
        public bool IsQuiet(int at, int readings)
        {
            var counted = 0;
            for (var before = at - 1; before >= 0 && counted < readings; before--)
            {
                if (Readings[before] is not { RadarCounts: true, SensesSomebody: false })
                    return false;
                if (!Readings[before].IsAfterASetBack)
                    counted++;
            }

            return counted == readings;
        }

        /// <summary>Whether an event opened less than this many readings before this one.</summary>
        public bool HasOpenedWithin(int at, int readings) =>
            Before(at, readings - 1).Any(before => Results[before].HasOpened);

        /// <summary>The places of this many readings, the last of them just before this one.</summary>
        private static IEnumerable<int> Before(int at, int readings) => Enumerable.Range(at - readings, readings);
    }
}
