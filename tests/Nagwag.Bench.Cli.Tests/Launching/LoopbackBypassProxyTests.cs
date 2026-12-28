using System.Net;
using Nagwag.Bench.Cli.Launching;

namespace Nagwag.Bench.Cli.Tests.Launching;

/// <summary>
/// This computer's own addresses are asked straight, and every other one as the computer's proxy says.
/// </summary>
public sealed class LoopbackBypassProxyTests
{
    private static readonly Uri Proxy = new("http://proxy.invalid:8080");

    /// <summary>A request to this computer goes by no proxy.</summary>
    [TestCase("http://127.0.0.1:11434/api/chat")]
    [TestCase("http://localhost:11434/api/chat")]
    [TestCase("http://localhost.:11434/api/chat")]
    [TestCase("http://[::1]:11434/api/chat")]
    public void ThisComputer_IsAskedStraight(string address)
    {
        var inner = new WebProxy(Proxy);
        var proxy = new LoopbackBypassProxy(new Everywhere(inner));

        Assert.Multiple(() =>
        {
            Assert.That(proxy.IsBypassed(new Uri(address)), Is.True);
            Assert.That(proxy.GetProxy(new Uri(address)), Is.Null);
        });
    }

    /// <summary>Any other address goes by the computer's proxy, but for those that proxy leaves out itself.</summary>
    [Test]
    public void AnotherAddress_GoesAsTheComputersProxySays()
    {
        var login = new NetworkCredential("a-user", "a-word");
        var inner = new WebProxy(Proxy, BypassOnLocal: false, [@"left-out\.invalid"], login);
        var proxy = new LoopbackBypassProxy(inner);
        var other = new Uri("https://models.invalid/v1");

        Assert.Multiple(() =>
        {
            Assert.That(proxy.IsBypassed(other), Is.False);
            Assert.That(proxy.GetProxy(other), Is.EqualTo(Proxy));
            Assert.That(proxy.IsBypassed(new Uri("https://left-out.invalid/v1")), Is.True);
            Assert.That(proxy.Credentials, Is.SameAs(login));
        });
    }

    /// <summary>A proxy that takes every address, as one set by a variable does.</summary>
    private sealed class Everywhere(WebProxy proxy) : IWebProxy
    {
        public ICredentials? Credentials { get; set; }

        public Uri? GetProxy(Uri destination) => proxy.Address;

        public bool IsBypassed(Uri host) => false;
    }
}
