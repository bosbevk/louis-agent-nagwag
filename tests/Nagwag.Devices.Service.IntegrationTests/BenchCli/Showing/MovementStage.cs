using System.Text;
using LouisAgent.Choices;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.WatchPack.Noticing;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Telling;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing;

/// <summary>
/// What a test needs to have somebody move before a whole pretend Eye, beside a whole chat that listens to it, and to
/// find what a model may never be sent of the photo that brings.
/// </summary>
internal static class MovementStage
{
    /// <summary>How the line of a movement starts.</summary>
    public const string SomethingNoticed = "The Eye noticed something at ";

    /// <summary>How the line of a photo by itself starts.</summary>
    public const string ByItself = "The photo by itself for the movement of ";

    /// <summary>What stands in the middle of the picture, and in no other text.</summary>
    private const string Middle = "an event photo nobody else has, long enough to be found";

    private static readonly string Presence = DeviceTool.MotionGetPresence.Wire();
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>A small picture by its start and its end.</summary>
    public static byte[] Picture { get; } =
        [0xFF, 0xD8, 0xFF, .. Encoding.ASCII.GetBytes(Middle), 0xFF, 0xD9];

    /// <summary>
    /// An Eye that senses nobody and lets a photo be asked for, in the one state that lasts whatever its sensors say.
    /// Its camera gives the small picture, or this one. With a photo every half second it has its own pictures.
    /// </summary>
    public static async Task<PretendEye> StartInAnAlertAsync(bool hasNoMotors = false, byte[]? picture = null,
        bool hasFastPhotos = false)
    {
        var eye = await PretendEye.StartAsync(hasNoMotors: hasNoMotors, fastPhotos: hasFastPhotos);
        try
        {
            eye.Camera.Show(picture ?? Picture);
            await eye.RaiseAlertAsync();
            return eye;
        }
        catch
        {
            // It has the port, which the next test's Eye needs.
            await eye.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Starts beside this chat what the program starts, on a health read of this Eye. What it has to say goes here, if
    /// the test listens.
    /// </summary>
    public static async Task<EventListening> ListenAsync(BenchChat chat, PretendEye eye, LineLog log,
        EventPhotoLimits limits, Action<News>? tell = null)
    {
        var opening = await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default);
        Assert.That(opening.Health, Is.Not.Null, opening.Failure);
        return chat.Pack!.StartListening(opening, opensPhotos: true, limits, log, tell ?? (_ => { }));
    }

    /// <summary>The newest event the Eye says it opened, or none.</summary>
    public static async Task<NoticedEvent?> ReadNewestEventAsync(PretendEye eye) =>
        (await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default)).Health!.NewestEvent;

    /// <summary>
    /// Has both sensors notice somebody who came just now, and waits until the log has it and the Eye has its event.
    /// </summary>
    public static Task MoveAsync(PretendEye eye, LineLog log, int movement) => MoveAsync(eye,
        () => log.Lines.Count(line => line.StartsWith(SomethingNoticed)) == movement, movement);

    /// <summary>
    /// Has both sensors notice somebody who came just now. They go on doing so until the chat has it and the Eye, which
    /// reads them by itself and may come later, has opened its event.
    /// </summary>
    /// <param name="eye">The Eye they move before.</param>
    /// <param name="isHeard">Whether the chat has this movement.</param>
    /// <param name="movement">Which movement before this Eye it is, the first one 1.</param>
    /// <param name="opensAnEvent">Whether the Eye takes it for a new event. If not, only the chat is waited for.
    /// </param>
    public static async Task MoveAsync(PretendEye eye, Func<bool> isHeard, int movement, bool opensAnEvent = true)
    {
        eye.Presence.Sense(Reading(someone: false));
        // Only after two asks was a no surely heard, and the radar's yes is news again ten seconds after its last one.
        await PassAsksAsync(eye, movement == 1 ? 2 : 11);
        var before = (await ReadNewestEventAsync(eye))?.EventId;
        eye.Presence.Sense(Reading(someone: true));
        // Both came in one answer, so once the chat has it, it heard all of the movement.
        await UntilAsync(isHeard, $"Movement {movement} in the chat");
        if (opensAnEvent)
            await UntilAsync(async () => (await ReadNewestEventAsync(eye))?.EventId != before,
                $"The Eye's event for movement {movement}");

        eye.Presence.Sense(Reading(someone: false));
    }

    /// <summary>What a text holds that the AI may not have, for a photo kept at this path.</summary>
    public static List<string> FindLeaks(string sent, string path)
    {
        // A text inside JSON has its backslashes doubled, so a path is looked for by the names in it.
        (string Leak, string Sign)[] signs =
        [
            ("a link", "nagwag://"),
            ("the picture", Convert.ToBase64String(Picture)[8..40]),
            ("the picture as text", Middle),
            ("a path", Path.GetFileName(path)),
            ("a path", "pretend-photos-"),
            ("the Eye's sentence", "Taken at ")
        ];
        return
        [
            .. signs.Where(sign => sent.Contains(sign.Sign, StringComparison.OrdinalIgnoreCase))
                .Select(sign => sign.Leak).Distinct()
        ];
    }

    /// <summary>All that a model was sent once the person wrote one more line, which it holds too.</summary>
    public static async Task<string> SendALineAsync(BenchChat chat)
    {
        await chat.CallAsync(EyeCall.Pan(15));
        var sent = string.Join('\n', chat.Sent.All.SelectMany(request => request.Parts.Values));
        Assert.That(sent, Does.Contain("Go on."), "the person's line is among what is searched");
        return sent;
    }

    /// <summary>Waits until the Eye was asked about its sensors this many times more.</summary>
    public static Task PassAsksAsync(PretendEye eye, int more)
    {
        var enough = eye.Calls.CountOf(Presence) + more;
        return UntilAsync(() => eye.Calls.CountOf(Presence) >= enough, $"{more} more asks");
    }

    /// <summary>Waits until this holds, and fails naming it when it never does.</summary>
    /// <param name="holds">What is waited for.</param>
    /// <param name="what">Its name in the failure.</param>
    /// <param name="tellWhatIs">Says what there is instead, for the failure; none when the name says enough.</param>
    public static Task UntilAsync(Func<bool> holds, string what, Func<string>? tellWhatIs = null) =>
        UntilAsync(() => Task.FromResult(holds()), what, tellWhatIs);

    /// <summary>The same, for what has to be asked for.</summary>
    public static async Task UntilAsync(Func<Task<bool>> holds, string what, Func<string>? tellWhatIs = null)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!await holds())
        {
            if (over.IsCancellationRequested)
                Assert.Fail($"{what} never came in {Patience}. {tellWhatIs?.Invoke()}".TrimEnd());
            await Task.Delay(TimeSpan.FromMilliseconds(10), CancellationToken.None);
        }
    }

    /// <summary>What both sensors read, with someone four metres off or nobody.</summary>
    public static PresenceReading Reading(bool someone) =>
        new(new RadarReading(someone, someone ? 4 : 0), new HeatReading(someone));
}
