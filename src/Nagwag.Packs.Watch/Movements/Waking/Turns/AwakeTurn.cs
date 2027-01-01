using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.AwakeTool.Holes;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>
/// The one turn of the AI that runs now, if any: the one photo it may take, what came of that, and how the AI ended
/// it. Its tools write here and never hold anything of a turn themselves, so a call outside a turn does nothing.
/// </summary>
/// <remarks>
/// Each call brings the stop of the turn it was made in. A turn's stop is always asked for before the next one begins,
/// so a call that was left behind changes nothing in a later turn.
/// </remarks>
internal sealed class AwakeTurn
{
    /// <summary>Held for every look and change, since a model may call two tools at once.</summary>
    private readonly Lock _gate = new();

    /// <summary>A question of the AI's waits behind a new photo, since somebody new may be on that.</summary>
    public const int ForAQuestion = 0;

    /// <summary>A new photo that is read beside the turn.</summary>
    public const int ForANewPhoto = 1;

    /// <summary>
    /// The turns with the model that reads, which the AI's own questions and the looks beside them share.
    /// </summary>
    public ReadingTurns Readings { get; init; } = new(atOnce: 1);

    private TurnEnd? _now;
    private PhotoAttempt? _photo;

    /// <summary>The same once it is taken, which goes on saying whether the person asked for quiet.</summary>
    private PhotoAttempt? _taken;

    /// <summary>What the turn leaves for looks at its photo.</summary>
    private AskingRoom _asking = new(0, CancellationToken.None);

    private Action<TurnEnd>? _hearRead;

    private FirstSight? _firstTold;

    /// <summary>What everybody in the turn's scene is called.</summary>
    private SceneNames _names = SceneNames.None;

    /// <summary>What the person already read of the turn's photo at first sight; none when nothing.</summary>
    public FirstSight? FirstTold
    {
        get
        {
            lock (_gate) return _firstTold;
        }
    }

    /// <summary>Whether they read any of it.</summary>
    public bool WasFirstTold => FirstTold is not null;

    /// <summary>The person read who the turn's photo shows, so the AI need not say it.</summary>
    public void NoteFirstTold(FirstSight sight)
    {
        lock (_gate) _firstTold = sight;
    }

    /// <summary>Whether the person asked for quiet since the turn's photo was asked for.</summary>
    public bool IsHushed
    {
        get
        {
            lock (_gate) return _taken is { IsHushed: true };
        }
    }

    /// <summary>A turn begins.</summary>
    /// <param name="photo">What says before each ask of the camera whether it may be asked.</param>
    /// <param name="asking">How many looks it has, and until when.</param>
    /// <param name="hearRead">Hears at once what the turn knows when its photo was read; left out, nobody does.</param>
    public void Begin(PhotoAttempt photo, AskingRoom asking, Action<TurnEnd>? hearRead = null)
    {
        lock (_gate)
        {
            (_now, _photo, _taken, _asking, _firstTold) = (new TurnEnd(), photo, null, asking, null);
            (_hearRead, _names) = (hearRead, SceneNames.None);
        }
    }

    /// <summary>
    /// The AI goes by a scene with these names, so it may say an id wherever the person has to read a name.
    /// </summary>
    public void NoteScene(SceneNames names)
    {
        lock (_gate) _names = names;
    }

    /// <summary>The turn is over, and this is how it ended. A tool that still runs changes nothing any more.</summary>
    public TurnEnd End()
    {
        lock (_gate)
        {
            var ended = _now ?? throw new InvalidOperationException();
            (_now, _photo) = (null, null);
            return ended;
        }
    }

    /// <summary>Takes the turn's one photo, or gives none when that is gone or this call's turn is over.</summary>
    public PhotoAttempt? TakePhoto(CancellationToken stop)
    {
        lock (_gate)
        {
            if (stop.IsCancellationRequested) return null;

            var photo = _photo;
            _taken ??= photo;
            _photo = null;
            return photo;
        }
    }

    /// <summary>
    /// Uses one of the turn's looks: the first takes its one photo, and each later one has a question about that same
    /// photo. A call that may not look uses none up.
    /// </summary>
    /// <param name="asks">Whether the call brings a question.</param>
    /// <param name="stop">The stop of the turn the call was made in.</param>
    public TurnLook TakeLook(bool asks, CancellationToken stop)
    {
        lock (_gate)
        {
            if (TakePhoto(stop) is { } photo)
            {
                _asking = _asking.UseOne();
                return new TurnLook.First(photo, _asking);
            }

            var whyNot = stop.IsCancellationRequested ? AwakeToolMessage.HadItsLook : WhyNoQuestion(asks);
            if (whyNot is { } why) return new TurnLook.None(MessageText.Format(why));

            _asking = _asking.UseOne();
            return new TurnLook.Again(_now!.Seen!, _asking);
        }
    }

    /// <summary>
    /// Uses one of the turn's looks for a closer look at one marked place of its photo. A call that may not look, or
    /// names no such place, uses none up.
    /// </summary>
    /// <param name="place">The label the call names the place by.</param>
    /// <param name="asks">Whether the call brings a question.</param>
    /// <param name="stop">The stop of the turn the call was made in.</param>
    public TurnLook TakeCloser(string place, bool asks, CancellationToken stop)
    {
        lock (_gate)
        {
            if (WhyNoCloser(asks, stop) is { } why) return new TurnLook.None(MessageText.Format(why));

            var (photo, marks) = (_now!.Seen!, _now.Marks!);
            if (marks.FindMark(_names.FindName(place)) is not { } mark)
            {
                var labels = new LabelsHoles(_names.WriteIds(marks.TellLabels()));
                return new TurnLook.None(MessageText.Format(AwakeToolMessage.NotAPlace, labels));
            }

            _asking = _asking.UseOne();
            return new TurnLook.Closer(photo, mark, _names.WriteIds(mark.Label), _asking);
        }
    }

