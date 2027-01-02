using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>
/// A visit the program follows by itself, through a pretend camera and a reader whose short answers the test writes,
/// with a script in place of the AI that is woken.
/// </summary>
internal sealed class FollowRig : IAsyncDisposable
{
    /// <summary>A picture that shows nobody.</summary>
    public const string Nobody =
        """{"people":0,"writing_to_you":false,"persons":[],"others":[],"changed":"","cannot_see":""}""";

    /// <summary>A picture nobody can make out.</summary>
    public const string TooDark =
        """{"people":null,"writing_to_you":false,"persons":[],"others":[],"changed":"","cannot_see":"it is dark"}""";

    private const string APicture = "src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg";

    private Func<Task<ChatResponse>> _answer = () => LookRig.Reply(Nobody);
    private Func<Task<ChatResponse>>? _count;

    /// <summary>A visit nothing moved in yet, in which the AI finds nothing new until a test says otherwise.</summary>
    /// <param name="wordsWithin">How many seconds the program waits for the AI's words; left out, none.</param>
    /// <param name="firstWord">
    /// What the small copy of a visit's first photo is read as; left out, nothing gives such a first word.
    /// </param>
    /// <param name="most">What the looking may use; left out, what the program comes with.</param>
    /// <param name="lookSide">The longest side of a look's photo; left out, each goes out as it was taken.</param>
    /// <param name="realPhoto">Whether the camera takes a real picture, which it also does with a size set.</param>
    /// <param name="givesPlaces">Whether the reader says where everybody is, in thousandths.</param>
    /// <param name="sight">Whether the configured model is known to read pictures.</param>
    /// <param name="useReaderClock">Whether the reader's deadline follows the clock the test advances.</param>
    /// <param name="recordTestRead">Where the test recorder receives watch evidence, if enabled.</param>
    /// <param name="effort">How hard a person has the reader think; left out, nobody said.</param>
    /// <param name="judge">What has a person finder look first; left out, the reader looks alone.</param>
    /// <param name="stream">Makes the Eye's queue of photos every half second; left out, the Eye has none.</param>
    public FollowRig(int wordsWithin = 0, Func<Task<ChatResponse>>? firstWord = null, WakeLimits? most = null,
        int? lookSide = null, bool realPhoto = false, bool givesPlaces = false, PictureSight sight = PictureSight.Yes,
        bool useReaderClock = false, Action<WatchPhotoRead>? recordTestRead = null,
        DesktopPacketInput? packetInput = null, HealthRead? opening = null, ReasoningEffort? effort = null,
        Func<AwakeRig, PhotoJudge>? judge = null, Func<AwakeRig, StreamSource>? stream = null)
    {
        Reader = new PretendModel(_ => _answer()) { Counts = () => _count?.Invoke() ?? CountTheAnswerAsync() };
        // Its answers are whole looks, so no hands are asked about unless a test's own limits say so.
        var limits = (most ?? WakeLimits.Default with { HandsEvery = TimeSpan.Zero }) with
        {
            WordsWithin = TimeSpan.FromSeconds(wordsWithin)
        };
        Func<AwakeRig, FirstLook>? first = firstWord is null
            ? null
            : rig => new FirstLook(new EyePhotographer(Camera.OpenAsync, PhotoLimits.Default, rig.Clock),
                new PictureReader(new PretendModel(_ => firstWord()), ReadingLimits.Default, TimeProvider.System),
                EventPhotoLimits.Default)
            { Passed = rig.Passed };
        Rig = new AwakeRig(limits, opening: opening, first: first, story: rig =>
        {
            Camera = new StagedCamera(rig.Clock);
            // Only a real picture has a small copy, for the first word or for a look, and a size to give places on.
            if (firstWord is not null || lookSide is not null || realPhoto || givesPlaces)
                Camera.Still = File.ReadAllBytes(RepositoryFolder.PathOf(APicture));
            var photographer = new EyePhotographer(Camera.OpenAsync, PhotoLimits.Default, rig.Clock);
            // As in the program, each photo is stored as it comes in.
            rig.Passed.KeepWith(rig.Passed.Keeper, photographer);
            var reading = ReadingLimits.Default with
            {
                Effort = effort,
                LookSide = lookSide,
                Places = givesPlaces ? new Thousandths() : null
            };
            var reader = new PictureReader(Reader, reading, useReaderClock ? rig.Clock : TimeProvider.System, sight,
                refusalOf: AwakeRig.RefusalOf);
            var made = judge?.Invoke(rig);
            rig.Passed.Finder = made?.Photos;
            return Story = new StoryLook(rig.Turn, photographer, reader, rig.Limits, rig.People, rig.Clock)
            {
                RecordTestRead = recordTestRead,
                Judge = made,
                Found = rig.TellFinding,
                Passed = rig.Passed
            };
        }, packetInput: packetInput, stream: stream);
        End(Finding.NothingNew, "");
    }

