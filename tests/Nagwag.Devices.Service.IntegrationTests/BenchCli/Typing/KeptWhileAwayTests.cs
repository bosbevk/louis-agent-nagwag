using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typing;

/// <summary>
/// The real chat while its Eye has gone: a question about the kept events is answered from this computer, and nothing
/// that needs an Eye runs for it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class KeptWhileAwayTests
{
    /// <summary>
    /// The look-up runs with no Eye at all. A turn or a photo the model asks for in that same message is refused, and
    /// nobody is asked for a yes that could run it.
    /// </summary>
    [Test]
    public async Task AQuestionOfYesterday_IsLookedUp_AndNoOrderRuns()
    {
        var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await eye.DisposeAsync();

            var line = woken.TypeWhileAway("what happened yesterday");
            var found = await chat.SayAsync(line!, Call("FindEvents", ("day", "yesterday")));
            var turned = await chat.SayAsync(line!, EyeCall.Pan(15).Written());
            var taken = await chat.SayAsync(line!, Call("ShowPhoto"));

            Assert.Multiple(() =>
            {
                Assert.That(line, Does.EndWith("what happened yesterday").And.Contain("The Eye can't be heard"));
                Assert.That(woken.TypeWhileAway("is anybody there?"), Is.Empty);
                Assert.That(found.Read, Does.Contain("kept"));
                Assert.That(found.Asked, Is.Empty);
                Assert.That((turned.Asked, taken.Asked), Is.EqualTo(((AskedCall[])[], (AskedCall[])[])));
                Assert.That(eye.Camera.Orders, Is.Empty);
                Assert.That(photos.Viewer.Given, Is.Empty);
            });
        });
    }
}
