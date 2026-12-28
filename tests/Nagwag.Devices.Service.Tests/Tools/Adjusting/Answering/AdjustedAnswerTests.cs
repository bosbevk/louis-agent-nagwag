using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Frames.Strip;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;
using Nagwag.Devices.Service.Tools.Adjusting;
using Nagwag.Devices.Service.Tools.Adjusting.Answering;
using Nagwag.Devices.Service.Tools.Adjusting.Reading;

namespace Nagwag.Devices.Service.Tests.Tools.Adjusting.Answering;

/// <summary>
/// The tool for a picture with settings of its own, listed and called over MCP: what its caller reads, what a program
/// reads beside it and what the kept picture's stamp holds all say the same.
/// </summary>
public class AdjustedAnswerTests
{
    private const string Adjusted = "camera_capture_adjusted";
    private const string Ordinary = "camera_capture_frame";
    private const string Automatic = """{"focus":{"mode":"automatic"}}""";

    /// <summary>What every answer here begins with, unless the camera can't turn. No photo here gets a strip.</summary>
    private const string Taken = $"Taken at 2026-12-06T21:30:05Z, facing pan 0 and tilt 0 degrees. {NotPutOn}";

    private const string NotPutOn =
        "The louis-agent Eye strip couldn't be put on this photo. The photo itself is complete.";

    private const string NoProof = "That is no proof that the picture is sharp.";
    private const string WholeAndReal =
        "It shows the whole view. It is 2304 by 1296 pixels, all of them real.";
    private const string ItsOwn =
        "It was taken with settings of its own, so it isn't the camera's usual picture.";

    private static readonly FrameAddress GateCamera = new("gate-camera");
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private FakeTimeProvider _clock = null!;
    private FrameStore _store = null!;
    private CameraStates _states = null!;
    private PretendCamera _camera = null!;

