using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership.NodeHolders;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

/// <summary>
/// What the holders of a node mean before a case, during it and after it. Whatever went unread stops a case too, since
/// it might have been a holder.
/// </summary>
[Category("Integration")]
public sealed class NodeHolderCheckTests
{
    private const string Pins = "/dev/gpiomem";

    /// <summary>A still the runner started, which has the pins.</summary>
    private static readonly Holder Child = new(501, "still", Pins) { StartedByTheRunner = true };

    /// <summary>With every process read and no node held, a case goes on, before it and after.</summary>
    [Test]
    public void NothingHeld_Proceeds()
    {
        var found = new NodeHolders();

        Assert.That((NodeHolderCheck.Judge(found), NodeHolderCheck.JudgeLeftBehind(found)),
            Is.EqualTo((HolderVerdict.Proceed, HolderVerdict.Proceed)));
    }

    /// <summary>
    /// While a case runs, a node the runner holds is its own rig's. Once the case has stopped, the same node was left
    /// behind.
    /// </summary>
    [Test]
    public void JudgeLeftBehind_CountsTheRunnersOwnProcess()
    {
        var found = new NodeHolders { OwnHeld = [new Holder(500, "runner", Pins)] };

        Assert.That((NodeHolderCheck.Judge(found), NodeHolderCheck.JudgeLeftBehind(found)),
            Is.EqualTo((HolderVerdict.Proceed, LeftBehind("pid 500 (runner) holds /dev/gpiomem"))));
    }

    /// <summary>
    /// A process the runner started stands in the way of a case like any other. While a case runs it is that case's
    /// own, and after the case it was left behind.
    /// </summary>
    [Test]
    public void ARunnersChild_StopsACaseBeforeIt_IsTheRigsDuringIt_AndIsLeftBehindAfterIt()
    {
        var found = new NodeHolders { Held = [Child] };
        const string because = "pid 501 (still) holds /dev/gpiomem";

        Assert.That(new[]
            {
                NodeHolderCheck.Judge(found), NodeHolderCheck.JudgeDuring(found), NodeHolderCheck.JudgeLeftBehind(found)
            },
            Is.EqualTo(new[] { HeldByAnother(because), HolderVerdict.Proceed, LeftBehind(because) }));
    }

    /// <summary>
    /// While a case runs, an outsider who holds a node or a process that couldn't be read says as much as before it.
    /// </summary>
    [Test]
    public void DuringACase_OnlyWhatTheRunnerStartedIsLeftOut()
    {
        var found = new NodeHolders
        {
            Held = [Child, new Holder(202, "stranger", Pins)],
            OwnUserUnreadable = [new UnreadProcess(203, "vim")]
        };

        Assert.That(NodeHolderCheck.JudgeDuring(found), Is.EqualTo(HeldByAnother(
            "pid 202 (stranger) holds /dev/gpiomem; what pid 203 (vim) holds couldn't be read")));
    }

    /// <summary>What the runner left behind decides, and a stranger who holds a node isn't blamed for it.</summary>
    [Test]
    public void AStrangerBesideWhatWasLeft_DoesNotHideIt()
    {
        var found = new NodeHolders
        {
            Held = [new Holder(202, "stranger", Pins)],
            OwnHeld = [new Holder(500, "runner", Pins)]
        };

        Assert.That(NodeHolderCheck.JudgeLeftBehind(found),
            Is.EqualTo(LeftBehind("pid 500 (runner) holds /dev/gpiomem")));
    }

