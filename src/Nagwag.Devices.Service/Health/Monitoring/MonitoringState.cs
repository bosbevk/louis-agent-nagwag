using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Service.Health.Monitoring;

/// <summary>
/// What each way of watching can't see now, and the newest health check each driver was asked for, so only that
/// check's result counts. It holds no lock: the register calls it only while it holds its own, so a health reply
/// reads it and the parts as they stand together.
/// </summary>
internal sealed class MonitoringState
{
    // Each part a way of watching can't see is kept on its own, so one driver seen again leaves another unseen.
    private readonly Dictionary<MonitoringKind, HashSet<DevicePart>> _unseen =
        Enum.GetValues<MonitoringKind>().ToDictionary(kind => kind, _ => new HashSet<DevicePart>());

    // Each driver by its place in the register's list, since one driver may be given twice, for two sets of parts.
    private readonly Dictionary<int, long> _newestCheck = [];

    /// <summary>Notes that the driver at this place was just asked for a check, at this version.</summary>
    public void CheckStarted(int driver, long version) => _newestCheck[driver] = version;

    /// <summary>Whether this check is still the newest the driver at this place was asked for.</summary>
    public bool IsNewestCheck(int driver, long version) => _newestCheck.GetValueOrDefault(driver) == version;

    /// <summary>
    /// Keeps that this way of watching sees these parts again, or can't see them now, and answers whether that changed
    /// any.
    /// </summary>
    public bool Mark(MonitoringKind kind, IEnumerable<DevicePart> parts, bool seen) =>
        seen
            ? ChangesUnseen(kind, unseen => unseen.ExceptWith(parts))
            : ChangesUnseen(kind, unseen => unseen.UnionWith(parts));

    /// <summary>
    /// Keeps that this way of watching sees these of a driver's parts now and can't see the rest, in one step, and
    /// answers whether that changed any.
    /// </summary>
    public bool MarkSeenOnly(MonitoringKind kind, IEnumerable<DevicePart> parts,
        IReadOnlyCollection<DevicePart> seen) =>
        Mark(kind, seen, seen: true) | Mark(kind, parts.Except(seen), seen: false);

    /// <summary>Whether this way of watching can see this part now.</summary>
    public bool Sees(MonitoringKind kind, DevicePart part) => !_unseen[kind].Contains(part);

    /// <summary>Whether every way of watching can see this part now.</summary>
    public bool SeesInEveryWay(DevicePart part) => _unseen.Values.All(unseen => !unseen.Contains(part));

    /// <summary>Each way of watching that can't see a part now, in kind order, its parts in the inventory's.</summary>
    public IReadOnlyList<MonitoringFault> Faults() =>
    [
        .. Enum.GetValues<MonitoringKind>()
            .Where(kind => _unseen[kind].Count > 0)
            .Select(kind => new MonitoringFault(kind, [.. Enum.GetValues<DevicePart>().Where(_unseen[kind].Contains)]))
    ];

    /// <summary>Changes the parts this way of watching can't see, and answers whether that changed any.</summary>
    private bool ChangesUnseen(MonitoringKind kind, Action<HashSet<DevicePart>> change)
    {
        var unseen = _unseen[kind];
        var before = unseen.Count;
        change(unseen);
        return unseen.Count != before;
    }
}
