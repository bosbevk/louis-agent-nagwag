using System.Diagnostics;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;

namespace Nagwag.Bench.Cli.Reaching;

/// <summary>Which ssh is started, and what it is told.</summary>
/// <seealso href="https://man.openbsd.org/ssh_config">OpenSSH: the options of ssh_config</seealso>
internal static class SshCommand
{
    private const string Program = "ssh.exe";

    /// <summary>
    /// Windows' own ssh under its system folder, else the first on the path, but never one found by where the program
    /// happens to stand: a folder of the path that isn't a whole one, or that is the current folder, is passed over.
    /// </summary>
    public static string? Find(string systemFolder, string? path, string currentFolder)
    {
        var own = Path.Combine(systemFolder, "OpenSSH", Program);
        if (File.Exists(own)) return own;

        return (path ?? "").Split(Path.PathSeparator)
            .Where(folder => Path.IsPathFullyQualified(folder) && !IsSameFolder(folder, currentFolder))
            .Select(folder => Path.Combine(folder, Program))
            .FirstOrDefault(File.Exists);
    }

    /// <summary>
    /// The start of the ssh that forwards this port of the computer's own, and nothing beyond it, to the Eye. It can
    /// ask nothing, takes no key it doesn't know, ends when the line is dead, and Windows ends it with the program.
    /// </summary>
    /// <exception cref="ArgumentException">The host or the account isn't a plain name.</exception>
    public static ProcessStartInfo Prepare(string ssh, EyeLineOptions eye, int port)
    {
        // A name that starts with a hyphen would be read as an option, and one of those can run a program.
        if (!EyeLineOptions.IsPlainName(eye.Host) || !EyeLineOptions.IsPlainName(eye.Account))
            throw new ArgumentException(null, nameof(eye));

        var start = new ProcessStartInfo(ssh)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            // Its input is ours to close, so it never takes a key meant for the chat.
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        if (OperatingSystem.IsWindows()) start.KillOnParentExit = true;

        string[] options =
        [
            "ExitOnForwardFailure=yes",
            "BatchMode=yes",
            "StrictHostKeyChecking=yes",
            $"ConnectTimeout={(int)eye.ConnectTime.TotalSeconds}",
            $"ServerAliveInterval={(int)eye.AliveEvery.TotalSeconds}",
            $"ServerAliveCountMax={eye.AliveMisses}",
            // The photos come as text, which packs smaller, so each is here sooner.
            "Compression=yes"
        ];
        start.ArgumentList.Add("-N");
        foreach (var option in options)
        {
            start.ArgumentList.Add("-o");
            start.ArgumentList.Add(option);
        }

        start.ArgumentList.Add("-L");
        start.ArgumentList.Add($"127.0.0.1:{port}:127.0.0.1:{eye.EyePort}");
        start.ArgumentList.Add($"{eye.Account}@{eye.Host}");
        return start;
    }

    private static bool IsSameFolder(string one, string other) =>
        string.Equals(Whole(one), Whole(other), StringComparison.OrdinalIgnoreCase);

    private static string Whole(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}
