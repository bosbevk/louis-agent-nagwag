namespace Nagwag.Bench.Checks;

/// <summary>What a person has this program do: the first word they type after its name.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ChecksCommand
{
    /// <summary>Plays conversations with the real model.</summary>
    Evals,

    /// <summary>Types lines into the real command line.</summary>
    Typed,

    /// <summary>Has the judge asked, about the answers of its trial or about a kept run.</summary>
    Judge,

    /// <summary>Has the model look at a folder's photos twice each, and draws the boxes of both looks.</summary>
    Looks,

    /// <summary>Plays a folder's kept photos through a visit of the watch, on this computer alone.</summary>
    Visits,

    /// <summary>Asks the model about made-up scenes in words, or shows what that would send and cost.</summary>
    Scenes,

    /// <summary>Plays a kept run back, with no model asked.</summary>
    Replay,

    /// <summary>Puts the spotter's runtime files out of their wheel, with no model asked.</summary>
    Runtime,

    /// <summary>Times the person finder's looks at a folder's photos, on this computer alone.</summary>
    Timing,

    /// <summary>Reads for a while how warm the real Eye gets, with no model asked.</summary>
    Warming
}
