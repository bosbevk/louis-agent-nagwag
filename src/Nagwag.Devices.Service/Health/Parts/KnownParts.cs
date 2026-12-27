using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Health.Trust;

namespace Nagwag.Devices.Service.Health.Parts;

/// <summary>
/// The register's memory of each part: its last health, the version of its last write, whether it has answered, and
/// whether it is held as timed out. The register's lock guards it; it holds none of its own.
/// </summary>
internal sealed class KnownParts
{
    private readonly DeviceProfile _profile;
    private readonly Dictionary<DevicePart, PartHealth> _parts = [];
    private readonly Dictionary<DevicePart, long> _written = [];
    private readonly HashSet<DevicePart> _answered = [];
    private readonly TimedOutParts _timedOut = new();

    /// <summary>Every part as the profile starts it, given or not.</summary>
    public KnownParts(DeviceProfile profile, IReadOnlySet<DevicePart> given)
    {
        _profile = profile;
        foreach (var part in Enum.GetValues<DevicePart>())
            _parts[part] = profile.StartingHealth(part, given.Contains(part));
    }

    /// <summary>This part as it stands.</summary>
    public PartHealth this[DevicePart part] => _parts[part];

    /// <summary>Every part as it stands, in the inventory's order.</summary>
    public IReadOnlyList<PartHealth> All => [.. Enum.GetValues<DevicePart>().Select(part => _parts[part])];

    /// <summary>The readiness the profile gives the parts as they stand, and which of them have answered.</summary>
    public Readiness Readiness => _profile.ReadinessOf(_parts, _answered);

    /// <summary>
    /// The readiness the device says to the outside: the profile's, but never ready while no part a capability needs
    /// is both ok and seen, as this answers it.
    /// </summary>
    public Readiness SayReadiness(Func<DevicePart, bool> sees) => _profile.SaidReadinessOf(_parts, _answered, sees);

    /// <summary>Whether this part does its job, as it stands.</summary>
    public bool DoesItsJob(DevicePart part) => PartDuty.DoesItsJob(_parts[part]);

    /// <summary>Whether any of these parts is held as timed out.</summary>
    public bool HoldsAny(IEnumerable<DevicePart> parts) => parts.Any(_timedOut.Holds);

    /// <summary>
    /// Keeps each answer asked for at this version, or, when holding, holds each of their parts as timed out, and
    /// answers every part that changed.
    /// </summary>
    public IReadOnlyList<PartChange> Apply(IReadOnlyList<PartHealth> answers, long asked, bool holding)
    {
        List<PartChange> changes = [];
        foreach (var answer in answers)
        {
            var was = _parts[answer.Part];
            if (holding ? HoldTimedOut(answer.Part, asked) : Keep(answer, asked))
                changes.Add(new PartChange(was, _parts[answer.Part]));
        }

        return changes;
    }

    /// <summary>
    /// Keeps an answer asked for at this version, unless its part isn't a driver's to answer for, has had a newer
    /// write, or is held; answers whether it changed the part.
    /// </summary>
    private bool Keep(PartHealth answer, long asked)
    {
        var part = answer.Part;
        if (!IsAnsweredFor(part) || asked <= _written.GetValueOrDefault(part) || _timedOut.Holds(part))
            return false;

        var changed = _parts[part] != answer;
        Write(answer, asked);
        return changed;
    }

    /// <summary>Holds a part a driver answers for as timed out, for good; answers whether it was newly held.</summary>
    private bool HoldTimedOut(DevicePart part, long version)
    {
        if (!IsAnsweredFor(part) || !_timedOut.Hold(part))
            return false;

        Write(TimedOutParts.HealthOf(part), version);
        return true;
    }

    /// <summary>A part is answered for by a driver when it was given and its profile monitors it.</summary>
    private bool IsAnsweredFor(DevicePart part) =>
        _profile.PolicyOf(part) != PartPolicy.NotMonitored && _parts[part].Condition != PartCondition.NotFitted;

    /// <summary>Writes a part's health at this version, as answered.</summary>
    private void Write(PartHealth health, long version)
    {
        _parts[health.Part] = health;
        _written[health.Part] = version;
        _answered.Add(health.Part);
    }
}
