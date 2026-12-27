using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera.Heat;

/// <summary>Each picture of the pretend open camera says how warm its chip was when it was sent, or nothing.</summary>
public sealed class PretendFeedHeatTests
{
    /// <summary>How long, in real time, a read may take that never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// A picture that waits to be read keeps the temperature it was sent with, whatever the later ones say, one that
    /// says nothing among them. That holds for the camera's own pictures and for one a test sends by hand.
    /// </summary>
    [Test]
    public async Task EachPicture_KeepsTheTemperatureItWasSentWith()
    {
        var clock = new FakeTimeProvider();
        var port = new PretendCameraFeedPort(clock);
        await using var opened = await port.OpenAsync(CancellationToken.None);
        var feed = await port.OpenedAsync(1);

        double?[] said = [null, 46, null, 50];
        foreach (var celsius in said)
        {
            feed.SetSensorCelsius(celsius);
            clock.Advance(TimeSpan.FromMilliseconds(500));
        }

        feed.SetSensorCelsius(47);
        feed.SendTakenAt(clock.GetTimestamp());

        List<double?> given = [];
        for (var number = 1; number <= said.Length + 1; number++)
            given.Add((await opened.ReadAsync(CancellationToken.None).WaitAsync(Patience)).SensorCelsius);

        Assert.That(given, Is.EqualTo(new double?[] { null, 46, null, 50, 47 }));
    }
}
