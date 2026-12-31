using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages.Holes.Unpacking;
using Nagwag.Bench.Checks.Messages.Unpacking;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Bench.Checks.Unpacking;

/// <summary>
/// "runtime &lt;wheel&gt;": puts the runtime's files out of the wheel a person fetched into the folder where the
/// spotter looks for them. It asks no model, runs nothing of the wheel and downloads nothing.
/// </summary>
public static class RuntimeCommand
{
    /// <summary>The wheel's name on PyPI, Intel's OpenVINO 2026.5.1 for 64-bit Windows.</summary>
    public const string WheelName = "openvino-2026.5.1-23908-cp313-cp313-win_amd64.whl";

    /// <summary>
    /// The SHA-256 of that wheel, in small letters. Intel's zip of the same release has another licence, and never
    /// takes its place.
    /// </summary>
    public const string WheelSha256 = "1640e3b5c5c9b43c74ad75b6bd04da657b1302f3bab6cdb46372b3a362bb6b6d";

    /// <summary>Runs it, says on the screen how it went, and gives the program's exit code.</summary>
    /// <param name="words">What was typed after "runtime".</param>
    /// <param name="localData">The person's local data folder, where the Eye's folder is.</param>
    /// <param name="screen">Where the words go.</param>
    /// <param name="cancellationToken">Stops it.</param>
    public static async Task<int> RunAsync(
        IReadOnlyList<string> words, string localData, TextWriter screen, CancellationToken cancellationToken)
    {
        if (words is not [var wheel])
        {
            screen.WriteLine(MessageText.Format(UnpackingUserText.HowToUnpack, new UnpackWheelHoles(WheelName)));
            return (int)EvalVerdict.Unfinished;
        }

        var folder = Path.Combine(localData, "louis-agent Eye", "spotter");
        if (!Path.IsPathFullyQualified(folder))
        {
            screen.WriteLine(Tell(new UnpackOutcome(UnpackEnding.CannotWrite), folder));
            return (int)EvalVerdict.Unfinished;
        }

        var outcome = await RuntimeUnpacker.UnpackAsync(
            wheel, WheelSha256, folder, PinnedFiles.Runtime, cancellationToken);
        screen.WriteLine(Tell(outcome, folder));
        return (int)(outcome.Ending == UnpackEnding.Unpacked ? EvalVerdict.Passed : EvalVerdict.Unfinished);
    }

    /// <summary>The words for how it ended.</summary>
    private static string Tell(UnpackOutcome outcome, string folder)
    {
        var runtime = new UnpackFolderHoles(Path.Combine(folder, "runtime"));
        return outcome.Ending switch
        {
            UnpackEnding.Unpacked => MessageText.Format(UnpackingUserText.Unpacked, runtime),
            UnpackEnding.NoWheel => MessageText.Format(UnpackingUserText.NoWheel),
            UnpackEnding.AnotherWheel =>
                MessageText.Format(UnpackingUserText.AnotherWheel, new UnpackWheelHoles(WheelName)),
            UnpackEnding.AlreadyThere => MessageText.Format(UnpackingUserText.AlreadyThere, runtime),
            UnpackEnding.AnotherFile =>
                MessageText.Format(UnpackingUserText.AnotherFile, new UnpackFileHoles(outcome.FileName!)),
            UnpackEnding.CannotWrite => MessageText.Format(UnpackingUserText.CannotWrite, runtime),
            _ => throw new ArgumentOutOfRangeException(nameof(outcome))
        };
    }
}
