using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Messages.Start;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// The device's own record of how each of its parts is doing, and whether everything its profile needs works. Only a
/// part's driver can say it is ok; the register knows nothing of hardware.
/// </summary>
/// <remarks>
/// Versioned Value: every write to a part carries the version taken when its news was asked for, a check's before its
/// driver is asked and a mark-down's as it comes, and a part keeps only a write newer than its last. So a check begun
/// before a fault can't undo it, while one begun after can bring the part back, and no lock is held while a driver
/// answers.
/// </remarks>
/// <seealso href="https://martinfowler.com/articles/patterns-of-distributed-systems/versioned-value.html">Fowler: Versioned Value</seealso>
public sealed class HealthRegister
{
    private readonly Lock _gate = new();
    private readonly DeviceProfile _profile;
    private readonly IReadOnlyList<Source> _sources;
    private readonly ILogger<HealthRegister> _logger;
    private readonly Dictionary<DevicePart, PartHealth> _parts = [];
    private readonly Dictionary<DevicePart, long> _written = [];
    private readonly HashSet<DevicePart> _answered = [];

    // Each part a way of watching can't see is kept on its own, so one driver seen again leaves another unseen.
    private readonly Dictionary<MonitoringKind, HashSet<DevicePart>> _unseen =
        Enum.GetValues<MonitoringKind>().ToDictionary(kind => kind, _ => new HashSet<DevicePart>());

    private long _version;
    private long _revision;
    private HeldWork? _heldWork;

    /// <summary>
    /// A register for this profile and the drivers the device was given, each with the parts it answers for: those
    /// parts are the ones fitted. A missing driver, or parts that don't fit the profile, are refused.
    /// </summary>
    public HealthRegister(DeviceProfile profile, IReadOnlyList<Source> sources, ILogger<HealthRegister> logger)
    {
        // A driver can still come null from code that ignores the annotations, and the register asks every one.
        if (sources.Any(source => (object?)source.Driver is null) || !profile.Fits([.. sources.Select(source => source.Parts)]))
            throw new ArgumentException(MessageText.Template(DeviceServiceStartMessage.SourcesDontMatch),
                nameof(sources));

        _profile = profile;
        _sources = [.. sources];
        _logger = logger;
        var fitted = sources.SelectMany(source => source.Parts).ToHashSet();
        foreach (var part in Enum.GetValues<DevicePart>())
            _parts[part] = StartingHealth(part, fitted.Contains(part));
    }

    /// <summary>Every part of the hardware as it stands now, in the inventory's order.</summary>
    public IReadOnlyList<PartHealth> Parts
    {
        get
        {
            lock (_gate)
                return PartsNow();
        }
    }

    /// <summary>
    /// The camera's own work its controller has stopped trying, if any. It stands apart from the parts: a software
    /// failure is no part's fault, so it never touches readiness.
    /// </summary>
    internal HeldWork? HeldWork
    {
        get
        {
            lock (_gate)
                return _heldWork;
        }
    }

    /// <summary>Whether everything the profile needs is working, by what has answered so far.</summary>
    public Readiness Readiness
    {
        get
        {
            lock (_gate)
                return ReadinessNow();
        }
    }

    /// <summary>
    /// Announces the device's readiness each time it changes, with a revision that tells a later change from an
    /// earlier one, whatever order they are heard in.
    /// </summary>
    /// <remarks>
    /// Observer: the register says what changed and never what it means, so health depends on nothing that listens,
    /// and whoever runs the camera's states decides what a change does to them.
    /// </remarks>
    public event Action<ReadinessReport>? ReadinessChanged;

    /// <summary>
    /// Asks every driver how its parts are doing, keeps what each answers for a part it was given, and answers the
    /// readiness that leaves, with its revision. A driver that can't be asked leaves its parts as they were, shown as
    /// unseen, and the others are still asked.
    /// </summary>
    public async Task<ReadinessReport> RefreshAsync(CancellationToken cancellationToken)
    {
        foreach (var source in _sources)
            await CheckAsync(source, cancellationToken);

        lock (_gate)
            return new ReadinessReport(ReadinessNow(), _revision);
    }

    /// <summary>
    /// How the device is doing in this state, read in one go: its readiness, every part, the held work and each way
    /// of watching that fails, as they stand together. Nothing is asked of a driver.
    /// </summary>
    public HealthReply Report(OperatingState state)
    {
        lock (_gate)
            return new HealthReply(state, ReadinessNow(), PartsNow(), _heldWork, MonitoringNow());
    }

