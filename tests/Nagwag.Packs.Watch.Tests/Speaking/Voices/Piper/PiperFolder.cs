using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Piper;

/// <summary>
/// A folder of its own that looks as if Piper were installed: a program that is only an empty file, and in a folder
/// beside it the voices a test puts there. It goes when the test does.
/// </summary>
internal sealed class PiperFolder : IDisposable
{
    /// <summary>What the Afrikaans voice's own file says, cut down to what matters and a little that doesn't.</summary>
    public const string NineSpeakers =
        """{ "audio": { "sample_rate": 22050, "quality": "medium" }, "num_speakers": 9, "num_symbols": 256 }""";

    private readonly string _folder = Directory.CreateTempSubdirectory("nagwag-piper-").FullName;

    /// <summary>A folder with the program in it and no voice yet.</summary>
    public PiperFolder()
    {
        // The voices have a folder inside this one, so a name that leads out of theirs still stays in ours.
        Options = new PiperVoiceOptions
        {
            Program = Path.Combine(_folder, "python.exe"),
            VoicesFolder = Directory.CreateDirectory(Path.Combine(_folder, "voices")).FullName
        };
        File.WriteAllBytes(Options.Program, []);
    }

    /// <summary>The settings that point here.</summary>
    public PiperVoiceOptions Options { get; }

    /// <summary>The full path a file in the voices' folder has, whether it is there or not.</summary>
    public string PathOf(string file) => Path.Combine(Options.VoicesFolder, file);

    /// <summary>Puts a voice's two files here, the second saying this.</summary>
    public void AddVoice(string voice, string says = NineSpeakers)
    {
        File.WriteAllBytes(PathOf($"{voice}.onnx"), []);
        File.WriteAllText(PathOf($"{voice}.onnx.json"), says);
    }

    /// <summary>Takes the folder away, with all that is in it.</summary>
    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
