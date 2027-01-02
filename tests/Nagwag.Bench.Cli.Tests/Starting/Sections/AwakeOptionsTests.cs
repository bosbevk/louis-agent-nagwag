using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Sections.Waking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections;

/// <summary>
/// The numbers of the AI that is woken, as a person sets them: each reaches the chat's limits in its range, and stops
/// the start by its name past it.
/// </summary>
public sealed class AwakeOptionsTests
{
    /// <summary>Each setting fills its own limit, and with none of them every limit is its default.</summary>
    [Test]
    public void EachSetting_FillsItsOwnLimit()
    {
        var limits = ChatLimits.ReadFrom(Set(("NextLookAfter", "00:00:30"), ("VisitOverAfter", "00:09:00"),
            ("TurnTime", "00:00:50"), ("ToolCalls", "5"), ("AnswerLetters", "300"),
            ("PhotosKept", "40"), ("PhotoBytes", "67108864"), ("Looks", "3"),
            ("StillTryingEvery", "00:00:30"), ("WordsWithin", "00:00:07"), ("FullLookEvery", "00:00:20"),
            ("SameStepAgainAfter", "00:02:00"), ("PhotoEvery", "00:00:03"), ("ReadVisitActions", "true"),
            ("Thinking", "Low"), ("LongestPause", "00:00:25"), ("HandsEvery", "00:00:40"))).Waking;

        var expected = new WakeLimits(TimeSpan.FromMinutes(9), TimeSpan.FromSeconds(50), 5, 300, 40, 67108864)
        {
            LooksInATurn = 3,
            NextLookAfter = TimeSpan.FromSeconds(30),
            LongestPause = TimeSpan.FromSeconds(25),
            StillTryingEvery = TimeSpan.FromSeconds(30),
            WordsWithin = TimeSpan.FromSeconds(7),
            FullLookEvery = TimeSpan.FromSeconds(20),
            SameStepAgainAfter = TimeSpan.FromMinutes(2),
            HandsEvery = TimeSpan.FromSeconds(40),
            PhotoEvery = TimeSpan.FromSeconds(3),
            ReadVisitActions = true,
            Thinking = ReasoningEffort.Low
        };
        Assert.Multiple(() =>
        {
            Assert.That(limits, Is.EqualTo(expected));
            Assert.That(ChatLimits.ReadFrom(Set()).Waking, Is.EqualTo(WakeLimits.Default));
            Assert.That(WakeLimits.Default.ReadVisitActions, Is.False);
        });
    }

    /// <summary>
    /// A photo every half second is off where no file sets it, and once it is on no other pace asks the same camera.
    /// </summary>
    [Test]
    public void FastPhotos_AreOffWithNoFile_AndAreTheOnlyPaceOnceTheyAreOn()
    {
        var limits = ChatLimits.ReadFrom(Set(("FastPhotos", "true"), ("PhotoEvery", "00:00:03"))).Waking;

        Assert.Multiple(() =>
        {
            Assert.That(WakeLimits.Default.FastPhotos, Is.False);
            Assert.That(limits, Is.EqualTo(WakeLimits.Default with { FastPhotos = true }));
        });
    }

    /// <summary>
    /// The woken Manager's own effort goes over the one for all it does, and changes neither the chat's nor the looks'.
    /// </summary>
    [TestCase("", "", null)]
    [TestCase("low", "", ReasoningEffort.Low)]
    [TestCase("", "high", ReasoningEffort.High)]
    [TestCase("low", "high", ReasoningEffort.Low)]
    public void TheWokenManager_ThinksAsHardAsIsSetForIt(string woken, string always, ReasoningEffort? thinks)
    {
        var written = new Dictionary<string, string?>
        {
            ["Awake:ManagerThinking"] = woken,
            ["Agents:ManagerAgent:Effort"] = always
        };
        var limits = ChatLimits.ReadFrom(new ConfigurationBuilder().AddInMemoryCollection(written).Build());

        Assert.Multiple(() =>
        {
            Assert.That(limits.WokenEffort, Is.EqualTo(thinks));
            Assert.That(limits.ManagerEffort, Is.EqualTo(always.Length > 0 ? ReasoningEffort.High : null));
            Assert.That(limits.Waking.Thinking, Is.EqualTo(WakeLimits.Default.Thinking));
            Assert.That(limits.Reading.Effort, Is.Null);
        });
    }

