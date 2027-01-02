using System.Diagnostics;
using System.Globalization;
using LouisAgent.Choices;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// The stand-in for the still utility, set to play one scenario whoever starts it, and to write down its number. Let
/// go, it ends one that still runs.
/// </summary>
internal sealed class StandInStill : IDisposable
{
    /// <summary>How long a test waits, in real time, for the stand-in on a slow runner.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private readonly string _idFile = Path.Combine(Path.GetTempPath(), $"nagwag-still-{Guid.NewGuid():N}.pid");

    /// <summary>The stand-ins of this test, which begins as this is made.</summary>
    private readonly StandInChildren _children = new(TimeProvider.System.GetUtcNow());

    /// <summary>Every stand-in started from now on plays this scenario.</summary>
    public StandInStill(RpicamScenario scenario)
    {
        Environment.SetEnvironmentVariable(StillScript.ScenarioVariable, scenario.Wire());
        Environment.SetEnvironmentVariable(StillScript.IdFileVariable, _idFile);
    }

    /// <summary>The name the system knows it by.</summary>
    public static string Name { get; } = typeof(StillScript).Assembly.GetName().Name!;

    /// <summary>Where it is built, beside the tests.</summary>
    public static string ProgramFile { get; } = LauncherOf(Name);

    /// <summary>
    /// Where the same stand-in stands under another name, for a test whose system must know it by that one. It stays
    /// in the build's output, since Windows doesn't delete a program that has only just ended. Letting a stand-in go
    /// never ends one under another name, so the test that starts it ends it itself.
    /// </summary>
    public static string CopyAs(string name)
    {
        // Only the launcher is copied: it starts the stand-in's own library beside it, whatever it is called itself.
        string copy = LauncherOf(name);
        if (!File.Exists(copy)) File.Copy(ProgramFile, copy);
        return copy;
    }

    /// <summary>
    /// A hung stand-in a test starts and ends for itself, as its own program or through dotnet, which the system then
    /// knows by dotnet's name. It writes its number nowhere.
    /// </summary>
    public static Process StartUnlisted(bool hasItsName)
    {
        var start = hasItsName
            ? new ProcessStartInfo(ProgramFile)
            : new ProcessStartInfo("dotnet", [typeof(StillScript).Assembly.Location]);
        start.RedirectStandardError = true;
        start.Environment.Remove(StillScript.IdFileVariable);
        start.Environment[StillScript.ScenarioVariable] = RpicamScenario.Hang.Wire();
        return Process.Start(start)!;
    }

    /// <summary>Waits until one was started and wrote down its number, and gives it.</summary>
    public async Task<int> ReadIdAsync()
    {
        var waited = Stopwatch.StartNew();
        while (Ids().Count == 0)
        {
            Assert.That(waited.Elapsed, Is.LessThan(Patience), "the stand-in never wrote its number");
            await Task.Delay(TimeSpan.FromMilliseconds(20)).ConfigureAwait(false);
        }

        return Ids()[0];
    }

    /// <summary>Whether one of them wrote down, as its last act, that it finished.</summary>
    public bool HasFinished() => Lines().Contains(StillScript.FinishedMark);

    /// <summary>
    /// The stand-in of this test with this number while it still runs, or none when the number was never written down,
    /// or the program that has it now doesn't fit by its name or its start.
    /// </summary>
    public Process? FindRunning(int id) => Ids().Contains(id)
        ? _children.FindRunning(id, new DateTimeOffset(File.GetLastWriteTimeUtc(_idFile)))
        : null;

    /// <summary>Forgets the scenario, and ends each stand-in of this test that still runs.</summary>
    public void Dispose()
    {
        Environment.SetEnvironmentVariable(StillScript.ScenarioVariable, null);
        Environment.SetEnvironmentVariable(StillScript.IdFileVariable, null);

        foreach (int id in Ids())
        {
            using var running = FindRunning(id);
            running?.Kill();
            running?.WaitForExit(Patience);
        }

        File.Delete(_idFile);
    }

    /// <summary>The launcher of this name beside the tests, with the ending this system gives a program.</summary>
    private static string LauncherOf(string name) => Path.Combine(
        Path.GetDirectoryName(typeof(StillScript).Assembly.Location)!,
        OperatingSystem.IsWindows() ? $"{name}.exe" : name);

    /// <summary>The numbers written down so far, each on a line of its own.</summary>
    private List<int> Ids() => [.. Lines().Where(line => line != StillScript.FinishedMark)
        .Select(line => int.Parse(line, CultureInfo.InvariantCulture))];

    /// <summary>Every whole line written down so far.</summary>
    private string[] Lines()
    {
        if (!File.Exists(_idFile)) return [];

        // The stand-in may be writing at this moment, so its file is opened in a way that lets it.
        using var file = new FileStream(_idFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file);
        var lines = reader.ReadToEnd().Split('\n');

        // What stands after the last line's end isn't whole yet, or is empty.
        return lines[..^1];
    }
}
