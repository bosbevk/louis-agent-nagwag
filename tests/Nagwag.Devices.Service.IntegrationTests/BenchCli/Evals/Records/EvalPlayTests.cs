using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Records;

/// <summary>What a play is made of.</summary>
[Category("Integration")]
public class EvalPlayTests
{
    /// <summary>
    /// A turn that nothing is known of would drop out of the count unseen, so a play that lacks one is refused.
    /// </summary>
    [Test]
    public void ATurnThatIsMissing_IsRefused() =>
        Assert.That(() => EvalPlay.Of(MoveNineLeft.Conversation, []),
            Throws.ArgumentException.With.Property("ParamName").EqualTo("played"));
}
