using System.Runtime.Versioning;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

/// <summary>
/// Who holds a node is read from the kernel's files on every process, here a small copy of them in a temporary folder.
/// What can't be read is told apart from what isn't held.
/// </summary>
[Category("Integration")]
public sealed class DeviceNodeReaderTests
{
    private const string NeedsLink = "It needs a symbolic link, which Windows lets only an administrator make.";

    private const string Pins = "dev/gpiomem";
    private const string Chip = "dev/gpiochip0";
    private const string Video = "dev/video0";

    // A process has four users, the real, the effective, the saved and the file system's, and most often all are one.
    private const string Root = "0\t0\t0\t0";
    private const string RunnersUser = "1000\t1000\t1000\t1000";

    private const int First = 1;
    private const int Runner = 500;
    private const int Other = 202;

    private string _root = "";

    /// <summary>A copy that holds three free nodes and no process but the runner.</summary>
    [SetUp]
    public void MakeTheRoot()
    {
        _root = Directory.CreateTempSubdirectory("nagwag-holders-").FullName;
        foreach (string node in new[] { Pins, Chip, Video }) Write(node, "");
        WriteProcess(Runner, "runner");
    }

    /// <summary>The copy goes once the test is done.</summary>
    [TearDown]
    public void RemoveTheRoot() => Directory.Delete(_root, recursive: true);

    /// <summary>With no process but the runner nothing is held, nothing went unread, and a case goes on.</summary>
    [Test]
    public void WithTheRunnerAlone_NothingIsHeld()
    {
        var found = Read(Pins, Chip);

        Assert.Multiple(() =>
        {
            AssertNothingIsKnown(found);
            Assert.That(NodeHolderCheck.Judge(found), Is.EqualTo(HolderVerdict.Proceed));
        });
    }

    /// <summary>The pins stay mapped after their file is closed, so a mapping alone makes a holder.</summary>
    [Test]
    public void AMappedNode_IsHeld_WithNoFileOpen()
    {
        WriteProcess(Other, "python3", mapped: [PathOf(Pins), PathOf(Pins)]);

        var found = Read(Pins, Chip);

        var holder = new NodeHolders.Holder(Other, "python3", PathOf(Pins)) { ParentPid = First };
        Assert.That(found.Held, Is.EqualTo(new[] { holder }));
    }

    /// <summary>
    /// Whoever holds a chip's lines has its file open and nothing mapped, and is a holder too. It still is one once the
    /// node was taken away, which the kernel says behind the name.
    /// </summary>
    [TestCase("")]
    [TestCase(" (deleted)")]
    [Platform("Linux", Reason = NeedsLink)]
    public void AnOpenNode_IsHeld_WithNothingMapped(string after)
    {
        WriteProcess(Other, "gpiomon");
        Open(Other, 0, "/dev/null");
        Open(Other, 3, $"{PathOf(Chip)}{after}");
        Open(Other, 4, "socket:[2248868]");

        Assert.That(NamesOf(Read(Pins, Chip).Held), Is.EqualTo(new[] { (Other, "gpiomon", PathOf(Chip)) }));
    }

    /// <summary>A holder a person started by hand belongs to no unit of the system, and is found as well.</summary>
    [Test]
    public void AHolderOutsideAnyUnit_IsFound()
    {
        WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
        Write($"proc/{Other}/cgroup", "0::/user.slice/user-1000.slice/session-3.scope\n");

        Assert.That(NamesOf(Read(Pins).Held), Is.EqualTo(new[] { (Other, "python3", PathOf(Pins)) }));
    }

    /// <summary>What the runner itself holds is kept apart, so it never stops the runner's own case.</summary>
    [Test]
    public void TheRunnersOwnHold_IsKeptApart()
    {
        WriteProcess(Runner, "runner", mapped: [PathOf(Pins)]);

        var found = Read(Pins);

        Assert.Multiple(() =>
        {
            Assert.That(NamesOf(found.OwnHeld), Is.EqualTo(new[] { (Runner, "runner", PathOf(Pins)) }));
            Assert.That(NodeHolderCheck.Judge(found), Is.EqualTo(HolderVerdict.Proceed));
        });
    }

    /// <summary>
    /// A mapped path is the node only when it is the same from its first letter to its last, with any spaces in it. The
    /// one thing that may stand behind it is the kernel's word that the node was taken away.
    /// </summary>
    [TestCase("", "", true)]
    [TestCase("", " (deleted)", true)]
    [TestCase("", "0", false)]
    [TestCase("", " old", false)]
    [TestCase("/tmp/a copy of ", "", false)]
    public void AMappedPath_IsMatchedWhole(string before, string after, bool isHeld)
    {
        WriteProcess(Other, "python3", mapped: [$"{before}{PathOf(Pins)}{after}"]);

        Assert.That(Read(Pins).Held, Has.Count.EqualTo(isHeld ? 1 : 0));
    }

