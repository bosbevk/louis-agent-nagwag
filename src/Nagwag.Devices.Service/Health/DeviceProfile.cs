using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Health.Trust;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// What a kind of device is made of: a policy for every part of the hardware, and the capabilities any one of several
/// parts gives. The service checks it was given what the profile needs before it starts.
/// </summary>
/// <remarks>
/// A part's policy is written here, never worked out from whether a driver exists, so a driver that arrives later
/// doesn't make its part required by arriving: its policy changes here, on purpose.
/// </remarks>
public sealed class DeviceProfile
{
    private readonly IReadOnlyDictionary<DevicePart, PartPolicy> _policies;

    /// <summary>
    /// A profile with a policy for each part, and its capabilities. One that leaves a part out is refused.
    /// </summary>
    public DeviceProfile(IReadOnlyDictionary<DevicePart, PartPolicy> policies,
        IReadOnlyList<CapabilityRule> capabilities)
    {
        // The profile describes the whole hardware, so a part added to the inventory needs its policy here too.
        if (Enum.GetValues<DevicePart>().Any(part => !policies.ContainsKey(part)))
            throw new ArgumentException(null, nameof(policies));

        _policies = policies;
        Capabilities = capabilities;
    }

    /// <summary>
    /// The camera of Rev L: its module, its frame store, its head's position and its speaker required, presence from
    /// the radar or the heat sensor, the thermal sensor and the infrared lights welcome, and the parts no driver
    /// answers for yet named.
    /// </summary>
    public static DeviceProfile Camera { get; } = CameraWith(head: PartPolicy.Required);

    /// <summary>The same camera without motors, whose head is optional, so having none is no fault.</summary>
    public static DeviceProfile FixedCamera { get; } = CameraWith(head: PartPolicy.Optional);

    /// <summary>What the device needs that any one of several parts gives.</summary>
    public IReadOnlyList<CapabilityRule> Capabilities { get; }

    /// <summary>Whether this kind of device turns its camera: one that needs its head's position does.</summary>
    public bool Turns => PolicyOf(DevicePart.HeadPosition) == PartPolicy.Required;

    /// <summary>The parts this kind of device's camera answers for: its module, and its head when it turns.</summary>
    public IReadOnlyList<DevicePart> CameraParts => Turns ? ICamera.Parts : ICamera.FixedParts;

    /// <summary>The camera of Rev L with this policy for its head, every other part as both kinds have it.</summary>
    private static DeviceProfile CameraWith(PartPolicy head) => new(
        new Dictionary<DevicePart, PartPolicy>
        {
            [DevicePart.CameraModule] = PartPolicy.Required,
            [DevicePart.FrameStore] = PartPolicy.Required,
            [DevicePart.HeadPosition] = head,
            [DevicePart.ServoSupply] = PartPolicy.NotMonitored,
            [DevicePart.CoreSupply] = PartPolicy.NotMonitored,
            [DevicePart.Radar] = PartPolicy.Optional,
            [DevicePart.HeatSensor] = PartPolicy.Optional,
            [DevicePart.ThermalSensor] = PartPolicy.Optional,
            [DevicePart.Sonar] = PartPolicy.NotMonitored,
            [DevicePart.InfraredLights] = PartPolicy.Optional,
            [DevicePart.Microphones] = PartPolicy.NotMonitored,
            [DevicePart.Speaker] = PartPolicy.Required,
            [DevicePart.BoardLink] = PartPolicy.NotMonitored
        }, [new CapabilityRule(IPresenceSensor.Parts)]);

    /// <summary>What the profile says of this part.</summary>
    public PartPolicy PolicyOf(DevicePart part) => _policies[part];

    /// <summary>
    /// How a part stands before any driver answers: one the profile doesn't watch is not monitored, one given is
    /// unavailable until its driver answers, and any other is not fitted.
    /// </summary>
    public PartHealth StartingHealth(DevicePart part, bool given) =>
        (PolicyOf(part), given) switch
        {
            (PartPolicy.NotMonitored, _) => new PartHealth(part, PartCondition.NotMonitored, PartReason.NoDriver),
            (_, true) => new PartHealth(part, PartCondition.Unavailable, PartReason.NotCheckedYet),
            _ => new PartHealth(part, PartCondition.NotFitted, PartReason.NotFitted)
        };

