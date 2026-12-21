using Nagwag.Devices.Drivers.Presence.Hardware.Serial;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hardware.Serial;

/// <summary>
/// The radar's real serial port, on a machine with no radar: a blank name is refused, a cancelled open opens
/// nothing, and a port that isn't there fails to open. Its wire, and a real open, are proved only on the board.
/// </summary>
public sealed class SerialRadarPortTests
{
    /// <summary>A port named by nothing is refused when it is made, not at its first open.</summary>
    [TestCase("")]
    [TestCase("   ")]
    public void ABlankName_IsRefused(string portName)
    {
        Assert.That(() => new SerialRadarPort(portName), Throws.ArgumentException);
    }

    /// <summary>
    /// An open already given up gives a cancellation and opens nothing: the port named isn't there, so an open that
    /// was tried would have failed instead.
    /// </summary>
    [Test]
    public void AnOpenGivenUp_OpensNothing()
    {
        var port = new SerialRadarPort(NoSuchPort());
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        Assert.CatchAsync<OperationCanceledException>(async () => await port.OpenAsync(cancel.Token));
    }

    /// <summary>
    /// A port that isn't there fails to open with one of the failures the serial port's open names: denied on Linux,
    /// a name that doesn't start "COM" on Windows.
    /// </summary>
    [Test]
    public void APortThatIsNotThere_FailsToOpen()
    {
        var port = new SerialRadarPort(NoSuchPort());

        var thrown = Assert.CatchAsync(async () => await port.OpenAsync(CancellationToken.None));

        Assert.That(thrown,
            Is.InstanceOf<UnauthorizedAccessException>()
                .Or.InstanceOf<ArgumentException>()
                .Or.InstanceOf<IOException>());
    }

    /// <summary>A port's name no machine has, in a folder that holds no port.</summary>
    private static string NoSuchPort() => Path.Combine(Path.GetTempPath(), $"nagwag-no-port-{Guid.NewGuid():N}");
}
