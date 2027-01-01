namespace Nagwag.Bench.Cli.Warming.Waiting;

/// <summary>How the wait for the person finder came out, before the chat opens.</summary>
internal enum FinderStart
{
    /// <summary>Nothing looks at photos by itself here, so nobody waited.</summary>
    NotNeeded,

    /// <summary>It looked at the empty picture, so the first photo isn't slow.</summary>
    Works,

    /// <summary>It couldn't be started. The watch goes on without it, and it is tried again.</summary>
    NotWorking,

    /// <summary>The person ended the program first.</summary>
    Left
}
