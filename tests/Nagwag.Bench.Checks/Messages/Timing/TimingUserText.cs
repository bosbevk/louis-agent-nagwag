using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Timing;

namespace Nagwag.Bench.Checks.Messages.Timing;

/// <summary>What "timing" says to the person who typed it.</summary>
public enum TimingUserText
{
    [Description("""
        Say which photos, where the person finder's files are and, if you like, how many threads.
        From the repository's root:
          dotnet run -c Release --project tests/Nagwag.Bench.Checks -- timing <photos> <finder> <threads>
        <photos> is a folder outside the repository; its first 6 photos (*.jpg) by name are looked at.
        <finder> is the folder with the model's file and the runtime folder.
        <threads> is up to three different numbers from 1 to 64, such as 4,6. Without it, it is the finder's own.
        """)]
    HowTo,

    [Description("The folder for the person finder's files isn't there, so nothing was timed.")] NoModelFolder,

    [Description("The chat with your Eye runs on this computer. Close it first, since a timing would slow it down.")]
    EyeRuns,

    [Description("Timing whole looks at {Photos} photos, for about a minute. They are only read, never kept or sent.")]
    [Holes(typeof(TimingStartsHoles))]
    Starts,

    [Description("""
        {Threads} threads, {How}: {Looks} looks, middle {Middle} ms, 95% within {Most} ms, slowest {Slowest} ms.
          Busy cores: {Own} by this program, {Others} by others.
        """)]
    [Holes(typeof(RowTimedHoles))]
    RowTimed,

    [Description("one after the other")] InARow,

    [Description("one after the other once more, to see if the computer got slower")] InARowAgain,

    [Description("a photo each half second, of which {Waited} had to wait")]
    [Holes(typeof(AtThePaceHoles))]
    AtThePace,

    [Description("It was stopped, so not all of it was timed.")] Stopped,

    [Description("The person finder's files can't be used: {File} ({Why}).")]
    [Holes(typeof(FilesRefusedHoles))]
    FilesRefused,

    [Description("no one file")] NoOneFile,

    [Description("A look failed ({Fault}), so not all of it was timed. Is each photo a whole JPEG?")]
    [Holes(typeof(NotLookedHoles))]
    NotLooked
}
