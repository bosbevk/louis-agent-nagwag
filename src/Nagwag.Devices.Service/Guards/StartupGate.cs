namespace Nagwag.Devices.Service.Guards;

/// <summary>
/// Keeps every request out until the service has checked where it really listens. Until it is opened it answers
/// 503 with no body, and a service refused at that check never opens it.
/// </summary>
/// <remarks>
/// A gate with a fail-safe default: it starts closed and can only be opened, so a start that fails, or never reaches
/// the check, serves nothing. It is the first middleware the service adds, so whatever is mapped behind it is shut
/// too. It doesn't stop the server opening its socket, only a request getting past.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
internal sealed class StartupGate : IMiddleware
{
    private bool _open;

    /// <summary>Lets every request through from now on. Only the service opens it, once its check has passed.</summary>
    internal void Open() => Volatile.Write(ref _open, true);

    /// <summary>Passes the request on once the gate is open, and answers 503 until then.</summary>
    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // The gate is opened on the thread that started the service and read on each request's, so the read is
        // volatile, to see the open at once.
        if (Volatile.Read(ref _open))
            return next(context);

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return Task.CompletedTask;
    }
}
