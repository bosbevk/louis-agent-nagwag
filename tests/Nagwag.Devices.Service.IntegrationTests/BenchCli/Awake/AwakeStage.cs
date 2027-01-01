using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Testing.Awake;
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
        ["Awake:NextLookAfter"] = "00:09:00",
        // Their Eye counts the single photos it is asked for, and gives no photo every half second. Those have their
        // own tests, and so has what a person reads of an Eye without them. No other pace takes their place, as none
        // does in the program when such an Eye leaves it with single photos.
        [HalfSecondPhotos] = "false",
        ["Awake:PhotoEvery"] = "00:00:00",
        // Their model answers at once, so they read what its own words come to. That the program is first when it
        // needn't wait has its own test, on the settings the program comes with.
        [WordsWithin] = "00:00:06",
        // A look is one scripted answer, so nobody's hands are asked about unless a test's own settings say so.
        [HandsEvery] = "00:00:00"
    };

    /// <summary>Whether a movement is watched with a photo every half second.</summary>
    public const string HalfSecondPhotos = "Awake:FastPhotos";

    /// <summary>How often somebody's hands are asked about.</summary>
    public const string HandsEvery = "Awake:HandsEvery";

    /// <summary>How long the program waits for the AI's words.</summary>
    public const string WordsWithin = "Awake:WordsWithin";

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

    /// <summary>
    /// Waits until the person has read this many lines, and holds that there is none more. A failure says which lines
    /// there are, since the one that is missing may not be the one that was waited for.
    /// </summary>
    public static async Task UntilLinesAsync(WokenChat woken, int count, string what)
    {
        await UntilAsync(() => woken.Lines.Count >= count, what, TellLines);
        Assert.That(woken.Lines, Has.Count.EqualTo(count), $"{what}. {TellLines()}");

        string TellLines() => $"The lines there are: {string.Join(" | ", woken.Lines)}";
    }

    /// <summary>A call as a model writes it. It has no id: the scripted model gives it one.</summary>
    public static FunctionCallContent Call(string tool, params (string Name, object? Value)[] arguments) =>
        new("", tool, arguments.ToDictionary(argument => argument.Name, argument => argument.Value));

    /// <summary>How the program itself tells of the man in <see cref="OneMan"/>.</summary>
    public const string ManOneIsThere = "Somebody in a black coat is sitting on the left.";

    /// <summary>What the reader answers about a photo of one man, in the short form.</summary>
    /// <param name="does">What he does.</param>
    /// <param name="box">The edges of his place, with commas between; empty when the model gave none.</param>
    /// <param name="like">His number on the list that went along; none when he is on none.</param>
    /// <param name="people">How many people it counted.</param>
    /// <param name="changed">What it says stands open or changed.</param>
    public static string OneMan(string does = "types", string box = "", int? like = null, int people = 1,
        string changed = "")
    {
        var match = like is { } number ? $"\"match\":\"on_the_list\",\"like\":{number}," : "";
        return $$"""
                 {"people":{{people}},"writing_to_you":false,"persons":[{"kind":"man",{{match}}"spot":"left",
                 "box":[{{box}}],"posture":"sitting","does":"{{does}}","holds":"","clothing":"coat",
                 "colour":"black","hat":"none","shoes":"cannot_tell"}],"others":[],"changed":"{{changed}}",
                 "cannot_see":""}
                 """;
    }

    /// <summary>The end of a turn as a model writes it.</summary>
    public static FunctionCallContent End(string finding, string answer) =>
        Call("Conclude", ("finding", finding), ("answer", answer));
}
