using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reasons;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.Monitoring;
using Nagwag.Devices.Service.Health.Parts;
using Nagwag.Devices.Service.Health.Trust;
using Nagwag.Devices.Service.Messages.Start;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// The device's own record of how each of its parts is doing, and whether everything its profile needs works. Only a
/// part's driver can say it is ok; the register knows nothing of hardware.
/// </summary>
/// <remarks>
/// Every write to a part carries a version from one rising counter, taken under the register's lock: a check's as it
/// starts, a mark-down's as it comes. A part keeps only a write newer than its last, so a check begun before a fault
/// can't undo it, and no lock is held while a driver answers. Each check also becomes its driver's newest as it
/// starts, and its result may change that driver's health and monitoring only while it still is, so an older, slower
/// check can't overwrite a newer one.
/// </remarks>
public sealed class HealthRegister
{
    private readonly Lock _gate = new();
    private readonly IReadOnlyList<Source> _sources;
    private readonly ILogger<HealthRegister> _logger;
    private readonly KnownParts _known;
    private readonly MonitoringState _monitoring = new();
    private readonly TrustVersions _trust;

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
        if (sources.Any(source => (object?)source.Driver is null) ||
            !profile.Fits([.. sources.Select(source => source.Parts)]))
            throw new ArgumentException(MessageText.Template(DeviceServiceStartMessage.SourcesDontMatch),
                nameof(sources));

