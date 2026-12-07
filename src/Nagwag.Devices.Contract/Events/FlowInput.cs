namespace Nagwag.Devices.Contract.Events;

/// <summary>
/// One thing the event flow brings the camera: an outcome of an event it made, or an authorised alert control. The
/// two share the flow without pretending to be one, and neither carries a default id.
/// </summary>
/// <remarks>
/// A closed set of cases: an abstract record no one outside can extend, with its two cases sealed inside it, so a
/// reader handles exactly these two and the compiler knows there is no third.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public abstract record FlowInput
{
    /// <summary>Only the two cases below are inputs.</summary>
    private FlowInput()
    {
    }

    /// <summary>What was decided about an event the camera made, in the area it was made in.</summary>
    public sealed record EventOutcome : FlowInput
    {
        /// <summary>An outcome. One for a default event id, or with no area, is refused.</summary>
        public EventOutcome(DeviceEventId eventId, string area, OutcomeKind kind)
        {
            if (!eventId.IsValid)
                throw new ArgumentException(null, nameof(EventId));
            if (string.IsNullOrWhiteSpace(area))
                throw new ArgumentException(null, nameof(Area));

            EventId = eventId;
            Area = area;
            Kind = kind;
        }

        /// <summary>The event it is for.</summary>
        public DeviceEventId EventId { get; }

        /// <summary>The siren's board's id for the area the event was made in.</summary>
        public string Area { get; }

        /// <summary>What was decided.</summary>
        public OutcomeKind Kind { get; }
    }

    /// <summary>An authorised request for alert mode, or the clear of one, named by the request's id.</summary>
    public sealed record AlertControl : FlowInput
    {
        /// <summary>A control. One for a default request id is refused.</summary>
        public AlertControl(AlertRequestId requestId, AlertControlKind kind)
        {
            if (!requestId.IsValid)
                throw new ArgumentException(null, nameof(RequestId));

            RequestId = requestId;
            Kind = kind;
        }

        /// <summary>The request it makes, or the one it clears.</summary>
        public AlertRequestId RequestId { get; }

        /// <summary>What it asks.</summary>
        public AlertControlKind Kind { get; }
    }
}
