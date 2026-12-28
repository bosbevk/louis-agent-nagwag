using System.Text.Json;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Tests.Health.Reporting.Temperatures;

/// <summary>
/// The health says how warm the Pi's chip is, just as it was read and with the time it was read. When it can't say, it
/// says so and why, and never gives a zero or a number that got too old.
/// </summary>
public sealed class EyeWarmthTests
{
    /// <summary>A temperature with every digit the Pi gives.</summary>
    private const double Celsius = 58.532;

    /// <summary>How old the last number may get.</summary>
    private static readonly TimeSpan LongestAge = TimeSpan.FromSeconds(32);

    /// <summary>How long a test waits, in real time, for what must come though the clock stands still.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private WarmthRig _rig = null!;

    /// <summary>A health served anew for each test.</summary>
    [SetUp]
    public async Task SetUp() => _rig = await WarmthRig.ServedAsync();

    /// <summary>The server goes with its test.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// Whatever state the camera is in, Fault above all, the health gives the chip's number as it was read, or says
    /// that it can't be read.
    /// </summary>
    [Test]
    public async Task TheHealth_SaysHowWarmThePiIs_InEveryState(
        [Values] OperatingState state, [Values(Celsius, null)] double? celsius)
    {
        _rig.Enter(state);
        if (celsius is { } shown)
            _rig.Thermometer.Show(shown);
        else
            _rig.Thermometer.Refuse();

        var page = JsonElement.Parse(await _rig.ReadTextAsync());

        const string now = "2027-01-10T18:00:00Z";
        var expected = celsius is null
            ? new PageWarmth(now, Measured: false, null, null, "unreadable")
            : new PageWarmth(now, Measured: true, Celsius, now, null);
        Assert.Multiple(() =>
        {
            Assert.That(page.GetProperty("state").GetString(), Is.EqualTo(state.Wire()));
            Assert.That(PageWarmth.ReadFrom(page), Is.EqualTo(expected));
        });
    }

    /// <summary>
    /// When no newer number comes, the last one stands with the time it was read for 32 seconds, and a moment later
    /// there is none.
    /// </summary>
    [Test]
    public async Task TheLastNumber_StandsFor32Seconds_WithItsOwnTime()
    {
        _rig.Thermometer.Show(Celsius);
        await _rig.ReadWarmthAsync();
        _rig.Thermometer.Refuse();

        var tenSeconds = await ReadAfterAsync(TimeSpan.FromSeconds(10));
        var atTheAge = await ReadAfterAsync(LongestAge - TimeSpan.FromSeconds(10));
        var pastIt = await ReadAfterAsync(TimeSpan.FromTicks(1));

        const string readAt = "2027-01-10T18:00:00Z";
        Assert.Multiple(() =>
        {
            Assert.That(tenSeconds,
                Is.EqualTo(new PageWarmth("2027-01-10T18:00:10Z", Measured: true, Celsius, readAt, null)));
            Assert.That(atTheAge,
                Is.EqualTo(new PageWarmth("2027-01-10T18:00:32Z", Measured: true, Celsius, readAt, null)));
            Assert.That(pastIt, Is.EqualTo(
                new PageWarmth("2027-01-10T18:00:32.0000001Z", Measured: false, null, null, "unreadable")));
        });
    }

    /// <summary>
    /// A clock set right by an hour between the read and the answer changes nothing in how old the number is, nor in
    /// how long it stands.
    /// </summary>
    [TestCase(1)]
    [TestCase(-1)]
    public async Task AJumpOfTheTimeOfDay_ChangesNoAge(int hours)
    {
        _rig.Thermometer.Show(Celsius);
        await _rig.ReadWarmthAsync();
        _rig.Thermometer.Refuse();
        _rig.Clock.Jump(TimeSpan.FromHours(hours));

        var tenSeconds = await ReadAfterAsync(TimeSpan.FromSeconds(10));
        var atTheAge = await ReadAfterAsync(LongestAge - TimeSpan.FromSeconds(10));
        var pastIt = await ReadAfterAsync(TimeSpan.FromTicks(1));

        Assert.Multiple(() =>
        {
            Assert.That((tenSeconds?.Celsius, tenSeconds?.Age()), Is.EqualTo((Celsius, TimeSpan.FromSeconds(10))));
            Assert.That((atTheAge?.Celsius, atTheAge?.Age()), Is.EqualTo((Celsius, LongestAge)));
            Assert.That((pastIt?.Celsius, pastIt?.Missing), Is.EqualTo(((double?)null, "unreadable")));
        });
    }

    /// <summary>
    /// The whole of what the health says of its warmth, letter for letter, with a number read six seconds before the
    /// answer. No limit stands beside it and nothing is said of the camera, and both are written as null.
    /// </summary>
    [Test]
    public async Task ANumber_IsWrittenLetterForLetter()
    {
        _rig.Clock.Advance(TimeSpan.FromSeconds(1));
        _rig.Thermometer.Show(Celsius);
        await _rig.ReadTextAsync();
        _rig.Thermometer.Refuse();
        _rig.Clock.Advance(TimeSpan.FromSeconds(6));

        await AssertTheWarmthIsAsync("""{"measured":true,"value":58.532}""", "\"2027-01-10T18:00:01Z\"", "null");
    }

    /// <summary>The same with no number, whose value and time are written as null.</summary>
    [Test]
    public async Task AMissingNumber_IsWrittenLetterForLetter()
    {
        _rig.Clock.Advance(TimeSpan.FromSeconds(7));
        _rig.Thermometer.Refuse();

        await AssertTheWarmthIsAsync("""{"measured":false,"value":null}""", "null", "\"unreadable\"");
    }

    /// <summary>
    /// A caller who gives up while the thermometer hangs waits no longer, and the read goes on for whoever asks next.
    /// </summary>
    [Test]
    public async Task ACallerWhoGivesUp_EndsOnlyTheirOwnWaiting()
    {
        _rig.Thermometer.Show(Celsius);
        var hung = _rig.Thermometer.HangRead();
        using var caller = new CancellationTokenSource();
        try
        {
            var asking = _rig.Health.ReadAsync(null!, caller.Token).AsTask();
            await hung.Reached.WaitAsync(Patience);
            await caller.CancelAsync();

            Assert.That(async () => await asking.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        }
        finally
        {
            hung.LetGo();
        }

        Assert.That((await _rig.ReadWarmthAsync())?.Celsius, Is.EqualTo(Celsius));
    }

    /// <summary>What the health tells of the Pi's chip once this much time has passed.</summary>
    private Task<PageWarmth?> ReadAfterAsync(TimeSpan time)
    {
        _rig.Clock.Advance(time);
        return _rig.ReadWarmthAsync();
    }

    /// <summary>
    /// Holds that the health, read at 7 seconds past six, ends with a warmth whose one temperature is this.
    /// </summary>
    private async Task AssertTheWarmthIsAsync(string celsius, string readAt, string missing)
    {
        var temperature =
            $$"""{"of":"pi_chip","celsius":{{celsius}},"readAtUtc":{{readAt}},"missing":{{missing}},"limits":null}""";
        var warmth = $$$"""
            ,"warmth":{"answeredAtUtc":"2027-01-10T18:00:07Z","temperatures":[{{{temperature}}}],"camera":null}}
            """;
        Assert.That(await _rig.ReadTextAsync(), Does.EndWith(warmth));
    }
}
