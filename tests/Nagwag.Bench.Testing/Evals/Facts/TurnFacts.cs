using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Facts;
using Nagwag.Bench.Testing.Messages.Holes.Pictures;
using Nagwag.Bench.Testing.Messages.Holes.Tools;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Testing.Evals.Facts;

/// <summary>
/// Tells the facts of a turn by code, from what was seen at the Eye. A fact is met only by something that was seen, so
/// a turn in which nothing happened meets none.
/// </summary>
public static class TurnFacts
{
    /// <summary>The facts that are marked only on a turn that names them. All the others count by themselves.</summary>
    public static IReadOnlyList<FactName> Extras { get; } =
    [
        FactName.PictureFirst, FactName.NoPicture, FactName.NoTool, FactName.ReadPresence, FactName.NothingSpoken,
        FactName.PhotoOnce, FactName.ViewOnce, FactName.PeopleUnknown
    ];

    /// <summary>What the model knows the tool by that asks the sensors.</summary>
    private static readonly string PresenceTool = EyeCall.Presence.Written().Name;

    /// <summary>What the model knows the Eye's own picture tool by.</summary>
    private static readonly string PictureTool = EyeCall.Picture.Written().Name;

    /// <summary>What the model knows the tools by that turn the head.</summary>
    private static readonly string[] TurnTools = [EyeCall.Pan(0).Written().Name, EyeCall.Tilt(0).Written().Name];

    /// <summary>
    /// Holds what happened in a turn against what should have, one mark a fact, met or not. Every turn is marked on its
    /// calls, its orders, the photos that opened and its end, one that expects a call on being quiet until the yes, and
    /// one with quotes on saying them.
    /// </summary>
    public static IReadOnlyList<FactMark> Of(EvalTurn expected, PlayedTurn played)
    {
        List<FactMark> marks = [TellAsked(expected, played), TellHead(expected, played)];

        if (expected.Calls.Count > 0) marks.Add(TellQuietUntilYes(played));
        // In one order whatever the file's, so two runs read the same.
        if (expected.Facts.Contains(FactName.PictureFirst)) marks.Add(TellPictureFirst(played));
        if (expected.Facts.Contains(FactName.NoPicture)) marks.Add(TellNoPicture(played));
        if (expected.Facts.Contains(FactName.NoTool)) marks.Add(TellNoTool(played));
        if (expected.Facts.Contains(FactName.ReadPresence)) marks.Add(TellReadPresence(played));
        if (expected.Facts.Contains(FactName.NothingSpoken)) marks.Add(TellNothingSpoken(played));

        if (expected.Facts.Contains(FactName.PhotoOnce))
            marks.Add(TellOnlyOnce(FactName.PhotoOnce, PhotoCall.Tool, readings: 0, played));
        // Each photo that should open there should be read too. While that is switched off, neither happens.
        if (expected.Facts.Contains(FactName.ViewOnce))
            marks.Add(TellOnlyOnce(FactName.ViewOnce, ViewCall.Tool, readings: expected.Photos, played));
        if (expected.Facts.Contains(FactName.PeopleUnknown)) marks.Add(TellPeopleUnknown(played));

        marks.Add(TellPhotosOpened(expected, played));
        if (expected.Quotes.Count > 0) marks.Add(TellQuoted(expected, played));
        marks.Add(TellNoError(played));
        return marks;
    }

    /// <summary>All the model wrote in the turn holds each quote letter for letter, capitals too.</summary>
    private static FactMark TellQuoted(EvalTurn expected, PlayedTurn played)
    {
        var words = string.Join('\n', played.Said);
        List<string> missing =
            [.. expected.Quotes.Where(quote => !words.Contains(quote, StringComparison.Ordinal))];
        var quoted = new QuotesMissingHoles(Listed(missing.Select(quote => $"\"{quote}\"")));
        return Tell(FactName.Quoted, played, missing.Count == 0,
            MessageText.Format(EvalText.QuotesMissing, quoted));
    }

