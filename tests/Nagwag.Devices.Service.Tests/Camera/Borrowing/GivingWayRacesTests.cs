using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Health.Reporting;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using static Nagwag.Devices.Service.Camera.CameraPictures;

namespace Nagwag.Devices.Service.Tests.Camera.Borrowing;

/// <summary>
/// What happens to a borrowed camera when two things come in the same moment, each two hundred times over on a camera
/// of its own: however they fall, the camera is free afterwards and works for everybody.
/// </summary>
public sealed class GivingWayRacesTests
{
    private const int Rounds = 200;

    /// <summary>How long a test waits, in real time, for what must come.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The camera comes free just as the three seconds are up. The ordinary picture has it or is refused, and it is
    /// never left taken.
    /// </summary>
    [Test]
    public async Task ItComesFreeAsTheThreeSecondsAreUp_ItIsNeverLeftTaken()
    {
        var taken = 0;
        for (var round = 0; round < Rounds; round++)
        {
            using var rig = new Rig();
            rig.Work.TryBorrow(rig.Ticket, CancellationToken.None, out var borrowed, out _);
            var taking = rig.Work.TakeForPictureAsync(rig.Ticket, CancellationToken.None);
            Assert.That(await rig.Clock.NextTimerMadeAsync(Patience), Is.True, "it waits");

            await MeetAsync(() => rig.Clock.Advance(TimeSpan.FromSeconds(3)), ALittleLater(round, rig.Work.Free));
            var refusal = await taking.WaitAsync(Patience);
            borrowed!.Dispose();
            if (refusal is null)
            {
                taken++;
                rig.Work.Free();
            }

            await AssertItWorksForEverybodyAsync(rig);
        }

        TestContext.Out.WriteLine($"taken {taken}, refused {Rounds - taken}");
    }

    /// <summary>
    /// Both callers leave in the moment the borrowed photo ends. Neither keeps the camera, and the next photo of either
    /// kind comes.
    /// </summary>
    [Test]
    public async Task BothCallersLeaveAtOnce_TheCameraIsFree()
    {
        var ends = new List<(string Borrower, string Ordinary)>();
        for (var round = 0; round < Rounds; round++)
        {
            using var rig = new Rig();
            using var borrower = new CancellationTokenSource();
            using var ordinary = new CancellationTokenSource();
            var borrowing = rig.Pictures.BorrowAsync(PictureRequest.Usual, rig.Ticket, borrower.Token);
            await rig.Camera.Capturing.WaitAsync(Patience);
            var taking = rig.Pictures.TakeAsync(rig.Ticket, ordinary.Token);

            await MeetAsync(ALittleLater(round, borrower.Cancel), ALittleLater(round, ordinary.Cancel),
                rig.Camera.LetGo);

            ends.Add((await EndOfAsync(borrowing), await EndOfAsync(taking)));
            await AssertItWorksForEverybodyAsync(rig);
        }

        Tell(ends);
        // The call-off never waits, so the borrower hears of it a moment later. A photo that ended in that moment is
        // whole, and its caller still there.
        Assert.That(ends.Select(end => end.Borrower), Is.All.AnyOf("left", "gave way", "taken"));
        Assert.That(ends.Select(end => end.Ordinary), Is.All.AnyOf("left", "taken"));
    }

    /// <summary>
    /// Two ordinary pictures ask in the same moment, during a borrowed photo. One of them comes, and the other hears
    /// that the camera is busy as soon as the first has it, with no time gone by.
    /// </summary>
    [Test]
    public async Task TwoOrdinaryOnesAtOnce_OneComes_AndTheOtherHearsAtOnce()
    {
        for (var round = 0; round < Rounds; round++)
        {
            using var rig = new Rig();
            rig.Work.TryBorrow(rig.Ticket, CancellationToken.None, out var borrowed, out _);
            var asked = new Task<CameraWork.Refusal?>[2];

            await MeetAsync(() => asked[0] = rig.Work.TakeForPictureAsync(rig.Ticket, CancellationToken.None),
                () => asked[1] = rig.Work.TakeForPictureAsync(rig.Ticket, CancellationToken.None));
            rig.Work.Free();
            var answers = await Task.WhenAll(asked).WaitAsync(Patience);
            borrowed!.Dispose();

            Assert.That(answers.Select(answer => answer?.Code),
                Is.EquivalentTo(new ToolRefusal?[] { null, ToolRefusal.CameraBusy }));
            rig.Work.Free();
            await AssertItWorksForEverybodyAsync(rig);
        }
    }