    /// <summary>
    /// A file from when the program itself held what looking cost still starts it, whatever those three say, and they
    /// change nothing. They are found, so the person can be told. Any other setting nobody has is refused as ever.
    /// </summary>
    [Test]
    public void TheMoneyLimitsOfAnOlderFile_StopNoStart_AndLimitNothing()
    {
        var older = Set(("DayDollars", "500"), ("daylooks", "1"), ("TurnDollars", ""));

        Assert.Multiple(() =>
        {
            Assert.That(AwakeOptions.FindOldLimits(older),
                Is.EqualTo(new[] { "Awake:DayDollars", "Awake:DayLooks", "Awake:TurnDollars" }));
            Assert.That(AwakeOptions.FindOldLimits(Set(("ToolCalls", "5"))), Is.Empty);
            Assert.That(ChatLimits.ReadFrom(older).Waking, Is.EqualTo(WakeLimits.Default));
            Assert.That(Assert.Throws<DamagedSettingsException>(() => ChatLimits.ReadFrom(Set(("Dollars", "1"))))!
                .Message, Does.StartWith("No setting takes Awake:Dollars"));
        });
    }

    /// <summary>A file that still says how long to wait for the person starts it, and is no limit on money.</summary>
    [Test]
    public void AnOlderFilesWaitForThePerson_StopsNoStart()
    {
        var older = Set(("WaitForPerson", "00:04:00"));

        Assert.That(ChatLimits.ReadFrom(older).Waking, Is.EqualTo(WakeLimits.Default));
        Assert.That(AwakeOptions.FindOldLimits(older), Is.Empty);
    }

    /// <summary>
    /// A call that is refused costs no look but is a call all the same, so the defaults leave a turn calls to spare
    /// beside its looks and its end.
    /// </summary>
    [Test]
    public void TheDefaultCalls_LeaveRoomForRefusals()
    {
        var limits = ChatLimits.ReadFrom(Set()).Waking;

        Assert.That(limits.ToolCalls - WakeLimits.LeastCallsFor(limits.LooksInATurn), Is.GreaterThanOrEqualTo(2));
    }

    /// <summary>
    /// No setting lets it be woken, call, say or keep more than the limits in code, nor say too little to tell
    /// what it saw.
    /// </summary>
    [TestCase("ToolCalls", "15")]
    [TestCase("Looks", "0")]
    [TestCase("Looks", "8")]
    [TestCase("AnswerLetters", "601")]
    [TestCase("AnswerLetters", "239")]
    [TestCase("PhotosKept", "201")]
    [TestCase("PhotoBytes", "536870913")]
    [TestCase("TurnTime", "01:00:00")]
    [TestCase("StillTryingEvery", "00:00:09")]
    [TestCase("StillTryingEvery", "00:10:01")]
    [TestCase("LongestPause", "00:01:01")]
    public void PastItsRange_ItStopsTheStart_ByName(string name, string value) =>
        Assert.That(Assert.Throws<DamagedSettingsException>(() => ChatLimits.ReadFrom(Set((name, value))))!.Message,
            Does.StartWith($"Awake:{name} is outside its range"));

    /// <summary>
    /// Looks that a turn has no calls or time for stop the start, with the setting that is too small and the least it
    /// has to be.
    /// </summary>
    [TestCase("7", "ToolCalls", "7", "8")]
    [TestCase("4", "TurnTime", "00:00:44", "00:00:45")]
    public void LooksThatDontFitTheTurn_StopTheStart(string looks, string name, string value, string least)
    {
        var refused = Assert.Throws<DamagedSettingsException>(() =>
            ChatLimits.ReadFrom(Set(("Looks", looks), (name, value))));

        Assert.That(refused!.Message, Does.StartWith($"Awake:{name} leaves no room").And.Contain($"at least {least}."));
    }

    /// <summary>
    /// A slow model may have more time for a picture and for a turn. A turn that is too short for its picture stops the
    /// start, with the least it has to be, since the reading would then never come to an end.
    /// </summary>
    [TestCase("00:01:30", "00:03:00", 4)]
    [TestCase("00:01:30", "00:01:40", 1)]
    [TestCase("00:01:30", "00:01:39", 0)]
    [TestCase("00:00:20", "00:03:00", 4)]
    public void ASlowModelsTime_FitsTheTurn_OrStopsTheStart(string picture, string turn, int looks)
    {
        var settings = Set(("TurnTime", turn));
        settings["PictureReading:OnePicture"] = picture;

        if (looks > 0) Assert.That(ReadLooks(settings), Is.EqualTo(looks));
        else
        {
            Assert.That(Assert.Throws<DamagedSettingsException>(() => ReadLooks(settings))!.Message,
                Does.StartWith("Awake:TurnTime leaves no room for what PictureReading:OnePicture asks")
                    .And.Contain("at least 00:01:40."));
        }
    }