    /// <summary>A node whose own name has spaces in it is found by that whole name.</summary>
    [Test]
    public void ANodeWithSpacesInItsName_IsFound()
    {
        const string node = "dev/the  spare pins";
        Write(node, "");
        WriteProcess(Other, "python3", mapped: [PathOf(node)]);

        Assert.That(NamesOf(Read(node).Held), Is.EqualTo(new[] { (Other, "python3", PathOf(node)) }));
    }

    /// <summary>
    /// The serial port has a second name that leads to it by links, and the kernel only ever tells the port's own. The
    /// holder is found by that, and named by the name the rig gave.
    /// </summary>
    [Test]
    [Platform("Linux", Reason = NeedsLink)]
    public void ANodeIsMatchedByItsFinalTarget()
    {
        const string node = "dev/serial0";
        Write("dev/ttyS0", "");
        Link("dev/console-port", PathOf("dev/ttyS0"));
        Link(node, PathOf("dev/console-port"));
        WriteProcess(Other, "minicom");
        Open(Other, 3, PathOf("dev/ttyS0"));
        WriteProcess(203, "bystander");
        Open(203, 3, PathOf(Video));
        Open(Runner, 3, PathOf("dev/ttyS0"));

        var found = Read(node, Chip);

        Assert.Multiple(() =>
        {
            Assert.That(NamesOf(found.Held), Is.EqualTo(new[] { (Other, "minicom", PathOf(node)) }));
            Assert.That(NamesOf(found.OwnHeld), Is.EqualTo(new[] { (Runner, "runner", PathOf(node)) }));
        });
    }

    /// <summary>A node that isn't there is held by nobody. That it is missing is for whoever opens it to say.</summary>
    [Test]
    public void ANodeThatIsNotThere_IsHeldByNobody()
    {
        WriteProcess(Other, "python3");

        AssertNothingIsKnown(Read("dev/gpiochip9", "no-such-folder/node"));
    }

    /// <summary>
    /// A node may be a link that leads round in a circle, or lead through a folder the runner may not enter, at once or
    /// halfway. It is named, and the holders of the other nodes are found all the same.
    /// </summary>
    [TestCase("dev/closed/port", "dev/serial0", false)]
    [TestCase("dev/closed/port", Video, true)]
    [TestCase("dev/serial0", Video, true)]
    [Platform("Linux", Reason = NeedsLink)]
    [SupportedOSPlatform("linux")]
    public void ANodeWhoseLinkCantBeFollowed_IsNamed(string node, string end, bool isClosed)
    {
        Directory.CreateDirectory(PathOf("dev/closed"));
        Link("dev/serial0", PathOf("dev/closed/port"));
        Link("dev/closed/port", PathOf(end));

        if (isClosed) WhileClosed("dev/closed", () => AssertUnfollowed(node));
        else AssertUnfollowed(node);
    }

    /// <summary>A node whose name is longer than the system takes can't be followed either, on any system.</summary>
    [Test]
    public void ANodeThatCantBeLookedUp_IsNamed() => AssertUnfollowed($"dev/{new string('a', 300)}");

    /// <summary>
    /// A process of the runner's own user that refuses or fails a read may hold the node, so it is named and the case
    /// doesn't go on.
    /// </summary>
    [Test]
    public void AnUnreadableProcessOfTheRunnersUser_IsNamed([Values] bool isRefused)
    {
        WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
        string maps = PathOf($"proc/{Other}/maps");
        if (isRefused) RefuseReading(maps);
        using var hold = isRefused ? null : new FileStream(maps, FileMode.Open, FileAccess.Read, FileShare.None);

        var found = Read(Pins);

        AssertUnreadable(found, Other, "python3");
    }

    /// <summary>A process that won't list its open files may hold the node just as well.</summary>
    [Test]
    [Platform("Linux", Reason = "It takes away a folder's permissions, which Windows keeps in another way.")]
    [SupportedOSPlatform("linux")]
    public void AProcessWhoseOpenFilesAreRefused_IsNamed()
    {
        WriteProcess(Other, "python3");

        WhileClosed($"proc/{Other}/fd", () => AssertUnreadable(Read(Pins), Other, "python3"));
    }

