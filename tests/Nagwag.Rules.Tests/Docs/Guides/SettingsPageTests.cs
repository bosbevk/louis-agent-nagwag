using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Driver;
using Nagwag.Devices.Service.Settings.Connection;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.Speech;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Stills.Fixed;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Rules.Tests.Projects;

namespace Nagwag.Rules.Tests.Docs.Guides;

/// <summary>
/// Keeps the tables of numbers in the settings guide true, the Eye's and the chat's: each row is a setting, with the
/// default its appsettings.json gives it and the two ends the code refuses past, and every range in the code has its
/// row.
/// </summary>
public sealed class SettingsPageTests
{
    private const string Page = "docs/guides/the-settings.md";

    private const string SettingsFile = "src/Nagwag.Devices.Service/appsettings.json";

    private const string ChatsSettingsFile = "src/Nagwag.Bench.Cli/appsettings.json";

    /// <summary>The heading each table stands under.</summary>
    private const string EyesHeading = "## The numbers";

    private const string ChatsHeading = "## The chat's numbers";

    /// <summary>The first cell of the table's own head.</summary>
    private const string TableHead = "| Setting |";

    /// <summary>The projects a setting's range may be kept in.</summary>
    private static readonly string[] Projects =
    [
        "Nagwag.Bench.Cli", "Nagwag.Devices.Contract", "Nagwag.Devices.Drivers", "Nagwag.Devices.Service",
        "Nagwag.Packs.Watch"
    ];

    /// <summary>Each setting with a range, and where the code keeps it. A new one joins with its row.</summary>
    private static readonly Dictionary<string, CodeRange> Ranges = new()
    {
        ["Photos:MaxAge"] = ReadFrom(FrameLimits.MaxAgeRange),
        ["Photos:MaxFrames"] = ReadFrom(FrameLimits.MaxFramesRange),
        ["Photos:MaxBytes"] = ReadFrom(FrameLimits.MaxBytesRange),
        ["Speech:MaxCharacters"] = ReadFrom(SpeechLimits.MaxCharactersRange),
        ["Speech:Deadline"] = ReadFrom(SpeechLimits.DeadlineRange),
        ["Speech:Cooldown"] = ReadFrom(SpeechLimits.CooldownRange),
        ["Speech:VolumePercent"] = ReadFrom(SpeechLimits.VolumePercentRange),
        ["Controller:NewVisitAfter"] = ReadFrom(ControllerOptions.NewVisitAfterRange),
        ["Controller:FailedReadsToTell"] = ReadFrom(ControllerOptions.FailedReadsToTellRange),
        ["Controller:ClearPeriod"] = ReadFrom(ControllerOptions.ClearPeriodRange),
        ["Controller:RecoveryObserveTime"] = ReadFrom(ControllerOptions.RecoveryObserveTimeRange),
        ["Controller:PresenceSamplePeriod"] = ReadFrom(ControllerOptions.PresenceSamplePeriodRange),
        ["Controller:CorroborationWindow"] = ReadFrom(ControllerOptions.CorroborationWindowRange),
        ["Presence:ReadDeadline"] = ReadFrom(PresenceOptions.ReadDeadlineRange),
        ["PresenceSensors:LinesPeriod"] = ReadFrom(PresenceSensorsOptions.LinesPeriodRange),
        ["PresenceSensors:LinkSilenceBound"] = ReadFrom(PresenceSensorsOptions.LinkSilenceBoundRange),
        ["PresenceSensors:FaultsToLatch"] = ReadFrom(PresenceSensorsOptions.FaultsToLatchRange),
        ["PresenceSensors:FaultWindow"] = ReadFrom(PresenceSensorsOptions.FaultWindowRange),
        ["PresenceSensors:ReopenFirstDelay"] = ReadFrom(PresenceSensorsOptions.ReopenFirstDelayRange),
        ["PresenceSensors:ReopenMaxDelay"] = ReadFrom(PresenceSensorsOptions.ReopenMaxDelayRange),
        ["PresenceSensors:UnreadableNoteGap"] = ReadFrom(PresenceSensorsOptions.UnreadableNoteGapRange),
        ["Health:RefreshPeriod"] = ReadFrom(HealthOptions.RefreshPeriodRange),
        ["Health:CheckDeadline"] = ReadFrom(HealthOptions.CheckDeadlineRange),
        ["Retries:BoardFirstWait"] = ReadFrom(RetriesOptions.BoardFirstWaitRange),
        ["Retries:BoardLongestWait"] = ReadFrom(RetriesOptions.BoardLongestWaitRange),
        ["Retries:WorkTriesAgain"] = ReadFrom(RetriesOptions.WorkTriesAgainRange),
        ["Retries:CameraLookPeriod"] = ReadFrom(RetriesOptions.CameraLookPeriodRange),
        ["Retries:LongestPinRelease"] = ReadFrom(RetriesOptions.LongestPinReleaseRange),
        ["Connection:Port"] = ReadFrom(ConnectionOptions.PortRange)
    };

