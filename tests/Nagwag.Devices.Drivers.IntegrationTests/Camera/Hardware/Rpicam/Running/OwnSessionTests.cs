using System.Globalization;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// The camera's child runs in a session of its own, so a stop key or a closed window that ends our program's session
/// never reaches it, and its still runs on to its end. A test still knows it as its own.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class OwnSessionTests
{
    /// <summary>
    /// The child leads its own session and its own group, and the test's program belongs to others. It is still found
    /// by its written number, its name and its start, so letting the stand-in go would end it.
    /// </summary>
    [Test]
    public async Task TheCamerasChild_LeadsASessionOfItsOwn()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Ignore("Only Linux tells a program's session, in the file this test reads, so this runs there.");
            return;
        }

        using var standIn = new StandInStill(RpicamScenario.Hang);
        using var child = new ProcessCameraChild(StandInStill.ProgramFile, []);
        int id = await standIn.ReadIdAsync();

        var (group, session) = await ReadBelongingAsync(id);
        var (ownGroup, ownSession) = await ReadBelongingAsync(Environment.ProcessId);
        using var found = standIn.FindRunning(id);
        child.Kill();
        await child.WaitForExitAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.Not.Null, "the child isn't known as this test's own");
            Assert.That(session, Is.EqualTo(id), "the child is in somebody else's session");
            Assert.That(group, Is.EqualTo(id), "the child is in somebody else's group");
            Assert.That(ownSession, Is.Not.EqualTo(id));
            Assert.That(ownGroup, Is.Not.EqualTo(id));
        });
    }

    /// <summary>The group and the session of the program with this number, as the kernel tells them.</summary>
    private static async Task<(int Group, int Session)> ReadBelongingAsync(int id)
    {
        string stat = await File.ReadAllTextAsync($"/proc/{id.ToString(CultureInfo.InvariantCulture)}/stat");

        // The name stands in brackets and may hold anything, so the fields are counted from after its last bracket:
        // the state, the parent, the group and the session.
        var fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ');
        return (int.Parse(fields[2], CultureInfo.InvariantCulture), int.Parse(fields[3], CultureInfo.InvariantCulture));
    }
}