    /// <summary>
    /// Of the four users the kernel gives for a process only the second, the one it acts as, says whose it is. A tool
    /// the runner's user started as root is root's.
    /// </summary>
    [Test]
    public void OnlyTheEffectiveUser_MakesItTheRunners()
    {
        WriteProcess(Other, "root-tool", user: "1000\t0\t0\t0");
        RefuseReading(PathOf($"proc/{Other}/maps"));
        WriteProcess(203, "ours", user: "0\t1000\t0\t0");
        RefuseReading(PathOf("proc/203/maps"));

        var found = Read(Pins);

        Assert.Multiple(() =>
        {
            Assert.That(found.OtherUsersUnreadable, Is.EqualTo(1));
            AssertUnreadable(found, 203, "ours");
        });
    }

    /// <summary>
    /// A dead process stays listed until its parent takes note, and refuses to be read, yet it holds nothing. One whose
    /// first thread alone is dead still has its files, and is no more dead than one that sleeps.
    /// </summary>
    [TestCase("Z (zombie)", 1, true)]
    [TestCase("X (dead)", 0, true)]
    [TestCase("Z (zombie)", 2, false)]
    [TestCase("S (sleeping)", 1, false)]
    public void ADeadProcessNotYetReaped_HoldsNothing(string state, int threads, bool isDead)
    {
        WriteProcess(Other, "still", state: state, threads: threads);
        RefuseReading(PathOf($"proc/{Other}/maps"));

        var found = Read(Pins);

        if (isDead) AssertNothingIsKnown(found);
        else AssertUnreadable(found, Other, "still");
    }

    /// <summary>A process that won't say whose it is may be the runner's own user's, so it counts as one.</summary>
    [Test]
    public void AProcessOfAnUnknownUser_CountsAsTheRunnersUsers([Values] bool isRefused)
    {
        WriteProcess(Other, "python3");
        string status = PathOf($"proc/{Other}/status");
        if (isRefused) RefuseReading(status);
        else File.WriteAllText(status, "Name:\tpython3\n");
        RefuseReading(PathOf($"proc/{Other}/maps"));

        AssertUnreadable(Read(Pins), Other, "python3");
    }

    /// <summary>A hold that was seen is never thrown away, also when its process looks dead a moment later.</summary>
    [Test]
    public void AHoldSeenOfADeadProcess_StillCounts()
    {
        WriteProcess(Other, "still", mapped: [PathOf(Pins)], state: "Z (zombie)");
        // A file where the folder belongs can't be listed, on any system.
        Directory.Delete(PathOf($"proc/{Other}/fd"));
        Write($"proc/{Other}/fd", "");

        Assert.That(NamesOf(Read(Pins).Held), Is.EqualTo(new[] { (Other, "still", PathOf(Pins)) }));
    }

    /// <summary>A hold that was seen counts, also when another file of the same process couldn't be read.</summary>
    [Test]
    public void AHoldBesideAnUnreadableFile_StillCounts()
    {
        WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
        RefuseReading(PathOf($"proc/{Other}/status"));

        var found = Read(Pins);

        Assert.Multiple(() =>
        {
            Assert.That(NamesOf(found.Held), Is.EqualTo(new[] { (Other, "python3", PathOf(Pins)) }));
            AssertUnreadable(found, Other, "python3");
        });
    }

    /// <summary>
    /// The runner is running, so where it can't be found or read among the processes, the list can't be trusted.
    /// </summary>
    [TestCase("", null)]
    [TestCase("/maps", "runner")]
    public void WithoutTheRunnerItself_TheListIsNotTrusted(string missing, string? comm)
    {
        string path = PathOf($"proc/{Runner}{missing}");
        if (File.Exists(path)) File.Delete(path);
        else Directory.Delete(path, recursive: true);

        AssertUnreadable(Read(Pins), Runner, comm);
    }

    /// <summary>
    /// Most processes of other users can't be read by the runner, on every run. They are counted and stop nothing, and
    /// one that can be read is still named when it holds a node.
    /// </summary>
    [Test]
    public void OtherUsersUnreadableProcesses_AreCounted()
    {
        foreach (int pid in new[] { First, 33, 44 })
        {
            WriteProcess(pid, "daemon", user: Root);
            RefuseReading(PathOf($"proc/{pid}/maps"));
        }

        var alone = Read(Pins);
        WriteProcess(55, "stranger", user: Root, mapped: [PathOf(Pins)]);
        var withAHolder = Read(Pins);

        Assert.Multiple(() =>
        {
            Assert.That((alone.OtherUsersUnreadable, alone.OwnUserUnreadable.Count), Is.EqualTo((3, 0)));
            Assert.That(NodeHolderCheck.Judge(alone), Is.EqualTo(HolderVerdict.Proceed));
            Assert.That(NamesOf(withAHolder.Held), Is.EqualTo(new[] { (55, "stranger", PathOf(Pins)) }));
        });
    }

