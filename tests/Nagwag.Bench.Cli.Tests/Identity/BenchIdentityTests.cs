using Nagwag.Bench.Cli.Identity;

namespace Nagwag.Bench.Cli.Tests.Identity;

/// <summary>Who the bench's agent is, as the framework asks it.</summary>
public sealed class BenchIdentityTests
{
    /// <summary>A session that names no voice opens in the bench's own.</summary>
    [Test]
    public void TheBench_OpensInItsOwnVoice()
    {
        var identity = new BenchIdentity();

        Assert.Multiple(() =>
        {
            Assert.That(identity.Name, Is.EqualTo("bench"));
            Assert.That(identity.DefaultVoice, Is.EqualTo("bench/voice"));
        });
    }

    /// <summary>
    /// Two identities hand over the same prompt source, or the second host in a process would be refused at its start.
    /// </summary>
    [Test]
    public void EveryIdentity_SharesOnePromptSource()
    {
        var first = new BenchIdentity();
        var second = new BenchIdentity();

        Assert.That(second.Prompts, Is.SameAs(first.Prompts));
    }
}
