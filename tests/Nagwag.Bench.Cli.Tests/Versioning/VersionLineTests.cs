using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Versioning;

namespace Nagwag.Bench.Cli.Tests.Versioning;

/// <summary>What the program says of which version it is, on the screen and in the log.</summary>
public sealed class VersionLineTests
{
    private static readonly DateTimeOffset BuiltAt = new(2026, 12, 29, 6, 8, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));

    /// <summary>The person's own zone, two hours ahead of UTC.</summary>
    [SetUp]
    public void PutThePersonAhead() =>
        _clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two east", TimeSpan.FromHours(2), null, null));

    /// <summary>A whole stamp says the number and, in the person's own time, when it was built.</summary>
    [Test]
    public void AFullStamp_SaysItsNumberAndTime()
    {
        var stamp = new BuildStamp(48, "4bf394c5", HasChanges: false, BuiltAt);

        Assert.That(VersionLine.Of(stamp, _clock), Is.EqualTo("Version 0.1.48, built 29 December 08:08"));
    }

    /// <summary>A build nobody gave a number says so, and never a wrong one.</summary>
    [Test]
    public void AStampWithoutANumber_SaysItIsUnknown()
    {
        var stamp = new BuildStamp(null, null, HasChanges: false, BuiltAt);

        Assert.That(VersionLine.Of(stamp, _clock), Is.EqualTo("Version unknown, built 29 December 08:08"));
    }

    /// <summary>Built with files not committed, so two programs with one number are never taken for one.</summary>
    [Test]
    public void AStampWithChanges_SaysSo()
    {
        var stamp = new BuildStamp(48, "4bf394c5", HasChanges: true, BuiltAt);

        Assert.That(VersionLine.Of(stamp, _clock),
            Is.EqualTo("Version 0.1.48 with changes, built 29 December 08:08"));
    }

    /// <summary>A time nobody could read is left out.</summary>
    [Test]
    public void AStampWithoutATime_LeavesItOut()
    {
        var stamp = new BuildStamp(48, "4bf394c5", HasChanges: false, BuiltAt: null);

        Assert.That(VersionLine.Of(stamp, _clock), Is.EqualTo("Version 0.1.48"));
    }

    /// <summary>The log says which commit it was built from; the screen never does.</summary>
    [Test]
    public void TheLog_HasTheCommit_AndTheScreenDoesNot()
    {
        var stamp = new BuildStamp(48, "4bf394c5", HasChanges: false, BuiltAt);
        var log = new KeptLog();

        VersionLine.WriteTo(log, stamp, _clock);

        Assert.Multiple(() =>
        {
            Assert.That(log.Lines,
                Is.EqualTo(new[] { "Version 0.1.48, built 29 December 08:08, commit 4bf394c5" }));
            Assert.That(VersionLine.Of(stamp, _clock), Does.Not.Contain("4bf394c5"));
        });
    }

    /// <summary>A log that keeps each line it is given.</summary>
    private sealed class KeptLog : ILogger
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
    }
}