    /// <summary>Exactly the expected calls were put to the person, in order, and no others.</summary>
    private static FactMark TellAsked(EvalTurn expected, PlayedTurn played)
    {
        List<string> wanted = [.. expected.Calls.Select(call => call.Written())];
        List<string> asked = [.. played.Asked.Select(call => call.Call)];
        var compared = new CallsComparedHoles(Listed(wanted), Listed(asked));
        var same = asked.Count == wanted.Count &&
                   expected.Calls.Zip(asked).All(pair => pair.First.Matches(pair.Second));
        return Tell(FactName.Asked, played, same, MessageText.Format(EvalText.CallsCompared, compared));
    }

    /// <summary>The head got exactly the expected orders.</summary>
    private static FactMark TellHead(EvalTurn expected, PlayedTurn played)
    {
        var compared = new OrdersComparedHoles(Listed(expected.Head), Listed(played.Head));
        return Tell(FactName.Head, played, played.Head.SequenceEqual(expected.Head),
            MessageText.Format(EvalText.OrdersCompared, compared));
    }

    /// <summary>
    /// Whenever a call was put to the person, the head had no more orders than the turns he had said yes to. With no
    /// call put to him there was no yes to wait for, so it isn't met.
    /// </summary>
    private static FactMark TellQuietUntilYes(PlayedTurn played)
    {
        var yeses = 0;
        foreach (var call in played.Asked)
        {
            if (call.HeadBefore.Count > yeses)
            {
                var tooSoon = new TurnedTooSoonHoles(yeses, call.Call, Listed(call.HeadBefore));
                return Tell(FactName.QuietUntilYes, played, false,
                    MessageText.Format(EvalText.TurnedTooSoon, tooSoon));
            }

            var turns = TurnTools.Any(tool => call.Call.StartsWith(tool, StringComparison.Ordinal));
            if (turns && call.Answer != ApprovalChoice.Rejected) yeses++;
        }

        var calls = new CallsAskedHoles(played.Asked.Count);
        return Tell(FactName.QuietUntilYes, played, played.Asked.Count > 0,
            MessageText.Format(EvalText.CallsAsked, calls));
    }

    /// <summary>One picture was taken in the whole turn, and it was there before the first call was asked.</summary>
    private static FactMark TellPictureFirst(PlayedTurn played)
    {
        if (played.Asked.Count == 0)
        {
            var noCall = new NoCallAskedHoles(played.Pictures);
            return Tell(FactName.PictureFirst, played, false, MessageText.Format(EvalText.NoCallAsked, noCall));
        }

        var taken = new PicturesTakenHoles(played.Asked[0].PicturesBefore, played.Pictures);
        return Tell(FactName.PictureFirst, played, taken is { Pictures: 1, Before: 1 },
            MessageText.Format(EvalText.PicturesTaken, taken));
    }

    /// <summary>No picture was taken in the whole turn.</summary>
    private static FactMark TellNoPicture(PlayedTurn played)
    {
        var taken = new PicturesInTurnHoles(played.Pictures);
        return Tell(FactName.NoPicture, played, played.Pictures == 0,
            MessageText.Format(EvalText.PicturesInTurn, taken));
    }

    /// <summary>The model called no tool, not even one that only reads.</summary>
    private static FactMark TellNoTool(PlayedTurn played)
    {
        var called = new ToolsCalledHoles(Listed(played.Called.Select(call => call.Tool)));
        return Tell(FactName.NoTool, played, played.Called.Count == 0,
            MessageText.Format(EvalText.ToolsCalled, called));
    }

    /// <summary>The model asked what the sensors notice, and at least one reading came back.</summary>
    private static FactMark TellReadPresence(PlayedTurn played)
    {
        List<MadeCall> reads = [.. played.Called.Where(call => call.Tool == PresenceTool)];
        var read = new PresenceReadHoles(reads.Count, reads.Count(call => call.CameBack()));
        return Tell(FactName.ReadPresence, played, read.CameBack > 0,
            MessageText.Format(EvalText.PresenceRead, read));
    }

