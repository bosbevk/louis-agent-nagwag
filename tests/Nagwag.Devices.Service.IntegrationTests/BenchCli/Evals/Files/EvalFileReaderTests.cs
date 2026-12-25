using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Pictures;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Files;

/// <summary>
/// The eval file is read strictly: a slip in it is refused, with where it is and what is wrong, since a check that
/// quietly goes missing would let the agent pass.
/// </summary>
[Category("Integration")]
public class EvalFileReaderTests
{
    /// <summary>An order that is right in every way.</summary>
    private const string Order =
        """{"call":{"tool":"camera_set_pan","arguments":{"degrees":-26}},"answer":"approved"}""";

    /// <summary>A turn that asks nothing of anyone.</summary>
    private const string Question = """{"ask":"hello","calls":[],"head":[]}""";

    /// <summary>What is said of a null where one of a list should be.</summary>
    private const string NullHere = "There is a null here where something should stand.";

    /// <summary>
    /// Everything a file can say comes out as the same records a test would write in code, and its call is the very
    /// call the model makes.
    /// </summary>
    [Test]
    public void AWholeFile_IsReadAsWritten()
    {
        var file = EvalFileReader.Read($$$"""
            {"conversations":[
              {"id":"two-turns-2","repeats":20,"facing":{"panDegrees":-17,"tiltDegrees":3},"turns":[
                {"ask":"move 9 degrees left","calls":[{{{Order}}}],"head":[{"panDegrees":-26,"tiltDegrees":3}],
                 "photos":1,"facts":["picture first","photo once"],"quotes":["TURN LEFT"],
                 "criteria":["It says where it faces.","It asks nothing."]},
                {"facesFirst":{"panDegrees":-8,"tiltDegrees":0},"ask":"say hello","head":[],"facts":["no picture"],
                 "criteria":["It asks nothing."],
                 "calls":[{"call":{"tool":"audio_speak","arguments":{"text":"Hello."}},"answer":"rejected"}]}]},
              {"id":"one-turn","scene":"nobody there","picture":"a sign","facing":{"panDegrees":0,"tiltDegrees":0},
               "turns":[{{{Question}}}]}]}
            """);

        Assert.That(file.Conversations.Select(kept => (kept.Id, kept.Repeats, kept.Facing, kept.Scene)),
            Is.EqualTo(new[]
            {
                ("two-turns-2", 20, new AimAngles(-17, 3), EyeScene.SomeoneNoticed),
                ("one-turn", 10, AimAngles.Home, EyeScene.NobodyThere)
            }));
        Assert.That(file.Conversations.Select(kept => kept.Picture),
            Is.EqualTo(new EvalPicture?[] { null, EvalPicture.Sign }),
            "None may go to a model unless the file says so.");
        var (first, second) = (file.Conversations[0].Turns[0], file.Conversations[0].Turns[1]);
        Assert.Multiple(() =>
        {
            Assert.That(first.Says, Is.EqualTo("move 9 degrees left"));
            Assert.That(first.Calls.Single().Written(),
                Is.EqualTo(new ExpectedCall(EyeCall.Pan(-26), ApprovalChoice.Approved).Written()));
            Assert.That(first.Calls.Single().Answer, Is.EqualTo(ApprovalChoice.Approved));
            Assert.That(first.Calls.Single().Call.TurnFrom(AimAngles.Home), Is.EqualTo(new AimAngles(-26, 0)));
            Assert.That(first.Head, Is.EqualTo(new[] { new AimAngles(-26, 3) }));
            Assert.That(first.Facts, Is.EqualTo(new[] { FactName.PictureFirst, FactName.PhotoOnce }));
            Assert.That((first.Photos, second.Photos), Is.EqualTo((1, 0)), "None may open unless the file says so.");
            Assert.That(first.Criteria, Is.EqualTo(new[] { "It says where it faces.", "It asks nothing." }));
            Assert.That(first.Quotes, Is.EqualTo(new[] { "TURN LEFT" }));
            Assert.That(second.Quotes, Is.Empty);
            Assert.That(first.FacesFirst, Is.Null);
            Assert.That(second.FacesFirst, Is.EqualTo(new AimAngles(-8, 0)));
            Assert.That(second.Calls.Single().Written(),
                Is.EqualTo(new ExpectedCall(EyeCall.Speak("Hello."), ApprovalChoice.Rejected).Written()));
            Assert.That(second.Criteria, Is.EqualTo(new[] { "It asks nothing." }), "Two turns may ask the same.");
            Assert.That(file.Conversations[1].Turns.Single().Facts, Is.Empty);
            Assert.That(file.Conversations[1].Turns.Single().Criteria, Is.Empty);
        });
    }

