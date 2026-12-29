using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Testing.Eye;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake;

/// <summary>What each test of the woken AI needs: its settings, a movement, and what the model writes.</summary>
internal static class AwakeStage
{
    /// <summary>What follows its words when a photo is offered.</summary>
    public const string Offer = "Want to see it?";

    /// <summary>The tokens of one request, so few that a whole turn costs next to nothing.</summary>
    public static readonly UsageDetails Small = new() { InputTokenCount = 100, OutputTokenCount = 10 };

    /// <summary>The settings that have it woken, and let a picture go to a model or not.</summary>
    public static Dictionary<string, string?> Switches(bool goToTheAi = true) => new()
    {
        [LookSwitch.Setting] = "true",
        [PictureConsent.Setting] = goToTheAi ? "true" : "false",
        // These tests script one look for each movement, and the radar's yes holds for some seconds after it. So no
        // look follows by itself here; that it does has its own tests in the pack.
        // Nine minutes, since a visit of ten has to last a minute longer than that.
        ["Awake:NextLookAfter"] = "00:09:00"
    };

    /// <summary>Has both sensors notice somebody who came just now.</summary>
    public static async Task MoveAsync(PretendEye eye)
    {
        eye.Presence.Sense(Reading(someone: false));
        // Only after two asks was a no surely heard.
        await PassAsksAsync(eye, 2);
        eye.Presence.Sense(Reading(someone: true));
        await PassAsksAsync(eye, 2);
        eye.Presence.Sense(Reading(someone: false));
    }

    /// <summary>A call as a model writes it. It has no id: the scripted model gives it one.</summary>
    public static FunctionCallContent Call(string tool, params (string Name, object? Value)[] arguments) =>
        new("", tool, arguments.ToDictionary(argument => argument.Name, argument => argument.Value));

    /// <summary>The end of a turn as a model writes it.</summary>
    public static FunctionCallContent End(string finding, string answer) =>
        Call("Conclude", ("finding", finding), ("answer", answer));
}