    /// <summary>The same for the chat, whose settings file is its own.</summary>
    private static readonly Dictionary<string, CodeRange> ChatsRanges = new()
    {
        ["PictureReading:OnePicture"] = ReadFrom(ReadingLimits.OnePictureRange),
        ["PictureReading:SeveralPictures"] = ReadFrom(ReadingLimits.SeveralPicturesRange),
        ["PictureReading:PictureBytes"] = ReadFrom(ReadingLimits.PictureBytesRange),
        ["PictureReading:TogetherBytes"] = ReadFrom(ReadingLimits.TogetherBytesRange),
        ["PictureReading:AnswerTokens"] = ReadFrom(ReadingLimits.AnswerTokensRange),
        ["PictureReading:ToldLines"] = ReadFrom(ReadingLimits.ToldLinesRange),
        ["PictureReading:ToldLetters"] = ReadFrom(ReadingLimits.ToldLettersRange),
        ["PictureReading:HeldLines"] = ReadFrom(ReadingLimits.HeldLinesRange),
        ["PictureReading:HeldLetters"] = ReadFrom(ReadingLimits.HeldLettersRange),
        ["PictureReading:FirstSide"] = ReadFrom(ReadingLimits.FirstSideRange),
        ["EyePhotos:Time"] = ReadFrom(PhotoLimits.TimeRange),
        ["EyePhotos:TurnWait"] = ReadFrom(PhotoLimits.TurnWaitRange),
        ["EyePhotos:ReplyBytes"] = ReadFrom(PhotoLimits.ReplyBytesRange),
        ["EyePhotos:SaidLetters"] = ReadFrom(PhotoLimits.SaidLettersRange),
        ["EyeHealth:Patience"] = ReadFrom(EyeHealthLimits.PatienceRange),
        ["EyeHealth:ReplyBytes"] = ReadFrom(EyeHealthLimits.ReplyBytesRange),
        ["EventPhotos:Between"] = ReadFrom(EventPhotoLimits.BetweenRange),
        ["EventPhotos:LookEvery"] = ReadFrom(EventPhotoLimits.LookEveryRange),
        ["EventPhotos:LookFor"] = ReadFrom(EventPhotoLimits.LookForRange),
        ["ChatLines:InHand"] = ReadFrom(LineLimits.StockRange),
        ["ChatLines:LineGap"] = ReadFrom(LineLimits.LineGapRange),
        ["ChatLines:GatherAfter"] = ReadFrom(LineLimits.GatherAfterRange),
        ["ChatLines:SameAgainAfter"] = ReadFrom(LineLimits.HourRange),
        ["Awake:NextLookAfter"] = ReadFrom(WakeLimits.NextLookAfterRange),
        ["Awake:LongestPause"] = ReadFrom(WakeLimits.LongestPauseRange),
        ["Awake:NoLookToldAgainAfter"] = ReadFrom(WakeLimits.NoLookToldAgainAfterRange),
        ["Awake:StillLookingEvery"] = ReadFrom(WakeLimits.StillLookingEveryRange),
        ["Awake:StillTryingEvery"] = ReadFrom(WakeLimits.StillTryingEveryRange),
        ["Awake:VisitOverAfter"] = ReadFrom(WakeLimits.VisitOverAfterRange),
        ["Awake:TurnTime"] = ReadFrom(WakeLimits.TurnTimeRange),
        ["Awake:WordsWithin"] = ReadFrom(WakeLimits.WordsWithinRange),
        ["Awake:FullLookEvery"] = ReadFrom(WakeLimits.FullLookEveryRange),
        ["Awake:SameStepAgainAfter"] = ReadFrom(WakeLimits.SameStepAgainAfterRange),
        ["Awake:HandsEvery"] = ReadFrom(WakeLimits.HandsEveryRange),
        ["Awake:PhotoEvery"] = ReadFrom(WakeLimits.PhotoEveryRange),
        ["Awake:ToolCalls"] = ReadFrom(WakeLimits.ToolCallsRange),
        ["Awake:Looks"] = ReadFrom(WakeLimits.LooksInATurnRange),
        ["Awake:AnswerLetters"] = ReadFrom(WakeLimits.AnswerLettersRange),
        ["Awake:PhotosKept"] = ReadFrom(WakeLimits.PhotosKeptRange),
        ["Awake:PhotoBytes"] = ReadFrom(WakeLimits.PhotoBytesRange),
        ["WarnAtOnce:StaysLongAfter"] = ReadFrom(AtOnceList.StaysLongAfterRange),
        ["WarnAtOnce:NightFrom"] = ReadFrom(AtOnceList.NightFromRange),
        ["WarnAtOnce:NightUntil"] = ReadFrom(AtOnceList.NightUntilRange),
        ["ModelPictures:gemma:PacketPhotos"] = ReadFrom(WakeLimits.PacketPhotosRange),
        ["ModelPictures:gemma:PacketEarlierSide"] = ReadFrom(ReadingLimits.EarlierSideRange),
        ["ModelPictures:gemma:PacketAnswerTokens"] = ReadFrom(WakeLimits.PacketAnswerTokensRange),
        ["Spotter:Threads"] = ReadFrom(SpotterRanges.Threads),
        ["Spotter:Card"] = ReadFrom(SpotterRanges.Card),
        ["Spotter:BoxScore"] = ReadFrom(SpotterRanges.BoxScore),
        ["Spotter:LongestLook"] = ReadFrom(SpotterRanges.LongestLook),
        ["Spotter:LookWaits"] = ReadFrom(SpotLimits.LookWaitsRange),
        ["Spotter:CloseUps"] = ReadFrom(SpotLimits.CloseUpsRange),
        ["Spotter:AnimalStaysFor"] = ReadFrom(FixedAnimalLimits.StaysForRange),
        ["Spotter:AnimalPhotos"] = ReadFrom(FixedAnimalLimits.PhotosRange),
        ["Spotter:AnimalOverlap"] = ReadFrom(FixedAnimalLimits.OverlapRange),
        ["Spotter:AnimalForgottenAfter"] = ReadFrom(FixedAnimalLimits.ForgottenAfterRange),
        ["MaybePerson:SettledAfter"] = ReadFrom(MaybeLimits.SettledAfterRange),
        ["MaybePerson:RecheckEvery"] = ReadFrom(MaybeLimits.RecheckEveryRange),
        ["MaybePerson:ToldAgainAfter"] = ReadFrom(MaybeLimits.ToldAgainAfterRange),
        ["MaybePerson:LinesEvery"] = ReadFrom(MaybeLimits.LinesEveryRange),
        ["ModelPictures:gemma:PacketsAtOnce"] = ReadFrom(WakeLimits.PacketsAtOnceRange),
        ["KeptPhotos:Days"] = ReadFrom(KeptPhotosRanges.Days),
        ["KeptPhotos:Gigabytes"] = ReadFrom(KeptPhotosRanges.Gigabytes),
        ["RememberedPeople:Most"] = ReadFrom(PeopleLimits.MostRange),
        ["EyeLine:EyePort"] = ReadFrom(EyeLineRanges.EyePort),
        ["EyeLine:Patience"] = ReadFrom(EyeLineRanges.Patience),
        ["EyeLine:ConnectTime"] = ReadFrom(EyeLineRanges.ConnectTime),
        ["EyeLine:AliveEvery"] = ReadFrom(EyeLineRanges.AliveEvery),
        ["EyeLine:AliveMisses"] = ReadFrom(EyeLineRanges.AliveMisses),
        ["EyeLine:RetryAfter"] = ReadFrom(EyeLineRanges.RetryAfter),
        ["EyeLine:RetryAtMost"] = ReadFrom(EyeLineRanges.RetryAtMost),
        ["EyeLine:StartRetryAtMost"] = ReadFrom(EyeLineRanges.StartRetryAtMost)
    };