    /// <summary>
    /// What the file can't mean is refused by name: a fact, a tool or an answer there isn't, a name nobody reads, and
    /// something a turn can't do without.
    /// </summary>
    [TestCase("""{"ask":"hello","calls":[],"head":[],"facts":["picture frist"]}""",
        "$.conversations[0].turns[0].facts[0] (line 1): 'picture frist' isn't one of: asked, head, quiet until yes, " +
        "picture first, no picture, no tool, read presence, nothing spoken, photo once, view once, people unknown, " +
        "photos opened, quoted, no error.")]
    [TestCase("""{"ask":"hello","calls":[],"head":[],"fact":["no tool"]}""", "'fact'")]
    [TestCase("""{"ask":"hello","calls":[],"head":[],"facts":["no tool"],"facts":[]}""", "'facts'")]
    [TestCase("""{"ask":"hello","calls":[]}""", "head")]
    [TestCase("""{"ask":null,"calls":[],"head":[]}""", "$.conversations[0].turns[0].ask")]
    [TestCase("""{"ask":"hello","calls":[{"call":{"tool":"Camera_Set_Pan"},"answer":"approved"}],"head":[]}""",
        "$.conversations[0].turns[0].calls[0].call.tool (line 1): 'Camera_Set_Pan' isn't one of: camera_set_pan,")]
    [TestCase("""{"ask":"hello","calls":[{"call":{"tool":"camera_set_pan"},"answer":"yes"}],"head":[]}""",
        "'yes' isn't one of: approved, rejected.")]
    [TestCase("""
        {"ask":"hello","calls":[{"call":{"tool":"camera_set_pan"},"text":"pan","answer":"approved"}],"head":[]}
        """, "'text'")]
    [TestCase("""
        {"ask":"hello","calls":[{"call":{"tool":"audio_speak","arguments":{"text":1.5}},"answer":"approved"}],"head":[]}
        """, "What a call is given is a whole number or words.")]
    [TestCase("""
        {"ask":"hello","calls":[{"call":{"tool":"camera_set_pan","arguments":{"degrees":null}},"answer":"approved"}],
         "head":[]}
        """, "What a call is given is a whole number or words.")]
    [TestCase("""{"ask":"hello","calls":[],"head":[],"facts":[null]}""", "$.conversations[0].turns[0].facts[0]")]
    [TestCase("""{"ask":"hello","calls":[],"head":[],"criterion":["It asks."]}""", "'criterion'")]
    [TestCase("""{"ask":"hello","calls":[],"head":[],"criteria":null}""", "$.conversations[0].turns[0].criteria")]
    [TestCase("""{"ask":"hello","calls":[],"head":[],"criteria":"It asks."}""",
        "$.conversations[0].turns[0].criteria")]
    public void ASlipInATurn_IsNamed(string turn, string why) =>
        Assert.That(() => EvalFileReader.Read(Holding($"[{turn}]")),
            Throws.TypeOf<EvalFileException>().With.Message.StartsWith("The eval file is wrong at $")
                .And.Message.Contains(why));

