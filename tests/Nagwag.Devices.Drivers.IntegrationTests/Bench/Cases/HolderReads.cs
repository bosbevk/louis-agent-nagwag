using Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

/// <summary>
/// Reads who holds a part's nodes at the three moments of one bench case. It keeps each reading, so all of them can be
/// written down whatever became of the case.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HolderReads(string procRoot, int ownPid, IReadOnlyList<string> nodes, TimeProvider time)
{
    /// <summary>How long a process that is just ending gets before everything is read once more.</summary>
    private static readonly TimeSpan SecondLookAfter = TimeSpan.FromMilliseconds(200);

    /// <summary>What was read before the case, or none when it never got that far.</summary>
    public Reading? Before { get; private set; }

    /// <summary>What was read while the case ran, or none when it never got that far.</summary>
    public Reading? During { get; private set; }

    /// <summary>What was read once the case had stopped, or none when it never got that far.</summary>
    public Reading? After { get; private set; }

    /// <summary>Reads whether the case may start.</summary>
    public async Task<Reading> ReadBeforeAsync() =>
        Before = await ReadAsync(NodeHolderCheck.Judge).ConfigureAwait(false);

    /// <summary>Reads whether anyone but the case's own rig has the part.</summary>
    public async Task<Reading> ReadDuringAsync() =>
        During = await ReadAsync(NodeHolderCheck.JudgeDuring).ConfigureAwait(false);

    /// <summary>Reads whether the stopped case left the part free.</summary>
    public async Task<Reading> ReadAfterAsync() =>
        After = await ReadAsync(NodeHolderCheck.JudgeLeftBehind).ConfigureAwait(false);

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
            WasSeenHeld = judge(holdsAlone) != HolderVerdict.Proceed
        };
    }

    /// <summary>Whether the case could go on if it weren't for processes that couldn't be read.</summary>
    private static bool IsStoppedByUnreadAlone(NodeHolders found, Func<NodeHolders, HolderVerdict> judge) =>
        judge(found) != HolderVerdict.Proceed &&
        judge(found with { OwnUserUnreadable = [] }) == HolderVerdict.Proceed;

    /// <summary>Reads who holds the nodes now.</summary>
    private NodeHolders Look() => DeviceNodeReader.Read(procRoot, ownPid, nodes);

    /// <summary>What was found at one moment of a case, and what that means for the case.</summary>
    public sealed record Reading(DateTimeOffset Utc, NodeHolders Found, HolderVerdict Verdict)
    {
        /// <summary>Whether everything was read once more, because a process couldn't be read at first.</summary>
        public bool IsSecondLook { get; init; }

        /// <summary>Whether somebody who shouldn't was seen to hold a node.</summary>
        public bool WasSeenHeld { get; init; }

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
    }
}
