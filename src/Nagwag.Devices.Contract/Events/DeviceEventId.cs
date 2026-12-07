namespace Nagwag.Devices.Contract.Events;

/// <summary>
/// The id the camera gives an event it makes, which the siren's board names again in each outcome it sends back. A
/// new one is random, so it stays unique across a restart, when the camera sends an event again with its same id.
/// </summary>
/// <remarks>
/// A strongly typed id: an event's id and an alert request's id are both a Guid inside, but neither converts to the
/// other or to a Guid, so the compiler refuses one where the other is wanted. A default one, which C# can always
/// make for a value type, is never valid, and every input that carries one refuses it.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0009-an-event-is-written-down-before-it-is-answered.md">decision record 0009: an event is written down before it is answered</seealso>
public readonly record struct DeviceEventId
{
    private readonly Guid _value;

    /// <summary>An id of this Guid; only New makes one.</summary>
    private DeviceEventId(Guid value) => _value = value;

    /// <summary>Whether this is an id the camera made, never a default one.</summary>
    public bool IsValid => _value != Guid.Empty;

    /// <summary>A new event's id.</summary>
    public static DeviceEventId New() => new(Guid.NewGuid());

    /// <summary>The id as a Guid's text, for a log line.</summary>
    public override string ToString() => _value.ToString();
}