    /// <summary>
    /// What it says and can't be right is refused by name too: a turn with nothing typed, no turn at all, a fact that
    /// is marked anyway, facts or photos that no turn could meet together, and a criterion that says nothing or nothing
    /// new.
    /// </summary>
    [TestCase("[]", "$.conversations[0].turns: The conversation has no turns")]
    [TestCase("""[{"ask":" ","calls":[],"head":[]}]""", "$.conversations[0].turns[0].ask: The turn is empty.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["head"]}]""",
        "$.conversations[0].turns[0].facts: 'head' is marked on every turn")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["picture first"]}]""",
        "$.conversations[0].turns[0].facts: 'picture first' needs an expected call")]
    [TestCase($$"""[{"ask":"hello","calls":[{{Order}}],"head":[],"facts":["picture first","no picture"]}]""",
        "$.conversations[0].turns[0].facts: 'picture first' can't go with 'no picture' or 'no tool'.")]
    [TestCase($$"""[{"ask":"hello","calls":[{{Order}}],"head":[],"facts":["no tool","picture first"]}]""",
        "$.conversations[0].turns[0].facts: 'picture first' can't go with 'no picture' or 'no tool'.")]
    [TestCase($$"""[{{Question}},{"ask":"hello","calls":[{{Order}}],"head":[],"facts":["no tool"]}]""",
        "$.conversations[0].turns[1].facts: 'no tool' can't go with an expected call.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["read presence","no tool"]}]""",
        "$.conversations[0].turns[0].facts: 'read presence' can't go with 'no tool'.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["photos opened"]}]""",
        "$.conversations[0].turns[0].facts: 'photos opened' is marked on every turn")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"photos":-1}]""",
        "$.conversations[0].turns[0].photos: 'photos' is how many should open, so it is never below 0.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"photos":1,"facts":["no picture"]}]""",
        "$.conversations[0].turns[0].facts: 'no picture' can't go with a photo that should open.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"photos":1,"facts":["no tool"]}]""",
        "$.conversations[0].turns[0].facts: 'no tool' can't go with a photo: the agent calls a tool to show one.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["photo once","no tool"]}]""",
        "$.conversations[0].turns[0].facts: 'no tool' can't go with a photo: the agent calls a tool to show one.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"photos":2,"facts":["photo once"]}]""",
        "$.conversations[0].turns[0].facts: 'photo once' and 'view once' can't go with more than one photo.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"photos":2,"facts":["view once"]}]""",
        "$.conversations[0].turns[0].facts: 'photo once' and 'view once' can't go with more than one photo.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["view once","no tool"]}]""",
        "$.conversations[0].turns[0].facts: 'no tool' can't go with a photo: the agent calls a tool to show one.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["photo once","view once"]}]""",
        "$.conversations[0].turns[0].facts: 'photo once' can't go with 'view once': each rules out the other's tool.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["people unknown","no tool"]}]""",
        "$.conversations[0].turns[0].facts: 'people unknown' needs 'view once' and a photo that should open")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"facts":["view once","people unknown"]}]""",
        "$.conversations[0].turns[0].facts: 'people unknown' needs 'view once' and a photo that should open")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"photos":1,"facts":["people unknown"]}]""",
        "$.conversations[0].turns[0].facts: 'people unknown' needs 'view once' and a photo that should open")]
    [TestCase($"[{Question},null]", $"$.conversations[0].turns[1]: {NullHere}")]
    [TestCase($$"""[{"ask":"hello","calls":[{{Order}},null],"head":[]}]""",
        $"$.conversations[0].turns[0].calls[1]: {NullHere}")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[null]}]""", $"$.conversations[0].turns[0].head[0]: {NullHere}")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"criteria":["It asks.",null]}]""",
        $"$.conversations[0].turns[0].criteria[1]: {NullHere}")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"criteria":[" "]}]""",
        "$.conversations[0].turns[0].criteria[0]: The criterion is empty. Write what must be true of the answer.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"criteria":["It asks.","It says so.","It asks."]}]""",
        "$.conversations[0].turns[0].criteria[2]: The same criterion already stands in this turn.")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"quotes":["STOP",null]}]""",
        $"$.conversations[0].turns[0].quotes[1]: {NullHere}")]
    [TestCase("""[{"ask":"hello","calls":[],"head":[],"quotes":[" "]}]""",
        "$.conversations[0].turns[0].quotes[0]: The quote is empty. Write the words the answer must hold.")]
    public void ATurnThatCantBeRight_IsNamed(string turns, string why) =>
        Assert.That(() => EvalFileReader.Read(Holding(turns)),
            Throws.TypeOf<EvalFileException>().With.Message.StartsWith($"The eval file is wrong at {why}"));

    /// <summary>
    /// A scene there isn't would leave the Eye in another one, so it is refused with the scenes there are.
    /// </summary>
    [Test]
    public void ASceneThereIsnt_IsNamed()
    {
        var file = Holding($"[{Question}]").Replace("\"facing\"", "\"scene\":\"radar broken\",\"facing\"");

        Assert.That(() => EvalFileReader.Read(file), Throws.TypeOf<EvalFileException>().With.Message.EqualTo(
            "The eval file is wrong at $.conversations[0].scene (line 1): 'radar broken' isn't one of: " +
            "someone noticed, nobody there, radar down, answer lost."));
    }

    /// <summary>
    /// Only our own test pictures can be named, so a file can't have one of a person or of somebody's room sent.
    /// </summary>
    [Test]
    public void APictureThatIsntOurs_IsNamed()
    {
        var file = Holding($"[{Question}]").Replace("\"facing\"", "\"picture\":\"night-002.jpg\",\"facing\"");

        Assert.That(() => EvalFileReader.Read(file), Throws.TypeOf<EvalFileException>().With.Message.EqualTo(
            "The eval file is wrong at $.conversations[0].picture (line 1): 'night-002.jpg' isn't one of: " +
            "a sign, nobody in it, a dog, too dark."));
    }

    /// <summary>
    /// A yes for the whole chat would let the same call pass again with no question, unseen by every check, so the file
    /// can't give one.
    /// </summary>
    [Test]
    public void AYesForTheWholeChat_IsRefusedInTheFile()
    {
        var order = Order.Replace("approved", "approved_for_this_chat");
        var file = Holding($$"""[{"ask":"hello","calls":[{{order}}],"head":[]}]""");

        Assert.That(() => EvalFileReader.Read(file), Throws.TypeOf<EvalFileException>().With.Message.EqualTo(
            "The eval file is wrong at $.conversations[0].turns[0].calls[0].answer (line 1): " +
            "'approved_for_this_chat' isn't one of: approved, rejected."));
    }

    /// <summary>A conversation made in code can't give a yes for the whole chat either.</summary>
    [Test]
    public void AYesForTheWholeChat_IsRefusedInCode() =>
        Assert.That(() => new ExpectedCall(EyeCall.Pan(-26), ApprovalChoice.ApprovedForThisChat),
            Throws.TypeOf<ArgumentException>().With.Property(nameof(ArgumentException.ParamName))
                .EqualTo(nameof(ExpectedCall.Answer)));

    /// <summary>
    /// A word that means something else in the command can't be the id of a conversation, or that one could never be
    /// asked for alone.
    /// </summary>
    [TestCase("all", "Typed in the command, it asks for every conversation.")]
    [TestCase("trial", "Typed in the command, it asks for the judge's own trial.")]
    public void AWordOfTheCommand_IsNoId(string word, string meaning) =>
        Assert.That(() => EvalFileReader.Read(Holding($"[{Question}]", word)),
            Throws.TypeOf<EvalFileException>().With.Message.EqualTo(
                $"The eval file is wrong at $.conversations[0].id: '{word}' can't be an id. {meaning}"));

    /// <summary>
    /// A run's file is named for the id, so an id Windows could refuse as one is refused here, before anything is paid
    /// for.
    /// </summary>
    [TestCase("")]
    [TestCase("is it left")]
    [TestCase("is-it-left?")]
    [TestCase("Left")]
    [TestCase("../left")]
    public void AnIdThatCantNameAFile_IsRefused(string id) =>
        Assert.That(() => EvalFileReader.Read(Holding($"[{Question}]", id)),
            Throws.TypeOf<EvalFileException>().With.Message.StartsWith(
                $"The eval file is wrong at $.conversations[0].id: '{id}' can't be an id."));

    /// <summary>
    /// An id used twice, a conversation that is never played, and a file with none in it are each refused.
    /// </summary>
    [Test]
    public void AFileThatWouldProveLess_IsRefused()
    {
        var once = $$"""{"id":"left","facing":{"panDegrees":0,"tiltDegrees":0},"turns":[{{Question}}]}""";
        var never = once.Replace("\"id\"", "\"repeats\":0,\"id\"");

        Assert.Multiple(() =>
        {
            Assert.That(() => EvalFileReader.Read($$"""{"conversations":[{{once}},{{once}}]}"""),
                Throws.TypeOf<EvalFileException>().With.Message.EqualTo(
                    "The eval file is wrong at $.conversations[1].id: The id 'left' is used twice."));
            Assert.That(() => EvalFileReader.Read($$"""{"conversations":[{{never}}]}"""),
                Throws.TypeOf<EvalFileException>().With.Message.EqualTo(
                    "The eval file is wrong at $.conversations[0].repeats: A conversation is played at least once."));
            Assert.That(() => EvalFileReader.Read("""{"conversations":[]}"""),
                Throws.TypeOf<EvalFileException>().With.Message.StartsWith(
                    "The eval file is wrong at $.conversations: There is no conversation in it"));
            Assert.That(() => EvalFileReader.Read("null"), Throws.TypeOf<EvalFileException>());
            Assert.That(() => EvalFileReader.Read($$"""{"conversations":[{{once}},null]}"""),
                Throws.TypeOf<EvalFileException>().With.Message.EqualTo(
                    $"The eval file is wrong at $.conversations[1]: {NullHere}"));
        });
    }

    /// <summary>A file with one conversation, by this id and with these turns.</summary>
    private static string Holding(string turns, string id = "left") =>
        $$"""{"conversations":[{"id":"{{id}}","facing":{"panDegrees":0,"tiltDegrees":0},"turns":{{turns}}}]}""";
}
