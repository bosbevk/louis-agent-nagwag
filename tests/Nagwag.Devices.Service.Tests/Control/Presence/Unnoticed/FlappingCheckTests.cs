using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;

/// <summary>
/// The sensors' health check keeps failing and answering again. Whoever comes while it answers is written down, one
/// long stay is several events only while a stretch nobody could read is long, and the page says which stretch it is.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class FlappingCheckTests : IAsyncDisposable
{
    /// <summary>How long the check answers, then fails, kept well clear of the two minutes that end a visit.</summary>
    private static readonly TimeSpan Stretch = TimeSpan.FromSeconds(25);

    /// <summary>How far into a stretch somebody comes, and how long they stay.</summary>
    private static readonly TimeSpan Into = TimeSpan.FromSeconds(5);

    private readonly SensorOutDrive _eye = new();

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async ValueTask DisposeAsync() => await _eye.DisposeAsync();

    /// <summary>
    /// Somebody stays for seven minutes through stretches of 25 seconds seen and 25 unseen: they are written down
    /// again every two and a half minutes, the first event still driving, and the page says waiting while unseen.
    /// </summary>
    [Test]
    public async Task AStayThroughAFlappingCheck_IsSaidAgainEveryTwoAndAHalfMinutes()
    {
        await _eye.Rig.StartWatchingAsync();
        await _eye.QuietAsync(Into);
        var opened = new List<int>();
        var said = new List<Readiness>();

        for (var stretch = 0; stretch < 17; stretch++)
        {
            if (stretch > 0)
                await CheckAnswersAsync(stretch % 2 == 0);
            await _eye.StayAsync(stretch == 0 ? Stretch - Into : Stretch);
            opened.Add(_eye.Opened.Count);
            said.Add(Said());
        }

        Assert.Multiple(() =>
        {
            // By the end of each stretch: one from 5 seconds, a second from 150, a third from 300.
            Assert.That(opened, Is.EqualTo(new[] { 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3 }));
            Assert.That(said, Is.EqualTo(Enumerable.Range(0, 17)
                .Select(stretch => stretch % 2 == 0 ? Readiness.Ready : Readiness.Waiting)));
        });
        _eye.AssertOpened(3, Detection, drives: 0);
    }

    /// <summary>
    /// Three people, each in a stretch of their own that the check sees, are written down one each, the camera watching
    /// again before the next one comes.
    /// </summary>
    [Test]
    public async Task VisitorsBetweenTheUnseenStretches_AreWrittenDownOneEach()
    {
        await _eye.Rig.StartWatchingAsync();
        var found = new List<(int Opened, OperatingState State)>();

        for (var visitor = 0; visitor < 3; visitor++)
        {
            await _eye.QuietAsync(Into);
            found.Add((_eye.Opened.Count, _eye.Rig.States.Current));
            await _eye.StayAsync(Into);
            await _eye.QuietAsync(Stretch - Into - Into);
            await CheckAnswersAsync(false);
            await _eye.QuietAsync(Stretch);
            await CheckAnswersAsync(true);
        }

        await _eye.QuietAsync(Into);

        Assert.That(found, Is.EqualTo(new[] { (0, Watching), (1, Watching), (2, Watching) }));
        _eye.AssertOpened(3, Watching);
    }

    /// <summary>With stretches of five seconds, somebody who stays for five minutes is written down once.</summary>
    [Test]
    public async Task AStayThroughAQuickFlap_IsOneEvent()
    {
        await _eye.Rig.StartWatchingAsync();

        for (var flap = 0; flap < 30; flap++)
        {
            await CheckAnswersAsync(true);
            await _eye.StayAsync(Into);
            await CheckAnswersAsync(false);
            await _eye.StayAsync(Into);
        }

        _eye.AssertOpened(1, Detection, drives: 0);
    }

    /// <summary>
    /// With sampling listed as failing, the first good reading counts, though sampling is still listed as it is taken.
    /// </summary>
    [Test]
    public async Task TheFirstGoodReading_AfterSamplingFailed_Counts()
    {
        await _eye.Rig.StartWatchingAsync();
        var failure = new IOException("The sensors' link is lost.");
        _eye.Rig.Presence.FailWith(failure);
        await _eye.StayAsync(TimeSpan.FromSeconds(1.5));
        await ControllerRig.UntilAsync(() => Page().Monitoring.Count > 0, "Sampling failing");

        _eye.Rig.Presence.StopFailing();
        await _eye.StayAsync(TimeSpan.FromMilliseconds(500));
        _eye.Rig.Presence.FailWith(failure);
        await _eye.QuietAsync(Into);

        _eye.AssertOpened(1, Detection, drives: 0);
    }

    /// <summary>The sensors' check answers from now on, or fails, and the camera's health has heard it.</summary>
    private async Task CheckAnswersAsync(bool answers)
    {
        if (answers)
            _eye.Rig.Presence.StopFailingChecks();
        else
            _eye.Rig.Presence.FailChecksWith(new IOException("The sensors' bus stopped answering."));
        await _eye.Rig.Register.RefreshAsync(CancellationToken.None);
    }

    /// <summary>The health page as it stands.</summary>
    private HealthReply Page() =>
        _eye.Rig.Register.Report(_eye.Rig.States.Current, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread);

    /// <summary>What the page says of being ready.</summary>
    private Readiness Said() => Page().Readiness;
}
