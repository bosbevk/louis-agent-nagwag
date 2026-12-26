namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

/// <summary>
/// Who held the nodes of a part when they were read, and what of that couldn't be seen. It is what was found, and says
/// nothing yet of what that means for a case.
/// </summary>
public sealed record NodeHolders
{
    /// <summary>What every process but the runner's own holds.</summary>
    public IReadOnlyList<Holder> Held { get; init; } = [];

    /// <summary>What the runner's own process holds.</summary>
    public IReadOnlyList<Holder> OwnHeld { get; init; } = [];

    /// <summary>
    /// The processes of the runner's own user that wouldn't say what they hold. One whose user couldn't be told is
    /// among them.
    /// </summary>
    public IReadOnlyList<UnreadProcess> OwnUserUnreadable { get; init; } = [];

    /// <summary>How many processes of other users wouldn't say what they hold.</summary>
    public int OtherUsersUnreadable { get; init; }

    /// <summary>
    /// The nodes that couldn't be followed to where they lead, by the names the rig gave. Who holds one isn't known.
    /// </summary>
    public IReadOnlyList<string> UnfollowedNodes { get; init; } = [];

    /// <summary>Whether the processes couldn't even be listed, so nothing at all is known.</summary>
    public bool ListingFailed { get; init; }

    /// <summary>Whether this process could hold a node without a word of it here.</summary>
    public bool MayHideAHoldOf(int pid) =>
        ListingFailed || UnfollowedNodes.Count > 0 || OwnUserUnreadable.Any(unread => unread.Pid == pid);

    /// <summary>
    /// One node that one process holds, by the name the rig gave the node. Comm is the kernel's short name for the
    /// process, or none when it couldn't be read.
    /// </summary>
    public sealed record Holder(int Pid, string? Comm, string Node)
    {
        /// <summary>The process that started it, or the one that took it over since.</summary>
        public int? ParentPid { get; init; }

        /// <summary>Whether the runner is among its parents.</summary>
        public bool StartedByTheRunner { get; init; }

        /// <summary>The name of the file it runs, where that may be known. It decides nothing.</summary>
        public string? Exe { get; init; }
    }

    /// <summary>A process that wouldn't say what it holds.</summary>
    public sealed record UnreadProcess(int Pid, string? Comm);
}
