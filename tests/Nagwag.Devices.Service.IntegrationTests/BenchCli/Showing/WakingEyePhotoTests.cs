using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.IntegrationTests.WatchPack.Noticing;
using Nagwag.Packs.Watch.Movements;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing;

/// <summary>
/// The photo by itself at a whole pretend Eye whose own state gets in between: one that changes under the photo, and
/// one that says it is broken.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class WakingEyePhotoTests
{
    /// <summary>
    /// The Eye wakes for the movement, and an alert breaks off the photo it is taking. The second try opens, as one
    /// line of the log, and what a model is sent later holds nothing of it either.
    /// </summary>
    [Test]
    public async Task APhotoCutOffByTheWaking_IsAskedOnceMore_AndNothingOfItReachesTheAi()
    {
        await using var eye = await PretendEye.StartAsync();
        eye.Camera.Show(Picture);
        using var photos = new PretendPhotos();
        var log = new LineLog();
        var held = eye.Camera.HoldNextPicture();

        await BenchChat.RunAsync(photos, async chat =>
        {
            await using var listening = await ListenAsync(chat, eye, log, EventPhotoLimits.Default);
            await MoveAsync(eye, log, movement: 1);
            await held.WaitAsync(TimeSpan.FromSeconds(20));
            await eye.RaiseAlertAsync();
            await log.WaitForAsync(ByItself);

            Assert.Multiple(() =>
            {
                Assert.That(log.Lines.Where(line => line.StartsWith(ByItself)),
                    Has.One.Items.And.All.EndsWith(": opened."));
                Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(2), "the one broken off, and one more");
                Assert.That(photos.Viewer.Given.Select(photo => photo.Jpeg), Is.EqualTo(new[] { Picture }));
                Assert.That(chat.Sent.All, Is.Empty, "no model was asked anything");
            });

            var sent = await SendALineAsync(chat);
            Assert.That(FindLeaks(sent, photos.Viewer.Given.Single().Path), Is.Empty);
        });
    }

    /// <summary>
    /// An Eye that lost a part it needs goes on noticing, and its camera still works. So the movement has its line,
    /// and its photo too.
    /// </summary>
    [Test]
    public async Task AnEyeInFault_StillGivesALineAndAPhoto()
    {
        await using var eye = await PretendEye.StartAsync();
        eye.Camera.Show(Picture);
        using var photos = new PretendPhotos();
        var log = new LineLog();
        eye.Speaker.Answer(new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.NoResponse));
        // The Eye looks at its parts every half a minute.
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(50));
        while (eye.State != OperatingState.Fault) await Task.Delay(TimeSpan.FromMilliseconds(50), patience.Token);

        await BenchChat.RunAsync(photos, async chat =>
        {
            await using var listening = await ListenAsync(chat, eye, log, EventPhotoLimits.Default);
            await MoveAsync(eye, log, movement: 1);
            await log.WaitForAsync(ByItself);

            Assert.That(eye.State, Is.EqualTo(OperatingState.Fault));
            Assert.That(log.Lines, Has.One.StartsWith(SomethingNoticed));
            Assert.That(log.Lines.Single(line => line.StartsWith(ByItself)), Does.EndWith(": opened."));
            Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1));
        });
    }
}
