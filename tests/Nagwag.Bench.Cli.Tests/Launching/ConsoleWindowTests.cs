using Nagwag.Bench.Cli.Launching;

namespace Nagwag.Bench.Cli.Tests.Launching;

/// <summary>A window that closes with the program is held open for its last words, and no other ever waits.</summary>
public sealed class ConsoleWindowTests
{
    [Test]
    public void AWindowOfItsOwn_WaitsForAKey() =>
        Assert.That(ConsoleWindow.WaitsForAKey(isWindows: true, isRedirected: false, programsInTheWindow: 1), Is.True);

    [TestCase(true, false, 2)]
    [TestCase(true, true, 1)]
    [TestCase(true, false, 0)]
    [TestCase(false, false, 1)]
    public void ATerminalSomebodyElseKeeps_OrAPipe_NeverWaits(bool isWindows, bool isRedirected, int programs) =>
        Assert.That(ConsoleWindow.WaitsForAKey(isWindows, isRedirected, programs), Is.False);
}
