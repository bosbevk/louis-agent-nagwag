using System.Globalization;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

/// <summary>
/// Finds out which processes hold a device's nodes, from the files the kernel keeps on every process. What it can't
/// read it says, so it is never taken for a node nobody holds.
/// </summary>
public static class DeviceNodeReader
{
    /// <summary>How many parents of a holder are looked at before it counts as an outsider.</summary>
    private const int MostParents = 32;

    /// <summary>How reading one file of a process went.</summary>
    private enum ReadOutcome
    {
        /// <summary>It was read to its end.</summary>
        Whole,

        /// <summary>The process is there, and it couldn't be read.</summary>
        Refused,

        /// <summary>The process isn't there any more.</summary>
        Ended
    }

    /// <summary>Who holds any of these nodes now, by the processes listed below this root.</summary>
    public static NodeHolders Read(string procRoot, int ownPid, IReadOnlyList<string> nodes)
    {
        if (ListPids(procRoot) is not { } pids) return new NodeHolders { ListingFailed = true };

        // The kernel tells a file's own name, never that of a link to it.
        var wanted = nodes.Select(node => new Node(node, ReadOrNone(() => EndOf(node)))).ToArray();
        var seen = pids.Select(pid => ReadProcess(procRoot, pid, wanted)).OfType<SeenProcess>().ToArray();

        // The runner can't have ended, so where it isn't found it counts as a process that couldn't be read.
        var own = seen.FirstOrDefault(process => process.Pid == ownPid) ??
            new SeenProcess(ownPid, ReadComm(FolderOf(procRoot, ownPid)));
        var others = seen.Where(process => process.Pid != ownPid).ToArray();

        var parents = others.ToDictionary(process => process.Pid, process => process.ParentPid);
        var unread = others.Prepend(own).Where(process => !process.IsWhole).ToLookup(own.MayShareItsUserWith);

        return new NodeHolders
        {
            Held =
            [
                .. others.SelectMany(process => process.Holders).Select(holder =>
                    holder with { StartedByTheRunner = LeadsTo(ownPid, holder.ParentPid, parents) })
            ],
            OwnHeld = own.Holders,
            OwnUserUnreadable =
                [.. unread[true].Select(process => new NodeHolders.UnreadProcess(process.Pid, process.Comm))],
            OtherUsersUnreadable = unread[false].Count(),
            UnfollowedNodes = [.. wanted.Where(node => node.Target is null).Select(node => node.Name)]
        };
    }