    /// <summary>A pretend camera, its store and its state, on a clock that stands still.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 21, 30, 5, TimeSpan.Zero));
        _store = new FrameStore(FrameLimits.Default, _clock);
        _states = new CameraStates(_clock);
        _camera = new PretendCamera { Clock = _clock };
        _camera.Lens.SetFocusScore(731);
    }

    /// <summary>The store's timer and the state's lease go with them.</summary>
    [TearDown]
    public void TearDown()
    {
        _store.Dispose();
        _states.Dispose();
    }

    /// <summary>
    /// What came of a search is said by the camera's own word, with a distance only when it found one and could say
    /// where. The values always hold where the lens was and the score, and the sentence never holds the score.
    /// </summary>
    [TestCase(FocusResult.Found, 2, $"The camera says it found focus, at about 0.5 m. {NoProof}")]
    [TestCase(FocusResult.Found, 0.1, $"The camera says it found focus, at about 10 m. {NoProof}")]
    [TestCase(FocusResult.Found, 0.09, $"The camera says it found focus, far away. {NoProof}")]
    [TestCase(FocusResult.Found, 0, $"The camera says it found focus, far away. {NoProof}")]
    [TestCase(FocusResult.Found, null,
        $"The camera says it found focus, at a distance that isn't known. {NoProof}")]
    [TestCase(FocusResult.NotFound, 3,
        "The camera looked for focus and found none in time, so the picture may be blurred.")]
    [TestCase(FocusResult.NotSaid, null, "What came of the focus isn't known.")]
    public async Task WhatCameOfASearch_IsSaidAlikeInWordsAndValues(
        FocusResult result, double? dioptres, string words)
    {
        _camera.Lens.EndSearches(result, dioptres);
        await using var mcp = await ServedAsync();

        var answer = await CallAsync(mcp.Client, Adjusted, Automatic);

        Assert.That(TextOf(answer), Is.EqualTo($"{Taken} {words} {WholeAndReal} {ItsOwn}"));
        Assert.That(ReplyOf(answer), Is.EqualTo(new FrameReply(_clock.GetUtcNow(), AimAngles.Home, IsAdjusted: true,
            new PictureReading(dioptres, result, 731)
            {
                Framing = new PictureFraming().WorkOutReading(),
                Light = new LightReading(TimeSpan.FromMilliseconds(20), 2)
            },
            StripReply.WithoutStrip(StripOutcome.NotPutOn))));
    }

    /// <summary>A lens that was held says so, and one sent to a distance says the distance.</summary>
    [TestCase("{}", 1, "The lens stayed at its usual place, and the camera didn't look for focus.")]
    [TestCase("""{"focus":{"mode":"held"}}""", 1,
        "The lens stayed at its usual place, and the camera didn't look for focus.")]
    [TestCase("""{"focus":{"mode":"at_distance","lens_dioptres":2.5}}""", 2.5,
        "The lens was sent to focus at about 0.4 m, as asked, and the camera didn't look for focus.")]
    [TestCase("""{"focus":{"mode":"at_distance","lens_dioptres":0}}""", 0,
        "The lens was sent to focus far away, as asked, and the camera didn't look for focus.")]
    public async Task ALensThatDidntSearch_SaysWhereItWas(string call, double dioptres, string words)
    {
        await using var mcp = await ServedAsync();

        var answer = await CallAsync(mcp.Client, Adjusted, call);

        var reading = ReplyOf(answer)!.Reading;
        Assert.That(TextOf(answer), Is.EqualTo($"{Taken} {words} {WholeAndReal} {ItsOwn}"));
        Assert.That((reading.Focus, reading.LensDioptres), Is.EqualTo((FocusResult.Held, (double?)dioptres)));
    }

    /// <summary>
    /// A distance is never the one that was asked for, only the one the camera gave, and what the camera didn't say
    /// isn't known.
    /// </summary>
    [Test]
    public void WhatTheCameraDidntSay_IsNeverWorkedOutFromWhatWasAsked()
    {
        var reading = new PictureReading(null, FocusResult.Held, null);

        Assert.That(AdjustedPictureWords.Describe(reading, new PictureFocus.AtDistance(2.5)), Is.EqualTo(
            "The lens was sent to the distance asked for. Where it really went isn't known. " +
            $"How much of the view it shows isn't known. How many of its pixels are real isn't known. {ItsOwn}"));
    }

    /// <summary>
    /// A part is said in percents of the view, and one shown larger than its real pixels says so, in words and values.
    /// </summary>
    [Test]
    public async Task APartShownLarger_SaysWhatItShows_AndItsRealPixels()
    {
        await using var mcp = await ServedAsync();

        var answer = await CallAsync(mcp.Client, Adjusted,
            """{"picture":{"area":{"left":0.25,"top":0.5,"width":0.1,"height":0.2},"width":800}}""");

        Assert.That(TextOf(answer), Does.EndWith(
            "It shows a part: 10% of the view's width and 20% of its height,\nstarting 25% from the left and 50% " +
            $"from the top. It is 800 by 912 pixels, enlarged from 461 by 526 real ones,\nso it has " +
            $"no more detail than those. {ItsOwn}"));
        Assert.That(ReplyOf(answer)!.Reading.Framing, Is.EqualTo(new FramingReading(
            new ViewArea(0.25, 1292 / 2592d, 461 / 4608d, 526 / 2592d), new PixelSize(461, 526),
            new PixelSize(800, 912))));
    }

    /// <summary>
    /// Every picture of this tool is marked as having settings of its own, whatever was sent, and an ordinary one never
    /// is, by its answer and its stamp alike.
    /// </summary>
    [TestCase(Adjusted, "{}", true)]
    [TestCase(Adjusted, """{"focus":{"mode":"held"}}""", true)]
    [TestCase(Adjusted, Automatic, true)]
    [TestCase(Ordinary, "{}", false)]
    public async Task TheMark_IsTheToolsAlone_InTheAnswerAndTheStamp(string tool, string call, bool isAdjusted)
    {
        await using var mcp = await ServedAsync();

        var answer = await CallAsync(mcp.Client, tool, call);

        Assert.That(GateCamera.TryRead(LinkOf(answer).Uri, out var id), Is.True);
        Assert.That(_store.TryFindStamp(id, out var stamp), Is.True);
        Assert.That(ReplyOf(answer)?.IsAdjusted, Is.EqualTo(isAdjusted));
        Assert.That(stamp!.IsAdjusted, Is.EqualTo(isAdjusted));
        Assert.That(TextOf(answer).Contains(ItsOwn), Is.EqualTo(isAdjusted));
    }

    /// <summary>A camera that can't turn has no angle, in words or values.</summary>
    [Test]
    public async Task ACameraThatCantTurn_SaysNoAngle()
    {
        await using var mcp = await ServedAsync(turns: false);

        var answer = await CallAsync(mcp.Client, Adjusted, "{}");

        Assert.That(TextOf(answer), Does.StartWith("Taken at 2026-12-06T21:30:05Z, by a camera that can't turn. The "));
        Assert.That((ReplyOf(answer) is not null, ReplyOf(answer)?.Aim), Is.EqualTo((true, (AimAngles?)null)));
    }

    /// <summary>
    /// The ordinary tool takes no settings: a focus sent to it changes nothing, and it is the camera's usual picture.
    /// </summary>
    [Test]
    public async Task TheOrdinaryTool_TakesNoSettings()
    {
        await using var mcp = await ServedAsync();

        var answer = await CallAsync(mcp.Client, Ordinary, Automatic);

        Assert.That(TextOf(answer), Is.EqualTo(Taken));
        Assert.That(_camera.Requests.Single(), Is.SameAs(PictureRequest.Usual));
    }

    /// <summary>The tool is listed with its title, the ordinary picture's hints and the reader's own schema.</summary>
    [Test]
    public async Task TheList_ShowsItsHints_AndTheReadersSchema()
    {
        await using var mcp = await ServedAsync();

        var listed = (await mcp.Client.ListToolsAsync()).ToDictionary(tool => tool.Name, tool => tool.ProtocolTool);

        var (adjusted, ordinary) = (listed[Adjusted], listed[Ordinary]);
        Assert.That(adjusted.Title, Is.EqualTo("camera.capture_adjusted"));
        Assert.That(HintsOf(adjusted), Is.EqualTo(HintsOf(ordinary)));
        Assert.That(JsonElement.DeepEquals(adjusted.InputSchema,
            ArgumentForm.CreateSchemaOf<AdjustedPictureArguments>()), Is.True);
    }

    /// <summary>The numbers in the description, which are typed there, are the camera's own limits.</summary>
    [Test]
    public async Task TheDescriptionsNumbers_AreTheCamerasLimits()
    {
        await using var mcp = await ServedAsync();
        var listed = (await mcp.Client.ListToolsAsync()).Single(tool => tool.Name == Adjusted);

        var nearest = PictureLimits.Provisional.Lens.NearestDioptres;
        FormattableString[] limits =
        [
            $"a part at least {PictureLimits.SmallestPartSide} of the view wide and high;",
            $"a width of {PictureLimits.NarrowestPicture} to {PictureLimits.WidestPicture} pixels,",
            $"a multiple of {PictureLimits.BlockSide},",
            $"a height of {PictureLimits.LowestPicture} to {PictureLimits.HighestPicture},",
            $"light from {PictureLimits.LeastEv} to {PictureLimits.MostEv};",
            $"sharpness from {PictureLimits.LeastSharpness} to {PictureLimits.MostSharpness};",
            $"a lens distance from 0 to {nearest} dioptres."
        ];
        var onOneLine = listed.Description.ReplaceLineEndings(" ");
        foreach (var limit in limits)
            Assert.That(onOneLine, Does.Contain(FormattableString.Invariant(limit)));
    }

    /// <summary>
    /// The camera's two picture tools served over the pretend camera, every call let in under the state now.
    /// </summary>
    private Task<InMemoryMcp> ServedAsync(bool turns = true)
    {
        var work = new CameraWork(_states, _clock);
        var tools = new CameraTools(_camera, _store, GateCamera, work, LonePartCalls.Create(), OpenPace.Create(),
            new CameraOptions().CaptureDeadline, turns, PictureRequest.Usual, FrameStripRig.CreateWordless());
        return InMemoryMcp.StartAsync(tools.ServerTools, [], filters: Admitting.Now(_states));
    }

    /// <summary>Calls a tool with these arguments; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> CallAsync(McpClient client, string tool, string arguments)
    {
        var sent = JsonSerializer.Deserialize<Dictionary<string, object?>>(arguments);
        return await client.CallToolAsync(tool, sent).AsTask().WaitAsync(Patience);
    }

    /// <summary>What a listed tool says of what it changes and where it reaches.</summary>
    private static (bool?, bool?, bool?, bool?) HintsOf(Tool tool) =>
        (tool.Annotations?.ReadOnlyHint, tool.Annotations?.DestructiveHint, tool.Annotations?.IdempotentHint,
            tool.Annotations?.OpenWorldHint);

    /// <summary>The one link a picture answers.</summary>
    private static ResourceLinkBlock LinkOf(CallToolResult answer) =>
        answer.Content.OfType<ResourceLinkBlock>().Single();

    /// <summary>What a program reads of the picture.</summary>
    private static FrameReply? ReplyOf(CallToolResult answer) => FrameReply.FindIn(LinkOf(answer).Meta);

    /// <summary>The words of an answer.</summary>
    private static string TextOf(CallToolResult answer) => answer.Content.OfType<TextContentBlock>().Single().Text;
}
