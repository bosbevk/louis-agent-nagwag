using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;
using Nagwag.Bench.Cli.Messages.ModelView;
using Nagwag.Bench.Cli.ModelView.Claims.Finding;
using Nagwag.Bench.Cli.ModelView.Claims.Words;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using Nagwag.Packs.Watch.Movements.Waking.Told.Seen;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.ModelView.Claims;

/// <summary>
/// What one turn of the person's chat rests on: their line, and the tools that answered since. It says which sentence
/// claims more than those told, and which call would tell it. Where the line asks for what only a tool can tell, no
/// sentence at all goes before that tool.
/// </summary>
internal sealed class ChatTurn
{
    /// <summary>The tool by which the person's own chat is known.</summary>
    private const string ChatsOwn = nameof(PhotoTools.ShowPhoto);

    /// <summary>The tool that reads the sensors.</summary>
    private static readonly string Sensors = NameOf(DeviceTool.MotionGetPresence);

    /// <summary>The tools that take a new photo, which then is the one that was asked for.</summary>
    private static readonly string[] Taking = [nameof(PhotoTools.ShowPhoto), nameof(ViewTools.DescribeView)];

    /// <summary>The tools that tell how it is now.</summary>
    private static readonly string[] Seeing =
    [
        Sensors, NameOf(DeviceTool.ThermalGetHotspots), NameOf(DeviceTool.CameraCaptureFrame),
        nameof(ViewTools.DescribeView)
    ];

    /// <summary>The tools that open a photo of before, or take one.</summary>
    private static readonly string[] Opening =
        [nameof(KeptPhotoTools.ShowKeptPhotos), nameof(ToldPhotoTools.ShowToldPhoto), .. Taking];

    /// <summary>The tools that tell what was earlier.</summary>
    private static readonly string[] LookingUp =
    [
        nameof(EventTools.FindEvents), nameof(EventTools.ReadEvent), nameof(AskToldPhotoTools.AskToldPhoto), .. Opening
    ];

    private readonly AskedLine _asked;
    private readonly HashSet<string> _offered;
    private readonly ILookup<string, FunctionResultContent> _answers;

    /// <summary>The turn these messages end in.</summary>
    public ChatTurn(IReadOnlyList<ChatMessage> sent, ChatOptions? options)
    {
        _offered = [.. (options?.Tools ?? []).Select(tool => tool.Name)];
        // A yes to a call is a message of the person's too, and has no words.
        var line = sent.Index().LastOrDefault(one => one.Item.Role == ChatRole.User && one.Item.Text.Length > 0);
        _asked = AskedLine.In(line.Item?.Text ?? "");
        List<ChatMessage> since = [.. sent.Skip(line.Item is null ? 0 : line.Index + 1)];
        Said = string.Join('\n', since.Where(one => one.Role == ChatRole.Assistant).Select(one => one.Text));
        var turn = since.SelectMany(message => message.Contents).ToList();
        var names = turn.OfType<FunctionCallContent>().ToLookup(call => call.CallId, call => call.Name);
        _answers = turn.OfType<FunctionResultContent>().ToLookup(answer => names[answer.CallId].FirstOrDefault(""));
    }

    /// <summary>Whether it is the person's own chat. The watch's turns and the readers lack its tools.</summary>
    public bool IsChat { get; init; }

    /// <summary>Whether this request is of the person's own chat.</summary>
    public static bool IsOfChat(ChatOptions? options) => options?.Tools?.Any(tool => tool.Name == ChatsOwn) ?? false;

    /// <summary>The words the person read in this turn already, before a tool was called.</summary>
    public string Said { get; }

    /// <summary>What this sentence claims that no tool told in this turn; none when it may go on.</summary>
    public ClaimKind? FindClaim(string sentence)
    {
        // First, since "I don't see anybody" is of earlier when they asked of that.
        if (Lacks(ClaimKind.Record) && RecordClaims.IsIn(sentence, _asked)) return ClaimKind.Record;
        if (Lacks(ClaimKind.Health) && HealthClaims.IsIn(sentence)) return ClaimKind.Health;
        if (Lacks(ClaimKind.Now) && ClaimsNow(sentence)) return ClaimKind.Now;

        return _asked.Wants is { } wanted && Lacks(wanted) && SeenNow.Length == 0 ? wanted : null;
    }

    /// <summary>A photo of a moment ago tells who is there, though never what a sensor notices.</summary>
    private bool ClaimsNow(string sentence) => _asked.SeenNow.Length > 0
        || SeenNow.Length > 0
        ? NowClaims.IsOfSensors(sentence)
        : NowClaims.IsIn(sentence, hasLookedUp: _answers.Count > 0);

    /// <summary>Who the newest look showed, when that is a little longer ago; empty else.</summary>
    public string ShownLately { get; init; } = "";

    /// <summary>
    /// Who is there, when the line asks that: whoever a photo of a moment ago showed, or one of lately while a sensor
    /// notices something now. Empty else.
    /// </summary>
    public string SeenNow
    {
        get
        {
            if (_asked.Wants is not ClaimKind.Now) return "";
            if (_asked.SeenNow.Length > 0) return _asked.SeenNow;
            if (Seen.Now.Length > 0) return Seen.Now;
            return SensorWords.Notices(SensorAnswer) ? ShownLately : "";
        }
    }

    /// <summary>Gives who the newest photos show, which is asked once the model answers and not before.</summary>
    public Func<SeenLately> TellSeen { get; init; } = () => SeenLately.Nobody;

    private SeenLately Seen => field ??= TellSeen();

