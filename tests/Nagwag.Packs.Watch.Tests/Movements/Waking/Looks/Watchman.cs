using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;

/// <summary>
/// The AI that is woken, by a script: each turn it looks, through the real tool and a pretend camera, and then says
/// what the test wrote.
/// </summary>
internal sealed class Watchman
{
    private readonly AwakeRig _rig;
    private readonly LookTools _tools;
    private readonly List<string> _heard = [];
    private (string Reading, string Said, Finding? Finding) _next;

    /// <summary>What the reader says now.</summary>
    private string _reply = "";

    /// <summary>One that is woken by this rig, whose reader gives places when it has limits for them.</summary>
    public Watchman(AwakeRig rig, SeenLimits? places = null)
    {
        _rig = rig;
        Reader = new PretendModel(_ => LookRig.Reply(_reply));
        Camera = new StagedCamera(rig.Clock);
        _tools = new LookTools(rig.Turn, new EyePhotographer(Camera.OpenAsync, PhotoLimits.Default, rig.Clock),
            new PictureReader(Reader, ReadingLimits.Default with { Places = places }, TimeProvider.System),
            EventPhotoLimits.Default, rig.People);
        rig.Model = (_, stop) => TakeTurnAsync(stop);
    }

    /// <summary>The Eye's camera.</summary>
    public StagedCamera Camera { get; }

    /// <summary>The model that reads the photos.</summary>
    public PretendModel Reader { get; }

    /// <summary>What it was told of each photo.</summary>
    public IReadOnlyList<string> Heard => _heard;

    /// <summary>What happens once it has looked and before it ends its turn; nothing until a test says so.</summary>
    public Action BeforeItsEnd { get; set; } = () => { };

    /// <summary>What the reader answers to its question in each turn; with none it asks nothing.</summary>
    public string? Answer { get; set; }

    /// <summary>From now on the reader answers this, and it says this; no finding leaves its turn open.</summary>
    public void Expect(string reading, string said, Finding? finding = Finding.SomethingNew) =>
        _next = (reading, said, finding);

    /// <summary>One turn.</summary>
    private async Task TakeTurnAsync(CancellationToken stop)
    {
        _reply = _next.Reading;
        _heard.Add(await _tools.LookNow(cancellationToken: stop));
        if (Answer is { } answer)
        {
            _reply = answer;
            await _tools.LookNow("Is anybody there?", stop);
        }

        BeforeItsEnd();
        if (_next.Finding is { } finding) _rig.Turn.TryConclude(finding, _next.Said, stop);
    }
}
