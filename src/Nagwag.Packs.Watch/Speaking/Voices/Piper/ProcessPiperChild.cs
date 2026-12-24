using System.ComponentModel;
using System.Diagnostics;

namespace Nagwag.Packs.Watch.Speaking.Voices.Piper;

/// <summary>
/// Piper as a real program, started by its full path with its arguments one by one and never through a shell. Of our
/// environment it gets only the variables named here, and beside them two settings that are always the same.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
internal sealed class ProcessPiperChild : IPiperChild
{
    private readonly Process _process;

    /// <summary>
    /// Starts this program in this folder, or throws why it couldn't. A variable that is passed on by name but isn't
    /// set here is left out.
    /// </summary>
    public ProcessPiperChild(string program, IReadOnlyList<string> arguments, string workingFolder,
        IReadOnlyCollection<string> passedOn)
    {
        var start = new ProcessStartInfo(program)
        {
            WorkingDirectory = workingFolder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        FillEnvironment(start.Environment, passedOn);

        _process = new Process { StartInfo = start };
        try
        {
            _process.Start();
        }
        catch
        {
            // A program that couldn't start leaves nothing behind.
            _process.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public Stream Input => _process.StandardInput.BaseStream;

    /// <inheritdoc />
    public Stream Output => _process.StandardOutput.BaseStream;

    /// <inheritdoc />
    public Stream Errors => _process.StandardError.BaseStream;

    /// <inheritdoc />
    public bool HasExited => _process.HasExited;

    /// <inheritdoc />
    public int ExitCode => _process.ExitCode;

    /// <inheritdoc />
    public Task WaitForExitAsync(CancellationToken cancellationToken) =>
        _process.WaitForExitAsync(cancellationToken);

    /// <inheritdoc />
    public void Kill()
    {
        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch (Exception failure) when (failure is Win32Exception or InvalidOperationException or AggregateException)
        {
            // It was ending, had gone, or a part of it was out of reach. The wait for its end says whether it went.
        }
    }

    /// <summary>
    /// Lets go of the program and closes its input and outputs. A second program that a kill missed reads to the end
    /// of its input then, and stops.
    /// </summary>
    public void Dispose()
    {
        // Each by hand, since .NET leaves a stream open once somebody has used it.
        try
        {
            Input.Dispose();
        }
        catch (IOException)
        {
            // Words it never took can't be written any more, and nobody needs them.
        }

        Output.Dispose();
        Errors.Dispose();
        _process.Dispose();
    }

    /// <summary>Empties what a program is given of our environment, and puts back only what it may have.</summary>
    private static void FillEnvironment(IDictionary<string, string?> environment, IReadOnlyCollection<string> passedOn)
    {
        // It starts as a copy of ours, with every key in it.
        environment.Clear();
        foreach (var name in passedOn)
        {
            if (Environment.GetEnvironmentVariable(name) is { } value)
                environment[name] = value;
        }

        // The words go in as UTF-8, whatever this computer is set to.
        environment["PYTHONUTF8"] = "1";

        // Some builds of the library Piper runs on report their use over the internet, and this tells them not to. A
        // build that only writes to Windows' own event tracing doesn't read it.
        environment["ORT_DISABLE_TELEMETRY"] = "1";
    }
}
