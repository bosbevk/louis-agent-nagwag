using System.Diagnostics;

namespace Nagwag.Devices.Drivers.ScriptedRpicamStill;

/// <summary>
/// Plays one scenario as the camera's still utility would: its still on standard output, its errors on standard
/// error, and its exit code, or a hang that the test's adapter ends.
/// </summary>
public static class StillScript
{
    /// <summary>The variable that names the scenario, by its wire name.</summary>
    public const string ScenarioVariable = "NAGWAG_RPICAM_SCENARIO";

    /// <summary>The variable that names the file the stand-in writes its process id into, first of all.</summary>
    public const string IdFileVariable = "NAGWAG_RPICAM_PID_FILE";

    /// <summary>The variable that names the file a still on cue waits for, which only the test makes.</summary>
    public const string CueFileVariable = "NAGWAG_RPICAM_CUE_FILE";

    /// <summary>
    /// The line a stand-in leaves as its last act, so a test can tell one that finished from one that was ended. A
    /// still on cue adds it below its process id, and one that ends when it is asked writes it on its output.
    /// </summary>
    public const string FinishedMark = "finished";

    /// <summary>The utility's exit code for every failure: its main returns -1, which the system reads 255.</summary>
    public const int FailureExit = 255;

    /// <summary>The stand-in's own code for a scenario missing or unknown, which no scenario gives.</summary>
    public const int UnknownScenarioExit = 64;

    /// <summary>The utility's words when another process holds the camera, as its source throws them.</summary>
    public const string CameraHeldError = "ERROR: *** failed to acquire camera /base/soc/i2c0mux/i2c@1/imx708@1a ***";

    /// <summary>The words of any other failure, in the utility's shape.</summary>
    public const string OtherError = "ERROR: *** the scripted still failed on purpose ***";

    /// <summary>The words the stand-in says when the test named no scenario it knows.</summary>
    public const string UnknownScenario = "no scenario this stand-in knows was named";

    /// <summary>How much the error flood writes, sixteen times what a pipe holds.</summary>
    public const int FloodLength = 1024 * 1024;

    /// <summary>How long it hangs when nobody ends it, far longer than any test waits.</summary>
    // When the test run itself is killed nobody is left to end the stand-in, so it goes by itself in the end.
    private static readonly TimeSpan LongestHang = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Plays the scenario and gives its exit code. One that hangs gives it only when nobody has ended it for ten
    /// minutes.
    /// </summary>
    public static async Task<int> PlayAsync(RpicamScenario scenario)
    {
        await using var output = Console.OpenStandardOutput();
        await using var errors = Console.OpenStandardError();
        return scenario switch
        {
            RpicamScenario.Jpeg => await WriteAsync(output, ScriptedJpeg.Bytes),
            RpicamScenario.ExitFailure => await FailAsync(errors, OtherError),
            RpicamScenario.NoOutput => 0,
            RpicamScenario.Oversized => await FloodThenSleepAsync(output),
            RpicamScenario.NotJpeg => await WriteAsync(output, ScriptedJpeg.WithoutMarkers),
            RpicamScenario.Hang => await ExplainThenSleepAsync(errors),
            RpicamScenario.StderrFlood => await FloodErrorsThenWriteAsync(errors, output),
            RpicamScenario.CameraHeld => await FailAsync(errors, CameraHeldError),
            RpicamScenario.JpegWithMetadata =>
                await WriteAsync(output, ScriptedJpeg.Bytes, ScriptedMetadata.Short(ScriptedMetadata.WallClock)),
            RpicamScenario.JunkMetadata =>
                await WriteAsync(output, ScriptedJpeg.Bytes, ScriptedMetadata.Short(ScriptedMetadata.JunkWallClock)),
            RpicamScenario.ThumbnailThenMetadata =>
                await WriteAsync(output, ScriptedJpeg.WithThumbnail,
                    ScriptedMetadata.Short(ScriptedMetadata.WallClock)),
            RpicamScenario.LongMetadata => await WriteAsync(output, ScriptedJpeg.Bytes, ScriptedMetadata.Long()),
            RpicamScenario.JpegOnCue => await WriteOnCueAsync(output),
            RpicamScenario.EndsWhenAsked => await EndWhenAskedAsync(output),
            RpicamScenario.Feed => await FeedUntilAskedAsync(output, errors),
            RpicamScenario.DeafFeed => await FeedForEverAsync(output, errors),
            _ => UnknownScenarioExit
        };
    }

    /// <summary>Writes the bytes whole, and any metadata after them on the same pipe, and exits cleanly.</summary>
    private static async Task<int> WriteAsync(Stream output, IReadOnlyList<byte> bytes, byte[]? metadata = null)
    {
        await output.WriteAsync(bytes.ToArray());
        if (metadata is not null)
            await output.WriteAsync(metadata);
        await output.FlushAsync();
        return 0;
    }

