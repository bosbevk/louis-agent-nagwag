using Microsoft.Extensions.Primitives;

namespace Nagwag.Devices.Service.Guards;

/// <summary>
/// Turns away a request sent from a web page that isn't the service's own. A request with no Origin goes on, as a
/// native MCP client sends none; one with an Origin goes on only from the service's own, and otherwise gets 403.
/// </summary>
/// <remarks>
/// A middleware guard: it stands in front of /mcp, so a request it refuses never reaches an endpoint, and whatever is
/// mapped behind it is guarded too. It keeps MCP's transport rule that a server must check Origin, so a page open in a
/// browser on this machine can't use the browser to reach the camera, as DNS rebinding would.
/// </remarks>
/// <seealso href="https://modelcontextprotocol.io/specification/2025-11-25/basic/transports">MCP's transports: a server must validate the Origin header</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
public sealed class OriginGuard
{
    private readonly RequestDelegate _next;
    private readonly HashSet<string> _origins;

    /// <summary>
    /// A guard that lets in only the service's own origins: each of these hosts, over http, on this port.
    /// </summary>
    public OriginGuard(RequestDelegate next, IReadOnlyList<string> hosts, int port)
    {
        _next = next;
        _origins = hosts.Select(host => $"{Uri.UriSchemeHttp}://{host}:{port}").ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Lets the request go on, or answers 403 with no body when its Origin isn't the service's own.</summary>
    public Task InvokeAsync(HttpContext context)
    {
        var origins = context.Request.Headers.Origin;
        if (origins.Count == 0 || IsOwn(origins))
            return _next(context);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Exactly one Origin, holding a scheme, a host and a port and nothing else, which put back together is one of
    /// the service's own. Nothing passes for only looking like this machine.
    /// </summary>
    private bool IsOwn(StringValues origins)
    {
        if (origins.Count != 1 || !Uri.TryCreate(origins[0], UriKind.Absolute, out var origin))
            return false;

        var bare = origin is { UserInfo.Length: 0, AbsolutePath: "/", Query.Length: 0, Fragment.Length: 0 };
        return bare && _origins.Contains(origin.GetLeftPart(UriPartial.Authority));
    }
}