    private static readonly Table EyesTable = new(EyesHeading, SettingsFile, Ranges);

    private static readonly Table ChatsTable = new(ChatsHeading, ChatsSettingsFile, ChatsRanges);

    private string _base = "";

    /// <summary>A temporary folder for a planted copy, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted copy away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>The page's rows are the settings with a range, each as the file and the code have it.</summary>
    [Test]
    public void ThePagesTable_IsTrue() => Assert.That(FindProblems(RepositoryFiles.FindRoot(), EyesTable), Is.Empty);

    /// <summary>The same for the chat's table, under its own heading.</summary>
    [Test]
    public void TheChatsTable_IsTrue() => Assert.That(FindProblems(RepositoryFiles.FindRoot(), ChatsTable), Is.Empty);

    /// <summary>A wrong row of the chat's is named, so its half can't pass by reading nothing.</summary>
    [Test]
    public void ARowOfTheChats_SayingOtherwise_IsNamed()
    {
        Plant(Page, $"""
            {ChatsHeading}

            | Setting | What it says | Default | Allowed |
            |---|---|---|---|
            | `PictureReading:OnePicture` | Its time | `00:00:21` | `00:00:10` to `00:00:30` |
            """);
        Plant(ChatsSettingsFile,
            File.ReadAllText(Path.Combine(RepositoryFiles.FindRoot(), ChatsSettingsFile)));

        Assert.That(FindProblems(_base, ChatsTable), Does.Contain(
            "the page says PictureReading:OnePicture, 00:00:21 by default, 00:00:10 to 00:00:30"));
    }