    /// <summary>
    /// Waits for the test's cue, writes the still whole, and then says that it finished. With no cue it gives up in
    /// the end, as a hang does.
    /// </summary>
    private static async Task<int> WriteOnCueAsync(Stream output)
    {
        string? cueFile = Environment.GetEnvironmentVariable(CueFileVariable);
        string? idFile = Environment.GetEnvironmentVariable(IdFileVariable);
        var waited = Stopwatch.StartNew();
        while (!File.Exists(cueFile))
        {
            if (waited.Elapsed > LongestHang) return FailureExit;
            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }

        // The still is bigger than a pipe, so this is reached only when somebody read all of it.
        int exitCode = await WriteAsync(output, ScriptedJpeg.Bytes);
        if (idFile is not null) await File.AppendAllTextAsync(idFile, $"{FinishedMark}\n");
        return exitCode;
    }

    /// <summary>
    /// Waits until a line asks it to end, writes back the very bytes of that line and says that it finished.
    /// </summary>
    private static async Task<int> EndWhenAskedAsync(Stream output)
    {
        var line = await ReadTheAskingAsync();
        return await WriteAsync(output, line, System.Text.Encoding.ASCII.GetBytes($"{FinishedMark}\n"));
    }

    /// <summary>
    /// Sends pictures until it is asked to end, and says that it finished once all of them were read.
    /// </summary>
    private static async Task<int> FeedUntilAskedAsync(Stream output, Stream errors)
    {
        // On a thread of its own, since a read of the input holds the thread it is made on.
        await ScriptedFeed.SendUntilAsync(Task.Run(ReadTheAskingAsync), output, errors);
        if (Environment.GetEnvironmentVariable(IdFileVariable) is { } idFile)
            await File.AppendAllTextAsync(idFile, $"{FinishedMark}\n");
        return 0;
    }

    /// <summary>Sends pictures until it is ended, or until no test can be waiting for it any more.</summary>
    private static async Task<int> FeedForEverAsync(Stream output, Stream errors)
    {
        await ScriptedFeed.SendUntilAsync(Task.Delay(LongestHang), output, errors);
        return FailureExit;
    }

    /// <summary>
    /// Reads its input a whole line at a time, as the camera's open program does, until a line asks it to end, and
    /// gives that line. An input that closes first is no asking.
    /// </summary>
    private static async Task<IReadOnlyList<byte>> ReadTheAskingAsync()
    {
        await using var input = Console.OpenStandardInput();
        var line = new List<byte>();
        var next = new byte[1];
        while (await input.ReadAsync(next) > 0)
        {
            line.Add(next[0]);
            if (next[0] != '\n') continue;
            if (line[0] == 'x') return line;
            line.Clear();
        }

        await HangAsync();
        return line;
    }

    /// <summary>Writes the error as one line, and fails as the utility does.</summary>
    private static async Task<int> FailAsync(Stream errors, string words)
    {
        await errors.WriteAsync(System.Text.Encoding.UTF8.GetBytes($"{words}\n"));
        await errors.FlushAsync();
        return FailureExit;
    }

    /// <summary>Says what went wrong, and then hangs rather than ending.</summary>
    private static async Task<int> ExplainThenSleepAsync(Stream errors)
    {
        await FailAsync(errors, OtherError);
        return await HangAsync();
    }

    /// <summary>Writes without end. Once the reader has gone, the stand-in doesn't exit but hangs.</summary>
    private static async Task<int> FloodThenSleepAsync(Stream output)
    {
        var chunk = ScriptedJpeg.Bytes.ToArray();
        try
        {
            while (true)
                await output.WriteAsync(chunk);
        }
        catch (IOException)
        {
            // The pipe closed under the write: carry on as a child that hangs.
        }

        return await HangAsync();
    }

    /// <summary>Writes far more errors than a pipe holds, then the still, and exits cleanly.</summary>
    private static async Task<int> FloodErrorsThenWriteAsync(Stream errors, Stream output)
    {
        var line = System.Text.Encoding.UTF8.GetBytes($"{OtherError}\n");
        for (int written = 0; written < FloodLength; written += line.Length)
            await errors.WriteAsync(line);
        await errors.FlushAsync();

        return await WriteAsync(output, ScriptedJpeg.Bytes);
    }

    /// <summary>Hangs until somebody ends the stand-in, or until no test can be waiting for it any more.</summary>
    private static async Task<int> HangAsync()
    {
        await Task.Delay(LongestHang);
        return FailureExit;
    }
}
