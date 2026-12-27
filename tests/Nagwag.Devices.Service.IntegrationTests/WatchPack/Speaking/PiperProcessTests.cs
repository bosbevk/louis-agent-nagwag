using System.Diagnostics;
using System.IO.Pipes;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Piper;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Speaking;

/// <summary>
/// Piper's voice over a real program, which shows what a fake can't: that it really goes, that its errors never hold it
/// up, and that it is given almost nothing of our environment. Piper itself isn't started here.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PiperProcessTests
{
    private const string Words = "a marked sentence";

    /// <summary>How long a call that should end may take on a slow runner before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private static readonly VoiceProfile Piper4 = new("piper4", VoiceProviderName.Piper, ScriptedPiper.Voice,
        SpokenLanguage.Afrikaans, Speaker: 3, StandIn: null);

    /// <summary>Three variables of ours reach Piper, by name, and a fourth is a decision and not a slip.</summary>
    [Test]
    public void WhatIsPassedOn_IsThreeNames() =>
        Assert.That(PiperVoice.PassedOn, Is.EqualTo(new[] { "SystemRoot", "SystemDrive", "TEMP" }));

    /// <summary>A program that hangs is called off, and is really gone before the caller hears of it.</summary>
    [Test]
    public async Task AProgramThatHangs_IsGone_OnceItIsCalledOff()
    {
        using var piper = new ScriptedPiper(RpicamScenario.Hang);
        using var voice = piper.MakeVoice();
        using var stop = new CancellationTokenSource();

        var making = voice.MakeAsync(Piper4, Words, stop.Token);
        await piper.WaitUntilItRunsAsync(making);
        await stop.CancelAsync();

        Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(piper.IsRunning, Is.False, "the program still runs");
    }

    /// <summary>
    /// A running program that has the written number, but doesn't fit by its name or by when it started, isn't taken
    /// for Piper's stand-in, so letting the stand-in go never ends it. The test starts it, and ends it itself.
    /// </summary>
    [TestCase(false, 0, Description = "The stand-in run through dotnet, so a process of another name")]
    [TestCase(true, -60, Description = "A stand-in that started after the number was written")]
    public void AProgramThatDoesNotFit_IsLeftRunning(bool hasItsName, int writtenIn)
    {
        var piper = new ScriptedPiper(RpicamScenario.Hang);
        string idFile = Environment.GetEnvironmentVariable(StillScript.IdFileVariable)!;
        var start = hasItsName
            ? new ProcessStartInfo(piper.Options.Program)
            : new ProcessStartInfo("dotnet", [typeof(StillScript).Assembly.Location]);
        start.RedirectStandardError = true;
        start.Environment.Remove(StillScript.IdFileVariable);
        using var program = Process.Start(start)!;
        try
        {
            File.WriteAllText(idFile, $"{program.Id}\n");
            File.SetLastWriteTimeUtc(idFile, TimeProvider.System.GetUtcNow().AddSeconds(writtenIn).UtcDateTime);

            bool taken = piper.IsRunning;
            piper.Dispose();

            Assert.Multiple(() =>
            {
                Assert.That(taken, Is.False, "it was taken for Piper's stand-in");
                Assert.That(program.HasExited, Is.False, "letting the stand-in go ended it");
            });
        }
        finally
        {
            program.Kill(entireProcessTree: true);
            program.WaitForExit(Patience);
        }
    }

    /// <summary>A program that says it failed gives no sound, and its own words aren't passed on.</summary>
    [Test]
    public async Task AProgramThatFails_SaysSo()
    {
        using var piper = new ScriptedPiper(RpicamScenario.ExitFailure);
        using var voice = piper.MakeVoice();

        var (_, failure) = await EndOfAsync(voice);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.ExitFailed));
            Assert.That(failure?.InnerException, Is.Null);
        });
    }

    /// <summary>
    /// Errors that would fill a pipe sixteen times don't hold the program up, and the sound that comes after them is
    /// whole.
    /// </summary>
    [Test]
    public async Task AFloodOfErrors_DoesntHoldTheSoundUp()
    {
        using var piper = new ScriptedPiper(RpicamScenario.StderrFlood);
        using var voice = piper.MakeVoice();

        var (sound, failure) = await EndOfAsync(voice);

        // The stand-in's picture is an even number of bytes, so here it is as good as samples.
        var expected = SpeechSound.FromSamples([.. ScriptedJpeg.Bytes]);
        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.Null);
            Assert.That(sound?.Wav.Span.SequenceEqual(expected.Wav.Span), Is.True, "the sound isn't whole");
        });
    }

    /// <summary>
    /// A variable that is set here but isn't on the list never arrives. The stand-in is told its part by one, and
    /// without it doesn't know what to play.
    /// </summary>
    [Test]
    public async Task AVariableLeftOffTheList_NeverArrives()
    {
        // Its part here is to end well and say nothing, so a part that did arrive shows at once.
        using var piper = new ScriptedPiper(RpicamScenario.NoOutput);
        string[] withoutItsPart = [.. ScriptedPiper.PassedOn.Except([StillScript.ScenarioVariable])];
        using var child = new ProcessPiperChild(piper.Options.Program, [], withoutItsPart);

        var said = await ReadToEndAsync(child.Errors);
        await child.WaitForExitAsync(CancellationToken.None).WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(said, Does.Contain(StillScript.UnknownScenario));
            Assert.That(child.ExitCode, Is.EqualTo(StillScript.UnknownScenarioExit));
        });
    }

    /// <summary>
    /// The system ends the program when we are gone, and shows no window for it. That the system does so is .NET's to
    /// prove, so only what we ask for is looked at.
    /// </summary>
    [Test]
    public void ItIsStarted_ToEndWithUs_AndWithNoWindow()
    {
        // Never started, so no program needs that name.
        var start = ProcessPiperChild.Prepare("piper", [], []);

        Assert.Multiple(() =>
        {
            // By its name, since the build warns of a setting that not every system has.
            Assert.That(start, Has.Property("KillOnParentExit").EqualTo(true));
            Assert.That(start.CreateNoWindow, Is.True, "a window for each sentence");
        });
    }

    /// <summary>
    /// A pipe of ours that any program we start could take over isn't handed to this one. Its end is only read once
    /// nobody holds the other side any more.
    /// </summary>
    [Test]
    public async Task WhatWeHoldOpen_IsNotPassedOn()
    {
        using var piper = new ScriptedPiper(RpicamScenario.Hang);
        using var ours = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable);
        using var child = new ProcessPiperChild(piper.Options.Program, [], ScriptedPiper.PassedOn);
        try
        {
            await piper.WaitUntilItRunsAsync(child.WaitForExitAsync(CancellationToken.None));
            ours.DisposeLocalCopyOfClientHandle();

            var read = await ours.ReadAsync(new byte[1]).AsTask().WaitAsync(TimeSpan.FromSeconds(10));

            Assert.Multiple(() =>
            {
                Assert.That(read, Is.Zero);
                Assert.That(child.HasExited, Is.False, "the program had ended, so this proves nothing");
            });
        }
        finally
        {
            // Before the pipe goes: a read that is still waiting ends with the program.
            child.Kill();
        }
    }

    /// <summary>
    /// A program gets what is on the list, UTF-8 for Python and no usage reports, neither of two keys that are set
    /// here, and works in its own folder. The system's own shell tells what it was given.
    /// </summary>
    [Test]
    public async Task WhatAProgramIsGiven_HoldsNoKey()
    {
        const string passed = "NAGWAG_TEST_PASSED_ON";
        const string speechKey = "NAGWAG_TEST_SPEECH_KEY";
        const string modelKey = "NAGWAG_TEST_MODEL_KEY";
        var (shell, tellAll) = OperatingSystem.IsWindows()
            ? (Path.Combine(Environment.SystemDirectory, "cmd.exe"), new[] { "/d", "/c", "set & cd" })
            : ("/bin/sh", ["-c", "env; pwd"]);

        string given;
        using (new PlantedVariables((passed, "a-passed-value"), (speechKey, "a-made-up-speech-key"),
                   (modelKey, "a-made-up-model-key")))
        {
            using var child = new ProcessPiperChild(shell, tellAll, [.. PiperVoice.PassedOn, passed]);
            try
            {
                given = await ReadToEndAsync(child.Output);
            }
            finally
            {
                // The shell writes no number down, so nobody else would find one that hangs.
                child.Kill();
            }
        }

        // Only what is looked for is ever named, so a failure doesn't write out anybody's environment.
        string[] wanted = ["PYTHONUTF8=1", "ORT_DISABLE_TELEMETRY=1", "a-passed-value"];
        string[] lookedFor = [.. wanted, "a-made-up-speech-key", "a-made-up-model-key"];

        // The folder is what the shell says last. Only its last name counts, since /bin can be a link to /usr/bin.
        var worksIn = Path.GetFileName(given.TrimEnd().Split('\n')[^1].Trim());
        Assert.Multiple(() =>
        {
            Assert.That(lookedFor.Where(given.Contains), Is.EqualTo(wanted));
            Assert.That(worksIn, Is.EqualTo(Path.GetFileName(Path.GetDirectoryName(shell))).IgnoreCase);
        });
    }

    /// <summary>
    /// The voice our own programs will make starts the program in its settings, and passes on no more than the three.
    /// The part is set here, so the stand-in would give a sound if it were told of it.
    /// </summary>
    [Test]
    public async Task TheVoiceAProgramGets_PassesOnNothingElse()
    {
        using var piper = new ScriptedPiper(RpicamScenario.Jpeg);
        using var voice = new PiperVoice(piper.Options, VoiceLimits.Default, TimeProvider.System,
            NullLogger<PiperVoice>.Instance);

        var (_, failure) = await EndOfAsync(voice);

        Assert.That(failure?.Why, Is.EqualTo(VoiceFailure.ExitFailed));
    }

    /// <summary>One sentence in this voice: its sound, or why there is none.</summary>
    private static async Task<(SpeechSound? Sound, VoiceFailedException? Failure)> EndOfAsync(PiperVoice voice)
    {
        try
        {
            var sound = await voice.MakeAsync(Piper4, Words, CancellationToken.None).WaitAsync(Patience);
            return (sound, null);
        }
        catch (VoiceFailedException failure)
        {
            return (null, failure);
        }
    }

    /// <summary>All that a program writes here until it ends.</summary>
    private static async Task<string> ReadToEndAsync(Stream stream)
    {
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync().WaitAsync(Patience);
    }

    /// <summary>Variables of this process for as long as a test needs them. Their names are nobody else's.</summary>
    private sealed class PlantedVariables : IDisposable
    {
        private readonly (string Name, string Value)[] _planted;

        /// <summary>Sets each of these.</summary>
        public PlantedVariables(params (string Name, string Value)[] planted)
        {
            _planted = planted;
            foreach (var (name, value) in planted)
                Environment.SetEnvironmentVariable(name, value);
        }

        /// <summary>Takes them all away.</summary>
        public void Dispose()
        {
            foreach (var (name, _) in _planted)
                Environment.SetEnvironmentVariable(name, null);
        }
    }
}