    /// <summary>The waking.</summary>
    public AwakeRig Rig { get; }

    /// <summary>The model that reads the photos.</summary>
    public PretendModel Reader { get; }

    /// <summary>The Eye's camera.</summary>
    public StagedCamera Camera { get; private set; } = null!;

    /// <summary>What looks, and remembers the visit.</summary>
    public StoryLook Story { get; private set; } = null!;

    /// <summary>The program's words told so far, one for each line of its own.</summary>
    public IReadOnlyList<string?> Steps => [.. Rig.Told.Select(news => news.Steps)];

    /// <summary>Of each photo the reader was asked about, whether it was longer than a small one is.</summary>
    /// <param name="small">The longest side of a small one.</param>
    public IReadOnlyList<bool> AskedInFull(int small) =>
    [
        .. Reader.Asks.ToList().Select(ask => PictureSize.TryRead(ask.Messages.SelectMany(message => message.Contents)
            .OfType<DataContent>().Single().Data.Span)!.Width > small)
    ];

    /// <summary>A man who does this. In a second picture he is the one on the list with this number.</summary>
    public static string AMan(string does = "types", string posture = "sitting", int? like = null,
        string spot = "left", string holds = "", string clothing = "hoodie", string colour = "black") =>
        Picture(Somebody("man", clothing, does, posture, like, spot, holds, colour));

    /// <summary>A man and a woman, who in a second picture have these numbers on the list.</summary>
    public static string TwoPeople(int? man = null, int? woman = null) => Picture(
        Somebody("man", "hoodie", "types", "sitting", man, "left"),
        Somebody("woman", "dress", "reads", "sitting", woman, "right"));

    /// <summary>One man, whom the reader wrote down twice.</summary>
    public static string TwoAlike()
    {
        var man = Somebody("man", "hoodie", "types", "sitting", null, "left");
        return Picture(man, man);
    }

    /// <summary>One person who walks, written down in a dress and again in a shirt, where they do this.</summary>
    public static string OneDressedTwice(string second) => Picture(
        Somebody("person", "dress", "walks", "walking", null, "left", colour: "blue"),
        Somebody("person", "shirt", second, "walking", null, "left", colour: "blue"));

    /// <summary>The man of <see cref="AMan"/> at his typing, and beside him another in other clothes.</summary>
    public static string TwoMen() => Picture(
        Somebody("man", "hoodie", "types", "sitting", 1, "left"),
        Somebody("man", "jacket", "waits", "standing", null, "right", colour: "red"));

    /// <summary>A woman in a jacket of this colour, by the number the reader gives her.</summary>
    public static string InAJacket(string colour, string does, string posture, string spot, int? like = 1,
        string hat = "none", string shoes = "shoes") =>
        Picture(Somebody("woman", "jacket", does, posture, like, spot, colour: colour, hat: hat, shoes: shoes));

    /// <summary>From now on the reader answers this.</summary>
    public void Show(string reading) => _answer = () => LookRig.Reply(reading);

    /// <summary>
    /// From now on the reader answers this when it is asked only who is there. Until then that agrees with its full
    /// description.
    /// </summary>
    public void ShowCount(int people, string what = "", string seen = "clear") => _count = () =>
        LookRig.Reply($$"""{"seen":"{{seen}}","what":"{{what}}","people":{{people}}}""");

    /// <summary>The reader answers these, one to a look, and never answers after the last.</summary>
    public void ShowInTurn(params Func<Task<string>>[] readings)
    {
        var next = 0;
        _answer = async () =>
        {
            if (next == readings.Length) await Task.Delay(Timeout.InfiniteTimeSpan);
            return await LookRig.Reply(await readings[next++]());
        };
    }