        _sources = [.. sources];
        _logger = logger;
        _known = new KnownParts(profile, sources.SelectMany(source => source.Parts).ToHashSet());
        _trust = new TrustVersions(IsTrusted);
    }

    /// <summary>Every part of the hardware as it stands now, in the inventory's order.</summary>
    public IReadOnlyList<PartHealth> Parts => Locked(() => _known.All);

    /// <summary>
    /// The camera's own work its controller has stopped trying, if any. It stands apart from the parts: a software
    /// failure is no part's fault, so it never touches readiness.
    /// </summary>
    internal HeldWork? HeldWork => Locked(() => _heldWork);

    /// <summary>
    /// Whether the device can do its job now, as it says it to the outside: by what has answered so far, and by what
    /// can be seen. The camera's controller goes by a <see cref="ReadinessReport"/> instead.
    /// </summary>
    public Readiness Readiness => Locked(() => _known.SayReadiness(_monitoring.SeesInEveryWay));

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
    /// Asks every driver how its parts are doing, keeps what each answers when it answers for exactly its own parts,
    /// and answers the readiness that leaves, with its revision. A driver that can't be asked, or answers wrong,
    /// leaves its parts as they were, shown as unseen, and the others are still asked. A driver whose parts are held
    /// is never asked again. The drivers are asked side by side, so one slow check holds up no other.
    /// </summary>
    public async Task<ReadinessReport> RefreshAsync(CancellationToken cancellationToken)
    {
        var asked = Enumerable.Range(0, _sources.Count)
            .Where(driver => !Locked(() => _known.HoldsAny(_sources[driver].Parts)))
            .ToList();
        await Task.WhenAll(asked.Select(driver => CheckAsync(driver, cancellationToken)));

        return Locked(() => new ReadinessReport(_known.Readiness, _revision));
    }

    /// <summary>
    /// Holds these parts unavailable for this reason until the program stops, since their driver never proved itself,
    /// and answers whether that changed a part. Nothing a driver says later lifts or replaces the hold.
    /// </summary>
    public bool Hold(IReadOnlyCollection<DevicePart> parts, PartReason reason) =>
        Settle(null, NextVersion(), [.. parts.Select(part => new PartHealth(part, PartCondition.Unavailable, reason))],
            seen: [], holding: true).PartsChanged;

    /// <summary>
    /// How the device is doing in this state, read in one go: its readiness, every part, the held work and each way
    /// of watching that fails, as they stand together, beside the parts it runs as pretend, how the bench's picture
    /// switch stands, the newest event the camera opened and how warm the device is. Nothing is asked of a driver.
    /// </summary>
    public HealthReply Report(OperatingState state, IReadOnlyList<DevicePart> pretendParts, SwitchState pictures,
        NoticedEvent? newestEvent, WarmthReply warmth) =>
        Locked(() => new HealthReply(state, _known.SayReadiness(_monitoring.SeesInEveryWay), _known.All, _heldWork,
            _monitoring.Faults(), pretendParts, pictures, newestEvent, warmth));

    /// <summary>
    /// Whether a need is met now, by any one of its parts doing its job; when it isn't, each of its parts as it
    /// stands, with why.
    /// </summary>
    public CapabilityCheck Check(CapabilityRule rule) =>
        Locked(() => rule.AnyOf.Any(_known.DoesItsJob)
            ? new CapabilityCheck(true, [])
            : new CapabilityCheck(false, [.. rule.AnyOf.Select(part => _known[part])]));

    /// <summary>
    /// Marks a part given to the device unavailable at once, with why, as a driver's fault says, and answers whether
    /// that changed the part: a part not given, or already down for the same reason, is left as it was.
    /// </summary>
    public bool MarkDown(DevicePart part, PartReason reason) =>
        Settle(null, NextVersion(), [new PartHealth(part, PartCondition.Unavailable, reason)], seen: []).PartsChanged;

    /// <summary>
    /// Marks the part a driver's fault names down when the call was for it, logged once as it changes the part, and
    /// answers that the fault was the call's, even when the part was already down. A fault for another part changes
    /// nothing here, and is answered as not the call's, for the caller to tell as a failure of its own.
    /// </summary>
    public FaultOwnership MarkDown(IReadOnlyCollection<DevicePart> parts, PartFailedException failed)
    {
        if (!parts.Contains(failed.Part))
            return FaultOwnership.NotInCall;

        if (Settle(null, NextVersion(), [PartHealth.Of(failed)], seen: []).PartsChanged)
            _logger.LogWarning("{Down}", HealthLines.MarkedDown(failed));
        return FaultOwnership.OwnedByCall;
    }

    /// <summary>
    /// Keeps that this way of watching can't see these parts now, and answers whether one was seen until now. Their
    /// last health stays as it was, beside it, and no change of readiness is announced.
    /// </summary>
    public bool MarkMonitoringFailed(MonitoringKind kind, IReadOnlyList<DevicePart> parts) =>
        Locked(() => MarkSight(kind, parts, seen: false));

    /// <summary>
    /// Forgets that this way of watching can't see these parts, once it sees them again, and answers whether one was
    /// unseen until now.
    /// </summary>
    public bool ClearMonitoringFailed(MonitoringKind kind, IReadOnlyList<DevicePart> parts) =>
        Locked(() => MarkSight(kind, parts, seen: true));

    /// <summary>How far each of these parts can be trusted now, all read at one moment, in the order given.</summary>
    public IReadOnlyList<PartTrust> TrustOf(IReadOnlyList<DevicePart> parts) =>
        Locked(() => parts.Select(TrustNowOf).ToList());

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
    /// Asks the driver at this place how its parts are doing, and settles what it answers. A fault it reports for one
    /// of its parts marks that part down, and is its answer for that part alone; an answer not exactly for its own
    /// parts, one that says what only the device's setup says, or anything else it throws, leaves its parts as they
    /// were, unseen. Each is logged once, as it changes what is seen.
    /// </summary>
    private async Task CheckAsync(int driver, CancellationToken cancellationToken)
    {
        var source = _sources[driver];
        var asked = NextVersion(checking: driver);
        IReadOnlyList<PartHealth> answers;
        try
        {
            answers = [.. await source.Driver.CheckHealthAsync(cancellationToken)];
        }
        // Only the caller's own cancellation goes back to it; a driver's own, its timeout, is its failure.
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PartFailedException failed)
        {
            SettleFault(driver, asked, source.Parts, failed);
            return;
        }
        catch (Exception failure)
        {
            if (Settle(driver, asked, [], seen: []).SightChanged)
                _logger.LogWarning("{Failed}", HealthLines.CheckFailed(source.Parts, failure));
            return;
        }

        // An answer is taken whole or not at all: one that isn't exactly one health for each of the driver's own
        // parts keeps none of it, its own parts' included. So does one that says a part isn't fitted or isn't
        // monitored, which the device's setup says, never its driver.
        var whole = source.AnswersWhole(answers);
        var setupClaim = Source.SetupClaimIn(answers);
        var taken = whole && setupClaim is null;
        var settled = Settle(driver, asked, taken ? answers : [], seen: taken ? source.Parts : []);
        if (settled.SightChanged && taken)
            _logger.LogInformation("{Answers}", HealthLines.CheckAnswers(source.Parts));
        foreach (var change in settled.Changed.Where(change => change.IsWorthALine))
            Log(HealthLines.PartAnswered(change.Now));
        if (settled.SightChanged && !whole)
            _logger.LogWarning("{Wrong}", HealthLines.CheckAnsweredWrong(source.Parts, answers));
        if (settled.SightChanged && whole && setupClaim is { } claim)
            _logger.LogWarning("{Setup}", HealthLines.CheckAnsweredSetup(source.Parts, claim));
    }

    /// <summary>
    /// Settles a fault the driver's check reported for one of these, its parts: that part is marked down, logged once
    /// as it changes, and seen alone, so the driver's other parts are unseen. A fault for another's part is the
    /// driver's mistake: it marks nothing down, leaves all its parts unseen, and is logged as they become so.
    /// </summary>
    private void SettleFault(int checking, long asked, IReadOnlyCollection<DevicePart> parts,
        PartFailedException failed)
    {
        var own = parts.Contains(failed.Part);
        PartHealth[] down = own ? [PartHealth.Of(failed)] : [];
        var settled = Settle(checking, asked, down, seen: own ? [failed.Part] : []);
        if (!own && settled.SightChanged)
            _logger.LogWarning("{Warning}", HealthLines.CheckNamedAnotherPart(parts, failed));
        if (settled.PartsChanged)
            _logger.LogWarning("{Down}", HealthLines.MarkedDown(failed));
        if (settled.SightChanged && own)
            Log(HealthLines.FaultAnswered(parts, failed));
    }

    /// <summary>Writes a line of the health log at the level it was given.</summary>
    private void Log((LogLevel Level, string Text) line) => _logger.Log(line.Level, "{Line}", line.Text);

    /// <summary>
    /// A version no write has had yet, for a mark-down, or for a check about to ask the driver at this place, whose
    /// newest check it becomes.
    /// </summary>
    private long NextVersion(int? checking = null)
    {
        lock (_gate)
        {
            var version = ++_version;
            if (checking is { } driver)
                _monitoring.CheckStarted(driver, version);
            return version;
        }
    }

    /// <summary>
    /// Applies news in one step: each answer kept unless its part has had a newer write since the news was asked for,
    /// or is held, or, when holding, each part held at the health given; and, for a driver's check that is still its
    /// newest, the parts it saw seen and the driver's others unseen. A check a newer one overtook changes nothing. A
    /// change of readiness is announced once the gate is let go.
    /// </summary>
    private Settled Settle(
        int? driver, long asked, IReadOnlyList<PartHealth> answers, IReadOnlyCollection<DevicePart> seen,
        bool holding = false)
    {
        ReadinessReport? changed;
        Settled settled;
        lock (_gate)
        {
            if (driver is { } checking && !_monitoring.IsNewestCheck(checking, asked))
                return new Settled([], false);

            var before = _known.Readiness;
            var partsChanged = _known.Apply(answers, asked, holding);

            var sightChanged = driver is { } answered &&
                               _monitoring.MarkSeenOnly(MonitoringKind.HealthCheck, _sources[answered].Parts, seen);
            _trust.Follow();
            settled = new Settled(partsChanged, sightChanged);
            var now = _known.Readiness;
            changed = now == before ? null : new ReadinessReport(now, ++_revision);
        }

        // Whoever listens hears of the change once the gate is let go, so it can ask the register anything.
        if (changed is not null)
            ReadinessChanged?.Invoke(changed);
        return settled;
    }

    /// <summary>
    /// Runs a small read or mark of the register's own memory under its lock, and nothing else: never a driver, never
    /// a wait.
    /// </summary>
    /// <remarks>
    /// Execute Around: the register's quick reads and its monitoring marks, each of which answers a value, take the
    /// lock the same way, so it is taken here for them all. Three keep their own: the held-work marks, which answer
    /// nothing; NextVersion, which also starts a check; and Settle, which raises ReadinessChanged only after letting
    /// go.
    /// </remarks>
    /// <seealso href="https://java-design-patterns.com/patterns/execute-around/">Execute Around</seealso>
    private T Locked<T>(Func<T> read)
    {
        lock (_gate)
            return read();
    }

    /// <summary>A part is trusted while it is ok and its health check can see it.</summary>
    private bool IsTrusted(DevicePart part) => PartTrust.Counts(_known[part], IsSeen(part));

    /// <summary>Whether the health check can see this part now.</summary>
    private bool IsSeen(DevicePart part) => _monitoring.Sees(MonitoringKind.HealthCheck, part);

    /// <summary>How far this part can be trusted now, with the version its trust has reached.</summary>
    private PartTrust TrustNowOf(DevicePart part) => new(_known[part], IsSeen(part), _trust.VersionOf(part));

    /// <summary>
    /// Marks whether this way of watching can see these parts, moves the trust version of each part the mark changed,
    /// and answers whether the mark changed what is unseen.
    /// </summary>
    private bool MarkSight(MonitoringKind kind, IReadOnlyList<DevicePart> parts, bool seen)
    {
        var changed = _monitoring.Mark(kind, parts, seen);
        _trust.Follow();
        return changed;
    }

    /// <summary>
    /// A driver the device was given, and the parts it answers for; no other driver answers for them.
    /// </summary>
    public sealed record Source(IReportsHealth Driver, IReadOnlyList<DevicePart> Parts)
    {
        /// <summary>
        /// Whether an answer holds exactly one health for each of the driver's parts, and none for another.
        /// </summary>
        public bool AnswersWhole(IReadOnlyList<PartHealth> answers) =>
            answers.Count == Parts.Count && Parts.All(part => answers.Count(answer => answer.Part == part) == 1);

        /// <summary>
        /// The first health in an answer that says what only the device's setup or its register may say of a part it
        /// gave a driver: that it isn't fitted or isn't monitored, or a reason that isn't a driver's to give.
        /// </summary>
        public static PartHealth? SetupClaimIn(IReadOnlyList<PartHealth> answers) =>
            answers.FirstOrDefault(answer => answer.Condition is PartCondition.NotFitted or PartCondition.NotMonitored
                                             || answer.Reason is { } reason && !PartReasonOwnership.IsDrivers(reason));
    }

    /// <summary>
    /// The device's readiness by what its parts answered alone, which the camera's controller goes by, with its
    /// revision, which goes up by one at every change. What the device says to the outside can be less.
    /// </summary>
    public sealed record ReadinessReport(Readiness Readiness, long Revision);

    /// <summary>Whether a need is met, and when it isn't, the parts that fail it, as the register holds them.</summary>
    public sealed record CapabilityCheck(bool IsMet, IReadOnlyList<PartHealth> Failing);

    /// <summary>What a result did: the parts it changed, and whether it changed what is seen.</summary>
    private sealed record Settled(IReadOnlyList<PartChange> Changed, bool SightChanged)
    {
        /// <summary>Whether it changed a part.</summary>
        public bool PartsChanged => Changed.Count > 0;
    }
}
