using Nagwag.Spotter.RfDetr.Native;

namespace Nagwag.Spotter.RfDetr.Running;

/// <summary>
/// Makes a call to Intel and throws when it fails. Intel keeps one text of the last fault for the whole program, so a
/// call and the reading of its text are done under one lock, where no other call of ours can come between.
/// </summary>
internal static class OpenVinoCheck
{
    private static readonly Lock Faults = new();

    /// <summary>A call that hands out a pointer.</summary>
    public delegate OpenVinoStatus Maker(out nint made);

    /// <summary>Makes one call.</summary>
    /// <exception cref="OpenVinoException">The call failed.</exception>
    public static void Call(IOpenVinoCalls calls, Func<OpenVinoStatus> call)
    {
        lock (Faults)
        {
            var status = call();
            if (status != OpenVinoStatus.Ok)
                throw new OpenVinoException(status, calls.TakeLastError());
        }
    }

    /// <summary>Makes one call that hands out a pointer, and gives the pointer.</summary>
    /// <exception cref="OpenVinoException">The call failed.</exception>
    public static nint Make(IOpenVinoCalls calls, Maker make)
    {
        var made = nint.Zero;
        Call(calls, () => make(out made));
        return made;
    }
}
