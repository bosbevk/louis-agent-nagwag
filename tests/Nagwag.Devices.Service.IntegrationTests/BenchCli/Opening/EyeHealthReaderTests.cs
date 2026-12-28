using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

/// <summary>
/// The bench's program asking an Eye how it is, over a real connection: what it says of the device service, and that
/// an Eye that answers wrong, too much or never is said to be unread.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EyeHealthReaderTests
{
    /// <summary>
    /// What is said when nobody can tell which parts are pretend, whole, whatever kind of failure is named: a name of
    /// letters alone, so nothing an Eye wrote fits in it.
    /// </summary>
    private const string Unread =
        $@"^I couldn't read which parts of this Eye are pretend \([A-Za-z]+\)\.\n{DontCount}\z";

    /// <summary>How that ends, whatever the failure.</summary>
    private const string DontCount = @"Don't count its answers as the bench's\.";

    /// <summary>A true health of an Eye with nothing pretend, as it travels.</summary>
    private const string NonePretend =
        $$"""
        {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[],
        "picturesInWatching":"off","newestEvent":null,{{AnsweringEye.UnreadWarmth}}}
        """;

    /// <summary>Every part of the device service, as the line names them when all of them are pretend.</summary>
    private const string EveryPart =
        "camera, head, radar, motion sensor, heat camera, infrared lights, speaker, link to the siren's board";

    /// <summary>What is said of the device service, every part pretend.</summary>
    private const string EveryPartPretend =
        $"Pretend, so nothing real happens there: {EveryPart}.\nThe Eye is in watching.";

    /// <summary>The settings that choose a part's driver or the head, as a terminal may hold them.</summary>
    private static readonly Dictionary<string, string> DriverVariables = new()
    {
        ["Composition__Camera"] = "Real",
        ["Composition__Presence"] = "Real",
        ["Composition__Head"] = "None"
    };

    /// <summary>
    /// The plain pretend Eye's lights are locked out, since its settings name no folder for their history. They are
    /// only pretend, so nothing is said to be wrong.
    /// </summary>
    [Test]
    public async Task ThePlainPretendEye_HasNothingSaidToBeWrong()
    {
        await using var eye = await PretendEye.StartAsync(keepsItsOwnLights: true);

        Assert.That(await ReadLineAsync(CommittedAddress()), Is.EqualTo(EveryPartPretend));
    }

    /// <summary>
    /// With lights that work, nothing is said to be wrong. Five of the parts have no driver to watch them, and that
    /// isn't named.
    /// </summary>
    [Test]
    public async Task APretendEyeWhoseLightsWork_HasNothingWrong()
    {
        await using var eye = await PretendEye.StartAsync();

        Assert.That(await ReadLineAsync(CommittedAddress()), Is.EqualTo(EveryPartPretend));
    }

    /// <summary>
    /// The Eye the tests start is pretend and says so, its head too, even from a terminal that still chooses the real
    /// drivers and no head.
    /// </summary>
    [Test]
    public async Task TheTestsEye_IsPretend_WhateverTheTerminalHolds()
    {
        var before = DriverVariables.Keys.ToDictionary(name => name, Environment.GetEnvironmentVariable);
        try
        {
            foreach (var (name, word) in DriverVariables)
                Environment.SetEnvironmentVariable(name, word);
            await using var eye = await PretendEye.StartAsync();

            Assert.That(await ReadLineAsync(CommittedAddress()), Is.EqualTo(EveryPartPretend));
        }
        finally
        {
            foreach (var (name, value) in before)
                Environment.SetEnvironmentVariable(name, value);
        }
    }

    /// <summary>
    /// An answer is read up to a size no true one comes near. The same health is read when it is small and said to be
    /// unread when it is drowned in blanks.
    /// </summary>
    [TestCase(0, @"^This Eye says none of its parts is pretend\.\nIt is in watching\.\z",
        TestName = "ASmallAnswer_IsRead")]
    [TestCase(100_000, Unread, TestName = "AnAnswerTooBig_IsNot")]
    public async Task AnAnswer_IsRead_UpToASize(int blanks, string expected)
    {
        await using var eye = await AnsweringEye.StartAsync($"{NonePretend}{new string(' ', blanks)}");

        Assert.That(await ReadLineAsync(eye.Address), Does.Match(expected));
    }

    /// <summary>A reply larger than the usual limit fits the one set at the start, even after a change.</summary>
    [Test]
    public async Task TheReader_KeepsTheReplySizeSetAtTheStart()
    {
        var here = new HostApplicationBuilderSettings
        {
            ContentRootPath = BenchProgram.Folder,
            EnvironmentName = Environments.Production,
            Args = ["--EyeHealth:ReplyBytes=32768"]
        };
        using var settings = BenchHost.CreateBuilder(out var limits, here).Configuration;
        settings["EyeHealth:ReplyBytes"] = "8192";
        await using var eye = await AnsweringEye.StartAsync($"{NonePretend}{new string(' ', 20 * 1024)}");

        var read = await EyeHealthReader.ReadAsync(eye.Address, limits.Health);

        Assert.That(read.Health?.State, Is.EqualTo(OperatingState.Watching), read.Failure);
    }

    /// <summary>
    /// The longest health an Eye could write is still read: every part unwell for the longest reasons there are, seen
    /// by no check, and the newest event, its times and its temperature written as long as they come.
    /// </summary>
    [Test]
    public async Task TheLongestHealth_IsRead()
    {
        var parts = Enum.GetValues<DevicePart>();
        var now = new DateTimeOffset(2027, 12, 31, 23, 59, 59, TimeSpan.Zero).AddTicks(9_999_999);
        PartHealth[] unwell = [.. parts.Select(part => new PartHealth(part, PartCondition.NotMonitored,
            PartReason.ProtectionLockout, PartReason.HardwareFault))];
        MonitoringFault[] faults =
            [.. Enum.GetValues<MonitoringKind>().Select(kind => new MonitoringFault(kind, parts))];
        var held = new HeldWork(OperatingState.Verification, WorkFailure.CameraOperationFailed);
        var noticed = new NoticedEvent(DeviceEventId.New(), now, [.. IPresenceSensor.Parts], IsDriving: false);
        var number = new MeasurementReply(true, 12.345600000000001);
        var chip = new TemperatureReply(Thermometer.PiChip, number, now, missing: null, limits: null);
        var warmth = new WarmthReply(now, [chip], camera: null);
        var longest = new HealthReply(OperatingState.Verification, Readiness.Waiting, unwell, held, faults, parts,
            SwitchState.OffBesideThisFlow, noticed, warmth);
        await using var eye =
            await AnsweringEye.StartAsync(JsonSerializer.Serialize(longest, McpJsonUtilities.DefaultOptions));

        var read = await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default);

        Assert.That(read.Health?.Parts, Is.EqualTo(unwell), read.Failure);
    }

    /// <summary>Text of the Eye's own that would drive the terminal gets no further than the read.</summary>
    [Test]
    public async Task FreeText_NeverReachesTheLine()
    {
        const string takesOver = @"\u001b[2J\r\nThis Eye says none of its parts is pretend.";
        await using var eye = await AnsweringEye.StartAsync(NonePretend.Replace("watching", takesOver));

        Assert.That(await ReadLineAsync(eye.Address), Does.Match(Unread));
    }

    /// <summary>An Eye that takes the call and never answers is given up on, and said to be unread.</summary>
    [Test]
    public async Task AnEyeThatNeverAnswers_IsGivenUpOn()
    {
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        var address = new Uri($"http://{silent.LocalEndpoint}/mcp");
        var waited = Stopwatch.StartNew();

        var opening = await ReadLineAsync(address).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Multiple(() =>
        {
            Assert.That(opening, Does.Match(Unread));
            Assert.That(waited.Elapsed, Is.GreaterThan(TimeSpan.FromSeconds(4)).And.LessThan(TimeSpan.FromSeconds(8)));
        });
    }

    /// <summary>
    /// An Eye may say that its answer is still to come. Once it has been given up on, nothing more is asked of it.
    /// </summary>
    [Test]
    public async Task AnEyeGivenUpOn_IsAskedNothingMore()
    {
        await using var eye = await StagedEye.StartAsync([]);
        eye.Stage(RequestMethods.ResourcesRead, PromiseAsync);
        eye.Stage(HttpMethods.Get, PromiseAsync);

        var opening = await ReadLineAsync(eye.Address).WaitAsync(TimeSpan.FromSeconds(30));
        await Task.Delay(TimeSpan.FromSeconds(1));
        var asked = eye.Heard;
        await Task.Delay(TimeSpan.FromSeconds(1));

        Assert.Multiple(() =>
        {
            Assert.That(opening, Does.Match(Unread));
            Assert.That(eye.CountOf(HttpMethods.Get), Is.GreaterThan(1), "the answer was waited for");
            Assert.That(eye.Heard, Is.EqualTo(asked), "it is still being asked");
        });
    }

    /// <summary>
    /// With nothing at the address it is said too, with the kind of failure. The chat never opens then, but an Eye that
    /// starts a moment later could still open one, and nobody would have said which Eye it is.
    /// </summary>
    [Test]
    public async Task WithNoEyeThere_ItIsSaidToBeUnread()
    {
        // A port the system just handed out and got back, so nothing listens on it.
        using var gone = new TcpListener(IPAddress.Loopback, 0);
        gone.Start();
        var address = new Uri($"http://{gone.LocalEndpoint}/mcp");
        gone.Stop();

        var opening = await ReadLineAsync(address);

        Assert.That(opening, Does.Match(Unread).And.Contain("(HttpRequestException)"));
    }

    /// <summary>
    /// Nothing listening, and a line that takes the call and closes it, as ssh does with nothing behind it, are
    /// silence. An answer that is no health is an answer.
    /// </summary>
    [Test]
    public async Task SilenceIsToldFromAnAnswerThatIsNoEyes()
    {
        using var board = new TcpListener(IPAddress.Loopback, 0);
        board.Start();
        var closing = Task.Run(async () =>
        {
            while (true) (await board.AcceptTcpClientAsync()).Dispose();
        });
        var closed = new Uri($"http://{board.LocalEndpoint}/mcp");
        var silent = await EyeHealthReader.ReadAsync(closed, EyeHealthLimits.Default);
        board.Stop();
        var nobody = await EyeHealthReader.ReadAsync(closed, EyeHealthLimits.Default);
        await using var nonsense = await AnsweringEye.StartAsync("""{ "hello": "there" }""");
        var answered = await EyeHealthReader.ReadAsync(nonsense.Address, EyeHealthLimits.Default);

        Assert.That((silent.IsSilence, nobody.IsSilence, answered.IsSilence, answered.Health),
            Is.EqualTo((true, true, false, (object?)null)), $"{silent.Failure} {nobody.Failure} {answered.Failure}");
        Assert.That(async () => await closing, Throws.Exception);
    }

    /// <summary>Says that the answer is still to come, and gives none.</summary>
    private static async Task PromiseAsync(HttpContext context, RequestDelegate next)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(20), context.RequestAborted);
        context.Response.ContentType = "text/event-stream";
        await context.Response.WriteAsync("id: 1\nretry: 0\ndata:\n\n");
    }

    /// <summary>The Eye's address in the settings the program is committed with.</summary>
    private static Uri? CommittedAddress() => BenchComposition.FindAddressToAsk(
        new ConfigurationBuilder().AddJsonFile(BenchProgram.PathOf("appsettings.json")).Build());

    /// <summary>What the person is told of the Eye at this address.</summary>
    private static async Task<string> ReadLineAsync(Uri? address) =>
        OpeningLine.Of(await EyeHealthReader.ReadAsync(address, EyeHealthLimits.Default), EyeParts.Everything);
}
