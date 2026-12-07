namespace Nagwag.Devices.Contract.Events.Failures;

/// <summary>
/// The flow's sign that its connection to the board was lost, or couldn't be made: the transport's own trouble, which
/// passes, never a fault in what it carries. Its reader opens the flow again.
/// </summary>
public sealed class FlowLostException : Exception
{
    /// <summary>Lost, with the transport's own failure behind it when there is one.</summary>
    public FlowLostException(Exception? cause = null)
        : base(null, cause)
    {
    }
}
