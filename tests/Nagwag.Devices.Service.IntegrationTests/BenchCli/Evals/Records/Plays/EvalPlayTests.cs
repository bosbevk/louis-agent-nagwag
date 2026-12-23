using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Records.Plays;

/// <summary>What a play is made of.</summary>
[Category("Integration")]
public class EvalPlayTests
{
    /// <summary>
    /// A turn that nothing is known of would drop out of the count unseen, so a play that lacks one is refused.
    /// </summary>
    [Test]
    public void ATurnThatIsMissing_IsRefused()
    {
        var conversation = new EvalConversation("one-turn", AimAngles.Home, [new EvalTurn("hello", [], [])]);

        Assert.That(() => EvalPlay.Of(conversation, []),
            Throws.ArgumentException.With.Property("ParamName").EqualTo("played"));
    }
}
