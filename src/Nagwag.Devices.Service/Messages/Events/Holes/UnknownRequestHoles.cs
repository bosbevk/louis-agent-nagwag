namespace Nagwag.Devices.Service.Messages.Events.Holes;

/// <summary>A clear of a request this camera hadn't heard of: the request's id.</summary>
public sealed record UnknownRequestHoles(string RequestId);
