using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Looks;

namespace Nagwag.Bench.Checks.Messages.Looks;

/// <summary>What the program says while it has two looks at each photo of a folder.</summary>
public enum LooksUserText
{
    [Description("There is no photo (*.jpg) in {Folder}, so nothing was asked.")]
    [Holes(typeof(PhotoFolderHoles))]
    NoPhotos,

    [Description("""
        {Folder} is in the repository, which is public, so nothing was read. Keep the photos in a folder outside it.
        """)]
    [Holes(typeof(PhotoFolderHoles))]
    InTheRepository,

    [Description("""
        About to ask {Model} about {Photos} photos, twice each: a quick look at a small copy, then the full reading.
        It stops by itself once it has spent {Limit}.
        """)]
    [Holes(typeof(LooksStartHoles))]
    Starts,

    [Description("{Photo}, {Look}: {Boxes} boxes, {Seconds} s, tokens in {TokensIn}, tokens out {TokensOut}")]
    [Holes(typeof(LookedHoles))]
    Looked,

    [Description("{Photo}, {Look}: not read after {Seconds} s ({Why})")]
    [Holes(typeof(NotReadHoles))]
    NotRead,

    [Description("The two marked copies of each photo lie beside each other in {Folder}")]
    [Holes(typeof(PhotoFolderHoles))]
    Ends
}
