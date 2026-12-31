using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Unpacking;

namespace Nagwag.Bench.Checks.Messages.Unpacking;

/// <summary>What "runtime" says to the person who typed it.</summary>
public enum UnpackingUserText
{
    [Description("""
        Say which wheel. From the repository's root:
          dotnet run --project tests/Nagwag.Bench.Checks -- runtime <wheel>
        The wheel is {Wheel}, from PyPI. This program downloads nothing.
        """)]
    [Holes(typeof(UnpackWheelHoles))]
    HowToUnpack,

    [Description("Intel's five files are in {Folder}. None of them was run.")]
    [Holes(typeof(UnpackFolderHoles))]
    Unpacked,

    [Description("There is no file there, so nothing was written.")] NoWheel,

    [Description("That isn't the wheel we know, {Wheel}, so it wasn't opened.")]
    [Holes(typeof(UnpackWheelHoles))]
    AnotherWheel,

    [Description("{Folder} is there already, and is never written over. Move it away by hand first.")]
    [Holes(typeof(UnpackFolderHoles))]
    AlreadyThere,

    [Description("The wheel's file {Name} isn't the one we know, so there is no runtime folder.")]
    [Holes(typeof(UnpackFileHoles))]
    AnotherFile,

    [Description("The files couldn't be written to {Folder}, so there is no runtime folder.")]
    [Holes(typeof(UnpackFolderHoles))]
    CannotWrite
}
