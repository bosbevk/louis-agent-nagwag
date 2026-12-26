using System.Runtime.Versioning;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes.PlantedProcesses;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

/// <summary>
/// Who holds a node is read from the kernel's files on every process, here a small copy of them in a temporary folder.
/// What can't be read is told apart from what isn't held.
/// </summary>
[Category("Integration")]
public sealed class DeviceNodeReaderTests
{
    private const string NeedsLink = "It needs a symbolic link, which Windows lets only an administrator make.";

    private const int Other = 202;

    private PlantedProcesses _planted = null!;

    /// <summary>A copy that holds three free nodes and no process but the runner.</summary>
    [SetUp]
    public void MakeTheRoot() => _planted = new PlantedProcesses();

    /// <summary>The copy goes once the test is done.</summary>
    [TearDown]
    public void RemoveTheRoot() => _planted.Dispose();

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
        _planted.WriteProcess(Other, "python3", mapped: [PathOf(Pins), PathOf(Pins)]);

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
        _planted.WriteProcess(Other, "gpiomon");
        _planted.Open(Other, 0, "/dev/null");
        _planted.Open(Other, 3, $"{PathOf(Chip)}{after}");
        _planted.Open(Other, 4, "socket:[2248868]");

        Assert.That(NamesOf(Read(Pins, Chip).Held), Is.EqualTo(new[] { (Other, "gpiomon", PathOf(Chip)) }));
    }

    /// <summary>A holder a person started by hand belongs to no unit of the system, and is found as well.</summary>
    [Test]
    public void AHolderOutsideAnyUnit_IsFound()
    {
        _planted.WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
        _planted.Write($"proc/{Other}/cgroup", "0::/user.slice/user-1000.slice/session-3.scope\n");

        Assert.That(NamesOf(Read(Pins).Held), Is.EqualTo(new[] { (Other, "python3", PathOf(Pins)) }));
    }

    /// <summary>What the runner itself holds is kept apart, so it never stops the runner's own case.</summary>
    [Test]
    public void TheRunnersOwnHold_IsKeptApart()
    {
        _planted.WriteProcess(Runner, "runner", mapped: [PathOf(Pins)]);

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
        _planted.WriteProcess(Other, "python3", mapped: [$"{before}{PathOf(Pins)}{after}"]);

        Assert.That(Read(Pins).Held, Has.Count.EqualTo(isHeld ? 1 : 0));
    }

    /// <summary>A node whose own name has spaces in it is found by that whole name.</summary>
    [Test]
    public void ANodeWithSpacesInItsName_IsFound()
    {
        const string node = "dev/the  spare pins";
        _planted.Write(node, "");
        _planted.WriteProcess(Other, "python3", mapped: [PathOf(node)]);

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
        _planted.Write("dev/ttyS0", "");
        _planted.Link("dev/console-port", PathOf("dev/ttyS0"));
        _planted.Link(node, PathOf("dev/console-port"));
        _planted.WriteProcess(Other, "minicom");
        _planted.Open(Other, 3, PathOf("dev/ttyS0"));
        _planted.WriteProcess(203, "bystander");
        _planted.Open(203, 3, PathOf(Video));
        _planted.Open(Runner, 3, PathOf("dev/ttyS0"));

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
        _planted.WriteProcess(Other, "python3");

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
        _planted.Link("dev/serial0", PathOf("dev/closed/port"));
        _planted.Link("dev/closed/port", PathOf(end));

        if (isClosed) _planted.WhileClosed("dev/closed", () => AssertUnfollowed(node));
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
        _planted.WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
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
        _planted.WriteProcess(Other, "python3");

        _planted.WhileClosed($"proc/{Other}/fd", () => AssertUnreadable(Read(Pins), Other, "python3"));
    }

    /// <summary>
    /// Of the four users the kernel gives for a process only the second, the one it acts as, says whose it is. A tool
    /// the runner's user started as root is root's.
    /// </summary>
    [Test]
    public void OnlyTheEffectiveUser_MakesItTheRunners()
    {
        _planted.WriteProcess(Other, "root-tool", user: "1000\t0\t0\t0");
        RefuseReading(PathOf($"proc/{Other}/maps"));
        _planted.WriteProcess(203, "ours", user: "0\t1000\t0\t0");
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
        _planted.WriteProcess(Other, "still", state: state, threads: threads);
        RefuseReading(PathOf($"proc/{Other}/maps"));

        var found = Read(Pins);

        if (isDead) AssertNothingIsKnown(found);
        else AssertUnreadable(found, Other, "still");
    }

    /// <summary>A process that won't say whose it is may be the runner's own user's, so it counts as one.</summary>
    [Test]
    public void AProcessOfAnUnknownUser_CountsAsTheRunnersUsers([Values] bool isRefused)
    {
        _planted.WriteProcess(Other, "python3");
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
        _planted.WriteProcess(Other, "still", mapped: [PathOf(Pins)], state: "Z (zombie)");
        _planted.RefuseListing($"proc/{Other}/fd");

        var found = Read(Pins);

        Assert.Multiple(() =>
        {
            Assert.That(NamesOf(found.Held), Is.EqualTo(new[] { (Other, "still", PathOf(Pins)) }));
            AssertUnreadable(found, Other, "still");
        });
    }

    /// <summary>A hold that was seen counts, also when another file of the same process couldn't be read.</summary>
    [Test]
    public void AHoldBesideAnUnreadableFile_StillCounts()
    {
        _planted.WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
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
            _planted.WriteProcess(pid, "daemon", user: Root);
            RefuseReading(PathOf($"proc/{pid}/maps"));
        }

        var alone = Read(Pins);
        _planted.WriteProcess(55, "stranger", user: Root, mapped: [PathOf(Pins)]);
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
        _planted.WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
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
        _planted.WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);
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
        _planted.WriteProcess(First, "init", parent: 0, user: Root);
        _planted.WriteStill(501, parent: Runner);
        var ofTheRunner = Read(Video);
        _planted.EndProcess(501);
        _planted.WriteStill(601, parent: First);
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
        _planted.WriteProcess(501, "shell", parent: Runner);
        _planted.WriteStill(502, parent: 501);
        _planted.WriteStill(602, parent: 601);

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
        _planted.WriteStill(601, parent: 602);
        _planted.WriteProcess(602, "shell", parent: 601);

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
            _planted.WriteProcess(600 + step, "shell", parent: step == 1 ? Runner : 600 + step - 1);
        _planted.WriteStill(600 + steps, parent: 600 + steps - 1);

        var found = await Task.Run(() => Read(Video)).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(found.Held.Select(holder => (holder.Pid, holder.StartedByTheRunner)),
            Is.EqualTo(new[] { (600 + steps, isTheRunners) }));
    }

    /// <summary>The file a holder runs says more than its short name, so it goes along where it can be read.</summary>
    [Test]
    [Platform("Linux", Reason = NeedsLink)]
    public void AHoldersProgram_IsNamedWhereItCanBeRead()
    {
        _planted.WriteStill(501, parent: Runner);
        _planted.WriteProcess(502, "still", mapped: [PathOf(Video)]);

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
        _planted.WriteProcess(Other, "python3", mapped: [PathOf(Pins)]);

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

    /// <summary>Where a file of the copy is.</summary>
    private string PathOf(string file) => _planted.PathOf(file);
}