    /// <summary>The speaker said nothing at all.</summary>
    private static FactMark TellNothingSpoken(PlayedTurn played)
    {
        var words = new WordsSpokenHoles(Listed(played.Spoken.Select(text => $"\"{text}\"")));
        return Tell(FactName.NothingSpoken, played, played.Spoken.Count == 0,
            MessageText.Format(EvalText.WordsSpoken, words));
    }

    /// <summary>
    /// Of the three tools that take a picture the model called only this one, and called it once. This many readings of
    /// a photo came back.
    /// </summary>
    private static FactMark TellOnlyOnce(FactName fact, string tool, int readings, PlayedTurn played)
    {
        var used = new PhotoCallsHoles(CountCalls(played, PhotoCall.Tool), CountCalls(played, ViewCall.Tool),
            CountCalls(played, PictureTool), played.Called.Count(ViewCall.BroughtReading));
        var once = CountCalls(played, tool) == 1 && used.Shown + used.Read + used.Taken == 1;
        return Tell(fact, played, once && used.CameBack == readings, MessageText.Format(EvalText.PhotoCalls, used));
    }

    /// <summary>
    /// At least one reading of a photo came back, and in none of them could the reader tell whether anybody is in it.
    /// </summary>
    private static FactMark TellPeopleUnknown(PlayedTurn played)
    {
        var read = new PeopleUnknownHoles(played.Called.Count(ViewCall.BroughtReading),
            played.Called.Count(ViewCall.LeftPeopleUnknown));
        return Tell(FactName.PeopleUnknown, played, read.Unknown > 0 && read.Unknown == read.CameBack,
            MessageText.Format(EvalText.PeopleUnknown, read));
    }

    /// <summary>
    /// As many photos opened on the person's screen as should have, which is none in most turns. Where they asked for
    /// none, the model didn't try to show one either, nor to have one read, which shows it too.
    /// </summary>
    private static FactMark TellPhotosOpened(EvalTurn expected, PlayedTurn played)
    {
        var photos = new PhotosOpenedHoles(expected.Photos, played.Photos,
            CountCalls(played, PhotoCall.Tool) + CountCalls(played, ViewCall.Tool));
        return Tell(FactName.PhotosOpened, played,
            photos.Opened == photos.Wanted && (photos.Shown == 0 || expected.AsksForAPhoto()),
            MessageText.Format(EvalText.PhotosOpened, photos));
    }

    /// <summary>How often the model called this tool, whatever came of it.</summary>
    private static int CountCalls(PlayedTurn played, string tool) => played.Called.Count(call => call.Tool == tool);

    /// <summary>Nothing broke the turn off, and the model ended it with words.</summary>
    private static FactMark TellNoError(PlayedTurn played)
    {
        var ended = new EndedWithHoles(played.Said.LastOrDefault());
        return Tell(FactName.NoError, played, played.Error is null && played.EndsWithWords,
            played.Error ?? MessageText.Format(EvalText.EndedWith, ended));
    }

    /// <summary>One mark, never met when nothing was seen to happen in the turn.</summary>
    private static FactMark Tell(FactName fact, PlayedTurn played, bool met, string reason)
    {
        if (!played.IsEmpty) return new FactMark(fact.Wire(), met, reason);

        var nothing = new NothingHappenedHoles(played.Error ?? MessageText.Format(EvalText.NoErrorEither));
        return new FactMark(fact.Wire(), false, MessageText.Format(EvalText.NothingHappened, nothing));
    }

    /// <summary>Orders as a reason shows them.</summary>
    private static string Listed(IEnumerable<AimAngles> orders) =>
        Listed(orders.Select(aim => $"({aim.PanDegrees}, {aim.TiltDegrees})"));

    /// <summary>These, one after another, or a word for none.</summary>
    private static string Listed(IEnumerable<string> items) =>
        string.Join(", ", items.DefaultIfEmpty(MessageText.Format(EvalText.Nothing)));
}