    /// <summary>
    /// A visit has to last a minute longer than the wait for its next look, or it would be over before that look came.
    /// </summary>
    [TestCase("00:02:00", "00:02:00", "00:03:00")]
    [TestCase("00:10:00", "00:10:00", "00:11:00")]
    [TestCase("00:01:00", "00:02:00", null)]
    public void AVisitThatEndsBeforeItsNextLook_StopsTheStart(string next, string over, string? least)
    {
        string? refused = null;
        try
        {
            ChatLimits.ReadFrom(Set(("NextLookAfter", next), ("VisitOverAfter", over)));
        }
        catch (DamagedSettingsException stopped)
        {
            refused = stopped.Message.ReplaceLineEndings(" ");
        }

        Assert.That(refused, Is.EqualTo(least is null
            ? null
            : "Awake:VisitOverAfter leaves no room for what Awake:NextLookAfter asks: with that it has to be at " +
              $"least {least}. Make Awake:VisitOverAfter larger or Awake:NextLookAfter smaller, wherever you " +
              "set them."));
    }

    /// <summary>The fewest and the most looks each fit a turn that has just enough, the end of it counted in.</summary>
    [TestCase("1", "2", "00:00:30")]
    [TestCase("7", "8", "00:01:00")]
    public void LooksThatJustFit_AreTaken(string looks, string calls, string time)
    {
        var limits = ChatLimits.ReadFrom(Set(("Looks", looks), ("ToolCalls", calls), ("TurnTime", time))).Waking;

        Assert.That($"{limits.LooksInATurn}", Is.EqualTo(looks));
    }

    /// <summary>
    /// A person's own number for something else never stops the start: with no looks of their own the turn has as many
    /// as fit, and four at most. The shipped file's model gives places as well, whose time counts too.
    /// </summary>
    [TestCase("ToolCalls", "2", 1, 1)]
    [TestCase("ToolCalls", "4", 3, 3)]
    [TestCase("ToolCalls", "14", 4, 4)]
    [TestCase("TurnTime", "00:00:30", 1, 1)]
    [TestCase("TurnTime", "00:00:44", 2, 1)]
    [TestCase("TurnTime", "00:00:50", 4, 3)]
    [TestCase("TurnTime", "00:00:55", 4, 4)]
    public void WithNoLooksOfTheirOwn_TheMostThatFitAreTaken(string name, string value, int looks, int withPlaces)
    {
        var shipped = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(new Dictionary<string, string?> { [$"Awake:{name}"] = value })
            .Build();

        Assert.Multiple(() =>
        {
            Assert.That(ReadLooks(Set((name, value))), Is.EqualTo(looks));
            Assert.That(ReadLooks(Set((name, value), ("Looks", ""))), Is.EqualTo(looks), "a blank is none of theirs");
            Assert.That(ReadLooks(shipped), Is.EqualTo(withPlaces), "the shipped file has none of theirs either");
        });
    }

    /// <summary>A word for the thinking that is none of the four stops the start by its name alone.</summary>
    [TestCase("secret")]
    [TestCase("")]
    public void AThinkingNobodyKnows_StopsTheStart_ByName(string word)
    {
        var refused = Assert.Throws<DamagedSettingsException>(() => ChatLimits.ReadFrom(Set(("Thinking", word))));

        Assert.That(refused!.Message, Does.StartWith("Awake:Thinking can't be read").And.Contain("off")
            .And.Contain("high").And.Not.Contain("secret"));
    }

    /// <summary>Looks that are no number stop the start by their name, and what stands there isn't repeated.</summary>
    [Test]
    public void LooksThatAreNoNumber_StopTheStart_ByName() =>
        Assert.That(Assert.Throws<DamagedSettingsException>(() => ReadLooks(Set(("Looks", "secret"))))!.Message,
            Does.StartWith("Awake:Looks can't be read").And.Not.Contain("secret"));

    /// <summary>The looks of a turn with these settings.</summary>
    private static int ReadLooks(IConfiguration settings) => ChatLimits.ReadFrom(settings).Waking.LooksInATurn;

    /// <summary>These settings of the group, and no others.</summary>
    private static IConfiguration Set(params (string Name, string Value)[] settings) => new ConfigurationBuilder()
        .AddInMemoryCollection(settings.ToDictionary(set => $"Awake:{set.Name}", string? (set) => set.Value))
        .Build();
}
