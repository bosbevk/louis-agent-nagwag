using System.Net;

namespace Nagwag.Bench.Cli.Launching;

/// <summary>
/// The computer's own proxy for every address but this computer's: a request to a model or a price table here goes
/// straight there.
/// </summary>
/// <remarks>Decorator (Gang of Four) over the proxy .NET reads from the computer's settings.</remarks>
/// <param name="inner">The proxy that answers for every other address.</param>
/// <seealso href="https://learn.microsoft.com/dotnet/api/system.net.http.httpclient.defaultproxy">Microsoft: HttpClient.DefaultProxy</seealso>
internal sealed class LoopbackBypassProxy(IWebProxy inner) : IWebProxy
{
    /// <inheritdoc />
    public ICredentials? Credentials
    {
        get => inner.Credentials;
        set => inner.Credentials = value;
    }

    /// <summary>
    /// Has every web client of the program that names no proxy of its own go by this one. It is called once, before
    /// the first of them is made.
    /// </summary>
    public static void Use() => HttpClient.DefaultProxy = new LoopbackBypassProxy(HttpClient.DefaultProxy);

    /// <inheritdoc />
    public Uri? GetProxy(Uri destination) =>
        BenchComposition.IsThisComputer(destination) ? null : inner.GetProxy(destination);

    /// <inheritdoc />
    public bool IsBypassed(Uri host) => BenchComposition.IsThisComputer(host) || inner.IsBypassed(host);
}
