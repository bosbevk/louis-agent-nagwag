using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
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

    private const string APicture = "src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg";

    private Func<Task<ChatResponse>> _answer = () => LookRig.Reply(Nobody);

    /// <summary>A visit nothing moved in yet, in which the AI finds nothing new until a test says otherwise.</summary>
    /// <param name="wordsWithin">How many seconds the program waits for the AI's words; left out, none.</param>
    /// <param name="firstWord">
    /// What the small copy of a visit's first photo is read as; left out, nothing gives such a first word.
    /// </param>
    /// <param name="most">What the looking may use; left out, what the program comes with.</param>
    public FollowRig(int wordsWithin = 0, Func<Task<ChatResponse>>? firstWord = null, WakeLimits? most = null)
    {
        Reader = new PretendModel(_ => _answer());
        var limits = (most ?? WakeLimits.Default) with { WordsWithin = TimeSpan.FromSeconds(wordsWithin) };
        Func<AwakeRig, FirstLook>? first = firstWord is null
            ? null
            : rig => new FirstLook(new EyePhotographer(Camera.OpenAsync, PhotoLimits.Default, rig.Clock),
                new PictureReader(new PretendModel(_ => firstWord()), ReadingLimits.Default, TimeProvider.System),
                EventPhotoLimits.Default);
        Rig = new AwakeRig(limits, first: first, story: rig =>
        {
            Camera = new StagedCamera(rig.Clock);
            // Only a real picture has a small copy to give the first word from.
            if (firstWord is not null) Camera.Still = File.ReadAllBytes(RepositoryFolder.PathOf(APicture));
            var photographer = new EyePhotographer(Camera.OpenAsync, PhotoLimits.Default, rig.Clock);
            var reader = new PictureReader(Reader, ReadingLimits.Default, TimeProvider.System,
                refusalOf: AwakeRig.RefusalOf);
            return Story = new StoryLook(rig.Turn, photographer, reader, EventPhotoLimits.Default, rig.People,
                rig.Clock, openTakenOverWithin: limits.OpenTakenOverWithin);
        });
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

    /// <summary>A man who does this. In a second picture he is the one on the list with this number.</summary>
    /// <param name="does">What he does.</param>
    /// <param name="posture">How he holds himself.</param>
    /// <param name="like">That number; none in the first picture.</param>
    /// <param name="holds">What he holds.</param>
    /// <param name="spot">Where in the picture he is.</param>
    /// <param name="writes">Whether a sign in the picture is meant for the reader.</param>
    public static string AMan(string does = "types", string posture = "sitting", int? like = null, string holds = "",
        string spot = "left", bool writes = false) =>
        $$"""
          {"people":1,"writing_to_you":{{(writes ? "true" : "false")}},"persons":[{"kind":"man","match":"{{(like is null
              ? "somebody_else" : "on_the_list")}}","like":{{like?.ToString() ?? "null"}},"spot":"{{spot}}",
           "posture":"{{posture}}","does":"{{does}}","holds":"{{holds}}","clothing":"hoodie","colour":"black",
           "hat":"none","shoes":"boots"}],"others":[],"changed":"","cannot_see":""}
          """;

    /// <summary>A picture with nobody and one animal or thing, of this kind and name.</summary>
    public static string AnOther(string kind, string name) =>
        $$"""
          {"people":0,"writing_to_you":false,"persons":[],"others":[{"kind":"{{kind}}","name":"{{name}}",
           "colour":"black","size":"small","match":"another_one","like":null,"spot":"right","does":""}],
           "changed":"","cannot_see":""}
          """;

    /// <summary>From now on the reader answers this.</summary>
    public void Show(string reading) => _answer = () => LookRig.Reply(reading);

    /// <summary>From now on the reader answers this, once the test gives this sign.</summary>
    public void ShowAfter(Task sign, string reading) => _answer = async () =>
    {
        await sign;
        return await LookRig.Reply(reading);
    };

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

    /// <summary>What the person read, by whomever.</summary>
    public IReadOnlyList<string?> Lines => [.. Rig.Told.Select(news => news.Said ?? news.Steps)];

    /// <summary>A look at this, of which the AI says this and is heard.</summary>
    public async Task SayAsync(string reading, string words)
    {
        Show(reading);
        End(Finding.SomethingNew, words);
        await LookAsync("it told the person");
    }

    /// <summary>A look at this, of which the AI has nothing to say.</summary>
    public async Task SayNothingAsync(string reading)
    {
        Show(reading);
        End(Finding.NothingNew, "");
        await LookAsync();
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

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Rig.DisposeAsync();

    private int CountEnds(string end) =>
        Rig.Log.Lines.Count(line => line.Text.Contains(end, StringComparison.Ordinal));
}
