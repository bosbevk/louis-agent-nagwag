using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.Health;
using Nagwag.Devices.Service.Messages.Health.Holes;
using Nagwag.Devices.Service.Messages.HealthCheck;
using Nagwag.Devices.Service.Messages.HealthCheck.Holes;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// The lines the device's health log writes, the same from a tool's call and from a health check: a part marked
/// down, a fault named for a part the call didn't hold, and a driver's check that fails, answers for the wrong parts,
/// answers only with one part's fault, and answers again. A driver's own words reach them only cleaned.
/// </summary>
internal static class HealthLines
{
    /// <summary>
    /// A mark-down: the part and the code, with the end of the driver's own words on one clean line when it gave any.
    /// </summary>
    public static string MarkedDown(PartFailedException failed)
    {
        var detail = DiagnosticText.FromEnd(failed.Detail);
        if (detail.Length == 0)
        {
            var down = new PartMarkedDownHoles(failed.Part.Wire(), failed.Reason.Wire());
            return MessageText.Format(HealthMessage.PartMarkedDown, down);
        }

        var saying = new PartMarkedDownSayingHoles(failed.Part.Wire(), failed.Reason.Wire(), detail);
        return MessageText.Format(HealthMessage.PartMarkedDownSaying, saying);
    }

    /// <summary>
    /// A part whose driver answered a new condition or reason: information when it is ok, a warning when it isn't.
    /// </summary>
    public static (LogLevel Level, string Text) PartAnswered(PartHealth health)
    {
        var level = health.Condition == PartCondition.Ok ? LogLevel.Information : LogLevel.Warning;
        if (health.Reason is not { } reason)
        {
            var answered = new PartAnsweredHoles(health.Part.Wire(), health.Condition.Wire());
            return (level, MessageText.Format(HealthMessage.PartAnswered, answered));
        }

        var because = new PartAnsweredBecauseHoles(health.Part.Wire(), health.Condition.Wire(), reason.Wire());
        return (level, MessageText.Format(HealthMessage.PartAnsweredBecause, because));
    }

    /// <summary>A fault a driver named for a part the call wasn't for.</summary>
    public static string NotInCall(IReadOnlyCollection<DevicePart> parts, PartFailedException failed)
    {
        var mismatch = new FailedPartNotInCallHoles(failed.Part.Wire(), Named(parts));
        return MessageText.Format(HealthMessage.FailedPartNotInCall, mismatch);
    }

    /// <summary>A driver's health check that failed for its parts, with what it threw, cleaned.</summary>
    public static string CheckFailed(IReadOnlyCollection<DevicePart> parts, Exception failure)
    {
        var failed = new HealthCheckFailedHoles(Named(parts), DiagnosticText.From(failure));
        return MessageText.Format(HealthCheckMessage.HealthCheckFailed, failed);
    }

    /// <summary>
    /// A driver's health check whose answer wasn't once for each of its parts, naming what it answered for.
    /// </summary>
    public static string CheckAnsweredWrong(IReadOnlyCollection<DevicePart> parts, IReadOnlyList<PartHealth> answers)
    {
        var wrong = new HealthCheckAnsweredWrongHoles(Named(parts), Named([.. answers.Select(answer => answer.Part)]));
        return MessageText.Format(HealthCheckMessage.HealthCheckAnsweredWrong, wrong);
    }

    /// <summary>
    /// A driver's health check that reported another driver's part failed, so nothing was marked down and its own
    /// parts are unseen.
    /// </summary>
    public static string CheckNamedAnotherPart(IReadOnlyCollection<DevicePart> parts, PartFailedException failed)
    {
        var named = new HealthCheckNamedAnotherPartHoles(Named(parts), failed.Part.Wire());
        return MessageText.Format(HealthCheckMessage.HealthCheckNamedAnotherPart, named);
    }

    /// <summary>
    /// A driver's health check that said one of its parts isn't fitted or isn't monitored, so its answer was set
    /// aside and its parts are unseen.
    /// </summary>
    public static string CheckAnsweredSetup(IReadOnlyCollection<DevicePart> parts, PartHealth claim)
    {
        // A setup claim is never ok, and the contract gives every part that isn't ok its reason.
        var answered = new HealthCheckAnsweredSetupHoles(
            Named(parts), claim.Part.Wire(), claim.Condition.Wire(), claim.Reason!.Value.Wire());
        return MessageText.Format(HealthCheckMessage.HealthCheckAnsweredSetup, answered);
    }

    /// <summary>A driver's health check that answers again for its parts.</summary>
    public static string CheckAnswers(IReadOnlyCollection<DevicePart> parts)
    {
        var answers = new HealthCheckAnswersHoles(Named(parts));
        return MessageText.Format(HealthCheckMessage.HealthCheckAnswers, answers);
    }

    /// <summary>
    /// A check that answered with its own part's fault, as the log tells it: a warning naming the driver's other parts
    /// it left unseen, or, when the part is its only one, the check answering again.
    /// </summary>
    public static (LogLevel Level, string Text) FaultAnswered(
        IReadOnlyCollection<DevicePart> parts, PartFailedException failed)
    {
        DevicePart[] siblings = [.. parts.Where(part => part != failed.Part)];
        if (siblings.Length == 0)
            return (LogLevel.Information, CheckAnswers(parts));

        var onlyFault = new HealthCheckAnsweredOnlyFaultHoles(failed.Part.Wire(), Named(siblings));
        return (LogLevel.Warning, MessageText.Format(HealthCheckMessage.HealthCheckAnsweredOnlyFault, onlyFault));
    }

    /// <summary>The parts by their wire names, in the order given.</summary>
    public static string Named(IReadOnlyCollection<DevicePart> parts) =>
        string.Join(", ", parts.Select(part => part.Wire()));
}
