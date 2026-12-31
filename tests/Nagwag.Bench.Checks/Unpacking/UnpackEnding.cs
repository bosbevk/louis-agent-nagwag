namespace Nagwag.Bench.Checks.Unpacking;

/// <summary>How putting the runtime's files out of their wheel ended.</summary>
public enum UnpackEnding
{
    /// <summary>The files are in the runtime folder.</summary>
    Unpacked,

    /// <summary>There is no wheel where the person said.</summary>
    NoWheel,

    /// <summary>The file there isn't the wheel we know.</summary>
    AnotherWheel,

    /// <summary>There is a runtime folder already.</summary>
    AlreadyThere,

    /// <summary>A file in the wheel is missing or isn't the one we know.</summary>
    AnotherFile,

    /// <summary>The files couldn't be read or written.</summary>
    CannotWrite
}
