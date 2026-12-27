using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Lights.Reporting;
using Nagwag.Devices.Service.Messages.Reads;
using Nagwag.Devices.Service.Messages.Reads.Holes;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Lights.Reporting;

/// <summary>
/// The lights' reading at nagwag://infrared, behind the camera's real read gate, over the real driver on the pretend
/// lights and a clock only a test moves: the loop's latest trusted pass, never older than the stale age, read in every
/// state and while latched, and a failed read that marks the lights down once it is stale or the lights have stopped.
/// </summary>
public sealed class LightsResourceTests
{
    /// <summary>A current well past what the lights may draw.</summary>
    private const double TooMuch = 2.0;

    /// <summary>The board's temperature the pretend lights read until a test warms it.</summary>
    private const double Room = 25;

    private static readonly TimeSpan Patience = LightsRig.Patience;

    private LightsRig _rig = null!;

    /// <summary>The lights qualified and ok, the camera in Boot.</summary>
    [SetUp]
    public async Task SetUp() => _rig = await LightsRig.StartAsync();

    /// <summary>The rig goes with the test.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// The camera composed as the program composes it lists the reading at its address, under its contract name, as
    /// JSON, with its title and a description a reader can go by.
    /// </summary>
    [Test]
    public async Task TheReading_IsListed_AtItsAddress_WithItsTitle_AndADescription()
    {
        await using var service = CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow())
            .WithWebHost(web => web.UseTestServer())
            .Build();
        var server = InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        await service.StartAsync();
        await using var client = await InMemoryDeviceHost.ConnectAsync(server);

        var listed = await client.ListResourcesAsync().AsTask().WaitAsync(Patience);

