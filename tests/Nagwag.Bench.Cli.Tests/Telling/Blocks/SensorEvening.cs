using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using Nagwag.Packs.Watch.Telling.Sources;
using static Nagwag.Bench.Cli.Tests.Telling.ToldLinesRig;

namespace Nagwag.Bench.Cli.Tests.Telling.Blocks;

/// <summary>The sensors, the AI's turns and the chat, by seconds since the first movement.</summary>
internal sealed class SensorEvening : IAsyncDisposable
{
    private readonly ToldLinesRig _rig = new(awaitsPhotos: true);
    private readonly AwakeHost _host;
    private readonly Dictionary<double, News.Walk> _walks = [];

    public SensorEvening()
    {
        _host = new AwakeHost(null!, Told.Say, Told.SayBeside, Told.SayPassing, _rig.Clock,
            new WatchNotes(_rig.Clock));
        Lines = new MovementLines(Told.Tell, _rig.Clock, Told.Withdraw);
        Lines.LookAfter();
    }

    public ToldLines Told => _rig.Told;
    public MovementLines Lines { get; }

    public void Motion(double at, bool isFromTheStart = false)
    {
        PassTo(at);
        var walk = _walks[at] = new News.Walk(Began.AddSeconds(at));
        Lines.Tell(new News(EyeNews.MotionNoticed, walk.Began, walk) { IsFromTheStart = isFromTheStart });
    }

    public void Radar(double at, double of, bool isFromTheStart = false)
    {
        PassTo(at);
        Lines.Tell(new News(EyeNews.RadarNoticed, _walks[of].Began, _walks[of]) { IsFromTheStart = isFromTheStart });
    }

    /// <summary>The news of a movement that began some time before it came.</summary>
    public void MotionOfBefore(double at, double began, bool isFromTheStart)
    {
        PassTo(at);
        var walk = _walks[began] = new News.Walk(Began.AddSeconds(began));
        Lines.Tell(new News(EyeNews.MotionNoticed, walk.Began, walk) { IsFromTheStart = isFromTheStart });
    }

    public void EndVisit() => Lines.Hear(SensorsNow.Nothing);

    public void Nobody(double at, double photo) => Look(at, photo, "nobody", HelperSight.Nobody, people: 0);

    public void OnlyTheModelSeesNobody(double at, double photo)
    {
        PassTo(at);
        _host.TellFinding(new HelperFinding(HelperName.LookingAgent, "nobody", HelperSight.Nobody,
            Began.AddSeconds(photo))
        { People = 0 });
    }

    /// <summary>The program tells this of a photo of nobody.</summary>
    public void Words(string said, double photo)
    {
        OnlyTheModelSeesNobody(at: photo, photo);
        _host.Tell(new AwakeNews(Began, Said: null, Why: null, HasPhoto: false, PhotoAt: Began.AddSeconds(photo))
        {
            Steps = said
        }, new NewsOrigin(NoticingSensors.Radar, Guid.NewGuid()));
    }

    public void Somebody(double at, double photo) => Look(at, photo, "1 person", HelperSight.Somebody, people: 1);

    /// <summary>The AI's turn ends with nothing new, so the sensors' line is given on, as the log has it.</summary>
    public void TurnOver(double at, double of)
    {
        PassTo(at);
        Lines.ShowSeen([new Moved(_walks[of].Began, NoticingSensors.MotionSensor)]);
        Lines.BeginTurn();
    }

    /// <summary>Goes on to this second in steps, and lets the chat say what each brings.</summary>
    public void PassTo(double second)
    {
        Told.WaitUntilSaid();
        while (Left() > TimeSpan.Zero)
        {
            _rig.Clock.Advance(Left() < TimeSpan.FromSeconds(1) ? Left() : TimeSpan.FromSeconds(1));
            Told.WaitUntilSaid();
        }

        return;

        TimeSpan Left() => Began.AddSeconds(second) - _rig.Clock.GetUtcNow();
    }

    public async Task UntilSaidAsync(params string[] texts) =>
        Assert.That(await SaidAsync(), Is.EqualTo(texts));

    /// <summary>All that was said, once the chat has ended and nothing waits any more.</summary>
    public async Task<string[]> SaidAsync()
    {
        await Told.DisposeAsync();
        return [.. _rig.Screen.Texts];
    }

    public ValueTask DisposeAsync() => _rig.DisposeAsync();

    private void Look(double at, double photo, string words, HelperSight sees, int people)
    {
        PassTo(at);
        foreach (var who in (HelperName[])[HelperName.PersonFinder, HelperName.LookingAgent])
            _host.TellFinding(new HelperFinding(who, words, sees, Began.AddSeconds(photo)) { People = people });
    }
}
