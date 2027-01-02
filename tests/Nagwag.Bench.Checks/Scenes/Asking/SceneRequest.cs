using System.Reflection;
using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Config.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Scenes.Written;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Sensing;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Bench.Checks.Scenes.Asking;

/// <summary>What the model is sent for one question: the instructions, the message with the scene, one tool.</summary>
public static class SceneRequest
{
    /// <summary>The most tokens of an answer, its thinking counted in, so that an answer is never left empty.</summary>
    public const int MostTokensOut = 2000;

    private static readonly Lazy<string> Voice = new(WatchmanVoice.Write);

    private static readonly AIFunction EndTool = MakeConclude();

    /// <summary>
    /// How it is asked: with as much thinking as the program asks for when a setting says this, off too, and with the
    /// real tool that ends a turn alone.
    /// </summary>
    public static ChatOptions OptionsWith(ThinkingEffort effort) => new()
    {
        MaxOutputTokens = MostTokensOut,
        Reasoning = new ReasoningOptions
        {
            Effort = new AgentChoice { Effort = effort }.FindReasoning(),
            Output = ReasoningOutput.None
        },
        ToolMode = ChatToolMode.Auto,
        Tools = [EndTool]
    };

    /// <summary>The messages for this question.</summary>
    public static IReadOnlyList<ChatMessage> Write(SceneAsk ask) =>
        [new ChatMessage(ChatRole.System, Voice.Value), new ChatMessage(ChatRole.User, WriteWaking(ask))];

    /// <summary>
    /// The scene in the form that was asked for. Its drawing has the invented yard's background, which the program
    /// leaves out for a model, so an answer that was kept stays comparable.
    /// </summary>
    internal static string WriteScene(SceneAsk ask, WrittenScene written)
    {
        var sheet = new SceneFit(FarmYard.TellTime, SceneLimits.Default).Fit(written.Scene);
        return string.Join("\n\n", ask.Form.Parts.Select(form =>
            form is SceneForm.Svg ? SceneSvg.Write(sheet) : SceneForms.Write(sheet, [form])));
    }

    /// <summary>The words the program wakes the watchman with. The scene comes last and in a frame.</summary>
    private static string WriteWaking(SceneAsk ask)
    {
        var written = WrittenScenes.Of(ask);
        var isNew = written.ToldBefore.Length == 0;
        var moved = new MovedHoles(FarmYard.TellTime(written.Scene.Now),
            MessageText.Format(AwakePromptText.MotionSensor));
        var told = new ToldHoles(FarmYard.TellTime(FarmYard.At(0)), written.ToldBefore);
        var scene = new OutsideText(new OutsideSource(OutsideSourceKind.ToolResult, "the_look"),
            WriteScene(ask, written));
        return string.Join('\n', MessageText.Format(isNew ? AwakePromptText.NewVisit : AwakePromptText.SameVisit),
            MessageText.Format(AwakePromptText.Moved, moved), MessageText.Format(AwakePromptText.Notes),
            isNew
                ? MessageText.Format(AwakePromptText.NothingToldYet)
                : MessageText.Format(AwakePromptText.ToldBefore, told),
            scene.Framed());
    }

    /// <summary>The real tool as the model sees it. Nothing runs it here: its call is only read.</summary>
    private static AIFunction MakeConclude()
    {
        MethodInfo conclude = typeof(EndingTools).GetMethod(nameof(EndingTools.Conclude))!;
        return AIFunctionFactory.Create(conclude, new EndingTools(new AwakeTurn()), new AIFunctionFactoryOptions());
    }
}