    /// <summary>The processes there are now, or none when they can't be listed.</summary>
    private static int[]? ListPids(string procRoot)
    {
        try
        {
            return
            [
                .. Directory.GetDirectories(procRoot).Select(folder => ParsePid(Path.GetFileName(folder)))
                    .OfType<int>().Order()
            ];
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>What one process holds of these nodes, or nothing at all when it has ended.</summary>
    private static SeenProcess? ReadProcess(string procRoot, int pid, Node[] wanted)
    {
        string folder = FolderOf(procRoot, pid);
        string status = "";
        HashSet<string> files = [];
        ReadOutcome[] outcomes =
        [
            Try(folder, () => status = File.ReadAllText(Path.Combine(folder, "status"))),
            Try(folder, () => files.UnionWith(File.ReadLines(Path.Combine(folder, "maps")).Select(PathIn))),
            Try(folder, () => files.UnionWith(ReadOpenFiles(folder)))
        ];
        if (outcomes.Contains(ReadOutcome.Ended)) return null;

        // What was found counts, also where another of the process's files couldn't be read.
        var held = wanted.Where(node => node.IsAmong(files)).ToArray();
        if (held.Length == 0 && outcomes.Contains(ReadOutcome.Refused) && IsDead(folder)) return null;

        string? comm = ReadComm(folder);
        int? parent = ParsePid(ReadField(status, "PPid").FirstOrDefault());

        return new SeenProcess(pid, comm)
        {
            ParentPid = parent,
            // The second of its four users is the effective one, the user the process acts as.
            User = ReadField(status, "Uid").ElementAtOrDefault(1),
            IsWhole = outcomes.All(outcome => outcome == ReadOutcome.Whole),
            Holders =
            [
                .. held.Select(node => new NodeHolders.Holder(pid, comm, node.Name)
                {
                    ParentPid = parent,
                    Exe = ReadExe(folder)
                })
            ]
        };
    }

    /// <summary>Reads something of the process in this folder, and says how that went.</summary>
    private static ReadOutcome Try(string folder, Action read)
    {
        try
        {
            read();
            return ReadOutcome.Whole;
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            return ReadOutcome.Ended;
        }
        catch (UnauthorizedAccessException)
        {
            return ReadOutcome.Refused;
        }
        catch (IOException)
        {
            // A file that was open when its process ended fails like this too, and then the folder is gone as well.
            return Directory.Exists(folder) ? ReadOutcome.Refused : ReadOutcome.Ended;
        }
    }

    /// <summary>Whether a process that refused to be read is dead, and only waits for its parent's notice.</summary>
    private static bool IsDead(string folder)
    {
        // It may have died since its status was first read, so that is read again.
        string status = ReadOrNone(() => File.ReadAllText(Path.Combine(folder, "status"))) ?? "";
        bool hasEnded = ReadField(status, "State").FirstOrDefault() is "Z" or "X";
        // A dead first thread shows the same state while others live on, with the process's files still open.
        bool hasNoOtherThread = ReadField(status, "Threads").FirstOrDefault() is "0" or "1";

        return hasEnded && hasNoOtherThread;
    }

    /// <summary>The path at the end of a line of a process's maps, whole, or an empty one for plain memory.</summary>
    private static string PathIn(string line)
    {
        // Five fields come first, one space apart. The path is set out in a column, and may have spaces of its own.
        const int pathField = 5;
        string[] fields = line.Split(' ', pathField + 1);

        return fields.Length > pathField ? fields[pathField].TrimStart(' ') : "";
    }

    /// <summary>Where each open file of a process leads. One it closed just now is left out.</summary>
    private static IEnumerable<string> ReadOpenFiles(string folder) =>
        Directory.GetFileSystemEntries(Path.Combine(folder, "fd"))
            .Select(file => TargetOf(file, isFinal: false))
            .OfType<string>();

    /// <summary>
    /// The file a node leads to in the end. A node that isn't there keeps its own name, since once a link is gone
    /// nothing tells any more where it led.
    /// </summary>
    private static string EndOf(string node)
    {
        string end = TargetOf(node, isFinal: true) ?? node;
        // On Linux a link that is refused halfway comes back as if it were the end. Looked at by itself, it throws.
        TargetOf(end, isFinal: false);

        return end;
    }

    /// <summary>Where a link leads, or none when it is no link or isn't there.</summary>
    private static string? TargetOf(string path, bool isFinal)
    {
        try
        {
            return File.ResolveLinkTarget(path, returnFinalTarget: isFinal)?.FullName;
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    /// <summary>The kernel's short name for the process, or none when it can't be read.</summary>
    private static string? ReadComm(string folder) =>
        ReadOrNone(() => File.ReadAllText(Path.Combine(folder, "comm")).TrimEnd('\n'));

    /// <summary>The name of the file the process runs, or none when it may not be known.</summary>
    private static string? ReadExe(string folder) =>
        ReadOrNone(() => Path.GetFileName(TargetOf(Path.Combine(folder, "exe"), isFinal: false)));

    /// <summary>Reads something where a failure is an answer too, and gives none for it.</summary>
    private static string? ReadOrNone(Func<string?> read)
    {
        try
        {
            return read();
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>What stands behind this name in a process's status, or nothing when it isn't there.</summary>
    private static string[] ReadField(string status, string name) =>
        status.Split('\n')
            .Select(line => line.Split([':', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries))
            .FirstOrDefault(words => words.Length > 1 && words[0] == name)?[1..] ?? [];

    /// <summary>Whether a holder's parents lead to the runner.</summary>
    private static bool LeadsTo(int runner, int? parent, Dictionary<int, int?> parents)
    {
        for (int step = 0; step < MostParents; step++)
        {
            if (parent == runner) return true;
            // One that ended meanwhile isn't listed. The very first process has parent 0, which is none.
            if (parent is not { } pid || !parents.TryGetValue(pid, out parent)) return false;
        }

        return false;
    }

    /// <summary>A process's number, or none for a name that isn't one.</summary>
    private static int? ParsePid(string? text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int pid) ? pid : null;

    /// <summary>Where the kernel keeps its files on a process.</summary>
    private static string FolderOf(string procRoot, int pid) =>
        Path.Combine(procRoot, pid.ToString(CultureInfo.InvariantCulture));

    /// <summary>A node by the name the rig gave it, and the file it leads to, or none when that isn't known.</summary>
    private sealed record Node(string Name, string? Target)
    {
        /// <summary>
        /// Whether these files hold the node. The kernel writes a word behind the name of a node that was taken away,
        /// and whoever had it before still has it.
        /// </summary>
        public bool IsAmong(HashSet<string> files) =>
            Target is not null && (files.Contains(Target) || files.Contains($"{Target} (deleted)"));
    }

    /// <summary>What one process showed of itself. Until it is known to be read whole, it isn't.</summary>
    private sealed record SeenProcess(int Pid, string? Comm)
    {
        /// <summary>The process that started it.</summary>
        public int? ParentPid { get; init; }

        /// <summary>The user it acts as, or none when that couldn't be read.</summary>
        public string? User { get; init; }

        /// <summary>What it was seen to hold.</summary>
        public NodeHolders.Holder[] Holders { get; init; } = [];

        /// <summary>Whether everything that could show a hold was read.</summary>
        public bool IsWhole { get; init; }

        /// <summary>Whether the two may act as the same user. Where either's user isn't known, they may.</summary>
        public bool MayShareItsUserWith(SeenProcess other) =>
            User is null || other.User is null || User == other.User;
    }
}
