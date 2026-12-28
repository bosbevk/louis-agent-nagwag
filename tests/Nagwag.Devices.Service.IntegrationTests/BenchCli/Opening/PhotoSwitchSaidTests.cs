using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.IntegrationTests.Hosting;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

/// <summary>
/// Whoever looks at an Eye that lets a photo be asked for while it watches is told so in three places: its start's log,
/// its health page and what the chat keeps of its opening.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PhotoSwitchSaidTests
{
    /// <summary>What the chat says of it.</summary>
    private const string InTheChat = "Its photo switch is on, so you can ask for a photo while it watches.";

    /// <summary>
    /// With the switch on, the log warns of it once, the page says on, and the chat says what it allows.
    /// </summary>
    [Test]
    public async Task TheSwitch_IsSaidInTheLog_OnTheHealthPage_AndWhenTheChatOpens()
    {
        var said = await StartAndReadAsync("True");

        Assert.Multiple(() =>
        {
            Assert.That(said.Warnings, Has.One.StartsWith("Bench:PicturesInWatching is on: any caller, the AI too,"));
            Assert.That(said.Health.Health?.PicturesInWatching, Is.EqualTo(SwitchState.On), said.Health.Failure);
            Assert.That(OpeningLine.Of(said.Health, EyeParts.Everything), Does.Contain(InTheChat));
        });
    }

    /// <summary>
    /// With it off, neither the log, read once the start has ended, nor the chat speaks of it, and the page says off.
    /// </summary>
    [Test]
    public async Task WithItOff_NoneOfThemSaysIt()
    {
        var said = await StartAndReadAsync("False");

        Assert.Multiple(() =>
        {
            Assert.That(said.Warnings, Has.None.Contains("PicturesInWatching"));
            Assert.That(said.Health.Health?.PicturesInWatching, Is.EqualTo(SwitchState.Off), said.Health.Failure);
            Assert.That(OpeningLine.Of(said.Health, EyeParts.Everything), Does.Not.Contain("photo"));
        });
    }

    /// <summary>
    /// Starts an Eye of pretend parts on its own port with this word for its switch, and reads what it says once it has
    /// started.
    /// </summary>
    private static async Task<Said> StartAndReadAsync(string word)
    {
        using var warnings = new KeptWarnings();
        await using var eye = RealCamera.Create(new PretendCamera(), $"--Bench:PicturesInWatching={word}")
            .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(warnings)))
            .Build();

        await eye.StartAsync();
        var health = await EyeHealthReader.ReadAsync(new Uri($"{RealCamera.LoopbackAddresses[0]}/mcp"),
            EyeHealthLimits.Default);

        return new Said(warnings.Kept, health);
    }

    /// <summary>What an Eye said: every warning of its log, and what a read of its health brought.</summary>
    private sealed record Said(IReadOnlyList<string> Warnings, HealthRead Health);

    /// <summary>Keeps every warning the service writes, whichever part of it writes one.</summary>
    private sealed class KeptWarnings : ILoggerProvider, ILogger
    {
        private readonly ConcurrentQueue<string> _kept = new();

        /// <summary>The warnings kept so far, in order.</summary>
        public IReadOnlyList<string> Kept => [.. _kept];

        /// <summary>The same one for every part.</summary>
        public ILogger CreateLogger(string categoryName) => this;

        /// <summary>Keeps the line when it is a warning.</summary>
        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) _kept.Enqueue(formatter(state, exception));
        }

        /// <summary>Warnings alone are kept.</summary>
        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        /// <summary>No scope is kept.</summary>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        /// <summary>Nothing is held to let go.</summary>
        public void Dispose()
        {
        }
    }
}
