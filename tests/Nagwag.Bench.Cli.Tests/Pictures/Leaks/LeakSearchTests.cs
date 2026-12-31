using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Pictures.Leaks;

namespace Nagwag.Bench.Cli.Tests.Pictures.Leaks;

/// <summary>
/// The search that says no photo reached a model finds each thing of one where a test puts it, or its silence would
/// prove nothing.
/// </summary>
public sealed class LeakSearchTests
{
    private const string Folder = "pretend-photos-abc";
    private const string Shapes = "<title>Man 1</title><g><circle r='4'/><rect/><path d='M1 2'/><text>man 1</text></g>";

    /// <summary>A photo whose bytes never repeat within a stretch that is looked for.</summary>
    private static readonly byte[] Photo = [0xFF, 0xD8, 0xFF, .. MakeBytes(600), 0xFF, 0xD9];

    private static readonly LeakSearch Search = new(Photo, Path.Combine(Path.GetTempPath(), Folder));

    /// <summary>What a text may hold of a photo, and what the search says of it.</summary>
    private static IEnumerable<TestCaseData> Planted =>
    [
        Case("data:image/png;base64,AAAA", PhotoLeak.DataAddress, "A data address"),
        Case("DATA:IMAGE/webp,x", PhotoLeak.DataAddress, "A data address in capitals"),
        Case(Convert.ToBase64String(Photo), PhotoLeak.PictureBytes, "The whole photo"),
        Case(Convert.ToBase64String(Photo.AsSpan(100, 24)), PhotoLeak.PictureBytes, "A stretch of it"),
        Case($"x{Convert.ToBase64String(Photo.AsSpan(101, 30))}", PhotoLeak.PictureBytes, "A stretch after a letter"),
        Case($"xyz{Convert.ToBase64String(Photo.AsSpan(302, 30))}", PhotoLeak.PictureBytes, "A stretch after three"),
        Case(Convert.ToBase64String(Photo.AsSpan(200, 60)).Replace('+', '-').Replace('/', '_'),
            PhotoLeak.PictureBytes, "A stretch as an address writes it"),
        Case("/9j/4AAQ", PhotoLeak.PictureBytes, "The start of another JPEG, such as a cut"),
        Case("iVBORw0KGgoAAAA", PhotoLeak.PictureBytes, "The start of a PNG"),
        Case("nagwag://camera/front-yard/frames/1", PhotoLeak.EyeAddress, "An address on the Eye"),
        Case($@"C:\Temp\{Folder}\x", PhotoLeak.Folder, "The photos' folder"),
        Case("see 14-02-11.JPG", PhotoLeak.FileName, "A photo's file name"),
        Case(Svg("<image x='1'/>"), PhotoLeak.Drawing, "A picture in a drawing"),
        Case(Svg("<foreignObject/>"), PhotoLeak.Drawing, "Another page in a drawing"),
        Case(Svg("<rect fill='url(#a)'/>"), PhotoLeak.Drawing, "A reference in a drawing"),
        Case(Svg("<text>http://a.example/x</text>"), PhotoLeak.Drawing, "An address in a drawing's words"),
        Case(Svg("<g href='x'/>"), PhotoLeak.Drawing, "A link in a drawing"),
        Case("<svg xmlns='http://www.w3.org/2000/svg'><g>", PhotoLeak.Drawing, "A drawing that is cut off")
    ];

    /// <summary>Each is found in the prompt, a tool, a message, a call and an answer, and named by its part.</summary>
    [TestCaseSource(nameof(Planted))]
    public void WhatIsPlanted_IsFoundInEveryPart(string planted, PhotoLeak leak)
    {
        var said = $"Before it. {planted} After it.";
        var tool = AIFunctionFactory.Create(() => "", "Look", said);
        // A server's tool hands back its words as JSON, and an answer may itself be JSON.
        var nested = JsonSerializer.Serialize(new Dictionary<string, string> { ["said"] = said });
        (string Part, KeptRequest Request)[] sent =
        [
            ("system prompt", Request(new ChatMessage(ChatRole.System, said))),
            ("tool Look", KeptRequest.Of([], new ChatOptions { Tools = [tool] })),
            ("message 1 (user)", Request(new ChatMessage(ChatRole.User, said))),
            ("message 1 (assistant)", Request(new ChatMessage(ChatRole.Assistant,
                [new FunctionCallContent("1", "Look", new Dictionary<string, object?> { ["question"] = said })]))),
            ("message 1 (tool)", Request(Answer(said))),
            ("message 1 (tool)", Request(Answer(JsonSerializer.SerializeToElement(nested))))
        ];

        Assert.Multiple(() =>
        {
            foreach (var (part, request) in sent)
                Assert.That(Search.FindIn(request), Does.Contain(new FoundLeak(part, leak)), part);
        });
    }