    /// <summary>A range the code gains is named until it is listed here, and so gets its row.</summary>
    [Test]
    public void EveryRangeInTheCode_IsOneTheTableIsHeldTo()
    {
        var found = FindRangesInCode().ToList();

        var held = Ranges.Values.Concat(ChatsRanges.Values).ToList();
        var unlisted = found.Where(range => held.All(listed => !ReferenceEquals(listed.Range, range.Value)))
            .Select(range => range.Name);

        Assert.Multiple(() =>
        {
            Assert.That(found, Has.Count.GreaterThanOrEqualTo(held.Count));
            Assert.That(unlisted, Is.Empty);
        });
    }

    /// <summary>A copy of the page and the file as they are has nothing wrong with it.</summary>
    [Test]
    public void AnUnchangedCopy_Passes()
    {
        PlantCopy(page => page);

        Assert.That(FindProblems(_base, EyesTable), Is.Empty);
    }

    /// <summary>A default or an end the page says differently is named, beside what the code says.</summary>
    [TestCase("| `00:10:00`", "| `00:05:00`", "00:05:00 by default, 00:01:00 to 01:00:00")]
    [TestCase("to `01:00:00`", "to `02:00:00`", "00:10:00 by default, 00:01:00 to 02:00:00")]
    [TestCase("| `00:01:00`", "| `00:00:30`", "00:10:00 by default, 00:00:30 to 01:00:00")]
    public void ARowSayingOtherwise_IsNamed(string was, string planted, string said)
    {
        // Only in that one row, since another setting may have the same default or end.
        PlantCopy(page => string.Join('\n', page.Split('\n').Select(line =>
            line.StartsWith("| `Photos:MaxAge`", StringComparison.Ordinal)
                ? line.Replace(was, planted, StringComparison.Ordinal)
                : line)));

        Assert.That(FindProblems(_base, EyesTable), Is.EqualTo(new[]
        {
            $"the page says Photos:MaxAge, {said}",
            "the code says Photos:MaxAge, 00:10:00 by default, 00:01:00 to 01:00:00"
        }));
    }

    /// <summary>A name that is no setting is named, and so is the setting left with no row.</summary>
    [Test]
    public void ARowNamingNoSetting_IsNamed()
    {
        PlantCopy(page => page.Replace("| `Photos:MaxFrames`", "| `Photo:MaxFrames`", StringComparison.Ordinal));

        Assert.That(FindProblems(_base, EyesTable), Is.EqualTo(new[]
        {
            "the page says Photo:MaxFrames, 20 by default, 2 to 100",
            "the code says Photos:MaxFrames, 20 by default, 2 to 100"
        }));
    }