    /// <summary>
    /// Whether a need is met now, by any one of its parts being ok; when it isn't, each of its parts as it stands,
    /// with why.
    /// </summary>
    public CapabilityCheck Check(CapabilityRule rule)
    {
        lock (_gate)
            return rule.AnyOf.Any(IsOk)
                ? new CapabilityCheck(true, [])
                : new CapabilityCheck(false, [.. rule.AnyOf.Select(part => _parts[part])]);
    }

    /// <summary>
    /// Marks a part given to the device unavailable at once, with why, as a driver's fault says, and answers whether
    /// that changed the part: a part not given, or already down for the same reason, is left as it was.
    /// </summary>
    public bool MarkDown(DevicePart part, PartReason reason) =>
        Keep([new PartHealth(part, PartCondition.Unavailable, reason)], NextVersion());

    /// <summary>
    /// Marks the part a driver's fault names down, when the call was for it, and logs it once, as the register takes
    /// the change. A fault named for another part is the driver's own mistake, so it is logged and marks nothing down.
    /// </summary>
    public void MarkDown(IReadOnlyCollection<DevicePart> parts, PartFailedException failed)
    {
        if (!parts.Contains(failed.Part))
        {
            _logger.LogWarning("{Warning}", HealthLines.NotInCall(parts, failed));
            return;
        }

        if (MarkDown(failed.Part, failed.Reason))
            _logger.LogWarning("{Down}", HealthLines.MarkedDown(failed));
    }

    /// <summary>
    /// Keeps that this way of watching can't see these parts now, and answers whether one was seen until now. Their
    /// last health stays as it was, beside it, and so does the readiness.
    /// </summary>
    public bool MarkMonitoringFailed(MonitoringKind kind, IReadOnlyList<DevicePart> parts) =>
        ChangesUnseen(kind, unseen => unseen.UnionWith(parts));

    /// <summary>
    /// Forgets that this way of watching can't see these parts, once it sees them again, and answers whether one was
    /// unseen until now.
    /// </summary>
    public bool ClearMonitoringFailed(MonitoringKind kind, IReadOnlyList<DevicePart> parts) =>
        ChangesUnseen(kind, unseen => unseen.ExceptWith(parts));

    /// <summary>Keeps the work the controller stopped trying in this state, with the code of where it failed.</summary>
    internal void MarkWorkHeld(OperatingState state, WorkFailure failure)
    {
        var held = new HeldWork(state, failure);
        lock (_gate)
            _heldWork = held;
    }

    /// <summary>Forgets the held work, once the camera's state has changed and its new work starts afresh.</summary>
    internal void ClearHeldWork()
    {
        lock (_gate)
            _heldWork = null;
    }

    /// <summary>
    /// A part with no driver yet is not monitored, one given is unavailable until its driver answers, and any other
    /// is not fitted.
    /// </summary>
    private PartHealth StartingHealth(DevicePart part, bool given) =>
        (_profile.PolicyOf(part), given) switch
        {
            (PartPolicy.NotMonitored, _) => new PartHealth(part, PartCondition.NotMonitored, PartReason.NoDriver),
            (_, true) => new PartHealth(part, PartCondition.Unavailable, PartReason.NotCheckedYet),
            _ => new PartHealth(part, PartCondition.NotFitted, PartReason.NotFitted)
        };

    /// <summary>
    /// Asks one driver how its parts are doing, and keeps what it answers. A fault it reports for one of its parts
    /// marks that part down, and is its answer; anything else it throws leaves its parts as they were, unseen.
    /// </summary>
    private async Task CheckAsync(Source source, CancellationToken cancellationToken)
    {
        // A version taken before the driver is asked, so an answer that comes back after a newer write to its part is
        // known to be older news, and is dropped.
        var asked = NextVersion();
        IReadOnlyList<PartHealth> answers;
        try
        {
            answers = await source.Driver.CheckHealthAsync(cancellationToken);
        }
        // Only the caller's own cancellation goes back to it; a driver's own, its timeout, is its failure.
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PartFailedException failed)
        {
            MarkDown(source.Parts, failed);
            Seen(source);
            return;
        }
        catch (Exception failure)
        {
            Unseen(source, failure);
            return;
        }