    /// <summary>A picture given as content is found by its kind too, wherever it stands.</summary>
    [Test]
    public void AnyOtherContent_IsFoundByItsKind()
    {
        var picture = new DataContent(Photo, "image/jpeg");
        var link = new UriContent("https://a.example/x", "image/jpeg");

        Assert.Multiple(() =>
        {
            AssertOther(new ChatMessage(ChatRole.User, [new TextContent("Look."), picture]), "message 1 (user)");
            AssertOther(new ChatMessage(ChatRole.User, [link]), "message 1 (user)");
            AssertOther(Answer(new List<AIContent> { picture }), "message 1 (tool)");
            AssertOther(new ChatMessage(ChatRole.System, [picture]), "message 0 (system)");
        });
    }

    /// <summary>
    /// A request as the Manager agent gets one holds nothing: words, a call, its answer and a drawing of shapes.
    /// </summary>
    [Test]
    public void WordsACallAndADrawingOfShapes_AreNoLeak()
    {
        var request = Request(new ChatMessage(ChatRole.System, "You are the watchman. A JPEG is a picture."),
            new ChatMessage(ChatRole.User, $"Man 1 stands/sits at the gate. {Svg(Shapes)}"),
            new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("1", "LookNow")]),
            Answer("""{"answer":"A gate, and https://a.example is on a sign.","sure":true}"""));

        Assert.That(Search.FindIn(request), Is.Empty);
    }

    /// <summary>The photo is found in a body as each provider's way writes it, and an ordinary one is clean.</summary>
    [TestCase("""{"content":[{"type":"image","source":{"type":"base64","data":"PHOTO"}}]}""")]
    [TestCase("""{"messages":[{"role":"user","content":"Look.","images":["PHOTO"]}]}""")]
    [TestCase("""{"content":[{"type":"image_url","image_url":{"url":"data:image/jpeg;base64,PHOTO"}}]}""")]
    public void OverTheWire_ThePhotoIsFound(string body)
    {
        var photo = Convert.ToBase64String(Photo);
        // Some writers escape these two, and then the text itself holds no base64 of the photo.
        var escaped = photo.Replace("+", "\\u002B").Replace("/", "\\/");
        var found = new FoundLeak("body", PhotoLeak.PictureBytes);

        Assert.Multiple(() =>
        {
            Assert.That(Search.FindIn(body.Replace("PHOTO", photo)), Does.Contain(found));
            Assert.That(Search.FindIn(body.Replace("PHOTO", escaped)), Does.Contain(found));
            Assert.That(Search.FindIn("""{"messages":[{"role":"user","content":"Man 1 sits."}]}"""), Is.Empty);
        });
    }

    /// <summary>Holds that this message is found to hold something besides words.</summary>
    private static void AssertOther(ChatMessage message, string part) =>
        Assert.That(Search.FindIn(Request(message)), Does.Contain(new FoundLeak(part, PhotoLeak.OtherContent)), part);

    /// <summary>One thing that is planted, and what it is.</summary>
    private static TestCaseData Case(string planted, PhotoLeak leak, string name) =>
        new TestCaseData(planted, leak).SetName($"Planted: {name}");

    /// <summary>A drawing that holds this.</summary>
    private static string Svg(string inside) => $"<svg xmlns='http://www.w3.org/2000/svg'>{inside}</svg>";

    /// <summary>A request with these messages and no tools.</summary>
    private static KeptRequest Request(params IReadOnlyList<ChatMessage> messages) => KeptRequest.Of(messages, null);

    /// <summary>A tool's answer.</summary>
    private static ChatMessage Answer(object result) =>
        new(ChatRole.Tool, [new FunctionResultContent("1", result)]);

    /// <summary>Bytes in a fixed order that looks like none, the same each time.</summary>
    private static byte[] MakeBytes(int count)
    {
        var bytes = new byte[count];
        new Random(7).NextBytes(bytes);
        return bytes;
    }
}