    /// <summary>Writes the page, changed as asked, and the settings file as it is, into the planted copy.</summary>
    private void PlantCopy(Func<string, string> change)
    {
        string root = RepositoryFiles.FindRoot();
        Plant(Page, change(File.ReadAllText(Path.Combine(root, Page))));
        Plant(SettingsFile, File.ReadAllText(Path.Combine(root, SettingsFile)));
    }

    /// <summary>Writes a file at this path, from the planted copy's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    /// <summary>Each row of a table that the page and the code don't both have, whichever has it.</summary>
    private static List<string> FindProblems(string root, Table table)
    {
        var said = ReadRows(root, table);
        var held = ReadHeld(root, table);
        return
        [
            .. said.Except(held).Select(row => $"the page says {row.Words()}"),
            .. held.Except(said).Select(row => $"the code says {row.Words()}")
        ];
    }

    /// <summary>The rows of the table under this heading, after its head and the rule below it.</summary>
    private static List<Row> ReadRows(string root, Table table) =>
        File.ReadLines(Path.Combine(root, Page))
            .SkipWhile(line => line != table.Heading)
            .SkipWhile(line => !line.StartsWith(TableHead, StringComparison.Ordinal))
            .Skip(2)
            .TakeWhile(line => line.StartsWith('|'))
            .Select(RowFrom)
            .ToList();

    /// <summary>One row's name, default and ends, each read from the code marks in its cell.</summary>
    private static Row RowFrom(string line)
    {
        // Before the first bar is nothing; then the name, what it says, the default and what is allowed.
        string[] cells = line.Split('|');
        var ends = CodeIn(cells[4]);
        // A default with no code in it says that the file leaves the setting blank.
        return new Row(CodeIn(cells[1])[0], CodeIn(cells[3]).FirstOrDefault(""), ends[0], ends[^1]);
    }

    /// <summary>The words between each pair of backticks in a cell.</summary>
    private static string[] CodeIn(string cell) => cell.Split('`').Where((_, at) => at % 2 == 1).ToArray();

    /// <summary>The row each listed setting should have, from the settings file and the code.</summary>
    private static List<Row> ReadHeld(string root, Table table)
    {
        using var file = File.OpenRead(Path.Combine(root, table.SettingsFile));
        var settings = new ConfigurationBuilder().AddJsonStream(file).Build();
        return table.Ranges
            .Select(listed => new Row(listed.Key, settings[listed.Key], listed.Value.Least, listed.Value.Most))
            .ToList();
    }

    /// <summary>Every range a type of ours keeps, by the type's and the member's names.</summary>
    private static IEnumerable<(string Name, object? Value)> FindRangesInCode() =>
        Projects.SelectMany(project => Assembly.Load(ProjectFile.AssemblyOf(project)).GetTypes())
            .Where(type => !type.ContainsGenericParameters)
            .SelectMany(type => type
                .GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(property => IsARange(property.PropertyType))
                .Select(property => ($"{type.Name}.{property.Name}", property.GetValue(null))));

    /// <summary>Whether this is an allowed range, of whatever kind of value.</summary>
    private static bool IsARange(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(AllowedRange<>);

    /// <summary>A range as the page writes it: the range itself, and its two ends as text.</summary>
    private static CodeRange ReadFrom<T>(AllowedRange<T> range)
        where T : IComparable<T> =>
        new(range,
            string.Create(CultureInfo.InvariantCulture, $"{range.Least}"),
            string.Create(CultureInfo.InvariantCulture, $"{range.Most}"));

    /// <summary>One table of the page: its heading, its settings file and the settings it lists.</summary>
    private sealed record Table(string Heading, string SettingsFile, Dictionary<string, CodeRange> Ranges);

    /// <summary>One range of the code and its ends.</summary>
    private sealed record CodeRange(object Range, string Least, string Most);

    /// <summary>One setting's name, default and ends.</summary>
    private sealed record Row(string Setting, string? Default, string Least, string Most)
    {
        /// <summary>The row in a sentence, for a failure to say.</summary>
        public string Words() => $"{Setting}, {Default} by default, {Least} to {Most}";
    }
}
