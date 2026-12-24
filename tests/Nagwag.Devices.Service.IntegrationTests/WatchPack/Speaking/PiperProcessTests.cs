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
        using var child = new ProcessPiperChild(piper.Options.Program, [], piper.Options.VoicesFolder, withoutItsPart);

        var said = await ReadToEndAsync(child.Errors);
        await child.WaitForExitAsync(CancellationToken.None).WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(said, Does.Contain(StillScript.UnknownScenario));
            Assert.That(child.ExitCode, Is.EqualTo(StillScript.UnknownScenarioExit));
        });
    }

    /// <summary>
    /// A program gets what is on the list, UTF-8 for Python, no usage reports and the folder it works in, and neither
    /// of two keys that are set here. The system's own shell tells what it was given.
    /// </summary>
    [Test]
    public async Task WhatAProgramIsGiven_HoldsNoKey()
    {
        const string passed = "NAGWAG_TEST_PASSED_ON";
        const string speechKey = "NAGWAG_TEST_SPEECH_KEY";
        const string modelKey = "NAGWAG_TEST_MODEL_KEY";
        using var piper = new ScriptedPiper(RpicamScenario.NoOutput);
        var (shell, tellAll) = OperatingSystem.IsWindows()
            ? (Path.Combine(Environment.SystemDirectory, "cmd.exe"), new[] { "/d", "/c", "set & cd" })
            : ("/bin/sh", ["-c", "env; pwd"]);

        string given;
        using (new PlantedVariables((passed, "a-passed-value"), (speechKey, "a-made-up-speech-key"),
                   (modelKey, "a-made-up-model-key")))
        {
            using var child = new ProcessPiperChild(shell, tellAll, piper.Options.VoicesFolder,
                [.. PiperVoice.PassedOn, passed]);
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

        // The folder by its last name only: Windows' shell writes in an old encoding, and a person's name can have an
        // accent. Only what is looked for is ever named, so a failure doesn't write out anybody's environment.
        var folder = Path.GetFileName(piper.Options.VoicesFolder);
        string[] wanted = ["PYTHONUTF8=1", "ORT_DISABLE_TELEMETRY=1", "a-passed-value", folder];
        string[] lookedFor = [.. wanted, "a-made-up-speech-key", "a-made-up-model-key"];
        Assert.That(lookedFor.Where(given.Contains), Is.EqualTo(wanted));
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
