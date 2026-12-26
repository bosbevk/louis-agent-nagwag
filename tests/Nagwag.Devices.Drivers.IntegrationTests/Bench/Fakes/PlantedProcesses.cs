using System.Runtime.Versioning;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;

/// <summary>
/// A small copy of the kernel's files on every process, and of the nodes they may hold, in a temporary folder of its
/// own. It starts with three free nodes and no process but the runner.
/// </summary>
public sealed class PlantedProcesses : IDisposable
{
    /// <summary>The node of the board's pins.</summary>
    public const string Pins = "dev/gpiomem";

    /// <summary>The node of the chip whose lines a program can ask for.</summary>
    public const string Chip = "dev/gpiochip0";

    /// <summary>The camera's node.</summary>
    public const string Video = "dev/video0";

    /// <summary>
    /// A process of root's. A process has four users, the real, the effective, the saved and the file system's, and
    /// most often all are one.
    /// </summary>
    public const string Root = "0\t0\t0\t0";

    /// <summary>A process of the runner's own user.</summary>
    public const string RunnersUser = "1000\t1000\t1000\t1000";

    /// <summary>The pid of the very first process.</summary>
    public const int First = 1;

    /// <summary>The runner's pid.</summary>
    public const int Runner = 500;

    private readonly string _root = Directory.CreateTempSubdirectory("nagwag-holders-").FullName;

    /// <summary>Plants the nodes and the runner.</summary>
    public PlantedProcesses()
    {
        foreach (string node in new[] { Pins, Chip, Video }) Write(node, "");
        WriteProcess(Runner, "runner");
    }

    /// <summary>Takes the copy away.</summary>
    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Writes a process that has the camera's node mapped and runs the still utility.</summary>
    public void WriteStill(int pid, int parent)
    {
        WriteProcess(pid, "still", parent, mapped: [PathOf(Video)]);

        // Where a link can be made, the program is the same for every still, so it can't tell whose one is.
        if (OperatingSystem.IsLinux()) Link($"proc/{pid}/exe", "/usr/bin/still-utility");
    }

    /// <summary>Writes a process as the kernel shows it, with these paths mapped beside a library and memory.</summary>
    public void WriteProcess(int pid, string comm, int parent = First, string user = RunnersUser,
        string[]? mapped = null, string state = "S (sleeping)", int threads = 1)
    {
        Write($"proc/{pid}/comm", $"{comm}\n");
        Write($"proc/{pid}/status",
            $"""
             Name:	{comm}
             State:	{state}
             Pid:	{pid}
             PPid:	{parent}
             Uid:	{user}
             Gid:	77	77	77	77
             Threads:	{threads}

             """);
        string[] paths = ["/usr/lib/libc.so.6", "", .. mapped ?? []];
        Write($"proc/{pid}/maps", string.Concat(paths.Select(MapsLine)));
        Directory.CreateDirectory(PathOf($"proc/{pid}/fd"));
    }

    /// <summary>Writes a process of the runner's own user that won't say what it holds.</summary>
    public void WriteUnreadProcess(int pid, string comm)
    {
        WriteProcess(pid, comm);
        RefuseReading(PathOf($"proc/{pid}/maps"));
    }

    /// <summary>Ends a process, so nothing of it is left.</summary>
    public void EndProcess(int pid) => Directory.Delete(PathOf($"proc/{pid}"), recursive: true);

    /// <summary>Runs this while a folder of the copy lets nobody in. Root always gets in, so root skips it.</summary>
    [SupportedOSPlatform("linux")]
    public void WhileClosed(string folder, Action act)
    {
        if (Environment.IsPrivilegedProcess) Assert.Ignore("Root may use any folder, so nothing is refused here.");

        File.SetUnixFileMode(PathOf(folder), UnixFileMode.None);
        try
        {
            act();
        }
        finally
        {
            // Or the copy can't be taken away.
            File.SetUnixFileMode(PathOf(folder),
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>Makes a file one that may not be read. A folder in its place is refused on every system.</summary>
    public static void RefuseReading(string file)
    {
        File.Delete(file);
        Directory.CreateDirectory(file);
    }

    /// <summary>Makes a folder of the copy one that is there and can't be listed.</summary>
    public void RefuseListing(string folder)
    {
        Directory.Delete(PathOf(folder), recursive: true);

        // Linux takes a plain file here for a folder that isn't there, but it can't follow a link that leads to itself.
        if (OperatingSystem.IsWindows()) Write(folder, "");
        else Link(folder, PathOf(folder));
    }

    /// <summary>Gives a process an open file, as the link the kernel shows for it.</summary>
    public void Open(int pid, int number, string target) => Link($"proc/{pid}/fd/{number}", target);

    /// <summary>Makes a link in the copy.</summary>
    public void Link(string link, string target) => File.CreateSymbolicLink(PathOf(link), target);

    /// <summary>Writes a file of the copy, and the folders above it.</summary>
    public void Write(string file, string text)
    {
        string path = PathOf(file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>Where a file of the copy is, written the way the system itself writes it.</summary>
    public string PathOf(string file) => Path.GetFullPath(Path.Combine(_root, file));

    /// <summary>
    /// A line of a process's maps, its path set out in a column of its own as the kernel does. Plain memory has no
    /// path.
    /// </summary>
    private static string MapsLine(string path) =>
        $"7fa0000000-7fa0001000 rw-s 3f200000 00:06 130                        {path}\n";
}