    /// <summary>From now on the reader answers this, once the test gives this sign.</summary>
    public void ShowAfter(Task sign, string reading) => _answer = async () =>
    {
        await sign;
        return await LookRig.Reply(reading);
    };

    /// <summary>From now on the reader answers what this gives each time it is asked.</summary>
    public void ShowBy(Func<Task<string>> reading) => _answer = async () => await LookRig.Reply(await reading());

    /// <summary>From now on the reader's model fails with this.</summary>
    public void Fail(Exception failure) => _answer = () => Task.FromException<ChatResponse>(failure);

    /// <summary>From now on the AI ends each turn with this.</summary>
    public void End(Finding finding, string words) => Rig.Model = (_, stop) =>
    {
        Rig.Turn.TryConclude(finding, words, stop);
        return Task.CompletedTask;
    };

    /// <summary>
    /// Something moves three seconds later, and the look for it ends with this line in the log.
    /// </summary>
    public async Task LookAsync(string end = "nothing new")
    {
        var ends = CountEnds(end);
        Rig.MoveAfterSeconds(3);
        await UntilEndedAsync(end, ends + 1);
    }

    /// <summary>Waits until so many looks ended with this in the log.</summary>
    public Task UntilEndedAsync(string end, int times) =>
        Rig.UntilAsync(() => CountEnds(end) >= times, $"End {times} of a look with '{end}'");

    /// <summary>Lets the time pass that the AI has for its words, once it is waited for.</summary>
    public async Task PassTheWaitAsync()
    {
        var wait = Rig.Limits.WordsWithin;
        await Rig.UntilAsync(() => Rig.Clock.Runs(wait), "The wait for the AI's words");
        Rig.Clock.Advance(wait);
    }

    /// <summary>
    /// Lets this wait for the next photo pass, and waits until one more came than these of the visit so far.
    /// </summary>
    public async Task PassThePaceAsync(TimeSpan pace, int photos)
    {
        await Rig.UntilAsync(() => Story.Photos.ListLast(100).Count >= photos && Rig.Clock.Runs(pace),
            $"The wait for photo {photos + 1}");
        Rig.Clock.Advance(pace);
        await Rig.UntilAsync(() => Story.Photos.ListLast(100).Count > photos, $"Photo {photos + 1}");
    }

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Rig.DisposeAsync();

    /// <summary>One person of a picture, as the reader gives them.</summary>
    private static string Somebody(string kind, string clothing, string does, string posture, int? like,
        string spot, string holds = "", string colour = "black", string hat = "none", string shoes = "boots") =>
        $$"""
          {"kind":"{{kind}}","match":"{{(like is null ? "somebody_else" : "on_the_list")}}",
           "like":{{like?.ToString() ?? "null"}},"spot":"{{spot}}","posture":"{{posture}}",
           "box":[100,300,300,900],"does":"{{does}}","holds":"{{holds}}","clothing":"{{clothing}}",
           "colour":"{{colour}}","hat":"{{hat}}","shoes":"{{shoes}}"}
          """;

    /// <summary>A picture that shows these people and nothing else.</summary>
    private static string Picture(params string[] persons) =>
        $$"""
          {"people":{{persons.Length}},"writing_to_you":false,"persons":[{{string.Join(',', persons)}}],"others":[],
           "changed":"","cannot_see":""}
          """;

    /// <summary>The short answer that agrees with the full one, and is as unusable when that one is.</summary>
    private async Task<ChatResponse> CountTheAnswerAsync()
    {
        var answer = await _answer();
        if (!answer.Text.StartsWith('{')) return answer;

        using var form = JsonDocument.Parse(answer.Text);
        var people = form.RootElement.GetProperty("people");
        var isDark = people.ValueKind is JsonValueKind.Null;
        return await LookRig.Reply(isDark
            ? """{"seen":"too dark","what":"","people":0}"""
            : $$"""{"seen":"clear","what":"","people":{{people.GetInt32()}}}""");
    }

    /// <summary>How many looks ended with this in the log.</summary>
    public int CountEnds(string end) =>
        Rig.Log.Lines.Count(line => line.Text.Contains(end, StringComparison.Ordinal));
}
