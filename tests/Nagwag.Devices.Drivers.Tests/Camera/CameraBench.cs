using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;
using Nagwag.Devices.Emulators.Camera;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// The camera's driver over the pretend camera hardware, on a fake clock and beside a cool Pi, as each of its tests
/// sets it up: qualified already, or not yet.
/// </summary>
internal sealed class CameraBench
{
    /// <summary>How long real time is given for a call the test has already decided to finish.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>A driver that hasn't qualified yet.</summary>
    public CameraBench()
    {
        Heat = new CameraHeat(HeatLimits.Highest, Clock);
        Pi = new SteadyPi(Heat, Clock);
        Driver = new CameraDriver(Hardware, QuietWatch.BuildOver(Heat), Journal, Clock);
        Journal.Follow(Driver);
    }

    /// <summary>The clock the driver stamps its pictures with, and measures its hold-off on.</summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero));

    /// <summary>The camera's hardware, which the test fails, holds, gives a sensor time and counts.</summary>
    public PretendCameraHardware Hardware { get; } = new();

    /// <summary>What the driver's stills told of that camera's heat.</summary>
    public CameraHeat Heat { get; }

    /// <summary>The Pi beside it, cool until a test says otherwise.</summary>
    public SteadyPi Pi { get; }

    /// <summary>Every note the driver sent, in order.</summary>
    public RecordingCameraJournal Journal { get; } = new();

    /// <summary>The driver under test.</summary>
    public CameraDriver Driver { get; }

    /// <summary>A driver that has qualified, with its one still taken.</summary>
    public static async Task<CameraBench> QualifiedAsync()
    {
        var bench = new CameraBench();
        await bench.Driver.QualifyAsync(CancellationToken.None);
        return bench;
    }

    /// <summary>The watch's round looks at the camera's power now and finds this.</summary>
    public void LookAtThePower(CameraPowerStatus power) => Driver.TakeRound(Heat.BeginLook(), power);

    /// <summary>What the driver's health says of one of its parts now, if it says anything.</summary>
    public async Task<PartHealth?> HealthOfAsync(DevicePart part)
    {
        var health = await Driver.CheckHealthAsync(CancellationToken.None);
        return health.SingleOrDefault(answer => answer.Part == part);
    }

    /// <summary>What asking for a usual picture threw, or none when one came back.</summary>
    public Task<Exception?> OutcomeOfAPictureAsync() =>
        OutcomeOfAsync(Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));

    /// <summary>
    /// Waits for a call the test has already decided, failing if it doesn't finish in real time, and gives what it
    /// threw, or none when it ended well.
    /// </summary>
    public static async Task<Exception?> OutcomeOfAsync(Task call)
    {
        var first = await Task.WhenAny(call, Task.Delay(Patience));
        Assert.That(first, Is.SameAs(call), "the call never finished");
        try
        {
            await call;
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Waits until a still has reached its hold, failing if it doesn't in real time.</summary>
    public static async Task ReachedAsync(HeldCapture held)
    {
        var first = await Task.WhenAny(held.Reached, Task.Delay(Patience));
        Assert.That(first, Is.SameAs(held.Reached), "the still never reached the camera's port");
    }

    /// <summary>A failure that names the camera module, for this reason.</summary>
    public static IResolveConstraint FailedAsTheModule(PartReason reason) =>
        Is.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Part)).EqualTo(DevicePart.CameraModule)
            .And.Property(nameof(PartFailedException.Reason)).EqualTo(reason);

    /// <summary>Whether a call that must still be waiting is still waiting, after a moment of real time.</summary>
    public static async Task<bool> IsStillWaitingAsync(Task call)
    {
        await Task.WhenAny(call, Task.Delay(TimeSpan.FromMilliseconds(100)));
        return !call.IsCompleted;
    }
}
