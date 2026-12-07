namespace Nagwag.Devices.Contract.Events;

/// <summary>
/// The id the siren's board gives an authorised request for alert mode, which a clear of that request names again.
/// A new one is random, so no two requests share one.
/// </summary>
/// <remarks>
/// A strongly typed id, as an event's is: neither converts to the other or to a Guid, so a clear can never be handed
/// an event's id. A default one is never valid, and every input that carries one refuses it.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public readonly record struct AlertRequestId
{
    private readonly Guid _value;

    /// <summary>An id of this Guid; only New makes one.</summary>
    private AlertRequestId(Guid value) => _value = value;

    /// <summary>Whether this is an id the board made, never a default one.</summary>
    public bool IsValid => _value != Guid.Empty;

    /// <summary>A new request's id.</summary>
    public static AlertRequestId New() => new(Guid.NewGuid());

    /// <summary>The id as a Guid's text, for a log line.</summary>
    public override string ToString() => _value.ToString();
}