    /// <summary>
    /// A process that ended while it was read has lost some of its files. It holds nothing any more, and isn't one that
    /// couldn't be read.
    /// </summary>
    [TestCase("status")]
    [TestCase("maps")]
    [TestCase("fd")]
    public void AProcessThatEndedMeanwhile_HoldsNothing(string gone)
    {
        WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
        Assert.That(Read(Pins).Held, Has.Count.EqualTo(1), "while it still runs");

        string path = PathOf($"proc/{Other}/{gone}");
        if (File.Exists(path)) File.Delete(path);
        else Directory.Delete(path);

        AssertNothingIsKnown(Read(Pins));
    }

    /// <summary>With no list of processes nothing is known at all, and the case doesn't go on.</summary>
    [Test]
    public void WithoutAListOfProcesses_NothingIsKnown()
    {
        Directory.Delete(PathOf("proc"), recursive: true);

        var found = Read(Pins);

        Assert.Multiple(() =>
        {
            Assert.That(found.ListingFailed, Is.True);
            Assert.That(NodeHolderCheck.Judge(found).Outcome, Is.EqualTo(HolderVerdict.Answer.HeldByAnother));
        });
    }

    /// <summary>A holder whose name can't be read is still a holder, known by its pid.</summary>
    [Test]
    public void AHolderWithNoName_IsStillAHolder()
    {
        WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
        File.Delete(PathOf($"proc/{Other}/comm"));

        Assert.That(NamesOf(Read(Pins).Held), Is.EqualTo(new[] { (Other, (string?)null, PathOf(Pins)) }));
    }

    /// <summary>
    /// The runner's own still and a stranger's run the same program under the same name, so only the parent tells whose
    /// it is.
    /// </summary>
    [Test]
    public void JudgeLeftBehind_CountsTheRunnersChild_NotAnOutsider()
    {
        WriteProcess(First, "init", parent: 0, user: Root);
        WriteStill(501, parent: Runner);
        var ofTheRunner = Read(Video);
        Directory.Delete(PathOf("proc/501"), recursive: true);
        WriteStill(601, parent: First);
        var ofAnOutsider = Read(Video);

        Assert.That(new[] { ofTheRunner, ofAnOutsider }.Select(found => NodeHolderCheck.JudgeLeftBehind(found).Outcome),
            Is.EqualTo(new[] { HolderVerdict.Answer.LeftBehind, HolderVerdict.Answer.HeldByAnother }));
    }

    /// <summary>
    /// A process the runner's child started is the runner's as well. Once that child has ended nothing ties the two
    /// together, and the process is an outsider.
    /// </summary>
    [Test]
    public void AGrandchildOfTheRunner_IsTheRunners()
    {
        WriteProcess(501, "shell", parent: Runner);
        WriteStill(502, parent: 501);
        WriteStill(602, parent: 601);

        Assert.That(Read(Video).Held.Select(holder => (holder.Pid, holder.ParentPid, holder.StartedByTheRunner)),
            Is.EqualTo(new[] { (502, (int?)501, true), (602, 601, false) }));
    }

    /// <summary>
    /// Pids are used again, so parents read at different moments can lead round in a circle. The read still ends, and
    /// the holder is an outsider.
    /// </summary>
    [Test]
    public async Task AParentChainThatLoops_EndsAsAnOutsider()
    {
        WriteStill(601, parent: 602);
        WriteProcess(602, "shell", parent: 601);

        var found = await Task.Run(() => Read(Video)).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(found.Held.Select(holder => (holder.Pid, holder.StartedByTheRunner)),
            Is.EqualTo(new[] { (601, false) }));
    }

    /// <summary>A holder's parents are followed for 32 steps and no further.</summary>
    [TestCase(32, true)]
    [TestCase(33, false)]
    public async Task ParentsAreFollowed_For32Steps(int steps, bool isTheRunners)
    {
        // Each process is the parent of the next, and the last of them is the holder.
        for (int step = 1; step < steps; step++)
            WriteProcess(600 + step, "shell", parent: step == 1 ? Runner : 600 + step - 1);
        WriteStill(600 + steps, parent: 600 + steps - 1);

        var found = await Task.Run(() => Read(Video)).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(found.Held.Select(holder => (holder.Pid, holder.StartedByTheRunner)),
            Is.EqualTo(new[] { (600 + steps, isTheRunners) }));
    }

