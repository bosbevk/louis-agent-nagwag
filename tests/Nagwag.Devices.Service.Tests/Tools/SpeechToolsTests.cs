using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Speech;
using Nagwag.Devices.Service.Messages.Speech.Holes;
using Nagwag.Devices.Service.Speech;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate.Fakes;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// The speaker's tool, listed and called through a real MCP client on a pretend clock. It says one plain utterance
/// at a time at the device's volume, refuses before the speaker is asked, and cuts off speech past its deadline.
/// </summary>
public class SpeechToolsTests
{
    private const string Speak = "audio_speak";
    private const string Hello = "Hello, this is Nagwag. You are on camera.";

    /// <summary>How long a test waits for what the server does on its own, such as a cancellation arriving.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly SpeechLimits Limits = SpeechLimits.Default;

    private FakeTimeProvider _clock = null!;
    private CameraStates _states = null!;

    /// <summary>A clock that moves only when a test moves it, and the camera's state.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _states = new CameraStates(_clock);
    }

    /// <summary>The state's lease goes with it.</summary>
    [TearDown]
    public void TearDown() => _states.Dispose();

    /// <summary>
    /// An utterance that reaches its tool with no ticket from the gate is the device's own defect: the caller reads
    /// the gate's one fixed failure, the gate logs why, and the speaker never says it.
    /// </summary>
    [Test]
    public async Task AnUtteranceWithNoTicket_IsTheDevicesDefect_AndNothingIsSaid()
    {
        var speaker = new PretendSpeaker();
        using var gate = new TicketLosingGate();
        await using var mcp = await ServedAsync(speaker, gate.Filters);

        var result = await CallAsync(mcp.Client, Hello);

        Assert.Multiple(() =>
        {
            gate.AssertFailedWithNoTicket(DeviceTool.AudioSpeak, result);
            Assert.That(speaker.Said, Is.Empty);
        });
    }

    /// <summary>An utterance let in under a state the camera has since left is refused as stale, not said.</summary>
    [Test]
    public async Task AnUtteranceFromAStateLeft_IsRefused_AndNothingIsSaid()
    {
        var speaker = new PretendSpeaker();
        var inBoot = _states.Ticket;
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        await using var mcp = await ServedAsync(speaker, Admitting.Under(inBoot));

        var result = await CallAsync(mcp.Client, Hello);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(SpeechToolMessage.StateChanged)));
            Assert.That(RefusalNote.FindIn(result.Meta), Is.Null, "speech never carries a code");
            Assert.That(speaker.Said, Is.Empty);
        });
    }

    /// <summary>
    /// The tool is listed under its title: it changes the world outside, destroys nothing, is heard again each time,
    /// and takes the text alone, never a volume.
    /// </summary>
    [Test]
    public async Task AudioSpeak_IsListed_WithItsTitleHintsAndTheTextAlone()
    {
        await using var mcp = await ServedAsync(new PretendSpeaker());

        var tools = await mcp.Client.ListToolsAsync();
        var tool = tools.SingleOrDefault(listed => listed.Name == Speak);

        Assert.That(tool, Is.Not.Null, $"{Speak} isn't listed");
        var hints = tool!.ProtocolTool.Annotations;
        var inputs = tool.ProtocolTool.InputSchema.GetProperty("properties").EnumerateObject()
            .Select(input => input.Name);
        Assert.Multiple(() =>
        {
            Assert.That(tool.ProtocolTool.Title, Is.EqualTo("audio.speak"));
            Assert.That(hints?.ReadOnlyHint, Is.False);
            Assert.That(hints?.DestructiveHint, Is.False);
            Assert.That(hints?.IdempotentHint, Is.False);
            Assert.That(hints?.OpenWorldHint, Is.True);
            Assert.That(inputs, Is.EqualTo(new[] { "text" }));
        });
    }

    /// <summary>A plain utterance reaches the speaker at the device's volume, and the answer says it's said.</summary>
    [Test]
    public async Task APlainUtterance_ReachesTheSpeakerAtSeventy_AndIsSpoken()
    {
        var speaker = new PretendSpeaker();
        await using var mcp = await ServedAsync(speaker);

        var result = await CallAsync(mcp.Client, Hello);

        Assert.Multiple(() =>
        {
            Assert.That(speaker.Said, Is.EqualTo(new[] { new Utterance(Hello, 70) }));
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(SpeechToolMessage.Spoken)));
        });
    }

    /// <summary>A blank text, markup and a control character are each refused with their reason, never said.</summary>
    [TestCase("   ", SpeechToolMessage.Blank)]
    [TestCase("<speak>Hello</speak>", SpeechToolMessage.NotPlain)]
    [TestCase("Hello\nthere", SpeechToolMessage.ControlCharacter)]
    public async Task ATextTheDeviceWontSay_IsRefused_AndTheSpeakerIsNeverAsked(string text, SpeechToolMessage why)
    {
        var speaker = new PretendSpeaker();
        await using var mcp = await ServedAsync(speaker);

        var result = await CallAsync(mcp.Client, text);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(why)));
            Assert.That(speaker.Said, Is.Empty);
        });
    }

    /// <summary>A text of 201 characters is refused, saying how many and the most, and is never said.</summary>
    [Test]
    public async Task ATextTooLong_IsRefused_AndTheSpeakerIsNeverAsked()
    {
        var speaker = new PretendSpeaker();
        await using var mcp = await ServedAsync(speaker);
        var tooLong = new TooLongHoles(201, 200);

        var result = await CallAsync(mcp.Client, new string('a', 201));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(SpeechToolMessage.TooLong, tooLong)));
            Assert.That(speaker.Said, Is.Empty);
        });
    }

    /// <summary>A second utterance while the first plays is refused, and the speaker isn't asked again.</summary>
    [Test]
    public async Task ASecondUtterance_WhileTheFirstPlays_IsRefused()
    {
        var speaker = new HeldSpeaker();
        await using var mcp = await ServedAsync(speaker);
        var first = CallAsync(mcp.Client, Hello);
        await speaker.Speaking.WaitAsync(Patience);

        var second = await CallAsync(mcp.Client, "Please step back.");

        speaker.LetGo();
        await first;
        Assert.Multiple(() =>
        {
            Assert.That(second.IsError, Is.True);
            Assert.That(TextOf(second), Is.EqualTo(MessageText.Template(SpeechToolMessage.Speaking)));
            Assert.That(speaker.Said, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// Past its 15 seconds the speaker's token is cancelled, but the turn holds until it is silent: an utterance is
    /// refused while it plays on, the cut-off answer comes once it stops, then the rest, then the next is said.
    /// </summary>
    [Test]
    public async Task PastTheDeadline_TheSpeakerIsCutOff_AndTheTurnWaitsForSilence()
    {
        var speaker = new HeldSpeaker();
        await using var mcp = await ServedAsync(speaker);
        var first = CallAsync(mcp.Client, Hello);
        await speaker.Speaking.WaitAsync(Patience);

        _clock.Advance(Limits.Deadline - TimeSpan.FromSeconds(1));
        var cancelledEarly = speaker.Cancelled.IsCompleted;
        _clock.Advance(TimeSpan.FromSeconds(1));
        await speaker.Cancelled.WaitAsync(Patience);
        var whilePlayingOn = await CallAsync(mcp.Client, "Please step back.");
        var answeredWhilePlaying = first.IsCompleted;
        speaker.LetGo();
        var cutOff = await first;
        var resting = await CallAsync(mcp.Client, "Please step back.");
        _clock.Advance(Limits.Cooldown);
        var rested = await CallAsync(mcp.Client, "Please step back.");

        var seconds = new CutOffHoles(15);
        Assert.Multiple(() =>
        {
            Assert.That(cancelledEarly, Is.False);
            Assert.That(TextOf(whilePlayingOn), Is.EqualTo(MessageText.Template(SpeechToolMessage.Speaking)));
            Assert.That(answeredWhilePlaying, Is.False);
            Assert.That(cutOff.IsError, Is.True);
            Assert.That(TextOf(cutOff), Is.EqualTo(MessageText.Format(SpeechToolMessage.CutOff, seconds)));
            Assert.That(TextOf(resting), Is.EqualTo(CoolingDown(5)));
            Assert.That(rested.IsError, Is.Not.True);
            Assert.That(TextOf(rested), Is.EqualTo(MessageText.Template(SpeechToolMessage.Spoken)));
        });
    }

    /// <summary>The answer keeps the half second, even where a decimal is written with a comma.</summary>
    [Test]
    [SetCulture("de-DE")]
    public async Task ADeadlineOfSevenAndAHalfSeconds_IsSaidAsItIs()
    {
        var speaker = new HeldSpeaker();
        var limits = Limits with { Deadline = TimeSpan.FromSeconds(7.5) };
        await using var mcp = await ServedAsync(speaker, Admitting.Now(_states), limits);
        var call = CallAsync(mcp.Client, Hello);
        try
        {
            await speaker.Speaking.WaitAsync(Patience);
            _clock.Advance(limits.Deadline);
            await speaker.Cancelled.WaitAsync(Patience);
        }
        finally
        {
            speaker.LetGo();
        }

        var cutOff = await call;
        Assert.That(cutOff.IsError, Is.True);
        Assert.That(TextOf(cutOff), Is.EqualTo(
            "The speaker was cut off after 7.5 seconds, so not all of it was said."));
    }

    /// <summary>
    /// A call its caller cancels cancels the speaker's token, and the turn is freed only once the speaker has
    /// stopped: until then an utterance is refused as speaking, after it as resting.
    /// </summary>
    [Test]
    public async Task ACancelledCall_CancelsTheSpeaker_AndFreesTheTurnOnlyOnceItStops()
    {
        var speaker = new HeldSpeaker();
        await using var mcp = await ServedAsync(speaker);
        using var cancel = new CancellationTokenSource();
        var first = CallAsync(mcp.Client, Hello, cancel.Token);
        await speaker.Speaking.WaitAsync(Patience);

        await cancel.CancelAsync();
        await speaker.Cancelled.WaitAsync(Patience);
        var whilePlayingOn = await CallAsync(mcp.Client, "Please step back.");
        speaker.LetGo();
        var once = await AnswerOnceSilentAsync(mcp.Client, "Please step back.");

        Assert.Multiple(() =>
        {
            Assert.That(async () => await first, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(TextOf(whilePlayingOn), Is.EqualTo(MessageText.Template(SpeechToolMessage.Speaking)));
            Assert.That(TextOf(once), Is.EqualTo(CoolingDown(5)));
        });
    }

    /// <summary>
    /// An utterance under way when the camera leaves the state it was let in under is stopped at the speaker, though
    /// neither its caller nor its deadline cancelled, and the call answers an error.
    /// </summary>
    [Test]
    public async Task AnUtteranceUnderWay_IsStoppedAtTheSpeaker_WhenItsStateEnds()
    {
        var speaker = new HeldSpeaker();
        await using var mcp = await ServedAsync(speaker);
        // Called with no timeout of its own, since the test waits its patience for the stop before it lets go.
        var arguments = new Dictionary<string, object?> { ["text"] = Hello };
        var call = mcp.Client.CallToolAsync(Speak, arguments).AsTask();
        await speaker.Speaking.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        var stopped = await Task.WhenAny(speaker.Cancelled, Task.Delay(Patience)) == speaker.Cancelled;
        speaker.LetGo();
        var result = await call;

        Assert.Multiple(() =>
        {
            Assert.That(stopped, Is.True, "The state ended, and the speaker went on.");
            Assert.That(result.IsError, Is.True);
        });
    }

    /// <summary>
    /// An utterance is an action, like a pan, so one that finished is answered as said even when its state ended
    /// meanwhile, unlike a reading or a picture. Behind the real gate a deaf speaker is let go after the state
    /// changed, and the words were said once.
    /// </summary>
    [Test]
    public async Task AnUtteranceFinishedAfterItsStateEnded_IsAnsweredSpoken_AndSaidOnce()
    {
        var speaker = new HeldSpeaker(deaf: true);
        var gate = await GateOverAsync(speaker);
        await using var mcp = await ServedAsync(speaker, filters => filters.CallToolFilters.Add(gate.Guard));
        var call = CallAsync(mcp.Client, Hello);
        await speaker.Speaking.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        speaker.LetGo();
        var result = await call;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(SpeechToolMessage.Spoken)));
            Assert.That(speaker.Said, Is.EqualTo(new[] { new Utterance(Hello, 70) }));
        });
    }

    /// <summary>
    /// An utterance cut off because its state ended says so in its own words, behind the real gate: it never asks
    /// the caller to ask again, since saying it again would repeat the words that were already spoken.
    /// </summary>
    [Test]
    public async Task AnUtteranceCutOffByItsState_AnswersItsOwnWords_NeverAskAgain()
    {
        var speaker = new HeldSpeaker();
        var gate = await GateOverAsync(speaker);
        await using var mcp = await ServedAsync(speaker, filters => filters.CallToolFilters.Add(gate.Guard));
        var call = CallAsync(mcp.Client, Hello);
        await speaker.Speaking.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        await speaker.Cancelled.WaitAsync(Patience);
        speaker.LetGo();
        var result = await call;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(SpeechToolMessage.CutOffByStateChange)));
            Assert.That(TextOf(result), Is.Not.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
        });
    }

    /// <summary>An utterance in the rest after an ordinary one is refused, saying how long is left.</summary>
    [Test]
    public async Task AnUtteranceInTheRest_AfterAnOrdinaryOne_IsRefused()
    {
        var speaker = new PretendSpeaker();
        await using var mcp = await ServedAsync(speaker);
        await CallAsync(mcp.Client, Hello);
        _clock.Advance(TimeSpan.FromSeconds(2));

        var resting = await CallAsync(mcp.Client, "Please step back.");

        Assert.Multiple(() =>
        {
            Assert.That(resting.IsError, Is.True);
            Assert.That(TextOf(resting), Is.EqualTo(CoolingDown(3)));
            Assert.That(speaker.Said, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// A server with the tool for this speaker, on the test's clock, every call let in under the camera's state now,
    /// and a client connected.
    /// </summary>
    private Task<InMemoryMcp> ServedAsync(ISpeaker speaker) => ServedAsync(speaker, Admitting.Now(_states));

    /// <summary>The same server, its calls let in, or not, by these filters.</summary>
    private Task<InMemoryMcp> ServedAsync(ISpeaker speaker, Action<McpRequestFilters>? filters) =>
        ServedAsync(speaker, filters, Limits);

    /// <summary>The tool and its turn share the limits given to this speaker.</summary>
    private Task<InMemoryMcp> ServedAsync(ISpeaker speaker, Action<McpRequestFilters>? filters, SpeechLimits limits)
    {
        var turn = new SpeechTurn(limits, _clock, _states);
        return InMemoryMcp.StartAsync(
            new SpeechTools(speaker, limits, turn, _clock, LonePartCalls.Create()).ServerTools, [], filters: filters);
    }

    /// <summary>
    /// The real gate in front of the speaker's tool, which it lets in in every state, over a register this speaker
    /// has answered.
    /// </summary>
    private async Task<ToolGate> GateOverAsync(ISpeaker speaker)
    {
        HealthRegister.Source[] parts = [new(speaker, [DevicePart.Speaker])];
        var register = new HealthRegister(DeviceProfile.Camera, parts, NullLogger<HealthRegister>.Instance);
        await register.RefreshAsync(CancellationToken.None);
        var alwaysAllowed = new HashSet<DeviceAction> { DeviceAction.AudioSpeak };
        var leaseBound = Enum.GetValues<DeviceAction>().ToHashSet();
        var permissions = new CallPermissions(alwaysAllowed, leaseBound);
        return new ToolGate(_states, permissions, register, NullLogger<ToolGate>.Instance);
    }

    /// <summary>Asks for an utterance to be said; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> CallAsync(
        McpClient client, string text, CancellationToken cancellationToken = default)
    {
        var arguments = new Dictionary<string, object?> { ["text"] = text };
        return await client.CallToolAsync(Speak, arguments, cancellationToken: cancellationToken).AsTask()
            .WaitAsync(Patience);
    }

    /// <summary>
    /// Asks until the speaker no longer says it is speaking, since the turn is freed on the server's side a moment
    /// after the speaker stops, and answers the first other answer.
    /// </summary>
    private static async Task<CallToolResult> AnswerOnceSilentAsync(McpClient client, string text)
    {
        var speaking = MessageText.Template(SpeechToolMessage.Speaking);
        using var patience = new CancellationTokenSource(Patience);
        while (true)
        {
            var answer = await CallAsync(client, text);
            if (TextOf(answer) != speaking)
                return answer;
            await Task.Delay(TimeSpan.FromMilliseconds(10), patience.Token);
        }
    }

    /// <summary>The refusal that says how many whole seconds of rest are left.</summary>
    private static string CoolingDown(int secondsLeft)
    {
        var left = new CoolingDownHoles(secondsLeft);
        return MessageText.Format(SpeechToolMessage.CoolingDown, left);
    }

    /// <summary>The answer's one line of text.</summary>
    private static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
}