        var reading = listed.SingleOrDefault(resource => resource.Uri == "nagwag://infrared");
        Assert.That(reading, Is.Not.Null, "nagwag://infrared isn't listed");
        Assert.Multiple(() =>
        {
            Assert.That(reading!.Name, Is.EqualTo("infrared"));
            Assert.That(reading.MimeType, Is.EqualTo("application/json"));
            Assert.That(reading.Title, Is.EqualTo("infrared.reading"));
            Assert.That(reading.Description, Is.Not.Null.And.Not.Empty);
        });
    }

    /// <summary>
    /// Each read answers the loop's latest trusted pass, what it read and when its read began, never older than the
    /// stale age.
    /// </summary>
    [Test]
    public async Task EachRead_IsTheLoopsLatestTrustedPass_NeverOlderThanTheStaleAge()
    {
        var staleAge = _rig.Hardware.Limits.StaleAge;

        foreach (var celsius in (double[])[31, 33.5])
        {
            _rig.Hardware.Warm(celsius);
            var passBegan = _rig.Clock.GetUtcNow() + _rig.Hardware.Limits.SamplingPeriod;
            await PassAsync(() => BoardIs(celsius));

            var json = await ReadJsonAsync();

            var readAt = json.GetProperty("readAtUtc").GetDateTimeOffset();
            Assert.Multiple(() =>
            {
                Assert.That(BoardOf(json), Is.EqualTo(celsius));
                Assert.That(json.GetProperty("readAtUtc").GetString(), Does.EndWith("Z"));
                Assert.That(readAt, Is.EqualTo(passBegan));
                Assert.That(_rig.Clock.GetUtcNow() - readAt, Is.LessThanOrEqualTo(staleAge));
            });
        }
    }

    /// <summary>
    /// A pass whose current wasn't measured is still a reading, not a failure: the read answers it, the current marked
    /// not measured with no number, and the board as it was read.
    /// </summary>
    [Test]
    public async Task AnUnmeasuredValue_IsReadAsNotMeasured_NotAFailure()
    {
        await UnmeasuredCurrentPassAsync();

        var json = await ReadJsonAsync();

        var current = json.GetProperty("currentAmps");
        Assert.Multiple(() =>
        {
            Assert.That(current.GetProperty("measured").GetBoolean(), Is.False);
            Assert.That(current.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(BoardOf(json), Is.EqualTo(Room));
        });
    }

    /// <summary>
    /// The reading's exact text on the wire, an unmeasured current beside a measured board, with the time its pass
    /// began written in UTC with a Z.
    /// </summary>
    [Test]
    public async Task TheReadingsText_IsPinned()
    {
        var passBegan = await UnmeasuredCurrentPassAsync();

        var text = await ReadTextAsync();

        const string current = """{"measured":false,"value":null}""";
        const string board = """{"measured":true,"value":25}""";
        var time = passBegan.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        var pinned = $$"""{"currentAmps":{{current}},"boardCelsius":{{board}},"readAtUtc":"{{time}}Z"}""";
        IEqualityComparer<string?> ordinal = StringComparer.Ordinal;
        Assert.That(text, Is.EqualTo(pinned).Using(ordinal));
    }

    /// <summary>
    /// With no pass trusted since, the last trusted one is read up to the stale age, and past it the read fails,
    /// never handing back the old value.
    /// </summary>
    [Test]
    public async Task APassPastTheStaleAge_IsAFailedRead_NeverTheOldValue()
    {
        _rig.Hardware.StopMeasuringTemperature();

        PassTime(StalePeriods() - 1);
        var atTheStaleAge = await ReadJsonAsync();
        PassTime(1);
        var past = await FailedReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(BoardOf(atTheStaleAge), Is.EqualTo(Room));
            AssertLeftAsTheFixedMessage(past);
        });
    }

    /// <summary>Lights whose loop has stopped answer a failed read, never the reading they last trusted.</summary>
    [Test]
    public async Task AStoppedLoop_IsAFailedRead_NeverTheOldValue()
    {
        var before = await ReadJsonAsync();

        await _rig.Driver.StopAsync(CancellationToken.None).WaitAsync(Patience);
        var stopped = await FailedReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(BoardOf(before), Is.EqualTo(Room));
            AssertLeftAsTheFixedMessage(stopped);
        });
    }

    /// <summary>
    /// A failed read goes the one way every call to a driver goes, so the lights' health reads no response at once,
    /// with no refresh between.
    /// </summary>
    [Test]
    public async Task AFailedRead_GoesThroughPartCalls_AndShowsInHealth()
    {
        _rig.Hardware.StopMeasuringTemperature();
        var before = _rig.LightsHealth;

        PassTime(StalePeriods());
        await FailedReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_rig.LightsHealth,
                Is.EqualTo(new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable,
                    PartReason.NoResponse)));
        });
    }

    /// <summary>Lights latched by an over-current still answer their reading, the one that tripped them.</summary>
    [Test]
    public async Task TheReading_IsReadWhileLatched()
    {
        _rig.WalkTo(Verification);
        var lit = await _rig.CallAsync(LightsOutput.On);
        Assert.That(lit.IsError, Is.Not.True, LightsRig.TextOf(lit));
        _rig.Hardware.Draw(TooMuch);

        await PassAsync(() => _rig.Driver.ReadLatest().Reading.CurrentAmps == Measurement.Of(TooMuch));
        var reason = await UntilLatchedAsync();
        var json = await ReadJsonAsync();

        Assert.Multiple(() =>
        {
            Assert.That(reason, Is.EqualTo(PartReason.OverCurrent));
            Assert.That(_rig.Hardware.IsLit, Is.False);
            Assert.That(json.GetProperty("currentAmps").GetProperty("measured").GetBoolean(), Is.True);
            Assert.That(json.GetProperty("currentAmps").GetProperty("value").GetDouble(), Is.EqualTo(TooMuch));
        });
    }

    /// <summary>The reading is read in each of the camera's nine states, through the camera's real read gate.</summary>
    [Test]
    public async Task TheReading_IsRead_InEveryState([Values] OperatingState state)
    {
        _rig.WalkTo(state);

        var json = await ReadJsonAsync();

        Assert.That(BoardOf(json), Is.EqualTo(Room));
    }

    /// <summary>
    /// An extreme reading that is still a number is answered as it is, and the service decides nothing from it: the
    /// read marks nothing down, switches nothing and leaves the camera's state as it was.
    /// </summary>
    [Test]
    public async Task AnExtremeFiniteReading_LeadsToNoDecisionOfTheServices()
    {
        _rig.WalkTo(Watching);
        _rig.Hardware.Warm(double.MaxValue);
        await PassAsync(() => BoardIs(double.MaxValue));

        var json = await ReadJsonAsync();

        Assert.Multiple(() =>
        {
            Assert.That(BoardOf(json), Is.EqualTo(double.MaxValue));
            Assert.That(_rig.LightsHealth, Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_rig.States.Current, Is.EqualTo(Watching));
            Assert.That(_rig.LinesOf<LightsTurn>(), Is.Empty);
            Assert.That(_rig.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A board read as no number at all is never answered: the read gives the last trusted pass until the stale age,
    /// and past it fails, with no NaN ever written.
    /// </summary>
    [Test]
    public async Task ANonFiniteValue_IsRefused()
    {
        _rig.Hardware.Warm(double.NaN);

        PassTime(StalePeriods() - 1);
        var text = await ReadTextAsync();
        PassTime(1);
        var past = await FailedReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(BoardOf(JsonElement.Parse(text)), Is.EqualTo(Room));
            Assert.That(text, Does.Not.Contain("NaN"));
            AssertLeftAsTheFixedMessage(past);
        });
    }

    /// <summary>
    /// A read while a switch holds the lights' turn answers at once, from memory: it never waits for the turn and asks
    /// the hardware nothing.
    /// </summary>
    [Test]
    public async Task ARead_NeverTakesTheLightsTurn()
    {
        _rig.WalkTo(Watching);
        var switching = _rig.Hardware.Hold(LightsCall.Switch);
        var off = _rig.Turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, _rig.States.Ticket,
            CancellationToken.None);
        await switching.Reached.WaitAsync(Patience);

        // Any read of the hardware from here on would hang at this hold.
        var hardwareRead = _rig.Hardware.Hold(LightsCall.Read);
        var json = await ReadJsonAsync();

        Assert.Multiple(() =>
        {
            Assert.That(BoardOf(json), Is.EqualTo(Room));
            Assert.That(off.IsCompleted, Is.False);
            Assert.That(hardwareRead.Reached.IsCompleted, Is.False);
        });
        switching.Release();
        hardwareRead.Release();
        await off.WaitAsync(Patience);
    }

    /// <summary>
    /// Moves the clock one sampling period, so the loop runs its next pass, and waits until that pass is what the
    /// driver keeps.
    /// </summary>
    private async Task PassAsync(Func<bool> kept)
    {
        PassTime(1);
        await ControllerRig.UntilAsync(kept, "The loop's next pass");
    }

    /// <summary>
    /// Lights never switched on stop measuring their current, and the next pass, trusted without it, is what the
    /// driver keeps; gives back when that pass began.
    /// </summary>
    private async Task<DateTimeOffset> UnmeasuredCurrentPassAsync()
    {
        // A trusted pass may lack the current only while the lights may not be on, as the driver's monitor decides;
        // these lights were never switched on, so their marker is clear.
        _rig.Hardware.StopMeasuringCurrent();
        var passBegan = _rig.Clock.GetUtcNow() + _rig.Hardware.Limits.SamplingPeriod;
        await PassAsync(() => !_rig.Driver.ReadLatest().Reading.CurrentAmps.IsMeasured);
        return passBegan;
    }

    /// <summary>Moves the clock on this many sampling periods, one at a time, as the loop sees them.</summary>
    private void PassTime(int periods)
    {
        for (var period = 0; period < periods; period++)
            _rig.Clock.Advance(_rig.Hardware.Limits.SamplingPeriod);
    }

    /// <summary>Whether the driver keeps a pass that read the board at this temperature.</summary>
    private bool BoardIs(double celsius) => _rig.Driver.ReadLatest().Reading.BoardCelsius == Measurement.Of(celsius);

    /// <summary>How many sampling periods first pass the stale age.</summary>
    private int StalePeriods() =>
        (int)(_rig.Hardware.Limits.StaleAge / _rig.Hardware.Limits.SamplingPeriod) + 1;

    /// <summary>The lights' own reason once their driver reports them latched, or as it stands at last.</summary>
    private async Task<PartReason?> UntilLatchedAsync()
    {
        var patience = Stopwatch.StartNew();
        var health = await _rig.Driver.CheckHealthAsync(CancellationToken.None);
        while (health.Single().Reason != PartReason.OverCurrent && patience.Elapsed < Patience)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10));
            health = await _rig.Driver.CheckHealthAsync(CancellationToken.None);
        }

        return health.Single().Reason;
    }

    /// <summary>Reads the lights' reading, one JSON text at its address; a refusal fails the test.</summary>
    private async Task<string> ReadTextAsync()
    {
        ReadResourceResult read;
        try
        {
            read = await _rig.Client.ReadResourceAsync(LightsResource.Address).AsTask().WaitAsync(Patience);
        }
        catch (McpProtocolException refused)
        {
            Assert.Fail($"The reading was refused: {refused.ErrorCode}, {refused.Message}");
            throw new UnreachableException();
        }

        Assert.That(read.Contents, Has.Count.EqualTo(1), "The reading is one item");
        var text = read.Contents[0] as TextResourceContents;
        Assert.That(text, Is.Not.Null, "The reading is text");
        Assert.Multiple(() =>
        {
            Assert.That(text!.Uri, Is.EqualTo(LightsResource.Address));
            Assert.That(text.MimeType, Is.EqualTo("application/json"));
        });
        return text!.Text;
    }

    /// <summary>Reads the lights' reading, and parses it as JSON.</summary>
    private async Task<JsonElement> ReadJsonAsync() => JsonElement.Parse(await ReadTextAsync());

    /// <summary>The failure a read of the lights' reading answers; a read that answers fails the test.</summary>
    private async Task<McpProtocolException> FailedReadAsync()
    {
        try
        {
            await _rig.Client.ReadResourceAsync(LightsResource.Address).AsTask().WaitAsync(Patience);
        }
        catch (McpProtocolException failed)
        {
            return failed;
        }

        Assert.Fail("The reading was answered");
        throw new UnreachableException();
    }

    /// <summary>
    /// A failed read reached its caller as the read gate's fixed message at the internal-error code, and the gate
    /// logged the lights' no response once, at Warning.
    /// </summary>
    private void AssertLeftAsTheFixedMessage(McpProtocolException failed)
    {
        var noResponse = new ReadPartFailedHoles(LightsResource.Address, PartReason.NoResponse.Wire());
        Assert.Multiple(() =>
        {
            Assert.That(failed.ErrorCode, Is.EqualTo(McpErrorCode.InternalError));
            Assert.That(failed.Message, Does.EndWith(MessageText.Template(ReadToolMessage.ReadFailed)));
            Assert.That(_rig.LinesOf<ReadGate>(),
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(ReadMessage.ReadPartFailed, noResponse)) }));
        });
    }

    /// <summary>The board's temperature a reading answered, which must have been measured.</summary>
    private static double BoardOf(JsonElement json)
    {
        var board = json.GetProperty("boardCelsius");
        Assert.That(board.GetProperty("measured").GetBoolean(), Is.True, "The board was measured");
        return board.GetProperty("value").GetDouble();
    }
}
