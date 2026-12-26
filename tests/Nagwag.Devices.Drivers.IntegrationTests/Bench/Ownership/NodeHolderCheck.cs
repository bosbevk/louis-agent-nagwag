namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

/// <summary>
/// Judges whether a bench case may go on with a part, by who holds its nodes.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public static class NodeHolderCheck
{
    /// <summary>
    /// The answer before a case, where only what the runner itself holds is left out. A login's own unread processes
    /// pass by their names, and since another process can borrow such a name, a person looks at all of them with
    /// <c>sudo lsof</c>.
    /// </summary>
    public static HolderVerdict Judge(NodeHolders found)
    {
        List<string> reasons = [];
        if (found.ListingFailed) reasons.Add("the processes couldn't be listed");
        reasons.AddRange(found.UnfollowedNodes.Select(node => $"where {node} leads couldn't be read"));
        reasons.AddRange(found.Held.Select(Describe));
        reasons.AddRange(found.OwnUserUnreadable
            .Where(unread => !IsOfALogin(unread))
            .Select(unread => $"what {Name(unread.Pid, unread.Comm)} holds couldn't be read"));

        return Decide(HolderVerdict.Answer.HeldByAnother, reasons) ?? HolderVerdict.Proceed;
    }

    /// <summary>
    /// The answer while a case runs. A process the runner started is then part of the case's own rig, and everything
    /// else counts as it does before a case.
    /// </summary>
    public static HolderVerdict JudgeDuring(NodeHolders found) =>
        Judge(found with { Held = [.. found.Held.Where(holder => !holder.StartedByTheRunner)] });

    /// <summary>
    /// The answer once a case has stopped. Whatever the runner or a process it started still holds was left behind.
    /// </summary>
    public static HolderVerdict JudgeLeftBehind(NodeHolders found)
    {
        var left = found.OwnHeld.Concat(found.Held.Where(holder => holder.StartedByTheRunner));

        // With nothing left behind, whatever would stop a case before it still counts, a read that failed too.
        return Decide(HolderVerdict.Answer.LeftBehind, left.Select(Describe)) ?? Judge(found);
    }

    /// <summary>
    /// Whether this is one of the three processes that every login over SSH leaves, by its exact name. They act as the
    /// person who logged in, and refuse to be read even by that person.
    /// </summary>
    private static bool IsOfALogin(NodeHolders.UnreadProcess process) =>
        process.Comm is "(sd-pam)" or "sshd-session" or "systemd";

    /// <summary>This answer with its reasons, or none when there is no reason for it.</summary>
    private static HolderVerdict? Decide(HolderVerdict.Answer answer, IEnumerable<string> reasons)
    {
        string because = string.Join("; ", reasons);
        return because.Length == 0 ? null : new HolderVerdict(answer, because);
    }

    /// <summary>Who holds which node.</summary>
    private static string Describe(NodeHolders.Holder holder) =>
        $"{Name(holder.Pid, holder.Comm, holder.Exe)} holds {holder.Node}";

    /// <summary>A process by its pid, with what else is known of it behind that.</summary>
    private static string Name(int pid, string? comm, string? exe = null)
    {
        string known = string.Join(", ", new[] { comm, exe is null ? null : $"running {exe}" }.OfType<string>());
        return known.Length == 0 ? $"pid {pid}" : $"pid {pid} ({known})";
    }
}
