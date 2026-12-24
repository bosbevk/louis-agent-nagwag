using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

/// <summary>
/// Reads who holds a part's nodes at the three moments of one bench case. It keeps each reading, so all of them can be
/// written down whatever became of the case.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HolderReads(
    string procRoot, int ownPid, Func<IReadOnlyList<string>> nameNodes, TimeProvider time)
{
    /// <summary>How long a process or a call that is just ending gets before anyone looks once more.</summary>
    public static readonly TimeSpan SecondLookAfter = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// How long one reading may take, from naming the nodes to the end of a second look. How long one needs on the Pi
    /// hasn't been measured.
    /// </summary>
    private static readonly TimeSpan ReadDeadline = TimeSpan.FromSeconds(8);

    // Its own and never the case's, where a reading that still runs would count as a call to the driver.
    private readonly BenchBound _bound = new(time);

    /// <summary>The nodes that are looked for, once somebody has looked.</summary>
    private IReadOnlyList<string>? _nodes;

    /// <summary>What was read before the case, or none when it never got that far.</summary>
    public Reading? Before { get; private set; }

    /// <summary>What was read while the case ran, or none when it never got that far.</summary>
    public Reading? During { get; private set; }

    /// <summary>What was read once the case had stopped, or none when it never got that far.</summary>
    public Reading? After { get; private set; }

    // Each is kept here, outside the deadline, so a reading that was given up can't write itself in later.

    /// <summary>Reads whether the case may start.</summary>
    public async Task<Reading> ReadBeforeAsync() =>
        Before = await ReadInTimeAsync(NodeHolderCheck.Judge, "the reading before the case").ConfigureAwait(false);

    /// <summary>Reads whether anyone but the case's own rig has the part.</summary>
    public async Task<Reading> ReadDuringAsync() =>
        During = await ReadInTimeAsync(NodeHolderCheck.JudgeDuring, "the reading during the case")
            .ConfigureAwait(false);

    /// <summary>Reads whether the stopped case left the part free.</summary>
    public async Task<Reading> ReadAfterAsync() =>
        After = await ReadInTimeAsync(NodeHolderCheck.JudgeLeftBehind, "the reading after the case")
            .ConfigureAwait(false);

    /// <summary>The readings that were taken, each with the word for its moment.</summary>
    private IEnumerable<(string Moment, Reading Reading)> Taken
    {
        get
        {
            (string Moment, Reading? Reading)[] all = [("before", Before), ("during", During), ("after", After)];
            return from one in all where one.Reading is not null select (one.Moment, one.Reading);
        }
    }

    /// <summary>
    /// The reads of a case that drives this rig. One that names no node is refused at the first look, since its part
    /// would always seem free.
    /// </summary>
    public static HolderReads For<TRig>(string procRoot, string deviceRoot, int ownPid, TimeProvider time)
        where TRig : IBenchRig
    {
        return new HolderReads(procRoot, ownPid, NameNodes, time);

        IReadOnlyList<string> NameNodes()
        {
            var nodes = TRig.Nodes(deviceRoot);
            if (nodes.Count > 0) return nodes;

            throw new InvalidOperationException(
                $"{typeof(TRig).Name} names no node in {deviceRoot}, so nobody can tell whether its part is free");
        }
    }

    /// <summary>What was counted at each reading, as rows for the run's file.</summary>
    public IEnumerable<MeasurementRow> WriteRows(string caseId, int repeat) =>
        from taken in Taken
        from count in taken.Reading.Counts
        select new MeasurementRow(caseId, repeat, taken.Reading.Utc, $"{count.Of} {taken.Moment}", count.Unit)
        {
            Observed = count.Number
        };

    /// <summary>
    /// What a row has no room for, in words: what each reading meant for the case, and below it every process it found.
    /// </summary>
    public IEnumerable<string> WriteLines() =>
        Taken.SelectMany(taken => taken.Reading.WriteLines().Prepend($"holders {taken.Moment}, {taken.Reading.Told}"));

    /// <summary>Takes a reading, or fails by its name when it hasn't ended at its deadline.</summary>
    private Task<Reading> ReadInTimeAsync(Func<NodeHolders, HolderVerdict> judge, string reading) =>
        _bound.RunAsync(_ => ReadAsync(judge), ReadDeadline, CancellationToken.None, reading);

    /// <summary>
    /// Looks once, and once more a moment later when a process that couldn't be read is all that stands in the way. The
    /// last look counts, whatever it finds.
    /// </summary>
    private async Task<Reading> ReadAsync(Func<NodeHolders, HolderVerdict> judge)
    {
        var found = Look();
        bool isSecondLook = IsStoppedByUnreadAlone(found, judge);
        if (isSecondLook)
        {
            await Task.Delay(SecondLookAfter, time).ConfigureAwait(false);
            found = Look();
        }

        // Only this moment's judge knows whose hold matters now, so it is asked again about the holds alone.
        var holdsAlone = new NodeHolders { Held = found.Held, OwnHeld = found.OwnHeld };
        return new Reading(time.GetUtcNow(), found, judge(found))
        {
            IsSecondLook = isSecondLook,
            WasSeenHeld = judge(holdsAlone) != HolderVerdict.Proceed,
            MayHideTheRunner = found.MayHideAHoldOf(ownPid)
        };
    }

    /// <summary>Whether the case could go on if it weren't for processes that couldn't be read.</summary>
    private static bool IsStoppedByUnreadAlone(NodeHolders found, Func<NodeHolders, HolderVerdict> judge) =>
        judge(found) != HolderVerdict.Proceed &&
        judge(found with { OwnUserUnreadable = [] }) == HolderVerdict.Proceed;

    /// <summary>Reads who holds the nodes now.</summary>
    private NodeHolders Look()
    {
        // Named at the first look and kept, so a node that is taken away during the case is still looked for after it.
        _nodes ??= nameNodes();
        return DeviceNodeReader.Read(procRoot, ownPid, _nodes);
    }

    /// <summary>What was found at one moment of a case, and what that means for the case.</summary>
    public sealed record Reading(DateTimeOffset Utc, NodeHolders Found, HolderVerdict Verdict)
    {
        /// <summary>Whether everything was read once more, because a process couldn't be read at first.</summary>
        public bool IsSecondLook { get; init; }

        /// <summary>Whether somebody who shouldn't was seen to hold a node.</summary>
        public bool WasSeenHeld { get; init; }

        /// <summary>Whether the runner itself could hold a node without this reading showing it.</summary>
        public bool MayHideTheRunner { get; init; }

        /// <summary>
        /// Why the case can't go on, for a person, or nothing when it can. The device is only called held when somebody
        /// was seen to hold it.
        /// </summary>
        public string Explanation => (Verdict.Outcome, WasSeenHeld) switch
        {
            (HolderVerdict.Answer.Proceed, _) => "",
            (_, true) => $"the device was held: {Verdict.Because}",
            _ => $"it couldn't be told whether the device was held: {Verdict.Because}"
        };

        /// <summary>When it was read and what it means, in one line.</summary>
        internal string Told =>
            $"{Utc.UtcDateTime:O}{(IsSecondLook ? " at a second look" : "")}: " +
            $"{(Explanation.Length == 0 ? "nobody in the way" : Explanation)}";

        /// <summary>How many of each kind were found. When the processes couldn't be listed, nobody knows.</summary>
        internal IEnumerable<Count> Counts
        {
            get
            {
                int ofTheRunner = Found.OwnHeld.Count + Found.Held.Count(holder => holder.StartedByTheRunner);
                int ofOthers = Found.Held.Count(holder => !holder.StartedByTheRunner);

                return new Count[]
                {
                    new("held by the runner", "holds", ofTheRunner),
                    new("held by others", "holds", ofOthers),
                    new("unread of our own user", "processes", Found.OwnUserUnreadable.Count),
                    new("unread of other users", "processes", Found.OtherUsersUnreadable),
                    new("links not followed", "nodes", Found.UnfollowedNodes.Count)
                }.Select(count => Found.ListingFailed ? count with { Number = null } : count);
            }
        }

        /// <summary>Every process that was found to hold a node or wouldn't say, one that stops nothing too.</summary>
        internal IEnumerable<string> WriteLines() =>
        [
            .. Found.OwnHeld.Concat(Found.Held).Select(holder => $"  {holder}"),
            .. Found.OwnUserUnreadable.Select(unread => $"  {unread}")
        ];

        /// <summary>How many there were of one kind, or none when that couldn't be told.</summary>
        internal sealed record Count(string Of, string Unit, int? Number);
    }
}
