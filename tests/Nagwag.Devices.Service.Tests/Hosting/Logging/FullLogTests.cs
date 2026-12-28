using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.Tests.Hosting.Logging;

/// <summary>
/// What the service does when its log is full is no setting: it drops the line. How a line looks still is one, and so
/// is how many lines may wait, up to the service's own number.
/// </summary>
public sealed class FullLogTests
{
    /// <summary>.NET's setting for a full log.</summary>
    private const string WhenFull = "Logging:Console:QueueFullMode";

    /// <summary>
    /// A log nobody reads must never hold a sensor's loop, so a full one drops lines with nothing set, with waiting
    /// asked for, and with a null, which .NET reads as waiting.
    /// </summary>
    [Test]
    public async Task AFullLog_DropsLines_WhateverTheSettingsSay()
    {
        KeyValuePair<string, string?>[][] settings = [[], [new(WhenFull, "Wait")], [new(WhenFull, null)]];

        List<ConsoleLoggerQueueFullMode> modes = [];
        foreach (var given in settings)
            modes.Add((await OptionsUnderAsync<ConsoleLoggerOptions>(given)).QueueFullMode);

        Assert.That(modes, Is.All.EqualTo(ConsoleLoggerQueueFullMode.DropWrite));
    }

    /// <summary>
    /// A setting may have fewer lines wait for the log, never more than the service's own 2,500, so a log nobody reads
    /// never fills the memory.
    /// </summary>
    [TestCase("2499", 2499)]
    [TestCase("2501", 2500)]
    [TestCase("2147483647", 2500)]
    public async Task ALongerQueue_IsHeldToTheServicesOwn(string asked, int held)
    {
        var length = new KeyValuePair<string, string?>("Logging:Console:MaxQueueLength", asked);

        var log = await OptionsUnderAsync<ConsoleLoggerOptions>(length);

        Assert.That(log.MaxQueueLength, Is.EqualTo(held));
    }

    /// <summary>
    /// A queue with no room for a line stops the start in a line that names the setting, where .NET alone breaks off
    /// without saying which setting it means.
    /// </summary>
    [TestCase("0")]
    [TestCase("-1")]
    public void AQueueWithNoRoom_IsRefused_NamingItsKey(string asked)
    {
        var builder = CompleteCamera.Create(new PretendCamera(), $"--Logging:Console:MaxQueueLength={asked}");

        var refused = Assert.Catch(() => builder.Build());

        Assert.That(refused?.Message,
            Is.EqualTo("Logging:Console:MaxQueueLength is outside its range: it may be from 1 to 2500."));
    }

    /// <summary>The log's form and the time on each line are still the settings' own.</summary>
    [Test]
    public async Task TheLogsFormAndTime_AreStillSettings()
    {
        var form = await OptionsUnderAsync<ConsoleLoggerOptions>(
            new("Logging:Console:FormatterName", ConsoleFormatterNames.Simple),
            new("Logging:Console:MaxQueueLength", "100"));
        var time = await OptionsUnderAsync<SimpleConsoleFormatterOptions>(
            new("Logging:Console:FormatterName", ConsoleFormatterNames.Simple),
            new("Logging:Console:FormatterOptions:TimestampFormat", "HH:mm:ss "));

        Assert.Multiple(() =>
        {
            Assert.That(form.FormatterName, Is.EqualTo(ConsoleFormatterNames.Simple));
            Assert.That(form.MaxQueueLength, Is.EqualTo(100));
            Assert.That(time.TimestampFormat, Is.EqualTo("HH:mm:ss "));
        });
    }

    /// <summary>The log's options in a service built with these settings over its own.</summary>
    private static async Task<TOptions> OptionsUnderAsync<TOptions>(params KeyValuePair<string, string?>[] settings)
    {
        var builder = CompleteCamera.Create(new PretendCamera());
        ((IConfigurationBuilder)builder.Configuration).AddInMemoryCollection(settings);

        await using var service = builder.Build();
        return service.Services.GetRequiredService<IOptionsMonitor<TOptions>>().CurrentValue;
    }
}
