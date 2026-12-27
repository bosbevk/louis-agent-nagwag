using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;
using Nagwag.Packs.Watch.Speaking.Voices.Piper;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Speaking;

/// <summary>
/// A real program in Piper's place: the camera's stand-in, playing the part a test gives it, with a made-up folder of
/// voices. When the test is over none of it is left running, and its folder and variables are gone.
/// </summary>
internal sealed class ScriptedPiper : IDisposable
{
    /// <summary>The name of the one voice in the folder.</summary>
    public const string Voice = "af_ZA-google-medium";

    /// <summary>Where a Linux runner says .NET is, which the stand-in needs to start and Piper doesn't.</summary>
    private const string DotnetFolder = "DOTNET_ROOT";

    /// <summary>The stand-in's own name, as a file and as a running program.</summary>
    private static readonly string StandIn = $"{typeof(StillScript).Assembly.GetName().Name}";

    /// <summary>How long the program may take to show that it runs, on a slow runner.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>How far apart the system's records of a program's start and of a file's writing may be.</summary>
    private static readonly TimeSpan ClockSlack = TimeSpan.FromSeconds(1);

    private readonly DateTimeOffset _made = TimeProvider.System.GetUtcNow();
    private readonly string _folder = Directory.CreateTempSubdirectory("nagwag-piper-").FullName;
    private readonly string _idFile = Path.Combine(Path.GetTempPath(), $"nagwag-piper-{Guid.NewGuid():N}.pid");

    /// <summary>The program that plays this part once it is started.</summary>
    public ScriptedPiper(RpicamScenario part)
    {
        File.WriteAllBytes(Path.Combine(_folder, $"{Voice}.onnx"), []);
        File.WriteAllText(Path.Combine(_folder, $"{Voice}.onnx.json"),
            """{ "audio": { "sample_rate": 22050 }, "num_speakers": 9 }""");
        Options = new PiperVoiceOptions { Program = PathOfTheStandIn(), VoicesFolder = _folder };

        Environment.SetEnvironmentVariable(StillScript.ScenarioVariable, part.Wire());
        Environment.SetEnvironmentVariable(StillScript.IdFileVariable, _idFile);
    }

    /// <summary>The settings that point at the program and its folder.</summary>
    public PiperVoiceOptions Options { get; }

    /// <summary>What a program passes on, and what the stand-in needs to start and to know its part.</summary>
    public static IReadOnlyCollection<string> PassedOn =>
        [.. PiperVoice.PassedOn, DotnetFolder, StillScript.ScenarioVariable, StillScript.IdFileVariable];

    /// <summary>Whether the program was started and still runs.</summary>
    public bool IsRunning
    {
        get
        {
            using var program = FindRunning();
            return program is not null;
        }
    }

    /// <summary>Piper's voice, which starts this program for each sentence.</summary>
    public PiperVoice MakeVoice() => new(Options, VoiceLimits.Default, TimeProvider.System,
        NullLogger<PiperVoice>.Instance,
        arguments => new ProcessPiperChild(Options.Program, arguments, PassedOn));

    /// <summary>Waits until the program runs for this sentence, and fails when the sentence is over first.</summary>
    public async Task WaitUntilItRunsAsync(Task making)
    {
        var waited = Stopwatch.StartNew();
        while (!IsRunning)
        {
            Assert.That(making.IsCompleted, Is.False, "the sentence was over before the program was seen to run");
            Assert.That(waited.Elapsed, Is.LessThan(Patience), "the program never said that it runs");
            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }
    }

    /// <summary>Ends the program when a test left it running, and takes away all that was made for it.</summary>
    public void Dispose()
    {
        // The variables first, so no other test finds them when ending the program fails.
        Environment.SetEnvironmentVariable(StillScript.ScenarioVariable, null);
        Environment.SetEnvironmentVariable(StillScript.IdFileVariable, null);

        using (var program = FindRunning())
        {
            // Its end is waited for, so nothing of it runs on into the next test.
            program?.Kill(entireProcessTree: true);
            program?.WaitForExit(Patience);
        }

        File.Delete(_idFile);
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>The stand-in's own launcher, built beside the tests.</summary>
    private static string PathOfTheStandIn() =>
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? $"{StandIn}.exe" : StandIn);

    /// <summary>The program while it runs, or none when it never started or has gone.</summary>
    private Process? FindRunning()
    {
        if (ReadId() is not { } id) return null;

        Process? program = null;
        try
        {
            program = Process.GetProcessById(id);

            // Opened first and held, so Windows gives the number to nobody else before a kill.
            _ = program.SafeHandle;

            // The system gives a number out again, so its name and its start are looked at first: a program of
            // somebody else's is never ended here.
            if (program.ProcessName == StandIn && StartedForThis(program) && !program.HasExited) return program;
        }
        catch (Exception gone) when (gone is ArgumentException or InvalidOperationException or Win32Exception)
        {
            // No program has that number any more, it went while it was looked at, or the system won't tell of it.
        }

        program?.Dispose();
        return null;
    }

    /// <summary>
    /// Whether it started after this was made and no later than the number was written: one that got the number after
    /// ours ended started later than that.
    /// </summary>
    private bool StartedForThis(Process program)
    {
        var started = new DateTimeOffset(program.StartTime);
        var written = new DateTimeOffset(File.GetLastWriteTimeUtc(_idFile));
        return started >= _made - ClockSlack && started <= written + ClockSlack;
    }

    /// <summary>The number the program wrote down as it started, or none when it hasn't yet.</summary>
    private int? ReadId()
    {
        try
        {
            var written = File.Exists(_idFile) ? File.ReadAllText(_idFile) : "";
            return written.EndsWith('\n') ? int.Parse(written, CultureInfo.InvariantCulture) : null;
        }
        catch (IOException)
        {
            // It is writing the number right now.
            return null;
        }
    }
}
