using System.Net;
using System.Net.Sockets;
using Nagwag.Bench.Checks.Pretend;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Pretend;

/// <summary>
/// Only an Eye with nothing real behind it gets through, and one that doesn't say counts as real.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PretendCheckTests
{
    /// <summary>
    /// What an Eye says when all but its head is pretend. Nothing watches how that head does, so only its absence from
    /// the pretend parts tells it is real.
    /// </summary>
    internal const string RealHead = $$"""
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"speaker","condition":"ok","reason":null},
        {"part":"head_position","condition":"not_monitored","reason":"no_driver"}],
        "heldWork":null,"monitoring":[],"pretendParts":["camera_module","radar","heat_sensor","thermal_sensor",
        "infrared_lights","speaker","board_link"],"picturesInWatching":"off","newestEvent":null,
        {{AnsweringEye.UnreadWarmth}}}
        """;

    /// <summary>The same with its head pretend too, so nothing in it is real.</summary>
    internal const string AllPretend = $$"""
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"speaker","condition":"ok","reason":null},
        {"part":"head_position","condition":"not_monitored","reason":"no_driver"}],
        "heldWork":null,"monitoring":[],"pretendParts":["camera_module","head_position","radar","heat_sensor",
        "thermal_sensor","infrared_lights","speaker","board_link"],"picturesInWatching":"off","newestEvent":null,
        {{AnsweringEye.UnreadWarmth}}}
        """;

    /// <summary>
    /// What an Eye says when a part that has no pretend one, and so is never listed as pretend, has a real one working
    /// in it.
    /// </summary>
    private const string RealMicrophones = $$"""
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"speaker","condition":"ok","reason":null},
        {"part":"servo_supply","condition":"not_monitored","reason":"no_driver"},
        {"part":"microphones","condition":"ok","reason":null}],
        "heldWork":null,"monitoring":[],"pretendParts":["camera_module","head_position","radar","heat_sensor",
        "thermal_sensor","infrared_lights","speaker","board_link"],"picturesInWatching":"off","newestEvent":null,
        {{AnsweringEye.UnreadWarmth}}}
        """;

    /// <summary>The same with a real supply for its motors, one that is failing.</summary>
    private const string RealSupply = $$"""
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"speaker","condition":"ok","reason":null},
        {"part":"servo_supply","condition":"unavailable","reason":"not_checked_yet"}],
        "heldWork":null,"monitoring":[],"pretendParts":["camera_module","head_position","radar","heat_sensor",
        "thermal_sensor","infrared_lights","speaker","board_link"],"picturesInWatching":"off","newestEvent":null,
        {{AnsweringEye.UnreadWarmth}}}
        """;

    /// <summary>What says nothing of its parts at all, which proves none of them pretend.</summary>
    private const string EmptyHealth = $$"""
        {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[],
        "picturesInWatching":"off","newestEvent":null,{{AnsweringEye.UnreadWarmth}}}
        """;

    /// <summary>What has something real in it, or doesn't say, is refused, and the refusal names where it is.</summary>
    [TestCase(RealHead)]
    [TestCase(RealMicrophones)]
    [TestCase(RealSupply)]
    [TestCase(EmptyHealth)]
    public async Task AnEyeThatIsntAllPretend_IsRefused(string health)
    {
        await using var eye = await AnsweringEye.StartAsync(health);
        var read = await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default);
        Assert.That(read.Health, Is.Not.Null, read.Failure);

        Assert.That(() => PretendCheck.RequireAsync(eye.Address, EyeHealthLimits.Default),
            Throws.TypeOf<NotPretendException>().With.Message.Contains(eye.Address.ToString()));
    }

    /// <summary>With nothing there to answer, nobody can say it is pretend.</summary>
    [Test]
    public void WithNothingThere_ItIsRefused()
    {
        using var closed = new TcpListener(IPAddress.Loopback, 0);
        closed.Start();
        var address = new Uri($"http://127.0.0.1:{((IPEndPoint)closed.LocalEndpoint).Port}/mcp");
        closed.Stop();

        Assert.That(() => PretendCheck.RequireAsync(address, EyeHealthLimits.Default),
            Throws.TypeOf<NotPretendException>());
    }

    /// <summary>The pretend Eye itself gets through.</summary>
    [Test]
    public async Task ThePretendEye_GetsThrough()
    {
        await using var eye = await PretendEye.StartAsync();

        Assert.That(() => PretendCheck.RequireAsync(eye.Address, EyeHealthLimits.Default), Throws.Nothing);
    }
}
