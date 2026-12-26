using System.Runtime.InteropServices;
using Nagwag.Bench.Testing.Stops;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;

/// <summary>
/// A person's stop is passed on and never ends the program by itself, also when it is still on its way as the program
/// finishes. No key is pressed here: the stop is handed over as .NET hands it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PersonsStopTests
{
    /// <summary>A stop while the program runs is what it is there for.</summary>
    [Test]
    public void AStop_IsPassedOn_AndTheProgramGoesOn()
    {
        using var stop = new PersonsStop();
        Assert.That(stop.Token.IsCancellationRequested, Is.False);
        var pressed = new PosixSignalContext(PosixSignal.SIGINT);

        stop.OnStopped(pressed);

        AssertItWasHeard(stop, pressed);
    }

    /// <summary>
    /// The agent's own host hears the key first and can end the run on it. The key then gets here once nobody listens
    /// any more, and that breaks nothing.
    /// </summary>
    [Test]
    public void AStopThatComesTooLate_BreaksNothing()
    {
        var stop = new PersonsStop();
        var pressed = new PosixSignalContext(PosixSignal.SIGINT);
        stop.Dispose();

        Assert.DoesNotThrow(() => stop.OnStopped(pressed));

        AssertItWasHeard(stop, pressed);
    }

    /// <summary>Whoever holds the token can read it, and the system was told not to end the program.</summary>
    private static void AssertItWasHeard(PersonsStop stop, PosixSignalContext pressed) => Assert.Multiple(() =>
    {
        Assert.That(stop.Token.IsCancellationRequested, Is.True);
        Assert.That(pressed.Cancel, Is.True, "The system would end the program itself.");
    });
}
