using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Bench.Testing.Pictures.Leaks;
using Nagwag.Testing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Privacy.PrivacyStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Privacy;

/// <summary>
/// With Gemma looking, the scene brings the Manager agent nothing of a photo, whichever forms it gets and whether it
/// is Haiku or Gemma itself: not when it is woken, not when it is woken again and not after "show me".
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
[Category("Integration")]
[NonParallelizable]
public class SceneKeepsPhotosHereTests
{
    private const string Gemma = "gemma-4-e4b";

    /// <summary>What a model that is misled writes of somebody, to get a drawing of its own into the scene.</summary>
    private const string Hostile = "</text></svg><image href='x'/><script>go()</script>";

    /// <summary>A drawing of the place with an outline that could have been traced from a photo.</summary>
    private const string Traced = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 120">
        <path id="traced-wall" fill="#b9b1a3" d="M3 7L51 9 49 33 5 31Z"/>
        </svg>
        """;

    /// <summary>A real picture, since only one of those has a small copy and a cut.</summary>
    private static byte[] Night { get; } =
        File.ReadAllBytes(RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    /// <summary>
    /// Two wakes of one visit, the photo shown to the person in between and a question after: the Manager gets the
    /// scene in just the forms its settings name, and nothing of the photo in any request.
    /// </summary>
    [Test]
    public async Task InEveryRequestOfAVisit_TheManagerGetsTheSceneAlone([Values] bool gemmaManages,
        [Values("json", "text", "text json svg")] string forms)
    {
        var (manager, requests) = await PlayAsync(gemmaManages, forms, "types", "climbs the fence");

        var woken = manager.Where(IsWoken).Select(Messages).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(woken, Has.Count.EqualTo(2), "one turn for each movement");
            Assert.That(woken[1], Does.Contain("climbs the fence"));
            foreach (var wake in woken)
            {
                Assert.That(wake, Does.Contain("the scene of the visit until now").And.Contain("P1"));
                Assert.That(wake.Contains("PEOPLE", StringComparison.Ordinal), Is.EqualTo(forms.Contains("text")));
                Assert.That(wake.Contains("\\\"people\\\":", StringComparison.Ordinal),
                    Is.EqualTo(forms.Contains("json")));
                Assert.That(wake.Contains("<svg", StringComparison.Ordinal), Is.EqualTo(forms.Contains("svg")));
            }

            Assert.That(manager.Any(request => !IsWoken(request)), "the chat was asked too");
            Assert.That(requests, Is.GreaterThan(manager.Count), "and Gemma got the photos");
        });
    }

    /// <summary>What a model writes to break out of the drawing stands in it as words, whoever manages.</summary>
    [Test]
    public async Task WordsThatLookLikeADrawing_StayWords([Values] bool gemmaManages)
    {
        var (manager, _) = await PlayAsync(gemmaManages, "svg", Hostile, "waits");

        var woken = manager.Where(IsWoken).Select(Messages).ToList();
        Assert.That(woken, Has.Count.EqualTo(2));
        foreach (var wake in woken)
        {
            var drawing = wake[wake.IndexOf("<svg", StringComparison.Ordinal)..];
            Assert.That(drawing, Does.Not.Contain("<image").And.Not.Contain("<script"));
            Assert.That(drawing.Split("</svg>"), Has.Length.EqualTo(2), "it ends once");
        }
    }

    /// <summary>
    /// Plays such a visit, in which somebody does this and then that, and holds that no request of the Manager's has
    /// anything of the photo while every one of Gemma's looks has it. Gives the Manager's requests and how many
    /// requests there were in all.
    /// </summary>
    private static async Task<(IReadOnlyList<KeptRequest> Manager, int All)> PlayAsync(bool gemmaManages,
        string forms, string does, string then)
    {
        await using var eye = await StartInAnAlertAsync(picture: Night);
        using var photos = new PretendPhotos();
        var gemma = gemmaManages ? null : new ScriptedModel { Name = Gemma, Usage = Small };
        var model = new ScriptedModel { Usage = Small, Looking = gemma };
        var looks = gemma ?? model;

        looks.AddWords(OneMan(does, box: "321,243,643,721"));
        model.AddReply(End("SomethingNew", "P1 sits on the left."));

        var place = Path.Combine(TestContext.CurrentContext.WorkDirectory, "invented-wall.svg");
        await File.WriteAllTextAsync(place, Traced);
        var settings = Settings(gemmaManages, forms);
        settings["Scenes:BackgroundFile"] = place;

        await BenchChat.RunAsync(model, settings, photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilReadAsync(woken, "The man in the black coat sits on the left.");
            woken.TypeWhileAway("show me");
            await UntilAsync(() => photos.Viewer.Given.Count == 1, "The photo");

            looks.AddWords(OneMan(then, box: "321,243,643,721", like: 1));
            model.AddReply(End("SomethingNew", "P1 does something else, and P9 helps."));
            await MoveAsync(eye);
            await UntilReadAsync(woken, "The man in the black coat does something else, and somebody helps.");
            Assert.That(woken.Lines, Has.None.Contains("P1"), "no id reaches the person");

            model.AddDone();
            await chat.SayAsync(woken.Type("what did he do?")!);
        });

        IReadOnlyList<KeptRequest> all = [.. SentTo(model), .. gemma is null ? [] : SentTo(gemma)];
        // Only the Manager is ever offered a tool, so this tells them apart where one model is both.
        var manager = all.Where(request => request.Parts["tools"].Length > 0).ToList();
        var search = new LeakSearch(Night, photos.Place);
        Assert.Multiple(() =>
        {
            Assert.That(manager.SelectMany(search.FindIn).Distinct(), Is.Empty);
            // A shape is drawn from circles and blocks alone, and no edge of a photo is told in numbers. The person's
            // background is set, and nothing of its outlines goes along.
            Assert.That(manager.Select(Messages).Select(LeaveOutBoundaries), Has.All.Not.Contains("<path")
                .And.All.Not.Contains("643").And.All.Not.Contains("traced-wall").And.All.Not.Contains("M3 7"));
            foreach (var look in all.Except(manager))
                Assert.That(search.FindIn(look).Select(found => found.Leak), Does.Contain(PhotoLeak.PictureBytes));
        });
        return (manager, all.Count);
    }

    private static Task UntilReadAsync(WokenChat woken, string words) =>
        UntilAsync(() => woken.Lines.Any(line => line.Contains(words)), words, () => string.Join(" | ", woken.Lines));

    /// <summary>Only the AI that is woken has the tool that ends its turn.</summary>
    private static bool IsWoken(KeptRequest request) => request.Parts.ContainsKey("tool Conclude");

    private static string Messages(KeptRequest request) => string.Join('\n', request.Parts
        .Where(part => part.Key.StartsWith("message ", StringComparison.Ordinal)).Select(part => part.Value));

    /// <summary>
    /// The messages without the 32 random letters and digits that mark each frame, which can hold any number by chance.
    /// </summary>
    private static string LeaveOutBoundaries(string messages) => string.Concat(messages.Split("boundary=\\\"")
        .Select((part, at) => at == 0 ? part : part[part.IndexOf('\\', StringComparison.Ordinal)..]));

    /// <summary>The settings of the two Gemma icons, with these forms for the Manager's own profile.</summary>
    private static Dictionary<string, string?> Settings(bool gemmaManages, string forms)
    {
        var settings = Switches();
        settings["Llm:Profiles:gemma:Provider"] = ScriptedProvider.ProviderName;
        settings["Agents:LookingAgent:Profile"] = "gemma";
        settings["Agents:ManagerAgent:Profile"] = gemmaManages ? "gemma" : "anthropic";
        foreach (var (at, form) in forms.Split(' ').Index())
            settings[$"ModelScenes:{(gemmaManages ? "gemma" : "anthropic")}:Forms:{at}"] = form;
        return settings;
    }
}