    /// <summary>
    /// Whether these part lists, one for each driver, fit the profile: no part in two lists, no list empty, and only
    /// parts it watches.
    /// </summary>
    public bool Fits(IReadOnlyList<IReadOnlyList<DevicePart>> partsByDriver)
    {
        var owned = partsByDriver.SelectMany(parts => parts).ToList();
        return owned.Distinct().Count() == owned.Count && partsByDriver.All(parts => parts.Count > 0) &&
               owned.All(part => PolicyOf(part) != PartPolicy.NotMonitored);
    }

    /// <summary>
    /// Lost once a required part, or every part of a capability, has failed; ready once everything needed does its
    /// job; else waiting. A part has failed once it answered, or was marked down, and doesn't do its job.
    /// </summary>
    public Readiness ReadinessOf(
        IReadOnlyDictionary<DevicePart, PartHealth> parts, IReadOnlySet<DevicePart> answered)
    {
        var required = Enum.GetValues<DevicePart>().Where(part => PolicyOf(part) == PartPolicy.Required).ToList();
        if (required.Any(HasFailed) || Capabilities.Any(rule => rule.AnyOf.All(HasFailedOrIsMissing)))
            return Readiness.Lost;

        var allWork = required.All(DoesItsJob) && Capabilities.All(rule => rule.AnyOf.Any(DoesItsJob));
        return allWork ? Readiness.Ready : Readiness.Waiting;

        bool DoesItsJob(DevicePart part) => PartDuty.DoesItsJob(parts[part]);

        bool HasFailed(DevicePart part) => answered.Contains(part) && !DoesItsJob(part);

        // A part the device wasn't given can't hold a capability either.
        bool HasFailedOrIsMissing(DevicePart part) =>
            HasFailed(part) || parts[part].Condition == PartCondition.NotFitted;
    }

    /// <summary>
    /// The readiness the device says: what its parts answered, but only ready while each capability also has a part
    /// whose word counts now, ok and seen in every way it is watched.
    /// </summary>
    public Readiness SaidReadinessOf(IReadOnlyDictionary<DevicePart, PartHealth> parts,
        IReadOnlySet<DevicePart> answered, Func<DevicePart, bool> sees)
    {
        var answers = ReadinessOf(parts, answered);
        var canDoItsJob = Capabilities.All(rule => rule.AnyOf.Any(part => PartTrust.Counts(parts[part], sees(part))));
        return answers == Readiness.Ready && !canDoItsJob ? Readiness.Waiting : answers;
    }

    /// <summary>Finds the first thing the device needs that these parts don't give, and says what it is.</summary>
    public bool TryFindMissing(IReadOnlySet<DevicePart> fitted, [NotNullWhen(true)] out string? refusal)
    {
        var missingPart = Enum.GetValues<DevicePart>()
            .Where(part => PolicyOf(part) == PartPolicy.Required)
            .Where(part => !fitted.Contains(part))
            .Select(part => (DevicePart?)part)
            .FirstOrDefault();
        if (missingPart is { } required)
        {
            var named = new RequiredPartMissingHoles(required.Wire());
            refusal = MessageText.Format(DeviceServiceStartMessage.RequiredPartMissing, named);
            return true;
        }

        var missingCapability = Capabilities.FirstOrDefault(rule => !rule.AnyOf.Any(fitted.Contains));
        if (missingCapability is not null)
        {
            var names = string.Join(" or ", missingCapability.AnyOf.Select(anyOf => anyOf.Wire()));
            var parts = new RequiredCapabilityMissingHoles(names);
            refusal = MessageText.Format(DeviceServiceStartMessage.RequiredCapabilityMissing, parts);
            return true;
        }

        refusal = null;
        return false;
    }
}