        Keep(answers, asked);
        Seen(source);
    }

    /// <summary>
    /// The driver answered, so its parts are seen again; that it does so is logged once, as it changes.
    /// </summary>
    private void Seen(Source source)
    {
        if (ClearMonitoringFailed(MonitoringKind.HealthCheck, source.Parts))
            _logger.LogInformation("{Answers}", HealthLines.CheckAnswers(source.Parts));
    }

    /// <summary>
    /// The driver couldn't be asked, so its parts are unseen; that it fails is logged once, as it starts, with what it
    /// threw cleaned and never the exception itself.
    /// </summary>
    private void Unseen(Source source, Exception failure)
    {
        if (MarkMonitoringFailed(MonitoringKind.HealthCheck, source.Parts))
            _logger.LogWarning("{Failed}", HealthLines.CheckFailed(source.Parts, failure));
    }

    /// <summary>Changes the parts this way of watching can't see, and answers whether that changed any.</summary>
    private bool ChangesUnseen(MonitoringKind kind, Action<HashSet<DevicePart>> change)
    {
        lock (_gate)
        {
            var unseen = _unseen[kind];
            var before = unseen.Count;
            change(unseen);
            return unseen.Count != before;
        }
    }

    /// <summary>A version no write has had yet, for a check about to ask its driver or a mark-down.</summary>
    private long NextVersion()
    {
        lock (_gate)
            return ++_version;
    }

    /// <summary>
    /// Keeps what was answered for each part a driver answers for, unless the part has had a newer write since this
    /// news was asked for; any other part keeps how it started. Answers whether any part's health changed.
    /// </summary>
    private bool Keep(IEnumerable<PartHealth> answers, long asked)
    {
        ReadinessReport? changed = null;
        var anyChanged = false;
        lock (_gate)
        {
            var before = ReadinessNow();
            foreach (var answer in answers.Where(answer => IsAnsweredFor(answer.Part) && IsNewer(answer.Part, asked)))
            {
                anyChanged |= _parts[answer.Part] != answer;
                _parts[answer.Part] = answer;
                _written[answer.Part] = asked;
                _answered.Add(answer.Part);
            }

            var after = ReadinessNow();
            if (after != before)
                changed = new ReadinessReport(after, ++_revision);
        }

        // Whoever listens hears of the change once the gate is let go, so it can ask the register anything.
        if (changed is not null)
            ReadinessChanged?.Invoke(changed);
        return anyChanged;
    }

    /// <summary>Every part as it stands, in the inventory's order.</summary>
    private IReadOnlyList<PartHealth> PartsNow() => [.. Enum.GetValues<DevicePart>().Select(part => _parts[part])];

    /// <summary>Each way of watching that can't see a part now, in kind order, its parts in the inventory's.</summary>
    private IReadOnlyList<MonitoringFault> MonitoringNow() =>
    [
        .. Enum.GetValues<MonitoringKind>()
            .Where(kind => _unseen[kind].Count > 0)
            .Select(kind => new MonitoringFault(kind, [.. Enum.GetValues<DevicePart>().Where(_unseen[kind].Contains)]))
    ];

    /// <summary>News asked for at this version is newer than the part's last write.</summary>
    private bool IsNewer(DevicePart part, long asked) => asked > _written.GetValueOrDefault(part);

    /// <summary>A part is answered for by a driver when it was given and its profile monitors it.</summary>
    private bool IsAnsweredFor(DevicePart part) =>
        _profile.PolicyOf(part) != PartPolicy.NotMonitored && _parts[part].Condition != PartCondition.NotFitted;

    /// <summary>The readiness the profile gives the parts as they stand, and which of them have answered.</summary>
    private Readiness ReadinessNow() => _profile.ReadinessOf(_parts, _answered);

    /// <summary>A part whose driver last said it is ok.</summary>
    private bool IsOk(DevicePart part) => _parts[part].Condition == PartCondition.Ok;

    /// <summary>
    /// A driver the device was given, and the parts it answers for; no other driver answers for them.
    /// </summary>
    public sealed record Source(IReportsHealth Driver, IReadOnlyList<DevicePart> Parts);

    /// <summary>The device's readiness, with its revision, which goes up by one at every change.</summary>
    public sealed record ReadinessReport(Readiness Readiness, long Revision);

    /// <summary>Whether a need is met, and when it isn't, the parts that fail it, as the register holds them.</summary>
    public sealed record CapabilityCheck(bool IsMet, IReadOnlyList<PartHealth> Failing);
}