    /// <summary>What stands in the way of a closer look, whichever place it names; none when nothing does.</summary>
    private AwakeToolMessage? WhyNoCloser(bool asks, CancellationToken stop)
    {
        if (stop.IsCancellationRequested) return AwakeToolMessage.HadItsLook;
        // A turn with no trouble whose photo nobody asked for hasn't looked yet.
        if (_now is { Trouble: null } && _taken is null) return AwakeToolMessage.LookFirst;
        if (WhyNoQuestion(asks: true) is { } why) return why;
        if (!asks) return AwakeToolMessage.NeedsQuestion;

        return _now!.Marks is { All.Count: > 0 } ? null : AwakeToolMessage.NoPlaces;
    }

    /// <summary>What stands in the way of a question about the turn's photo; none when nothing does.</summary>
    private AwakeToolMessage? WhyNoQuestion(bool asks) => _now switch
    {
        null or { Trouble: not null } => AwakeToolMessage.HadItsLook,
        { Seen: null } => AwakeToolMessage.StillLooking,
        // In quiet the photo goes to no model again, as it wouldn't be taken in the first place.
        _ when !_asking.HasLook || _taken is { IsHushed: true } => AwakeToolMessage.LooksUsedUp,
        _ when !asks => AwakeToolMessage.QuestionNeeded,
        _ => null
    };

    /// <summary>This photo was read, and this is what the reader made of it.</summary>
    public void NoteSeen(EyePhoto photo, PictureReading reading, CancellationToken stop,
        IReadOnlyList<string?>? landmarks = null)
    {
        Action<TurnEnd>? hearRead;
        TurnEnd read;
        lock (_gate)
        {
            if (stop.IsCancellationRequested || _now is not { } turn) return;

            _now = read = turn with { Seen = photo, Reading = reading, Landmarks = landmarks ?? [] };
            hearRead = _hearRead;
        }

        // Outside the lock, since whoever hears it may ask the turn something.
        hearRead?.Invoke(read);
    }

    /// <summary>The people in this turn's photo have these names. Told before the photo is said to be seen.</summary>
    public void NoteNames(IReadOnlyList<SeenPerson> names, CancellationToken stop) =>
        Change(turn => turn with { Names = names }, stop);

    /// <summary>These places in this turn's photo have a label. Told before the photo is said to be seen.</summary>
    public void NoteMarks(LabelledMarks? marks, CancellationToken stop) =>
        Change(turn => turn with { Marks = marks }, stop);

    /// <summary>
    /// An answer about this turn's photo saw these people. It can only add to what the program goes by.
    /// </summary>
    public void NoteMorePeople(PeopleSeen people, CancellationToken stop) =>
        Change(turn => turn.NoteAnswered(people), stop);

    /// <summary>The reader said this of the turn's photo, so the AI may tell of it.</summary>
    public void NoteAnswer(string answer, CancellationToken stop) =>
        Change(turn => turn with { Answers = [.. turn.Answers, answer] }, stop);

    /// <summary>
    /// A closer look's cut failed, with this fault. It is kept for the log alone, the first of the turn, and costs the
    /// turn nothing of what it saw.
    /// </summary>
    public void NoteCutFault(string fault, CancellationToken stop) =>
        Change(turn => turn with { CutFault = turn.CutFault ?? fault }, stop);

    /// <summary>The form about its photo couldn't be used, with what was wrong with it, for the log alone.</summary>
    public void NoteRefused(ReadingFailedException failure, CancellationToken stop) =>
        Change(turn => turn with { Refused = failure.Fault, RefusedShape = failure.Shape }, stop);

    /// <summary>The look showed nothing, for this reason.</summary>
    public void NoteTrouble(NoLook why, string? eyeSaid, CancellationToken stop) =>
        Change(turn => turn with { Trouble = why, EyeSaid = eyeSaid }, stop);

    /// <summary>
    /// Takes the AI's own end of the turn. It says no to an end that would keep from the person what they have to hear:
    /// one with no words, or one that says what is there, or that nothing is, when it saw no picture.
    /// </summary>
    public bool TryConclude(Finding finding, string answer, CancellationToken stop)
    {
        lock (_gate)
        {
            if (stop.IsCancellationRequested || _now is not { } turn) return false;

            // Before anything reads the answer, since all that does goes by the names the person knows.
            var named = _names.WriteNames(answer);
            var isAnEnd = (finding is Finding.CannotTell || turn.Seen is not null) &&
                          (finding is Finding.NothingNew || !string.IsNullOrWhiteSpace(named));
            if (isAnEnd) _now = turn with { Finding = finding, Answer = named };
            return isAnEnd;
        }
    }

    /// <summary>Changes the turn that runs, if this call was made in it.</summary>
    private void Change(Func<TurnEnd, TurnEnd> change, CancellationToken stop)
    {
        lock (_gate)
        {
            if (!stop.IsCancellationRequested && _now is { } turn) _now = change(turn);
        }
    }
}