    /// <summary>
    /// Who was there last and that they are gone, when the line asks who is there and nobody is any more; empty else.
    /// After a yes of the program's own only that they are gone.
    /// </summary>
    public string SeenBefore
    {
        get
        {
            if (_asked.Wants is not ClaimKind.Now || Seen.Before.Length == 0) return "";

            var gone = Seen.IsGone ? MessageText.Format(NowText.GoneNow) : "";
            if (IsYesSaid) return gone;
            return SeenNow.Length > 0 ? "" : $"{Seen.Before} {gone}".TrimEnd();
        }
    }

    /// <summary>
    /// What the program answers before the model says a word, since a photo from right before the line has it; empty
    /// else. A slow model may need so long that whoever was there is gone by then.
    /// </summary>
    public string YesAtOnce => IsChat && IsYesSaid && Said.Length == 0 && _answers.Count == 0
        ? MessageText.Format(NowText.YesSeen, new SeenNowHoles(SeenNow))
        : "";

    /// <summary>
    /// What the program does by itself when the line asks for all that happened on a day: it looks the day up, and then
    /// gives the events in their order. None where that isn't asked or nothing was found, and the model answers.
    /// </summary>
    public AIContent? OfAWholeDay
    {
        get
        {
            if (!IsChat || !_asked.IsOfAWholeDay) return null;
            if (_answers.Count == 0) return Said.Length == 0 ? FindCall(ClaimKind.Record) : null;
            return InShort.ReadFrom(AnswerOf(nameof(EventTools.FindEvents))) is { Length: > 0 } events
                ? new TextContent(events)
                : null;
        }
    }

    /// <summary>Whether the program says the yes by itself, so that the model needn't.</summary>
    public bool IsYesSaid => HasYesAtOnce(_asked);

    /// <summary>Whether the program itself says yes to this line.</summary>
    public static bool HasYesAtOnce(AskedLine asked) => asked is { Wants: ClaimKind.Now, SeenNow.Length: > 0 };

    /// <summary>Whether the program itself says who is there, or who was there last.</summary>
    public bool IsAnsweredByUs => SeenNow.Length > 0 || SeenBefore.Length > 0;

    /// <summary>The call that tells it; none where the chat has no tool for that.</summary>
    public FunctionCallContent? FindCall(ClaimKind claim)
    {
        var (tool, given) = claim switch
        {
            ClaimKind.Now => (Sensors, []),
            ClaimKind.Health => (nameof(HealthTools.ReadEyeHealth), []),
            ClaimKind.Photo => (nameof(AskToldPhotoTools.AskToldPhoto), EarlierQuestion.Give(_asked)),
            _ => LookUp()
        };
        return _offered.Contains(tool) ? new FunctionCallContent($"call_{Guid.NewGuid():N}", tool, given) : null;
    }

    /// <summary>This content, where a search for all photos of something looks for the typed words too.</summary>
    public AIContent Widen(AIContent content) => AskedSearch.Widen(content, _asked);

    /// <summary>The words this tool answered with in this turn; empty when it didn't.</summary>
    public string AnswerOf(string tool) =>
        string.Join('\n', _answers[tool].Select(answer => answer.Result?.ToString() ?? ""));

    /// <summary>What the sensors answered in this turn; empty when they weren't read.</summary>
    public string SensorAnswer => AnswerOf(Sensors);

    /// <summary>Whether the sensors were read in this turn.</summary>
    public bool HasReadSensors => HasAnswered(Sensors);

    /// <summary>Whether the sensors alone told of this turn, which never know if it is anybody.</summary>
    public bool KnowsSensorsAlone => HasReadSensors && _answers.Count == 1;

    /// <summary>Whether kept photos were looked for in this turn.</summary>
    public bool HasShownKept => HasAnswered(nameof(KeptPhotoTools.ShowKeptPhotos));

    /// <summary>
    /// Whether nothing told this in this turn. What the chat has no tool for is let be, except who is there now.
    /// </summary>
    private bool Lacks(ClaimKind kind) => kind switch
    {
        ClaimKind.Now => !HasAnswered(Seeing),
        ClaimKind.Health => IsOffered(nameof(HealthTools.ReadEyeHealth)),
        ClaimKind.Photo => IsOffered(nameof(AskToldPhotoTools.AskToldPhoto)) && !HasAnswered(Taking),
        _ => IsOffered(nameof(EventTools.FindEvents)) && !HasAnswered(_asked.WantsPhotos ? Opening : LookingUp)
    };

    /// <summary>Whether the chat has this tool and it didn't answer yet.</summary>
    private bool IsOffered(string tool) => _offered.Contains(tool) && !HasAnswered(tool);

    private bool HasAnswered(params string[] tools) => tools.Any(_answers.Contains);

    /// <summary>The look-up by the person's own words.</summary>
    private (string Tool, Dictionary<string, object?> Given) LookUp()
    {
        var given = new Dictionary<string, object?>();
        if (_asked.Day.Length > 0) given["day"] = _asked.Day;
        if (!_asked.WantsPhotos)
        {
            // Only these, since an event fits an entry by all its words, and nobody kept "how many people".
            if (_asked.Things.Count > 0) given["words"] = _asked.Things;
            return (nameof(EventTools.FindEvents), given);
        }

        if (_asked.Words.Length > 0) given["words"] = new[] { _asked.Words };
        return (nameof(KeptPhotoTools.ShowKeptPhotos), given);
    }

    private static string NameOf(DeviceTool tool) => ServerToolName.Of(BenchComposition.Eye, tool.Wire());
}
