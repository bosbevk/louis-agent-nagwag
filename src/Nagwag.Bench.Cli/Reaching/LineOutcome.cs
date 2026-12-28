namespace Nagwag.Bench.Cli.Reaching;

/// <summary>How a try to have a line to the Eye came out.</summary>
internal enum LineOutcome
{
    /// <summary>The settings ask for no line: the Eye isn't named, or its address isn't this computer.</summary>
    NotWanted,

    /// <summary>Something already answered on the Eye's address, so it is used and left alone.</summary>
    AlreadyOpen,

    /// <summary>The program opened the line itself.</summary>
    Opened,

    /// <summary>No ssh was found, or it wouldn't start.</summary>
    NoSsh,

    /// <summary>The Eye didn't accept the person's key.</summary>
    KeyRefused,

    /// <summary>This computer doesn't know the Eye's key, or it isn't the one it knows.</summary>
    HostKeyUnknown,

    /// <summary>Something else holds the port on this computer.</summary>
    PortTaken,

    /// <summary>Nothing came of it: the Eye is off, away, or too slow.</summary>
    NotReached
}