    /// <summary>
    /// What couldn't be read may hide a holder, so neither before a case nor after it does it pass for a free node.
    /// </summary>
    [Test]
    public void WhatCouldNotBeRead_IsNeverTakenForAFreeNode()
    {
        var unlisted = new NodeHolders { ListingFailed = true };
        UnreadProcess[] processes = [new(202, "vim"), new(203, null)];
        var unread = new NodeHolders { OwnUserUnreadable = processes };
        var unfollowed = new NodeHolders { UnfollowedNodes = ["/dev/serial0"] };

        var notListed = HeldByAnother("the processes couldn't be listed");
        var notRead = HeldByAnother("what pid 202 (vim) holds couldn't be read; what pid 203 holds couldn't be read");
        var notFollowed = HeldByAnother("where /dev/serial0 leads couldn't be read");

        NodeHolders[] all = [unlisted, unread, unfollowed];
        HolderVerdict[] verdicts = [notListed, notRead, notFollowed];

        Assert.Multiple(() =>
        {
            Assert.That(all.Select(NodeHolderCheck.Judge), Is.EqualTo(verdicts), "before the case");
            Assert.That(all.Select(NodeHolderCheck.JudgeDuring), Is.EqualTo(verdicts), "during the case");
            Assert.That(all.Select(NodeHolderCheck.JudgeLeftBehind), Is.EqualTo(verdicts), "after the case");
        });
    }

    /// <summary>
    /// A person's login leaves three processes that never say what they hold, so those stop nothing. A name that only
    /// looks like one of theirs does, and so does no name, or a hold that was seen.
    /// </summary>
    [Test]
    public void ALoginsOwnProcesses_StopNothing()
    {
        UnreadProcess[] login = [new(301, "(sd-pam)"), new(302, "sshd-session"), new(303, "systemd")];
        var alone = new NodeHolders { OwnUserUnreadable = login };
        var besideOthers = alone with
        {
            OwnUserUnreadable = [.. login, new UnreadProcess(304, "sshd-session2"), new UnreadProcess(305, null)]
        };
        var holding = alone with { Held = [new Holder(303, "systemd", Pins)] };
        var held = HeldByAnother("pid 303 (systemd) holds /dev/gpiomem");

        Assert.Multiple(() =>
        {
            Assert.That((NodeHolderCheck.Judge(alone), NodeHolderCheck.JudgeLeftBehind(alone)),
                Is.EqualTo((HolderVerdict.Proceed, HolderVerdict.Proceed)));
            Assert.That(NodeHolderCheck.Judge(besideOthers), Is.EqualTo(HeldByAnother(
                "what pid 304 (sshd-session2) holds couldn't be read; what pid 305 holds couldn't be read")));
            Assert.That(NodeHolderCheck.Judge(holding), Is.EqualTo(held));
        });
    }

    /// <summary>
    /// Other users' processes can never all be read, so their number stops nothing. A person looks at those by hand.
    /// </summary>
    [Test]
    public void OtherUsersUnreadProcesses_StopNothing()
    {
        var found = new NodeHolders { OtherUsersUnreadable = 87 };

        Assert.That((NodeHolderCheck.Judge(found), NodeHolderCheck.JudgeLeftBehind(found)),
            Is.EqualTo((HolderVerdict.Proceed, HolderVerdict.Proceed)));
    }

    /// <summary>Every holder is named with all that is known of it, and with its pid at least.</summary>
    [Test]
    public void EveryHolder_IsNamedWithWhatIsKnownOfIt()
    {
        var found = new NodeHolders
        {
            Held =
            [
                new Holder(202, "python3", Pins),
                new Holder(203, "still", "/dev/video0") { Exe = "still-utility" },
                new Holder(204, null, "/dev/serial0")
            ]
        };

        Assert.That(NodeHolderCheck.Judge(found).Because.Split("; "),
            Is.EqualTo(new[]
            {
                "pid 202 (python3) holds /dev/gpiomem", "pid 203 (still, running still-utility) holds /dev/video0",
                "pid 204 holds /dev/serial0"
            }));
    }

    /// <summary>The verdict for a node in another's hands.</summary>
    private static HolderVerdict HeldByAnother(string because) => new(HolderVerdict.Answer.HeldByAnother, because);

    /// <summary>The verdict for a node the runner left held.</summary>
    private static HolderVerdict LeftBehind(string because) => new(HolderVerdict.Answer.LeftBehind, because);
}
