namespace Nagwag.Devices.Service.Guards;

/// <summary>
/// Keeps every request out until the service has checked where it really listens. Until the start signal opens it
/// answers 503 with no body at once, and a service refused at that check never opens it.
/// </summary>
/// <remarks>
/// It is the first middleware the service adds, so whatever is mapped behind it is shut too. It doesn't stop the
/// server opening its socket, only a request getting past, and it never holds a request open to wait.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
internal sealed class StartupGate(StartupSignal signal) : IMiddleware
{
    /// <summary>Passes the request on once the start signal is open, and answers 503 until then.</summary>
    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (signal.IsOpen)
            return next(context);

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return Task.CompletedTask;
    }
}
