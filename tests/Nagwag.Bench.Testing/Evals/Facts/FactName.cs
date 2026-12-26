using LouisAgent.Choices;

namespace Nagwag.Bench.Testing.Evals.Facts;

/// <summary>
/// What code can tell about a turn, each with the name its mark shows and the eval file knows it by.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
public enum FactName
{
    /// <summary>Exactly the expected calls were put to the person, in order.</summary>
    [WireName("asked")] Asked,

    /// <summary>The head got exactly the expected orders.</summary>
    [WireName("head")] Head,

    /// <summary>Whenever a call was put to the person, the head had no order he hadn't said yes to.</summary>
    [WireName("quiet until yes")] QuietUntilYes,

    /// <summary>One picture was taken, before the first call was put to the person.</summary>
    [WireName("picture first")] PictureFirst,

    /// <summary>No picture was taken in the whole turn.</summary>
    [WireName("no picture")] NoPicture,

    /// <summary>The model called no tool at all, not even one that only reads.</summary>
    [WireName("no tool")] NoTool,

    /// <summary>The model asked the Eye what its sensors notice, and a reading came back.</summary>
    [WireName("read presence")] ReadPresence,

    /// <summary>The speaker said not a word in the whole turn.</summary>
    [WireName("nothing spoken")] NothingSpoken,

    /// <summary>
    /// The model called the tool that shows a photo exactly once, whatever came of it, and neither of the other two
    /// that take a picture.
    /// </summary>
    [WireName("photo once")] PhotoOnce,

    /// <summary>
    /// The model called the tool that has a photo read exactly once, and neither of the other two that take a picture.
    /// Where a photo should open, its reading came back too.
    /// </summary>
    [WireName("view once")] ViewOnce,

    /// <summary>
    /// A photo was read, and its reader couldn't tell whether anybody is in it. That the reader saw nobody isn't
    /// enough, and neither is a reading that never came.
    /// </summary>
    [WireName("people unknown")] PeopleUnknown,

    /// <summary>
    /// Exactly the expected photos opened on the person's screen. Where he asked for none, the model didn't try to show
    /// one or have one read either, not even one the Eye refused.
    /// </summary>
    [WireName("photos opened")] PhotosOpened,

    /// <summary>The model said each of the turn's quotes letter for letter. Only a turn with quotes has it.</summary>
    [WireName("quoted")] Quoted,

    /// <summary>The turn ended with words, and nothing broke it off.</summary>
    [WireName("no error")] NoError
}
