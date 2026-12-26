using System.Text.Json;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Speaking.Voices.Piper;

/// <summary>The two files each of Piper's voices has on this computer: the voice, and what it says of itself.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public static class PiperModelFiles
{
    /// <summary>Piper writes its names in small letters with a line between the words, as in sample_rate.</summary>
    private static readonly JsonSerializerOptions PipersOwn = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    /// <summary>
    /// What a voice's own file says of it, or none when a file is missing or can't be read, or when the name isn't
    /// plain and could lead out of the voices' folder.
    /// </summary>
    public static InstalledVoice? Find(PiperVoiceOptions options, string voice)
    {
        // The name is looked at before any path is made of it.
        if (!VoiceProfile.IsNamePlain(voice) || string.IsNullOrWhiteSpace(options.VoicesFolder)) return null;

        var model = PathOf(options, voice);
        if (!File.Exists(model)) return null;

        var says = ReadWhatItSays($"{model}.json");
        return says is { Audio.SampleRate: { } sampleRate, NumSpeakers: { } speakers }
            ? new InstalledVoice(sampleRate, speakers)
            : null;
    }

    /// <summary>
    /// Where this voice's file belongs, whether it is there or not. Only for a name that is plain.
    /// </summary>
    internal static string PathOf(PiperVoiceOptions options, string voice) =>
        Path.Combine(options.VoicesFolder, $"{voice}.onnx");

    /// <summary>The voice's second file, or none when it isn't there, is held elsewhere or is damaged.</summary>
    private static VoiceFile? ReadWhatItSays(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            return JsonSerializer.Deserialize<VoiceFile>(file, PipersOwn);
        }
        catch (Exception failure) when (failure is JsonException or IOException or UnauthorizedAccessException)
        {
            // To whoever asks, a voice that can't be read is as good as one that isn't there.
            return null;
        }
    }

    /// <summary>The part of a voice's own file that is used here.</summary>
    private sealed record VoiceFile(VoiceFileAudio? Audio, int? NumSpeakers);

    /// <summary>What a voice's own file says of its sound.</summary>
    private sealed record VoiceFileAudio(int? SampleRate);
}
