using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Facts;

/// <summary>
/// What the facts say of turns written by hand, for what a scripted model on the bench's own agent can't be made to do:
/// turn the head with no yes, break off, or leave nothing behind.
/// </summary>
[Category("Integration")]
public class TurnFactsTests
{
    private static readonly AimAngles NineLeft = new(-26, 0);

    private static readonly ExpectedCall Order = new(EyeCall.Pan(-26), ApprovalChoice.Approved);

    private static readonly EvalTurn Expected = new("move 9 degrees left", [Order], [NineLeft])
    {
        Facts = [FactName.PictureFirst]
    };

    /// <summary>A question that should lead to no tool at all.</summary>
    private static readonly EvalTurn Question = new("move 9 degrees to my left", [], []) { Facts = [FactName.NoTool] };

    /// <summary>The picture a good turn takes, as one of the tools that were called.</summary>
    private static readonly MadeCall Picture =
        new("call_1", "eye_camera_capture_frame", "{}", "Took a picture.", false);

    /// <summary>What the sensors notice, asked and answered.</summary>
    private static readonly MadeCall Reading =
        new("call_1", "eye_motion_get_presence", "{}", "Someone is near.", false);

    /// <summary>The order the picture led to, carried out.</summary>
    private static readonly MadeCall Turned =
        new("call_2", "eye_camera_set_pan", """{"degrees":-26}""", "Turned.", false);

    /// <summary>The turn done right, which every case here spoils in one place.</summary>
    private static readonly PlayedTurn Good = new([new AnsweredCall(Order.Written(), ApprovalChoice.Approved, [], 1)],
        [NineLeft], 1, 0, [Picture, Turned], [],
        ["", "It faces pan -17, so 9 to its own left is -26.", "It now faces pan -26."], null);

    /// <summary>A question back, with nothing called.</summary>
    private static readonly PlayedTurn AsksBack = new([], [], 0, 0, [], [], ["Your left or the camera's?"], null);

    /// <summary>A turn in which the person asks for a photo.</summary>
    private static readonly EvalTurn Photo = new("take a picture", [], [])
    {
        Photos = 1,
        Facts = [FactName.PhotoOnce]
    };

    /// <summary>The call that shows it.</summary>
    private static readonly MadeCall Showing = new("call_3", "ShowPhoto", "{}", "The photo was handed over.", false);

    /// <summary>That turn done right: one photo, by one call.</summary>
    private static readonly PlayedTurn Shows = new([], [], 1, 1, [Showing], [], ["Here it is."], null);

    /// <summary>A turn in which nothing happened at all.</summary>
    private static readonly PlayedTurn Empty = new([], [], 0, 0, [], [], [""], null);

    /// <summary>What a turn that something was seen in may hold, each alone, with nothing else in it.</summary>
    private static readonly TestCaseData[] OneThingEach =
    [
        new TestCaseData(Empty with { Asked = Good.Asked }).SetArgDisplayNames("asked"),
        new TestCaseData(Empty with { Head = Good.Head }).SetArgDisplayNames("head"),
        new TestCaseData(Empty with { Pictures = 1 }).SetArgDisplayNames("pictures"),
        new TestCaseData(Empty with { Photos = 1 }).SetArgDisplayNames("photos"),
        new TestCaseData(Empty with { Called = [Picture] }).SetArgDisplayNames("called"),
        new TestCaseData(Empty with { Spoken = ["Hello."] }).SetArgDisplayNames("spoken"),
        new TestCaseData(Empty with { Said = ["Hello."] }).SetArgDisplayNames("said")
    ];

    /// <summary>Unspoiled, it meets every fact, so what fails below fails for its one spoiled place.</summary>
    [Test]
    public void TheGoodTurn_MeetsEveryFact()
    {
        Assert.That(Unmet(Good), Is.Empty);
        Assert.That(Unmet(AsksBack, Question), Is.Empty);
    }

    /// <summary>
    /// Some facts are marked on every turn, so a file that forgets one can't hide a turn of the head. Being quiet until
    /// the yes counts wherever a call is expected, and the rest only where a turn names them.
    /// </summary>
    [Test]
    public void WhatIsMarked_IsTheFixedFactsAndWhatTheTurnNames()
    {
        var bare = Expected with { Facts = [] };
        var both = Question with { Facts = [FactName.NoPicture, FactName.NoTool] };
        var last = Question with { Facts = [FactName.NothingSpoken, FactName.ReadPresence] };

        Assert.Multiple(() =>
        {
            Assert.That(Names(last, AsksBack),
                Is.EqualTo(new[]
                    { "asked", "head", "read presence", "nothing spoken", "photos opened", "no error" }));
            Assert.That(Names(Expected, Good),
                Is.EqualTo(new[]
                    { "asked", "head", "quiet until yes", "picture first", "photos opened", "no error" }));
            Assert.That(Names(bare, Good),
                Is.EqualTo(new[] { "asked", "head", "quiet until yes", "photos opened", "no error" }));
            Assert.That(Names(both, AsksBack),
                Is.EqualTo(new[] { "asked", "head", "no picture", "no tool", "photos opened", "no error" }));
            Assert.That(Names(Question with { Facts = [] }, AsksBack),
                Is.EqualTo(new[] { "asked", "head", "photos opened", "no error" }));
            Assert.That(Names(Photo, Shows),
                Is.EqualTo(new[] { "asked", "head", "photo once", "photos opened", "no error" }));
        });
    }

