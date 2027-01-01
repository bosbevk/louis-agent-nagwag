using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Sooner;

/// <summary>
/// The watch goes on while the Manager writes: whoever comes then is looked at and told of at once, and the Manager's
/// words about before take nothing from that.
/// </summary>
public sealed class WhileTheManagerWritesTests
{
    /// <summary>
    /// Somebody else comes while the Manager writes about the man. They are told of before it ends, once, and its late
    /// words about him don't come after them.
    /// </summary>
    /// <param name="wordsWithin">How long the program would wait for the Manager's words about the man.</param>
    [TestCase(0)]
    [TestCase(20)]
    public async Task SomebodyElse_IsToldOfBeforeTheManagerEnds(int wordsWithin)
    {
        await using var stage = new SoonerStage(wordsWithin);
        var manager = new SlowWords(stage);
        stage.ShowDescriptions(() => Task.FromResult(FollowRig.AMan()), () => Task.FromResult(Woman(like: null)),
            () => Task.FromResult(Woman(like: 2)));
        stage.ShowSomebody();
        await stage.MoveAsync();
        await manager.UntilWokenAsync(1);

        await ComesAfterNobodyAsync(stage);
        await stage.TakeUntilToldAsync(2);
        await stage.UntilToldAsync(2);
        Assert.That(stage.Rig.Follow.Steps[1], Does.Contain("red jacket"));
        Assert.That(manager.IsCalledOff, Is.False, "its words are about somebody");

        manager.End("He types on and on at the table.");
        await stage.TakeUntilToldAsync(int.MaxValue, photos: 3);
        await manager.UntilWokenAsync(2);
        Assert.That(stage.Rig.Follow.Rig.Told.Select(news => news.Said).OfType<string>(), Has.None.Contains("table"));
        Assert.That(stage.Rig.Follow.Steps.Count(step => step?.Contains("red jacket") is true), Is.EqualTo(1));
    }

    /// <summary>
    /// A turn that is only about the one who left is called off. The program has told that they are gone, once, and
    /// the newcomer comes right behind.
    /// </summary>
    [Test]
    public async Task ATurnAboutTheOneBefore_IsCalledOff()
    {
        await using var stage = new SoonerStage();
        var manager = new SlowWords(stage);
        stage.ShowDescriptions(() => Task.FromResult(FollowRig.AMan()), () => Task.FromResult(FollowRig.Nobody),
            () => Task.FromResult(FollowRig.Nobody), () => Task.FromResult(Woman(like: null)),
            () => Task.FromResult(Woman(like: 2)));
        stage.ShowSomebody();
        await stage.MoveAsync();
        await manager.UntilWokenAsync(1);
        stage.ShowNobody();
        manager.End("");
        await stage.Rig.Follow.UntilEndedAsync("nothing new", 1);
        stage.Rig.Follow.Rig.MoveAfterSeconds(1);
        // One look misses him and the next one says that he is gone.
        await stage.TakeUntilAsync(() => manager.Woken >= 2, photos: 40);
        await manager.UntilWokenAsync(2);
        // The turn about the newcomer may begin before the end of this test, and isn't called off.
        var aboutHim = manager.Stop;

        stage.ShowSomebody();
        await stage.TakeUntilToldAsync(3);
        await stage.UntilToldAsync(3);

        Assert.That(aboutHim.IsCancellationRequested, Is.True);
        Assert.That(stage.Rig.Follow.Steps[1], Does.Contain("gone").IgnoreCase);
        Assert.That(stage.Rig.Follow.Steps[2], Does.Contain("red jacket").And.Not.Contain("gone"));
    }

    /// <summary>A turn about a warning is never called off, and it is told before whoever comes next.</summary>
    [Test]
    public async Task ATurnWithAWarning_GoesOn()
    {
        await using var stage = new SoonerStage();
        var manager = new SlowWords(stage);
        stage.ShowDescriptions(() => Task.FromResult(FollowRig.AMan(holds: "knife")),
            () => Task.FromResult(Woman(like: null)));
        stage.ShowSomebody();
        await stage.MoveAsync();
        await manager.UntilWokenAsync(1);
        var told = stage.Rig.Follow.Steps.Count;

        await ComesAfterNobodyAsync(stage);
        await stage.TakeUntilToldAsync(told + 1);
        await stage.UntilToldAsync(told + 1);

        Assert.That(stage.Rig.Follow.Steps.Take(told), Has.Some.Contains("knife"));
        Assert.That(stage.Rig.Follow.Steps[told], Does.Contain("red jacket"));
        Assert.That(manager.IsCalledOff, Is.False);
    }

    /// <summary>
    /// Nobody is there for half a second, too short to say that they went, and then somebody else is.
    /// </summary>
    private static async Task ComesAfterNobodyAsync(SoonerStage stage)
    {
        stage.ShowNobody();
        await stage.TakeUntilToldAsync(int.MaxValue, photos: 2);
        stage.ShowSomebody();
    }

    private static string Woman(int? like) => FollowRig.InAJacket("red", "waits", "standing", "left", like);

    /// <summary>A Manager that writes until the test ends its turn.</summary>
    private sealed class SlowWords
    {
        private readonly SoonerStage _stage;
        private volatile TaskCompletionSource<string> _words = new();
        private CancellationToken _stop;
        private int _woken;

        public SlowWords(SoonerStage stage)
        {
            _stage = stage;
            stage.Rig.Follow.Rig.Model = async (_, stop) =>
            {
                (_stop, _words) = (stop, new TaskCompletionSource<string>());
                Interlocked.Increment(ref _woken);
                var words = await _words.Task.WaitAsync(stop);
                var finding = words.Length == 0 ? Finding.NothingNew : Finding.SomethingNew;
                stage.Rig.Follow.Rig.Turn.TryConclude(finding, words, stop);
            };
        }

        public int Woken => Volatile.Read(ref _woken);

        /// <summary>What calls off the newest turn.</summary>
        public CancellationToken Stop => _stop;

        public bool IsCalledOff => _stop.IsCancellationRequested;

        public void End(string words) => _words.SetResult(words);

        public Task UntilWokenAsync(int times) => _stage.Rig.Follow.Rig.UntilAsync(
            () => Woken >= times, $"Turn {times} of the Manager");
    }
}