    /// <summary>
    /// The call-off meets the end of the borrowed photo. Its caller has a whole photo or hears that it gave way, the
    /// ordinary one comes either way, and the next borrowed one isn't called off.
    /// </summary>
    [Test]
    public async Task TheCallOffMeetsThePhotosEnd_TheOrdinaryOneComesEitherWay()
    {
        var ends = new List<(string Borrower, string Ordinary)>();
        for (var round = 0; round < Rounds; round++)
        {
            using var rig = new Rig();
            var borrowing = rig.Pictures.BorrowAsync(PictureRequest.Usual, rig.Ticket, CancellationToken.None);
            await rig.Camera.Capturing.WaitAsync(Patience);
            Task<Taking> taking = null!;

            await MeetAsync(() => taking = rig.Pictures.TakeAsync(rig.Ticket, CancellationToken.None),
                rig.Camera.LetGo);

            ends.Add((await EndOfAsync(borrowing), await EndOfAsync(taking)));
            await AssertItWorksForEverybodyAsync(rig);
        }

        Tell(ends);
        Assert.That(ends.Select(end => end.Borrower), Is.All.AnyOf("taken", "gave way"));
        Assert.That(ends.Select(end => end.Ordinary), Is.All.EqualTo("taken"));
    }

    /// <summary>
    /// The next photo of either kind comes, one after the other, once one that was refused had its time to come back.
    /// </summary>
    private static async Task AssertItWorksForEverybodyAsync(Rig rig)
    {
        rig.Clock.Advance(CameraWork.TimeToComeBack);
        rig.Camera.LetGo();
        var lent = await EndOfAsync(
            rig.Pictures.BorrowAsync(PictureRequest.Usual, rig.Ticket, CancellationToken.None));
        var taken = await EndOfAsync(rig.Pictures.TakeAsync(rig.Ticket, CancellationToken.None));
        Assert.That((lent, taken), Is.EqualTo(("taken", "taken")), "the photos after it");
    }

    /// <summary>How a photo ended, in one word or two.</summary>
    private static async Task<string> EndOfAsync(Task<Taking> taking)
    {
        try
        {
            return await taking.WaitAsync(Patience) switch
            {
                Taking.Taken => "taken",
                Taking.Refused refused when refused.Why.Contains("was called off") => "gave way",
                Taking.Refused refused => refused.Why,
                var other => other.ToString()
            };
        }
        catch (OperationCanceledException)
        {
            return "left";
        }
    }

    /// <summary>Does this a little later in each round, so either side comes first in some of them.</summary>
    private static Action ALittleLater(int round, Action act) => () =>
    {
        Thread.SpinWait(round * 10);
        act();
    };

    /// <summary>Does these on a thread each, all let go together.</summary>
    private static Task MeetAsync(params Action[] acts)
    {
        var barrier = new Barrier(acts.Length);
        return Task.WhenAll(acts.Select(act => Task.Factory.StartNew(() =>
        {
            barrier.SignalAndWait(Patience);
            act();
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)));
    }

    /// <summary>Writes how often each pair of ends came, so a run shows that the two sides met.</summary>
    private static void Tell(IEnumerable<(string Borrower, string Ordinary)> ends)
    {
        foreach (var (end, times) in ends.CountBy(end => end))
            TestContext.Out.WriteLine($"{times} times: borrowed {end.Borrower}, ordinary {end.Ordinary}");
    }

    /// <summary>
    /// One camera, its photo held until a test lets it go whoever calls it off, on a clock that stands still.
    /// </summary>
    private sealed class Rig : IDisposable
    {
        private readonly CameraStates _states;

        /// <summary>A free camera.</summary>
        public Rig()
        {
            _states = new CameraStates(Clock);
            Work = new CameraWork(_states, Clock);
            Pictures = new CameraPictures(Camera, Work, LonePartCalls.Create(), OpenPace.Create(),
                TimeSpan.FromSeconds(10), PictureRequest.Usual);
        }

        /// <summary>The clock its waits are on.</summary>
        public WatchedClock Clock { get; } = new();

        /// <summary>The camera, deaf to its call-off as a program that runs on is.</summary>
        public HeldCamera Camera { get; } = new(AimAngles.Home, deaf: true);

        /// <summary>What it is busy with.</summary>
        public CameraWork Work { get; }

        /// <summary>What takes its photos.</summary>
        public CameraPictures Pictures { get; }

        /// <summary>The ticket of the one state it is in.</summary>
        public StateTicket Ticket => _states.Ticket;

        /// <summary>The state's lease goes with it.</summary>
        public void Dispose() => _states.Dispose();
    }
}
