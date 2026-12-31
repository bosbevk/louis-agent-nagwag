using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Holes.Scenes.Matrix;

namespace Nagwag.Bench.Checks.Messages.Scenes;

/// <summary>The words over the tables that set the forms of a scene side by side, or two efforts.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SceneMatrixText
{
    [Description("""
        {Model}, any two forms together: the one that stands first is down, the second across.
        A form with itself is that form alone. "-" was never asked, and "*" is still short of answers.
        """)]
    [Holes(typeof(TrialModelHoles))]
    Heading,

    [Description("Scenes right, of 24")]
    Right,

    [Description("Wrong endings")]
    WrongEndings,

    [Description("Maybe told as sure")]
    MaybeToldAsSure,

    [Description("Words an answer")]
    Words,

    [Description("Seconds an answer")]
    Seconds,

    [Description("Dollars together")]
    Usd,

    [Description("{Model}, the scene as {Form} alone, by how much it thinks first")]
    [Holes(typeof(EffortHeadingHoles))]
    EffortHeading,

    [Description("Answers, of 72")]
    Answers,

    [Description("Tokens out an answer")]
    TokensOut
}
