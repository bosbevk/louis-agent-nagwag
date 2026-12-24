using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Piper;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Speaking;

/// <summary>
/// The real Piper, where a person installed it: it says a sentence, runs no file that only lies beside the voices, and
/// when it is ended nothing of it is left. It runs only when it is asked for by its name, so no other test may hold
/// RealPiper in its name.
/// </summary>
[Category("Integration")]
[Explicit("It starts the Piper that is installed on this computer. Run it after each update of Piper.")]
[NonParallelizable]
public class RealPiperTests
{
    private const string Model = "af_ZA-google-medium";

    /// <summary>How long Piper may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private static readonly VoiceProfile Piper4 =
        new("piper4", VoiceProviderName.Piper, Model, SpokenLanguage.Afrikaans, Speaker: 3, StandIn: null);

    private PiperVoiceOptions _installed = null!;
    private string? _copies;

    /// <summary>Looks for Piper where it belongs on this computer, and skips the test when it isn't there.</summary>
    [SetUp]
    public void FindPiper()
    {
        _copies = null;
        var home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nagwag",
            "piper");
        _installed = new PiperVoiceOptions
        {
            Program = Path.Combine(home, "venv", "Scripts", "python.exe"),
            VoicesFolder = Path.Combine(home, "voices")
        };
        if (!File.Exists(_installed.Program) || PiperModelFiles.Find(_installed, Model) is null)
            Assert.Ignore("Piper isn't installed on this computer.");
    }

    /// <summary>
    /// Takes away the copies a test made of a voice, 77 MB of them, whether it passed or not. Windows can hold a file
    /// for a moment after the program that read it has gone, so it tries again for a while.
    /// </summary>
    [TearDown]
    public async Task TakeTheCopiesAway()
    {
        if (_copies is null) return;

        var waited = Stopwatch.StartNew();
        while (Directory.Exists(_copies))
        {
            try
            {
                Directory.Delete(_copies, recursive: true);
            }
            catch (Exception held) when (held is IOException or UnauthorizedAccessException
                                         && waited.Elapsed < Patience)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100));
            }
        }
    }

    /// <summary>
    /// It says a sentence with accents in it, and leaves no file behind, beside the voices or in the folder it works
    /// in.
    /// </summary>
    [Test]
    public async Task ASentence_IsSaid_AndLeavesNoFile()
    {
        var before = FilesOf(_installed);

        var sound = await SayAsync(_installed);

        Assert.Multiple(() =>
        {
            Assert.That(sound.Duration, Is.InRange(TimeSpan.FromSeconds(0.3), TimeSpan.FromSeconds(5)));
            Assert.That(FilesOf(_installed), Is.EquivalentTo(before));
        });
    }

    /// <summary>
    /// A file among the voices that is named like Piper itself isn't taken for it. This one is empty, so Python would
    /// run it, end well and give no sound.
    /// </summary>
    [Test]
    public async Task AStrayFileAmongTheVoices_IsNeverRun()
    {
        // Copies, so nothing is ever put among the real voices.
        _copies = Directory.CreateTempSubdirectory("nagwag-voices-").FullName;
        foreach (var file in new[] { $"{Model}.onnx", $"{Model}.onnx.json" })
            File.Copy(Path.Combine(_installed.VoicesFolder, file), Path.Combine(_copies, file));
        await File.WriteAllBytesAsync(Path.Combine(_copies, "piper_tts.py"), []);

        var sound = await SayAsync(_installed with { VoicesFolder = _copies });

        Assert.That(sound.Duration, Is.InRange(TimeSpan.FromSeconds(0.3), TimeSpan.FromSeconds(5)));
    }

    /// <summary>
    /// Ended while it waits for more words, all of it goes. Piper is two programs, and only the first one's end can be
    /// waited for, but its output ends only when neither holds it any more.
    /// </summary>
    [Test]
    public async Task EndedWhileItRuns_BothItsProgramsGo()
    {
        string[] arguments =
            ["-P", "-m", "piper_tts", "-m", Path.Combine(_installed.VoicesFolder, $"{Model}.onnx"), "--output-raw"];
        using var piper = new ProcessPiperChild(_installed.Program, arguments, PiperVoice.PassedOn);
        try
        {
            // It says each line as it comes, so its first sound shows that both programs run. Its input stays open.
            await piper.Input.WriteAsync("Môre, reën\n"u8.ToArray()).AsTask().WaitAsync(Patience);
            await piper.Input.FlushAsync().WaitAsync(Patience);
            var heard = await piper.Output.ReadAsync(new byte[1]).AsTask().WaitAsync(Patience);
            piper.Kill();

            Assert.That(heard, Is.EqualTo(1), "Piper made no sound");
            Assert.That(async () => await piper.WaitForExitAsync(CancellationToken.None)
                .WaitAsync(VoiceLimits.Default.ReapBound), Throws.Nothing, "the first program still runs");
            Assert.That(async () => await piper.Output.CopyToAsync(Stream.Null).WaitAsync(Patience), Throws.Nothing,
                "the second program still runs");
        }
        finally
        {
            piper.Kill();
        }
    }

    /// <summary>One short sentence, said by the voice our own programs will make with these settings.</summary>
    private static async Task<SpeechSound> SayAsync(PiperVoiceOptions options)
    {
        using var voice = new PiperVoice(options, VoiceLimits.Default, TimeProvider.System,
            NullLogger<PiperVoice>.Instance);

        // The voice has no time limit of its own. Called off it ends Piper, which giving up on the wait wouldn't.
        using var stop = new CancellationTokenSource(Patience);
        return await voice.MakeAsync(Piper4, "Môre, reën", stop.Token);
    }

    /// <summary>All that lies among the voices and beside the program.</summary>
    private static string[] FilesOf(PiperVoiceOptions options) =>
    [
        .. Directory.GetFileSystemEntries(options.VoicesFolder),
        .. Directory.GetFileSystemEntries(Path.GetDirectoryName(options.Program)!)
    ];
}
