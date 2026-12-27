namespace Nagwag.Devices.Service.State;

/// <summary>
/// One thing that happened to the camera, with the one fact its row's guard reads, such as whether an outcome is for
/// the event that drives the camera. Whoever sends it knows the fact; the table only reads it.
/// </summary>
/// <remarks>
/// A guard on the event's own data, as a UML state machine's guard reads its event's parameters. The table stays a
/// lookup on the state and the input alone, and each kind is made by its own method, so an input can't be sent
/// without the fact its guard needs.
/// </remarks>
public sealed record StateInput
{
    /// <summary>An input of this kind, its facts set by the method that makes it.</summary>
    private StateInput(InputKind kind) => Kind = kind;

    /// <summary>What happened.</summary>
    public InputKind Kind { get; }

    /// <summary>Boot's own first check of the parts has run.</summary>
    public bool AfterFirstCheck { get; private init; }

    /// <summary>The pending event that waits may drive the camera now.</summary>
    public bool IsEligible { get; private init; }

    /// <summary>The visit of whoever is sensed has no event yet.</summary>
    public bool IsNewVisit { get; private init; }

    /// <summary>The outcome is for the event that drives the camera.</summary>
    public bool ForDrivingEvent { get; private init; }

    /// <summary>The event that drives the camera was already accepted.</summary>
    public bool DrivingEventAccepted { get; private init; }

    /// <summary>The danger is for an event still open.</summary>
    public bool ForOpenEvent { get; private init; }

    /// <summary>The request's id hasn't been seen before.</summary>
    public bool IsNewRequest { get; private init; }

    /// <summary>The cause cleared is the last one the alert had.</summary>
    public bool ClearsLastCause { get; private init; }

    /// <summary>The work belongs to the state the camera is in now.</summary>
    public bool IsCurrentGeneration { get; private init; }

    /// <summary>At least one cause of the alert is still open.</summary>
    public bool HasOpenCause { get; private init; }

    /// <summary>Every required part and capability answered ok.</summary>
    public static StateInput PartsReady(bool afterFirstCheck) =>
        new(InputKind.PartsReady) { AfterFirstCheck = afterFirstCheck };

    /// <summary>A required part or capability is no longer ok.</summary>
    public static StateInput RequiredLost(bool afterFirstCheck) =>
        new(InputKind.RequiredLost) { AfterFirstCheck = afterFirstCheck };

    /// <summary>Every required part and capability is ok again.</summary>
    public static StateInput FaultCleared() => new(InputKind.FaultCleared);

    /// <summary>Someone is sensed.</summary>
    public static StateInput PresenceSensed(bool isNewVisit) =>
        new(InputKind.PresenceSensed) { IsNewVisit = isNewVisit };

    /// <summary>No one has been sensed for the corroboration window.</summary>
    public static StateInput PresenceGone(bool drivingEventAccepted) =>
        new(InputKind.PresenceGone) { DrivingEventAccepted = drivingEventAccepted };

    /// <summary>The target is close enough to speak to.</summary>
    public static StateInput TargetInZone() => new(InputKind.TargetInZone);

    /// <summary>The target has left.</summary>
    public static StateInput TargetLeft() => new(InputKind.TargetLeft);

    /// <summary>Recovery's clear period ran out.</summary>
    public static StateInput ClearPeriodEnded() => new(InputKind.ClearPeriodEnded);

    /// <summary>A pending event waits for its turn.</summary>
    public static StateInput PendingWaiting(bool isEligible) =>
        new(InputKind.PendingWaiting) { IsEligible = isEligible };

    /// <summary>Failed work may start again.</summary>
    public static StateInput RetryWork(bool isCurrentGeneration) =>
        new(InputKind.RetryWork) { IsCurrentGeneration = isCurrentGeneration };

    /// <summary>The state's ongoing work failed.</summary>
    public static StateInput WorkFailed(bool isCurrentGeneration) =>
        new(InputKind.WorkFailed) { IsCurrentGeneration = isCurrentGeneration };

    /// <summary>An event was accepted for a closer look.</summary>
    public static StateInput Accepted(bool forDrivingEvent) =>
        new(InputKind.Accepted) { ForDrivingEvent = forDrivingEvent };

    /// <summary>An event was confirmed.</summary>
    public static StateInput Confirmed(bool forDrivingEvent) =>
        new(InputKind.Confirmed) { ForDrivingEvent = forDrivingEvent };

    /// <summary>An event couldn't be confirmed.</summary>
    public static StateInput NotConfirmed(bool forDrivingEvent) =>
        new(InputKind.NotConfirmed) { ForDrivingEvent = forDrivingEvent };

    /// <summary>A danger was confirmed.</summary>
    public static StateInput DangerConfirmed(bool forOpenEvent) =>
        new(InputKind.DangerConfirmed) { ForOpenEvent = forOpenEvent };

    /// <summary>An authorised person asked for alert mode.</summary>
    public static StateInput AlertRequested(bool isNewRequest) =>
        new(InputKind.AlertRequested) { IsNewRequest = isNewRequest };

    /// <summary>One cause of the alert was cleared.</summary>
    public static StateInput AlertCleared(bool clearsLastCause) =>
        new(InputKind.AlertCleared) { ClearsLastCause = clearsLastCause };

    /// <summary>The camera came back to Watching, and the alert's causes were looked at first.</summary>
    public static StateInput AlertStanding(bool hasOpenCause) =>
        new(InputKind.AlertStanding) { HasOpenCause = hasOpenCause };
}
