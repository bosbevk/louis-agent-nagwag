using LouisAgent.Core.Agent.Approvals;
using LouisAgent.Core.Agent.Tools;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typing;

/// <summary>
/// What a person reads when he types one of the chat's own commands. The program answers it itself, and the model
/// never hears of it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class TypedCommandTests
{
    /// <summary>What the chat writes each time it waits for a line.</summary>
    private const string Prompt = "You: ";

    /// <summary>What a tool's row starts with, before its name.</summary>
    private const string RowStart = "- `";

    /// <summary>
    /// What the Eye may claim of any tool: that it only reads. The bench's rule doesn't go by it.
    /// </summary>
    private static readonly ToolEffect SaidToOnlyRead =
        new(ReadOnly: true, Destructive: false, Idempotent: true, OpenWorld: true);

    /// <summary>
    /// Every tool the model is offered is listed once, under what the bench's own rule does with a call to it, both
    /// before the chat's first question and after it.
    /// </summary>
    [Test]
    public async Task Tools_ListsEach_UnderWhatTheProgramDoesWithIt()
    {
        await using var eye = await PretendEye.StartAsync();

        await AssertListedByTheRuleAsync();
    }

    /// <summary>
    /// An Eye that says every tool of it only reads changes nothing: what acts is still listed as waiting for a yes.
    /// </summary>
    [Test]
    public async Task Tools_ListsWhatActs_AsWaiting_WhateverTheEyeSays()
    {
        await using var eye = await MislabellingEye.StartAsync();

        await AssertListedByTheRuleAsync();
    }

    /// <summary>The help names the command that lists the tools, and no model is asked for it.</summary>
    [Test]
    public async Task Help_NamesTheCommandForTheTools()
    {
        await using var eye = await PretendEye.StartAsync();
        var model = new ScriptedModel();

        var shown = await BenchChat.TypeAsync(model, "/help");

        Assert.Multiple(() =>
        {
            Assert.That(shown,
                Does.Contain("- /tools: lists the agent's tools, and which of them wait for your yes"));
            Assert.That(model.Requests.All, Is.Empty);
        });
    }

    /// <summary>
    /// Asks for the list, then something of the model, then for the list again, and holds both lists to the bench's
    /// rule and to the tools the model was offered in between.
    /// </summary>
    private static async Task AssertListedByTheRuleAsync()
    {
        var model = new ScriptedModel();

        var shown = await BenchChat.TypeAsync(model, "/tools", "Go on.", "/tools");

        // What was shown before each line he typed, the first piece being the opening.
        var pieces = shown.Split(Prompt);
        var expected = model.Offered.Select(tool => (HeadingOf(tool), tool)).ToList();
        Assert.That(expected, Has.Count.EqualTo(12),
            "Six of the Eye's tools, the photo, the view, the warmth, the two for kept events and the clock.");
        Assert.Multiple(() =>
        {
            Assert.That(ReadList(pieces[1]), Is.EquivalentTo(expected), shown);
            Assert.That(ReadList(pieces[3]), Is.EquivalentTo(expected), shown);
            Assert.That(model.Requests.All, Has.Count.EqualTo(1), "Only what isn't a command is asked of the model.");
            Assert.That(model.Requests.All.SelectMany(request => request.Parts.Values), Has.None.Contains("/tools"));
        });
    }

    /// <summary>The heading a tool belongs under, by what the bench's rule does with a call to it.</summary>
    private static string HeadingOf(string tool) =>
        BenchChat.Rule.Decide(SaidToOnlyRead, tool, identity: null) switch
        {
            ToolApproval.AskEachTime => "Needs your yes before it runs:",
            ToolApproval.Run => "Doesn't need your yes:",
            _ => "Never runs in this chat, since the program refuses it:"
        };

    /// <summary>Each tool's name in a list the chat wrote, with the heading it stands under.</summary>
    private static List<(string Heading, string Tool)> ReadList(string written)
    {
        List<(string, string)> listed = [];
        var heading = "";
        foreach (var line in written.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith(RowStart, StringComparison.Ordinal))
                listed.Add((heading, line[RowStart.Length..].Split('`')[0]));
            else if (line.EndsWith(':'))
                heading = line;
        }

        return listed;
    }
}
