using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Logging;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Bench.Cli.Listening;

/// <summary>
/// Listens to the Eye's sensors while a chat is open, says in it what they notice and writes that in its log, and
/// answers the words a person types to the program. A single question is over too soon for any of it.
/// </summary>
/// <param name="pack">The chat's own tools for its Eye, which take one photo at a time.</param>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="opensPhotos">
/// Whether a photo may open by itself for a movement both sensors noticed, which the person's switch says.
/// </param>
/// <param name="limits">The chat's limits, as the person's settings said when the program started.</param>
/// <param name="sensors">The sensors the Eye has. With none there is nothing to listen to.</param>
/// <param name="show">Where a line of the program's own goes in the open chat.</param>
/// <param name="args">What the program was started with.</param>
internal sealed class ChatListening(WatchPack pack, HealthRead opening, bool opensPhotos, ChatLimits limits,
    NoticingSensors sensors, ShowLine show, IReadOnlyList<string> args) : ITypedAnswers, IAsyncDisposable
{
    /// <summary>The longest a person who asks for a photo waits for it to open before they may type again.</summary>
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    private readonly CancellationTokenSource _end = new();
    private EventListening? _listening;
    private ToldLines? _told;
    private AwakeHost? _awake;

    /// <summary>The AI that is woken for what the sensors notice; none while that switch is off.</summary>
    public AwakeAgent? Awake { get; init; }

    /// <summary>
    /// Starts it. It is called once the chat is open, since only then its log file is, and its tools accepted.
    /// </summary>
    public void Start()
    {
        if (SingleQuestion.IsIn(args) || _told is not null) return;

        // The words a person types are answered on an Eye with no sensor too.
        _told = new ToldLines(limits.Lines, show, sensors, TimeProvider.System, AgentLogging.For<ToldLines>())
        {
            IsAwake = Awake is not null,
            AwaitsPhotos = Awake is not null && pack.Spotter is not null
        };
        if (sensors is NoticingSensors.None) return;

        _awake = Awake is null
            ? null
            : new AwakeHost(Awake, _told.Say, _told.SayBeside, _told.SayPassing, TimeProvider.System, pack.Notes)
            { RecordTestRead = pack.RecordTestRead };
        // The lines are there before the first ask, so nothing the Eye notices comes too early for them.
        _listening = pack.StartListening(opening, opensPhotos, limits.EventPhotos,
            AgentLogging.For<LoggedListening>(), _told.Tell, sensors, _awake, _told.Withdraw);
    }

    /// <inheritdoc />
    public void Quiet()
    {
        // The photos first, so none opens under the answer.
        _listening?.SetQuiet(true);
        _awake?.Hush();
        _told?.Quiet();
    }

    /// <inheritdoc />
    public void Listen()
    {
        _listening?.SetQuiet(false);
        _told?.Listen();
    }

    /// <inheritdoc />
    public bool TryShowPhoto(WhichPhoto which)
    {
        if (_told is not { } told) return false;

        // Fixed as they pressed Enter: an offer the screen takes from now on isn't the one they answered.
        if (which is not WhichPhoto.OfSomebody && _listening is { } listening && told.IsOfferStanding &&
            told.Offer is { } offer)
            return Open(offer, listening.TryShowKeptAsync, told);
        if (which is WhichPhoto.Offered) return false;

        var atHand = pack.AtHand;
        if ((which is WhichPhoto.Newest ? atHand.FindNewest() : atHand.FindSomebody()) is var (photo, at))
            return Open(new ShownOffer(photo.Id, at), async (_, stop) => await atHand.OpenAsync(photo, stop), told);
        if (which is WhichPhoto.OfSomebody) return false;

        told.SayBeside(MessageText.Format(TypedUserText.NoPhotoYet));
        told.WaitUntilSaid();
        return true;
    }

    /// <summary>Opens this photo and says how that went. It is always done, whether or not the photo opened.</summary>
    private bool Open(ShownOffer photo, Func<Guid, CancellationToken, Task<OpenedPhoto?>> open, ToldLines told)
    {
        var opening = new OfferOpening(open, line => told.Say(line, offer: null), pack.Notes.NoteOpened,
            TimeProvider.System);
        // A disk that hangs holds the photo back, and never the person.
        Task.Run(() => opening.OpenAsync(photo, _end.Token)).Wait(LongestWait);
        told.WaitUntilSaid();
        return true;
    }

    /// <summary>Says a line of the program's own in the chat; nothing before it is open.</summary>
    public void SayBeside(string line) => _told?.SayBeside(line);

    /// <inheritdoc />
    public string PutToldBefore(string line) => ToldNotesWords.PutBefore(pack.Notes.TakeNew(), line);

    /// <inheritdoc />
    public bool TryKeepToEvents(bool only)
    {
        pack.Notes.IsOfKeptAlone = only;
        return true;
    }

    /// <inheritdoc />
    public void ForgetOffer() => _told?.ForgetOffer();

    /// <inheritdoc />
    public void SayEyeIsAway() => _told?.SayEyeIsAway();

    /// <inheritdoc />
    public void SayAnotherEye() => _told?.SayAnotherEye();

    /// <summary>Ends all of it side by side, within about a second, with a photo still on its way.</summary>
    public async ValueTask DisposeAsync()
    {
        await _end.CancelAsync();
        var listening = _listening?.DisposeAsync().AsTask() ?? Task.CompletedTask;
        var told = _told?.DisposeAsync().AsTask() ?? Task.CompletedTask;
        await Task.WhenAll(listening, told);
    }
}
