using System.Diagnostics;
using System.Globalization;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;
using ThreadState = System.Diagnostics.ThreadState;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// A program that has ended stays on Linux's list, by its name, until its parent has asked how it went. It holds no
/// camera any more, so the look over the running programs passes over it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class EndedChildTests
{
    /// <summary>How long any one step of the test may take. The parent ends by itself soon after.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The parent copies a short sleep to the path it is given, starts it, says its number, and becomes a longer sleep
    /// itself, which never asks after its child.
    /// </summary>
    private const string ParentsScript = """cp /bin/sleep "$1" && { "$1" 0.3 & echo $!; exec sleep 20; }""";

    /// <summary>
    /// The child is there by its own name, ended and not asked after, with no memory and every thread of it over. The
    /// look for programs of that name finds none.
    /// </summary>
    [Test]
    public async Task AChildThatEnded_AndNobodyAskedAfter_IsNotFound()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Ignore("Only Linux keeps an ended program on its list until its parent asks, so this runs there.");
            return;
        }

        // The name is this test's own, so no camera program is ever met, and short enough for Linux to keep it whole.
        string name = $"over{Environment.ProcessId.ToString(CultureInfo.InvariantCulture)}";
        var folder = Directory.CreateTempSubdirectory("nagwag-ended-child-");
        using var parent = Process.Start(new ProcessStartInfo("/bin/sh")
        {
            ArgumentList = { "-c", ParentsScript, "sh", Path.Combine(folder.FullName, name) },
            RedirectStandardOutput = true
        })!;
        int child;
        try
        {
            string? said = await parent.StandardOutput.ReadLineAsync().WaitAsync(Patience);
            child = int.Parse(said!, CultureInfo.InvariantCulture);
            await UntilStateIsAsync(child, 'Z');

            using var ended = Process.GetProcessById(child);
            var threads = ended.Threads.Cast<ProcessThread>().Select(thread => thread.ThreadState).ToList();
            var found = new CameraPrograms(name).FindRunning();

            Assert.Multiple(() =>
            {
                Assert.That(ended.ProcessName, Is.EqualTo(name), "the look would pass over it for its name");
                Assert.That(ended.WorkingSet64, Is.Zero);
                Assert.That(threads, Is.Not.Empty.And.All.EqualTo(ThreadState.Terminated));
                Assert.That(found, Is.Null);
                Assert.That(ReadState(child), Is.EqualTo('Z'), "it was gone too soon, so the look proves nothing");
            });
        }
        finally
        {
            parent.Kill();
            parent.WaitForExit(Patience);
            folder.Delete(recursive: true);
        }

        // With its parent gone the system asks after the child itself, and takes it off the list.
        await UntilStateIsAsync(child, null);
    }

    /// <summary>
    /// Waits until the program with this number is in this state, or with none is off the list, and fails if it isn't.
    /// </summary>
    private static async Task UntilStateIsAsync(int id, char? state)
    {
        var waited = Stopwatch.StartNew();
        while (ReadState(id) != state && waited.Elapsed < Patience)
            await Task.Delay(TimeSpan.FromMilliseconds(20));

        Assert.That(ReadState(id), Is.EqualTo(state), $"program {id}'s state");
    }

    /// <summary>The letter the kernel gives this program's state, or none when it is off the list.</summary>
    private static char? ReadState(int id)
    {
        try
        {
            string stat = File.ReadAllText($"/proc/{id.ToString(CultureInfo.InvariantCulture)}/stat");

            // The name stands in brackets and may hold anything, so the state is counted from after its last bracket.
            return stat[stat.LastIndexOf(')') + 2];
        }
        catch (IOException)
        {
            return null;
        }
    }
}
