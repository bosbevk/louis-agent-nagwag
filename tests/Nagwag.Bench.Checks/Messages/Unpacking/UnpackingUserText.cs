using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Unpacking;

namespace Nagwag.Bench.Checks.Messages.Unpacking;

/// <summary>What "runtime" says to the person who typed it.</summary>
public enum UnpackingUserText
{
    [Description("""
        Say which packages. From the repository's root, for the processor and for the graphics card:
          dotnet run --project tests/Nagwag.Bench.Checks -- runtime <wheel>
          dotnet run --project tests/Nagwag.Bench.Checks -- runtime card <onnxruntime> <directml>
        The wheel is {Wheel}, from PyPI. The other two are
        {CardsRuntime} and {CardsDriver}, from nuget.org.
        This program downloads nothing.
        """)]
    [Holes(typeof(UnpackPackagesHoles))]
    HowToUnpack,

    [Description("The files are in {Folder}. None of them was run.")]
    [Holes(typeof(UnpackFolderHoles))]
    Unpacked,

    [Description("There is no file there, so nothing was written.")] NoWheel,

    [Description("That isn't what we know, {Wheel}, so nothing was written.")]
    [Holes(typeof(UnpackWheelHoles))]
    AnotherWheel,

    [Description("{Folder} is there already, and is never written over. Move it away by hand first.")]
    [Holes(typeof(UnpackFolderHoles))]
    AlreadyThere,

    [Description("The file {Name} in it isn't the one we know, so no folder was made.")]
    [Holes(typeof(UnpackFileHoles))]
    AnotherFile,

    [Description("The files couldn't be written to {Folder}, so there is no such folder.")]
    [Holes(typeof(UnpackFolderHoles))]
    CannotWrite
}