    /// <summary>The file a holder runs says more than its short name, so it goes along where it can be read.</summary>
    [Test]
    [Platform("Linux", Reason = NeedsLink)]
    public void AHoldersProgram_IsNamedWhereItCanBeRead()
    {
        WriteStill(501, parent: Runner);
        WriteProcess(502, "still", mapped: [PathOf(Video)]);

        Assert.That(Read(Video).Held.Select(holder => (holder.Pid, holder.Exe)),
            Is.EqualTo(new[] { (501, "still-utility"), (502, (string?)null) }));
    }

    /// <summary>What the copy says of these nodes.</summary>
    private NodeHolders Read(params string[] nodes) =>
        DeviceNodeReader.Read(PathOf("proc"), Runner, [.. nodes.Select(PathOf)]);

    /// <summary>Who holds what, by pid, short name and node.</summary>
    private static IEnumerable<(int, string?, string)> NamesOf(IEnumerable<NodeHolders.Holder> holders) =>
        holders.Select(holder => (holder.Pid, holder.Comm, holder.Node));

    /// <summary>Holds that no node is held and that nothing went unread either.</summary>
    private static void AssertNothingIsKnown(NodeHolders found) =>
        Assert.That((found.Held.Count, found.OwnHeld.Count, found.OwnUserUnreadable.Count, found.OtherUsersUnreadable,
            found.UnfollowedNodes.Count, found.ListingFailed), Is.EqualTo((0, 0, 0, 0, 0, false)));

    /// <summary>Holds that this node is named as one nobody could follow, beside a holder of another.</summary>
    private void AssertUnfollowed(string node)
    {
        WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);

        var found = Read(node, Pins);

        Assert.Multiple(() =>
        {
            Assert.That(found.UnfollowedNodes, Is.EqualTo(new[] { PathOf(node) }));
            Assert.That(NamesOf(found.Held), Is.EqualTo(new[] { (Other, "python3", PathOf(Pins)) }));
            Assert.That(NodeHolderCheck.Judge(found).Because, Does.Contain(PathOf(node)).And.Contain("python3"));
        });
    }

    /// <summary>Holds that this one process couldn't be read, and that this alone stops a case.</summary>
    private static void AssertUnreadable(NodeHolders found, int pid, string? comm) =>
        Assert.Multiple(() =>
        {
            Assert.That(found.OwnUserUnreadable, Is.EqualTo(new[] { new NodeHolders.UnreadProcess(pid, comm) }));
            Assert.That(NodeHolderCheck.Judge(found).Outcome, Is.EqualTo(HolderVerdict.Answer.HeldByAnother));
        });

    /// <summary>Writes a process that has the camera's node mapped and runs the still utility.</summary>
    private void WriteStill(int pid, int parent)
    {
        WriteProcess(pid, "still", parent, mapped: [PathOf(Video)]);

        // Where a link can be made, the program is the same for every still, so it can't tell whose one is.
        if (OperatingSystem.IsLinux()) Link($"proc/{pid}/exe", "/usr/bin/still-utility");
    }

    /// <summary>Writes a process as the kernel shows it, with these paths mapped beside a library and memory.</summary>
    private void WriteProcess(int pid, string comm, int parent = First, string user = RunnersUser,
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

    /// <summary>Runs this while a folder of the copy lets nobody in. Root always gets in, so root skips it.</summary>
    [SupportedOSPlatform("linux")]
    private void WhileClosed(string folder, Action act)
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

    /// <summary>
    /// A line of a process's maps, its path set out in a column of its own as the kernel does. Plain memory has no
    /// path.
    /// </summary>
    private static string MapsLine(string path) =>
        $"7fa0000000-7fa0001000 rw-s 3f200000 00:06 130                        {path}\n";

    /// <summary>Makes a file one that may not be read. A folder in its place is refused on every system.</summary>
    private static void RefuseReading(string file)
    {
        File.Delete(file);
        Directory.CreateDirectory(file);
    }

    /// <summary>Gives a process an open file, as the link the kernel shows for it.</summary>
    private void Open(int pid, int number, string target) => Link($"proc/{pid}/fd/{number}", target);

    /// <summary>Makes a link in the copy.</summary>
    private void Link(string link, string target) => File.CreateSymbolicLink(PathOf(link), target);

    /// <summary>Writes a file of the copy, and the folders above it.</summary>
    private void Write(string file, string text)
    {
        string path = PathOf(file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>Where a file of the copy is, written the way the system itself writes it.</summary>
    private string PathOf(string file) => Path.GetFullPath(Path.Combine(_root, file));
}
