using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;

/// <summary>
/// One turn with the look the AI has in it, on a pretend camera and a reader whose answers the test writes, one for
/// each time it is asked.
/// </summary>
internal sealed class LookRig : IDisposable
{
    /// <summary>What the reader says of the photo: one person, who holds something.</summary>
    public const string Reading =
        """
        {"seen":[{"what":"A man stands at the gate and holds something dark.","pictures":[1]}],"cannot_tell":[],
        "people":"one","writing_to_you":false}
        """;

    /// <summary>What it answers to a question.</summary>
    public const string Answer = """{"answer":"It looks like a crowbar.","can_tell":true,"sure":"fairly_sure"}""";

    private readonly Queue<Func<Task<ChatResponse>>> _answers = new();
    private readonly CancellationTokenSource _over = new();
    private readonly LookTools _tools;

    /// <summary>A turn with this many looks that runs already.</summary>
    public LookRig(int looks)
    {
        Model = new PretendModel(_ => _answers.Dequeue()());
        var photographer = new EyePhotographer(Camera.OpenAsync, PhotoLimits.Default, Camera.Clock);
        _tools = new LookTools(Turn, photographer,
            new PictureReader(Model, ReadingLimits.Default, TimeProvider.System), EventPhotoLimits.Default,
            new PeopleInThisChat(PeopleLimits.Default));
        var health = EventPhotosRig.Pretend;
        var hold = new PhotoLock(health, () => Task.FromResult(health), opensByItself: false);
        Turn.Begin(new PhotoAttempt(hold, () => IsQuiet), new AskingRoom(looks, _over.Token));
    }

    /// <summary>Whether the person asked for quiet since the turn began.</summary>
    public bool IsQuiet { get; set; }

    /// <summary>The camera.</summary>
    public StagedCamera Camera { get; } = new();

    /// <summary>The reader's model.</summary>
    public PretendModel Model { get; }

    /// <summary>The turn.</summary>
    public AwakeTurn Turn { get; } = new();

    /// <summary>A reply of these words, which may give a reason why it ended there.</summary>
    public static Task<ChatResponse> Reply(string words, ChatFinishReason? because = null)
    {
        var said = new ChatMessage(ChatRole.Assistant, words);
        return Task.FromResult(new ChatResponse(said) { FinishReason = because });
    }

    /// <summary>The next answer of the reader.</summary>
    public void Say(string words) => Give(() => Reply(words));

    /// <summary>The next answer is whatever comes of this.</summary>
    public void Give(Func<Task<ChatResponse>> answer) => _answers.Enqueue(answer);

    /// <summary>The AI looks, with this question or none.</summary>
    public Task<string> LookAsync(string question = "", CancellationToken stop = default) =>
        _tools.LookNow(question, stop).WaitAsync(TimeSpan.FromSeconds(20), CancellationToken.None);

    /// <summary>The time for questions is over.</summary>
    public void EndTheAsking() => _over.Cancel();

    /// <summary>Lets its clock go.</summary>
    public void Dispose() => _over.Dispose();
}
