using Nagwag.Bench.Cli.Messages.Spotter;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Spotter.RfDetr;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Bench.Cli.Starting.Spotting;

/// <summary>The real model, RF-DETR, made from its files on this computer, and why it can't be had.</summary>
internal static class SpotterModel
{
    /// <summary>The variable that names the person's own data folder.</summary>
    private const string PersonsData = "LOCALAPPDATA";

    /// <summary>Checks its files, loads them and runs it once, so the first photo isn't slow.</summary>
    /// <exception cref="PinnedFileException">One of its files can't be had.</exception>
    public static async Task<ISpotter> MakeAsync(ModelSpottingOptions options) =>
        await RfDetrSpotterMaker.MakeAsync(FolderOf(options, Environment.GetEnvironmentVariable(PersonsData)),
            options.ToLimits(), CancellationToken.None);

    /// <summary>The folder its files are in: the one a person set, or the program's own in their data folder.</summary>
    /// <exception cref="PinnedFileException">Nobody set one, and this computer names no such data folder.</exception>
    internal static string FolderOf(ModelSpottingOptions options, string? personsData)
    {
        if (!string.IsNullOrWhiteSpace(options.Folder)) return options.Folder;

        return Path.IsPathFullyQualified(personsData ?? "")
            ? Path.Combine(personsData!, "louis-agent Eye", "spotter")
            : throw new PinnedFileException(PinnedFileFault.Missing, PinnedFiles.Model.Name);
    }

    /// <summary>Why it can't be had, in words for the person that name no path.</summary>
    internal static SpotterOffText WhyNot(Exception failure) => failure switch
    {
        PinnedFileException file => WhyNot(file.Fault, file.FileName == PinnedFiles.Model.Name),
        TimeoutException => SpotterOffText.TooSlow,
        _ => SpotterOffText.DidntStart
    };

    /// <summary>The words for a file at fault, the model's own or one of those that run it.</summary>
    private static SpotterOffText WhyNot(PinnedFileFault fault, bool isTheModel) => fault switch
    {
        PinnedFileFault.Missing => isTheModel ? SpotterOffText.NoModel : SpotterOffText.NoProgramFiles,
        PinnedFileFault.OtherFile => isTheModel ? SpotterOffText.AnotherModel : SpotterOffText.OtherProgramFiles,
        PinnedFileFault.Unreadable =>
            isTheModel ? SpotterOffText.ModelUnreadable : SpotterOffText.ProgramFilesUnreadable,
        PinnedFileFault.ExtraFile => SpotterOffText.ExtraFiles,
        PinnedFileFault.OtherSystem => SpotterOffText.OtherSystem,
        _ => throw new ArgumentOutOfRangeException(nameof(fault))
    };
}
