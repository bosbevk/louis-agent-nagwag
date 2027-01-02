using LouisAgent.Core.Agent.Toolsets;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Accepting;

namespace Nagwag.Bench.Cli.Tests.Starting.Accepting;

/// <summary>What the person reads when the chat can't use the Eye's tools.</summary>
public sealed class RefusedEyeTests
{
    private const string UnknownVersion =
        "This program doesn't know this Eye's version, so it won't use it until one of the two is updated.";

    private static readonly ToolsetException Refused = new($"No hash in {EyeTools.MovingHashSetting}.");

    /// <summary>An Eye that got no yes is told of in one sentence, also before there is a log.</summary>
    [Test]
    public void AnEyeThatGotNoYes_IsToldInOneSentence()
    {
        var yes = new EyeYes(YesGiver.Neither, new string('d', 64));

        Assert.That(RefusedEye.Describe(Refused, yes, hasNoMotors: false, log: null), Is.EqualTo(UnknownVersion));
    }

    /// <summary>Any other refusal says why, and names the setting this kind of Eye's hash goes in.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public void AnyOtherRefusal_NamesTheSettingForThisKindOfEye(bool hasNoMotors)
    {
        var said = RefusedEye.Describe(Refused, yes: null, hasNoMotors, log: null);

        Assert.That(said, Does.Contain($"dotnet user-secrets set \"{EyeTools.HashSettingFor(hasNoMotors)}\"")
            .And.Contain($"No hash in {EyeTools.HashSettingFor(hasNoMotors)}"));
    }
}
