namespace Nagwag.Devices.Drivers.Tests.Camera.Feed;

/// <summary>
/// Two threads meet at the open camera, each round on fresh ones: whoever comes first, there is never a second program
/// nor one without an owner, and everyone who asked hears something.
/// </summary>
public sealed class FeedRaceTests
{
    /// <summary>How many times each meeting is tried, since one try may never make the two meet.</summary>
    private const int Rounds = 200;

    /// <summary>How long real time is given for everyone to come to the meeting.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>How long real time is given for a picture before it counts as one no camera sent.</summary>
    private static readonly TimeSpan FoundNoCamera = TimeSpan.FromMilliseconds(50);

    /// <summary>
    /// Five proofs at once share one opening. All five get its picture, and no program is left after them.
    /// </summary>
    [Test]
    public async Task FiveProofsAtOnce_OpenOneProgram()
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var bench = new FeedBench();
            var proofs = await MeetAsync(5, _ => bench.Hardware.ProveAsync(CancellationToken.None));
            await bench.FinishOpeningAsync(Task.WhenAll(proofs), opening: 1);

            Assert.That((bench.Port.Openings, bench.Port.MostPrograms, bench.Port.Programs), Is.EqualTo((1, 1, 0)),
                $"round {round}");
        }
    }

    /// <summary>
    /// An opening's call-off meets its first good picture. Either the picture came first, and the camera is open and
    /// serves, or the call-off did, and no program is left.
    /// </summary>
    [Test]
    public async Task ACallOffThatMeetsTheFirstPicture_LeavesAnOpenCamera_OrNoProgram()
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var bench = new FeedBench();
            using var callOff = new CancellationTokenSource();
            var opening = bench.Hardware.OpenAsync(callOff.Token);
            await bench.FeedAsync(1);

            await MeetAsync(2, number =>
            {
                if (number == 0) bench.Clock.Advance(FeedBench.Pace);
                else callOff.Cancel();
                return Task.CompletedTask;
            });
            bool isOpen = await CameraBench.OutcomeOfAsync(opening) is null;

            Assert.That(bench.Port.Programs, Is.EqualTo(isOpen ? 1 : 0), $"round {round}, open: {isOpen}");
            if (!isOpen) continue;

            await AssertServesAsync(bench);
        }
    }

    /// <summary>
    /// A proof that has its picture closes the camera as somebody else opens it. The opening always ends on a camera
    /// that is open and serves, with never a second program.
    /// </summary>
    [Test]
    public async Task AProofsClosingThatMeetsAnOpening_LeavesTheCameraOpen()
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var bench = new FeedBench();
            var proof = bench.Hardware.ProveAsync(CancellationToken.None);
            await bench.FeedAsync(1);

            // The proof is given its picture on other threads, so an opening that comes a little later each round
            // comes before its look at who keeps the camera open, at it and after it.
            bench.Clock.Advance(FeedBench.Pace);
            Thread.SpinWait(round * 20);
            var opening = bench.Hardware.OpenAsync(CancellationToken.None);
            await SendPicturesUntilAsync(opening, bench);

            Assert.That(await CameraBench.OutcomeOfAsync(opening), Is.Null, $"round {round}, the opening");
            Assert.That(await CameraBench.OutcomeOfAsync(proof), Is.Null, $"round {round}, the proof");
            Assert.That((bench.Port.Programs, bench.Port.MostPrograms), Is.EqualTo((1, 1)), $"round {round}");
            await AssertServesAsync(bench);
        }
    }

    /// <summary>The driver's stop meets the start's check, and whoever comes first, no program is left.</summary>
    [Test]
    public async Task AStopThatMeetsTheStartsCheck_LeavesNoProgram()
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var bench = new FeedBench();

            // A little later each round, so the stop comes before the check begins, as it does and after it.
            var both = await MeetAsync(2, number =>
            {
                if (number == 0) return bench.Driver.QualifyAsync(CancellationToken.None);
                Thread.SpinWait(round * 5);
                return bench.Driver.StopAsync(CancellationToken.None);
            });
            var qualification = await CameraBench.OutcomeOfAsync(both[0]);
            var stop = await CameraBench.OutcomeOfAsync(both[1]);

            Assert.Multiple(() =>
            {
                Assert.That(qualification, Is.Not.Null, $"round {round}");
                Assert.That(stop, Is.Null, $"round {round}");
                Assert.That(bench.Port.Programs, Is.Zero, $"round {round}");
            });
        }
    }

    /// <summary>
    /// A caller asks as the program dies. It hears why, whether it still joined those waiting or came a moment later.
    /// </summary>
    [Test]
    public async Task ACallThatMeetsTheLoss_AlwaysHearsWhy()
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var (bench, feed) = await FeedBench.OpenAsync();
            Task asked = Task.CompletedTask;

            await MeetAsync(2, number =>
            {
                if (number == 0) feed.Die();
                else asked = bench.AskAsync();
                return Task.CompletedTask;
            });

            Assert.That(await FeedBench.CauseOfAsync(asked), Is.Not.Null, $"round {round}");
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)), $"round {round}");
        }
    }

    /// <summary>Sees the open camera give one more picture, and closes it.</summary>
    private static async Task AssertServesAsync(FeedBench bench)
    {
        var asked = bench.AskAsync();
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.StillOfAsync(asked);
        await bench.Hardware.CloseAsync();
    }

    /// <summary>
    /// Lets picture after picture come until this call has ended, since nobody can tell which one it waits for. Each is
    /// read before the next, but for one that found no camera to send it, or the camera would look quiet.
    /// </summary>
    private static async Task SendPicturesUntilAsync(Task ended, FeedBench bench)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!ended.IsCompleted && !patience.IsCancellationRequested)
        {
            await Task.WhenAny(ended, Task.Delay(TimeSpan.FromMilliseconds(1)));
            int read = bench.Port.PicturesRead;
            bench.Clock.Advance(FeedBench.Pace);
            SpinWait.SpinUntil(
                () => ended.IsCompleted || bench.Port.Programs == 0 || bench.Port.PicturesRead > read,
                FoundNoCamera);
        }
    }

    /// <summary>Has this many threads begin their call at the same moment, and gives the calls once all have.</summary>
    private static async Task<Task[]> MeetAsync(int threads, Func<int, Task> begin)
    {
        using var together = new Barrier(threads);
        var begun = Enumerable.Range(0, threads).Select(number => Task.Factory.StartNew(() =>
        {
            Assert.That(together.SignalAndWait(Patience), Is.True, "not everyone came");
            return begin(number);
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        // Each task here is a thread whose result is the call it began, so the calls themselves may still run.
        return await Task.WhenAll(begun);
    }
}
