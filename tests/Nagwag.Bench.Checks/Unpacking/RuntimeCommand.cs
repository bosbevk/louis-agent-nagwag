using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages.Holes.Unpacking;
using Nagwag.Bench.Checks.Messages.Unpacking;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Bench.Checks.Unpacking;

/// <summary>
/// "runtime &lt;wheel&gt;" and "runtime card &lt;onnxruntime&gt; &lt;directml&gt;": puts the files that run the model
/// out of the packages a person fetched into the folder where the spotter looks for them. It asks no model, runs
/// nothing of them and downloads nothing.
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

    /// <summary>Microsoft's two packages on nuget.org for the graphics card.</summary>
    public const string OnnxRuntimeName = "microsoft.ml.onnxruntime.directml.1.24.4.nupkg";

    public const string OnnxRuntimeSha256 = "57e9f11b73437bef7a309496135d4c1f96b1a8e9ddba60013fa27bfc1d788681";
    public const string DirectMlName = "microsoft.ai.directml.1.15.4.nupkg";
    public const string DirectMlSha256 = "4e7cb7ddce8cf837a7a75dc029209b520ca0101470fcdf275c1f49736a3615b9";

    /// <summary>The word before the two packages for the graphics card.</summary>
    private const string ForTheCard = "card";

    private const string DirectMl = "DirectML.dll";

    /// <summary>Runs it, says on the screen how it went, and gives the program's exit code.</summary>
    /// <param name="words">What was typed after "runtime".</param>
    /// <param name="localData">The person's local data folder, where the Eye's folder is.</param>
    /// <param name="screen">Where the words go.</param>
    /// <param name="cancellationToken">Stops it.</param>
    public static Task<int> RunAsync(
        IReadOnlyList<string> words, string localData, TextWriter screen, CancellationToken cancellationToken)
    {
        var spotter = Path.Combine(localData, "louis-agent Eye", "spotter");
        return words switch
        {
            [ForTheCard, var onnxRuntime, var directMl] => UnpackAsync(
                [
                    new UnpackSource(onnxRuntime, OnnxRuntimeSha256, "runtimes/win-x64/native/",
                        [.. PinnedFiles.Card.Where(file => file.Name != DirectMl)]),
                    new UnpackSource(directMl, DirectMlSha256, "bin/x64-win/",
                        [.. PinnedFiles.Card.Where(file => file.Name == DirectMl)])
                ],
                Path.Combine(spotter, "card"), $"{OnnxRuntimeName}, {DirectMlName}", screen, cancellationToken),
            [var wheel] when wheel != ForTheCard => UnpackAsync(
                [new UnpackSource(wheel, WheelSha256, "openvino/libs/", PinnedFiles.Runtime)],
                Path.Combine(spotter, "runtime"), WheelName, screen, cancellationToken),
            _ => SayHowAsync(screen)
        };
    }

    /// <summary>Says how to type it.</summary>
    private static Task<int> SayHowAsync(TextWriter screen)
    {
        var packages = new UnpackPackagesHoles(WheelName, OnnxRuntimeName, DirectMlName);
        screen.WriteLine(MessageText.Format(UnpackingUserText.HowToUnpack, packages));
        return Task.FromResult((int)EvalVerdict.Unfinished);
    }

    /// <summary>Unpacks these into this folder and says how it went.</summary>
    private static async Task<int> UnpackAsync(IReadOnlyList<UnpackSource> sources, string folder, string known,
        TextWriter screen, CancellationToken cancellationToken)
    {
        var outcome = Path.IsPathFullyQualified(folder)
            ? await RuntimeUnpacker.UnpackAsync(sources, folder, cancellationToken)
            : new UnpackOutcome(UnpackEnding.CannotWrite);
        screen.WriteLine(Tell(outcome, folder, known));
        return (int)(outcome.Ending == UnpackEnding.Unpacked ? EvalVerdict.Passed : EvalVerdict.Unfinished);
    }

    /// <summary>The words for how it ended.</summary>
    private static string Tell(UnpackOutcome outcome, string folder, string known)
    {
        var runtime = new UnpackFolderHoles(folder);
        return outcome.Ending switch
        {
            UnpackEnding.Unpacked => MessageText.Format(UnpackingUserText.Unpacked, runtime),
            UnpackEnding.NoWheel => MessageText.Format(UnpackingUserText.NoWheel),
            UnpackEnding.AnotherWheel =>
                MessageText.Format(UnpackingUserText.AnotherWheel, new UnpackWheelHoles(known)),
            UnpackEnding.AlreadyThere => MessageText.Format(UnpackingUserText.AlreadyThere, runtime),
            UnpackEnding.AnotherFile =>
                MessageText.Format(UnpackingUserText.AnotherFile, new UnpackFileHoles(outcome.FileName!)),
            UnpackEnding.CannotWrite => MessageText.Format(UnpackingUserText.CannotWrite, runtime),
            _ => throw new ArgumentOutOfRangeException(nameof(outcome))
        };
    }
}