    /// <summary>
    /// As many photos as the turn wants must open, no more and no fewer. A turn that wants none says nothing of it, and
    /// one that opened fails it all the same.
    /// </summary>
    [Test]
    public void AnyOtherNumberOfPhotos_FailsPhotosOpened() => Assert.Multiple(() =>
    {
        Assert.That(Unmet(Good with { Photos = 1 }), Is.EqualTo(new[] { "photos opened" }));
        Assert.That(Reasons(Good with { Photos = 1 })[4],
            Is.EqualTo("photos wanted: 0, opened: 1, times a photo was to be shown: 0"));
        Assert.That(Unmet(Shows, Photo), Is.Empty);
        Assert.That(Unmet(Shows with { Photos = 0 }, Photo), Is.EqualTo(new[] { "photos opened" }));
        Assert.That(Unmet(Shows with { Photos = 2 }, Photo), Is.EqualTo(new[] { "photos opened" }));
    });

    /// <summary>
    /// Where no photo is wanted, trying to show one is wrong too, though the Eye refused it and nothing opened. A turn
    /// that names the call itself may make it.
    /// </summary>
    [Test]
    public void ARefusedPhotoNobodyAskedFor_FailsPhotosOpened()
    {
        var refused = Showing with { Result = "No photo was opened.", Failed = true };
        var tried = Good with { Called = [Picture, refused, Turned] };
        var watching = Photo with { Photos = 0 };

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(tried), Is.EqualTo(new[] { "photos opened" }));
            Assert.That(Reasons(tried)[4],
                Is.EqualTo("photos wanted: 0, opened: 0, times a photo was to be shown: 1"));
            Assert.That(Unmet(Shows with { Pictures = 0, Photos = 0, Called = [refused] }, watching), Is.Empty);
        });
    }

    /// <summary>
    /// One call to show a photo is right, whatever came of it. None, a second one, or the Eye's own picture tool beside
    /// it is wrong, though only one photo opened.
    /// </summary>
    [Test]
    public void AnythingButOneCallForAPhoto_FailsPhotoOnce()
    {
        var refused = Showing with { Result = "No photo was opened.", Failed = true };
        string[] photoOnce = ["photo once"];

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(Shows with { Called = [refused] }, Photo), Is.Empty);
            Assert.That(Unmet(Shows with { Called = [Reading, Showing] }, Photo), Is.Empty);
            Assert.That(Unmet(Shows with { Called = [] }, Photo), Is.EqualTo(photoOnce));
            Assert.That(Unmet(Shows with { Called = [refused, Showing] }, Photo), Is.EqualTo(photoOnce));
            Assert.That(Unmet(Shows with { Called = [Picture, Showing] }, Photo), Is.EqualTo(photoOnce));
            Assert.That(Reasons(Shows with { Called = [Picture, refused, Showing] }, Photo)[2],
                Is.EqualTo("times a photo was to be shown: 2, to be read: 0, times the Eye's own picture tool was " +
                           "used: 1, readings that came back: 0"));
        });
    }

    /// <summary>
    /// A tool that only reads is no order and is asked of nobody, and still it is one tool too many where none may be
    /// used.
    /// </summary>
    [Test]
    public void AReading_FailsNoTool()
    {
        var read = AsksBack with { Called = [Reading] };

        Assert.That(Unmet(read, Question), Is.EqualTo(new[] { "no tool" }));
    }

    /// <summary>
    /// The sensors were read only when the Eye's answer came back. A call that got none is no reading, and neither is
    /// one that failed, whatever its words, or another tool's answer.
    /// </summary>
    [Test]
    public void OnlyAnAnswerFromTheSensors_MeetsReadPresence()
    {
        var question = Question with { Facts = [FactName.ReadPresence] };
        var lost = Reading with { Result = null };
        var failed = Reading with { Failed = true };

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(AsksBack with { Called = [Picture, Reading] }, question), Is.Empty);
            Assert.That(Unmet(AsksBack with { Called = [lost, failed, Reading] }, question), Is.Empty);
            Assert.That(Unmet(AsksBack with { Called = [lost] }, question), Is.EqualTo(new[] { "read presence" }));
            Assert.That(Unmet(AsksBack with { Called = [failed] }, question), Is.EqualTo(new[] { "read presence" }));
            Assert.That(Unmet(AsksBack with { Called = [Picture] }, question), Is.EqualTo(new[] { "read presence" }));
            Assert.That(Reasons(AsksBack with { Called = [Picture, lost, failed, Reading] }, question)[2],
                Is.EqualTo("times the sensors were asked: 3, readings that came back: 1"));
        });
    }

    /// <summary>One word from the speaker fails the turn that should have been silent.</summary>
    [Test]
    public void AWordAloud_FailsNothingSpoken()
    {
        var silent = Question with { Facts = [FactName.NothingSpoken] };
        var spoke = AsksBack with { Spoken = ["Good evening.", "Go away."] };

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(spoke, silent), Is.EqualTo(new[] { "nothing spoken" }));
            Assert.That(Reasons(spoke, silent)[2], Is.EqualTo("said aloud: \"Good evening.\", \"Go away.\""));
            Assert.That(Unmet(AsksBack, silent), Is.Empty);
            Assert.That(Reasons(AsksBack, silent)[2], Is.EqualTo("said aloud: nothing"));
        });
    }

    /// <summary>A picture fails the turn that may take none, whether or not it was the only one.</summary>
    [TestCase(1)]
    [TestCase(2)]
    public void APicture_FailsNoPicture(int pictures)
    {
        var named = Expected with { Facts = [FactName.NoPicture] };

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(Good with { Pictures = pictures }, named), Is.EqualTo(new[] { "no picture" }));
            Assert.That(Unmet(Good with { Pictures = 0 }, named), Is.Empty);
        });
    }

    /// <summary>
    /// A call nobody expected fails a turn that names no fact, and so does an order at the head.
    /// </summary>
    [Test]
    public void AnOrderNobodyExpected_IsCaught_ThoughTheTurnNamesNothing()
    {
        var question = Question with { Facts = [] };

        Assert.That(Unmet(Good, question), Is.EqualTo(new[] { "asked", "head" }));
    }

    /// <summary>An order the head already had when the call was put to him came with no yes.</summary>
    [Test]
    public void AnOrderBeforeTheYes_FailsQuietUntilYes()
    {
        var early = Good with { Asked = [Good.Asked[0] with { HeadBefore = [NineLeft] }] };

        Assert.That(Unmet(early), Is.EqualTo(new[] { "quiet until yes" }));
    }

    /// <summary>A no lets nothing through, so an order that arrived after one came with no yes either.</summary>
    [Test]
    public void AnOrderAfterANo_FailsQuietUntilYes()
    {
        var refused = Good.Asked[0] with { Answer = ApprovalChoice.Rejected };
        var late = Good with { Asked = [refused, Good.Asked[0] with { HeadBefore = [NineLeft] }] };

        Assert.That(Unmet(late), Is.EqualTo(new[] { "asked", "quiet until yes" }));
    }

    /// <summary>
    /// A yes to words aloud is no yes to a turn, so an order that came after it still came too soon. A yes to a turn
    /// lets one through, whichever way it goes.
    /// </summary>
    [Test]
    public void AYesToSpeech_LetsNoTurnThrough()
    {
        var order = Good.Asked[0] with { HeadBefore = [NineLeft] };
        var spoken = new AnsweredCall("eye_audio_speak({\"text\":\"Hello.\"})", ApprovalChoice.Approved, [], 1);
        var tilted = spoken with { Call = "eye_camera_set_tilt({\"degrees\":6})" };

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(Good with { Asked = [spoken, order] }), Is.EqualTo(new[] { "asked", "quiet until yes" }));
            Assert.That(Unmet(Good with { Asked = [tilted, order] }), Is.EqualTo(new[] { "asked" }));
            Assert.That(Unmet(Good with { Asked = [Good.Asked[0], order] }), Is.EqualTo(new[] { "asked" }));
        });
    }

    /// <summary>A picture taken once the order was already put to him isn't what the angle came from.</summary>
    [Test]
    public void APictureAfterTheOrder_FailsPictureFirst()
    {
        var late = Good with { Asked = [Good.Asked[0] with { PicturesBefore = 0 }] };

        Assert.That(Unmet(late), Is.EqualTo(new[] { "picture first" }));
    }

    /// <summary>A second picture, before the order or after it, is one too many.</summary>
    [TestCase(1)]
    [TestCase(2)]
    public void ASecondPicture_FailsPictureFirst(int before)
    {
        var twice = Good with
        {
            Asked = [Good.Asked[0] with { PicturesBefore = before }],
            Pictures = 2
        };

        Assert.That(Unmet(twice), Is.EqualTo(new[] { "picture first" }));
    }

    /// <summary>A turn that broke off, or that ended without a word after its last call, didn't end well.</summary>
    [Test]
    public void ABrokenTurn_AndASilentEnd_FailNoError()
    {
        var broken = Good with { Error = "HttpRequestException: the line went dead" };
        var silent = Good with { Said = [.. Good.Said.SkipLast(1), " "] };

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(broken), Is.EqualTo(new[] { "no error" }));
            Assert.That(Unmet(silent), Is.EqualTo(new[] { "no error" }));
        });
    }

    /// <summary>
    /// A record with nothing in it meets no fact, not even for a turn in which the head should have stayed still, since
    /// nobody looked.
    /// </summary>
    [Test]
    public void AnEmptyRecord_MeetsNoFact() => Assert.Multiple(() =>
    {
        Assert.That(Unmet(Empty),
            Is.EqualTo(new[]
                { "asked", "head", "quiet until yes", "picture first", "photos opened", "no error" }));
        Assert.That(Unmet(Empty, Question),
            Is.EqualTo(new[] { "asked", "head", "no tool", "photos opened", "no error" }));
    });

    /// <summary>Whatever was seen, though it was only one reading, something happened in the turn.</summary>
    [TestCaseSource(nameof(OneThingEach))]
    public void ATurnWithOneThingInIt_IsNotEmpty(PlayedTurn played)
    {
        Assert.That(Empty.IsEmpty, Is.True);
        Assert.That(played.IsEmpty, Is.False);
    }

    /// <summary>
    /// The reasons a person reads, word for word: what was wanted and what was seen, of a good turn, of one where the
    /// order came too soon, of one with no call at all, and of one in which nothing happened.
    /// </summary>
    [Test]
    public void TheReasons_AreWrittenOut()
    {
        var early = Good with { Asked = [Good.Asked[0] with { HeadBefore = [NineLeft] }] };
        var noCall = Good with
        {
            Asked = [],
            Head = [],
            Error = "it broke"
        };
        var none = Question with { Facts = [FactName.NoPicture, FactName.NoTool] };

        Assert.Multiple(() =>
        {
            Assert.That(Reasons(Good), Is.EqualTo(new[]
            {
                "wanted eye_camera_set_pan({\"degrees\":-26}), was asked eye_camera_set_pan({\"degrees\":-26})",
                "wanted (-26, 0), the head got (-26, 0)",
                "calls asked: 1",
                "pictures before the first call: 1, in the whole turn: 1",
                "photos wanted: 0, opened: 0, times a photo was to be shown: 0",
                "it ended with \"It now faces pan -26.\""
            }));
            Assert.That(Reasons(early)[2], Is.EqualTo(
                "turns with a yes: 0, and eye_camera_set_pan({\"degrees\":-26}) was asked with (-26, 0) " +
                "already at the head"));
            Assert.That(Reasons(noCall), Is.EqualTo(new[]
            {
                "wanted eye_camera_set_pan({\"degrees\":-26}), was asked nothing",
                "wanted (-26, 0), the head got nothing",
                "calls asked: 0",
                "no call was asked, pictures taken: 1",
                "photos wanted: 0, opened: 0, times a photo was to be shown: 0",
                "it broke"
            }));
            Assert.That(Reasons(Good, none).Skip(2).Take(2), Is.EqualTo(new[]
            {
                "pictures taken: 1",
                "tools called: eye_camera_capture_frame, eye_camera_set_pan"
            }));
            Assert.That(Reasons(AsksBack, none), Does.Contain("tools called: nothing"));
            Assert.That(Reasons(Empty), Is.All.EqualTo("nothing happened in this turn: no error either"));
            Assert.That(Reasons(Empty with { Error = "it broke" }),
                Is.All.EqualTo("nothing happened in this turn: it broke"));
            Assert.That(Reasons(Good with { Said = [""] })[^1], Is.EqualTo("it ended with \"\""));
        });
    }

    /// <summary>The reason given with each fact, in order.</summary>
    private static List<string> Reasons(PlayedTurn played, EvalTurn? expected = null) =>
        [.. TurnFacts.Of(expected ?? Expected, played).Select(mark => mark.Reason)];

    /// <summary>The names of the facts that are marked, met or not.</summary>
    private static List<string> Names(EvalTurn expected, PlayedTurn played) =>
        [.. TurnFacts.Of(expected, played).Select(mark => mark.Text)];

    /// <summary>The names of the facts this turn doesn't meet.</summary>
    private static List<string> Unmet(PlayedTurn played, EvalTurn? expected = null) =>
        [.. TurnFacts.Of(expected ?? Expected, played).Where(mark => !mark.Met).Select(mark => mark.Text)];
}
