using System.Text;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output.Measured;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output;

/// <summary>
/// The text after a picture gives its time, its lens, its focus and its score, each read on its own by one strict
/// rule. What is missing, bad, there twice or cut off is not said, and never a wrong value.
/// </summary>
public sealed class StillMetadataTests
{
    /// <summary>The line that names the sensor's time.</summary>
    private const string TimeKey = "FrameWallClock";

    /// <summary>The line that names where the lens was.</summary>
    private const string LensKey = "LensPosition";

    /// <summary>The line that names what the focus was doing.</summary>
    private const string StateKey = "AfState";

    /// <summary>The line that names the focus score.</summary>
    private const string ScoreKey = "FocusFoM";

    /// <summary>A search for focus.</summary>
    private static readonly PictureFocus Search = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal);

    /// <summary>The lens sent to 40 cm.</summary>
    private static readonly PictureFocus AtADistance = new PictureFocus.AtDistance(2.5);

    /// <summary>The lens held as always.</summary>
    private static readonly PictureFocus Held = new PictureFocus.Held();

    /// <summary>The moment the measured picture that found focus was taken.</summary>
    private static readonly DateTimeOffset FoundAt =
        new DateTimeOffset(2026, 12, 24, 13, 6, 15, TimeSpan.Zero).AddTicks(3_065_034);

    /// <summary>The moment the measured ordinary picture was taken.</summary>
    private static readonly DateTimeOffset OrdinaryAt =
        new DateTimeOffset(2026, 12, 24, 13, 17, 45, TimeSpan.Zero).AddTicks(417_676);

    /// <summary>The real text after a picture that found focus gives its time, distance, "found" and score.</summary>
    [Test]
    public void TheRealTextOfAFoundFocus_GivesItsTimeItsDistanceFoundAndItsScore() =>
        AssertSays(MeasuredMetadata.Found, Search, FoundAt, 2.663995, FocusResult.Found, 9672);

    /// <summary>The real text after an ordinary picture gives its time, its place, "held" and its score.</summary>
    [Test]
    public void TheRealTextOfAnOrdinaryPicture_GivesItsTimeItsPlaceHeldAndItsScore() =>
        AssertSays(MeasuredMetadata.Ordinary, Held, OrdinaryAt, 1, FocusResult.Held, 5443);

    /// <summary>On a machine that writes a comma in its numbers the utility's dot is still a dot.</summary>
    [Test]
    [SetCulture("de-DE")]
    public void TheRealText_UnderGermanSettings_GivesTheSameValues() =>
        AssertSays(MeasuredMetadata.Found, Search, FoundAt, 2.663995, FocusResult.Found, 9672);

    /// <summary>
    /// The state is read beside what was asked: only a search finds focus or doesn't, and only a lens that wasn't
    /// searching was held.
    /// </summary>
    [TestCaseSource(nameof(StatesBesideWhatWasAsked))]
    public void AState_IsReadBesideWhatWasAsked(PictureFocus asked, string state, FocusResult expected) =>
        AssertSays(FoundWith(StateKey, state), asked, FoundAt, 2.663995, expected, 9672);

    /// <summary>Each state the camera knows, after each kind of picture.</summary>
    private static IEnumerable<TestCaseData> StatesBesideWhatWasAsked()
    {
        yield return StateCase(Search, "0", FocusResult.NotSaid);
        yield return StateCase(Search, "1", FocusResult.NotFound);
        yield return StateCase(Search, "2", FocusResult.Found);
        yield return StateCase(Search, "3", FocusResult.NotFound);
        foreach (var still in new[] { Held, AtADistance })
        {
            yield return StateCase(still, "0", FocusResult.Held);
            yield return StateCase(still, "1", FocusResult.NotSaid);
            yield return StateCase(still, "2", FocusResult.NotSaid);
            yield return StateCase(still, "3", FocusResult.NotSaid);
        }
    }

    /// <summary>A bad lens position is not said, and the time, the focus and the score stay.</summary>
    [TestCase("")]
    [TestCase("nan")]
    [TestCase("-nan")]
    [TestCase("inf")]
    [TestCase("Infinity")]
    [TestCase("-1.000000")]
    [TestCase("+1.000000")]
    [TestCase("2,5")]
    [TestCase("2.5e0")]
    [TestCase(" 2.500000")]
    [TestCase("2.500000 ")]
    [TestCase("2.500000\r")]
    [TestCase("2.5\0\0")]
    [TestCase("[ 2.500000 ]")]
    public void ABadLensPosition_IsNotSaid_AndTheRestStays(string lens) =>
        AssertSays(FoundWith(LensKey, lens), Search, FoundAt, null, FocusResult.Found, 9672);

    /// <summary>A lens position with more digits than any number holds is not said either.</summary>
    [Test]
    public void ALensPositionPastEveryNumber_IsNotSaid_AndTheRestStays() =>
        AssertSays(FoundWith(LensKey, new string('9', 400)), Search, FoundAt, null, FocusResult.Found, 9672);

    /// <summary>A bad state is not said, and the time, the distance and the score stay.</summary>
    [TestCase("")]
    [TestCase("7")]
    [TestCase("-2")]
    [TestCase("+2")]
    [TestCase("02")]
    [TestCase("2.0")]
    [TestCase(" 2")]
    [TestCase("2 ")]
    [TestCase("Focused")]
    public void ABadState_IsNotSaid_AndTheRestStays(string state) =>
        AssertSays(FoundWith(StateKey, state), Search, FoundAt, 2.663995, FocusResult.NotSaid, 9672);

    /// <summary>A bad score is not said, and the time, the distance and the focus stay.</summary>
    [TestCase("")]
    [TestCase("-1")]
    [TestCase("+9672")]
    [TestCase("9672.5")]
    [TestCase("9672 ")]
    [TestCase("96\0\0")]
    [TestCase("1e4")]
    [TestCase("99999999999")]
    public void ABadScore_IsNotSaid_AndTheRestStays(string score) =>
        AssertSays(FoundWith(ScoreKey, score), Search, FoundAt, 2.663995, FocusResult.Found, null);

    /// <summary>A bad time is none, and all the camera says of its lens stays.</summary>
    [TestCase("")]
    [TestCase("junk")]
    [TestCase("-1798117575306503424")]
    [TestCase("1798117575306503424 ")]
    [TestCase("1798117575\0\0")]
    public void ABadTime_IsNone_AndTheRestStays(string time) =>
        AssertSays(FoundWith(TimeKey, time), Search, null, 2.663995, FocusResult.Found, 9672);

    /// <summary>A line that isn't there leaves its own value not said, and the others stay.</summary>
    [TestCase(TimeKey)]
    [TestCase(LensKey)]
    [TestCase(StateKey)]
    [TestCase(ScoreKey)]
    public void AMissingLine_LeavesItsOwnValueNotSaid(string key) =>
        AssertSaysAllBut(key, FoundLines().Where(line => !IsLineOf(key, line)));

    /// <summary>
    /// A line that comes twice, with the same value or another, leaves its own value not said, since nobody can tell
    /// which one is right. That holds when the second one is cut off too.
    /// </summary>
    [Test]
    public void ALineThatComesTwice_LeavesItsOwnValueNotSaid(
        [Values(TimeKey, LensKey, StateKey, ScoreKey)] string key, [Values("same", "other", "cut")] string second)
    {
        string first = FoundLines().Single(line => IsLineOf(key, line));
        var lines = FoundLines().SkipLast(2);
        string[] added = second switch
        {
            "same" => [first, "", ""],
            "other" => [$"{key}=1", "", ""],
            _ => [first]
        };

        AssertSaysAllBut(key, lines.Concat(added));
    }

    /// <summary>
    /// The lens is reported as far as it went, both infinity and nearer than a caller may ask for, since a search is
    /// the camera's own.
    /// </summary>
    [TestCase("0.000000", 0)]
    [TestCase("12.000000", 12)]
    public void ALensAtInfinity_OrNearerThanACallerMayAsk_IsKept(string lens, double expected) =>
        AssertSays(FoundWith(LensKey, lens), Search, FoundAt, expected, FocusResult.Found, 9672);

    /// <summary>
    /// Wherever the text is cut off, each value is the right one or not said, never another number.
    /// </summary>
    [Test]
    public void TextCutOffAnywhere_GivesEachValueRight_OrNotSaid([Values] bool searches)
    {
        byte[] text = searches ? MeasuredMetadata.Found : MeasuredMetadata.Ordinary;
        var asked = searches ? Search : Held;
        var (time, whole) = Read(text, asked);

        Assert.Multiple(() =>
        {
            for (int length = 0; length <= text.Length; length++)
            {
                var (cutTime, cut) = Read(text[..length], asked);
                Assert.That(cutTime, Is.Null.Or.EqualTo(time), $"the time, cut at {length}");
                Assert.That(cut.LensDioptres, Is.Null.Or.EqualTo(whole.LensDioptres), $"the lens, cut at {length}");
                Assert.That(cut.Focus, Is.EqualTo(FocusResult.NotSaid).Or.EqualTo(whole.Focus), $"cut at {length}");
                Assert.That(cut.FocusScore, Is.Null.Or.EqualTo(whole.FocusScore), $"the score, cut at {length}");
            }
        });
    }

    /// <summary>
    /// Each value is read as soon as its own line has ended, and not a byte before, so a cut costs only what it cut.
    /// </summary>
    [TestCase(TimeKey)]
    [TestCase(LensKey)]
    [TestCase(StateKey)]
    [TestCase(ScoreKey)]
    public void AValue_IsReadOnceItsLineHasEnded_AndNotBefore(string key)
    {
        string text = Encoding.ASCII.GetString(MeasuredMetadata.Found);
        int end = text.IndexOf('\n', text.IndexOf($"\n{key}=", StringComparison.Ordinal) + 1);

        Assert.Multiple(() =>
        {
            Assert.That(IsSaid(key, text[..end]), Is.False, "before its line end");
            Assert.That(IsSaid(key, text[..(end + 1)]), Is.True, "after its line end");
        });
    }

    /// <summary>Text that isn't ASCII isn't the utility's, so nothing in it counts.</summary>
    [Test]
    public void TextThatIsNotAscii_SaysNothing() =>
        AssertSays([.. MeasuredMetadata.Found, 0xC3, 0xA9, 0x0A], Search, null, null, FocusResult.NotSaid, null);

    /// <summary>No text at all, as when the utility wrote only the picture, says nothing.</summary>
    [Test]
    public void NoText_SaysNothing() => AssertSays([], Search, null, null, FocusResult.NotSaid, null);

    /// <summary>One state after one kind of picture, named by both.</summary>
    private static TestCaseData StateCase(PictureFocus asked, string state, FocusResult expected) =>
        new TestCaseData(asked, state, expected).SetArgDisplayNames(asked.GetType().Name, state, $"{expected}");

    /// <summary>The time and the reading in this text, after a picture asked for with this focus.</summary>
    private static (DateTimeOffset? Time, PictureReading Reading) Read(byte[] text, PictureFocus asked)
    {
        var metadata = new StillMetadata(text);
        return (metadata.SensorTimeUtc, metadata.ReadingFor(asked));
    }

    /// <summary>Holds that this text says exactly these four values.</summary>
    private static void AssertSays(byte[] text, PictureFocus asked, DateTimeOffset? time, double? lens,
        FocusResult focus, int? score)
    {
        var (readTime, reading) = Read(text, asked);

        Assert.Multiple(() =>
        {
            Assert.That(readTime, Is.EqualTo(time), "the time");
            Assert.That(reading.LensDioptres, Is.EqualTo(lens), "the lens");
            Assert.That(reading.Focus, Is.EqualTo(focus), "the focus");
            Assert.That(reading.FocusScore, Is.EqualTo(score), "the score");
        });
    }

    /// <summary>Holds that these lines, the found ones but for one key, say all but that key's value.</summary>
    private static void AssertSaysAllBut(string key, IEnumerable<string> lines) =>
        AssertSays(TextOf(lines), Search,
            key == TimeKey ? null : FoundAt,
            key == LensKey ? null : 2.663995,
            key == StateKey ? FocusResult.NotSaid : FocusResult.Found,
            key == ScoreKey ? null : 9672);

    /// <summary>Whether this text says the value of this key.</summary>
    private static bool IsSaid(string key, string text)
    {
        var (time, reading) = Read(Encoding.ASCII.GetBytes(text), Search);
        return key switch
        {
            TimeKey => time is not null,
            LensKey => reading.LensDioptres is not null,
            StateKey => reading.Focus != FocusResult.NotSaid,
            _ => reading.FocusScore is not null
        };
    }

    /// <summary>The measured found text with another value on the line of this key.</summary>
    private static byte[] FoundWith(string key, string value) =>
        TextOf(FoundLines().Select(line => IsLineOf(key, line) ? $"{key}={value}" : line));

    /// <summary>The found text's lines, the last two empty: its blank line, and what follows its end.</summary>
    private static string[] FoundLines() => Encoding.ASCII.GetString(MeasuredMetadata.Found).Split('\n');

    /// <summary>Whether this line holds the value of this key.</summary>
    private static bool IsLineOf(string key, string line) => line.StartsWith($"{key}=", StringComparison.Ordinal);

    /// <summary>These lines as the text the utility writes.</summary>
    private static byte[] TextOf(IEnumerable<string> lines) => Encoding.ASCII.GetBytes(string.Join('\n', lines));
}
