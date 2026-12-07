using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Speech;

namespace Nagwag.Devices.Emulators.Tests.Speech;

/// <summary>
/// The pretend speaker keeps every utterance it was asked to say, with its volume, in the order it was said.
/// </summary>
public class PretendSpeakerTests
{
    /// <summary>A speaker that was never asked has said nothing.</summary>
    [Test]
    public void AtFirst_NothingIsSaid() =>
        Assert.That(new PretendSpeaker().Said, Is.Empty);

    /// <summary>Three utterances said are kept with their volumes, in order.</summary>
    [Test]
    public async Task ThreeUtterances_AreKeptWithTheirVolumes_InOrder()
    {
        var speaker = new PretendSpeaker();

        await speaker.SpeakAsync("Good evening.", 60, CancellationToken.None);
        await speaker.SpeakAsync("You are on camera.", 60, CancellationToken.None);
        await speaker.SpeakAsync("Please leave.", 70, CancellationToken.None);

        Assert.That(speaker.Said,
            Is.EqualTo(new[]
            {
                new Utterance("Good evening.", 60), new Utterance("You are on camera.", 60),
                new Utterance("Please leave.", 70)
            }));
    }

    /// <summary>An utterance whose caller has already given up isn't said, and isn't kept.</summary>
    [Test]
    public void AnUtteranceAlreadyCancelled_Throws_AndIsNotKept()
    {
        var speaker = new PretendSpeaker();

        Assert.That(async () => await speaker.SpeakAsync("Hello.", 60, new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(speaker.Said, Is.Empty);
    }

    /// <summary>
    /// With the speaker failed, an utterance fails as a real driver's would, naming the speaker and why, and isn't
    /// kept as said.
    /// </summary>
    [Test]
    public void WithTheSpeakerFailed_AnUtteranceFailsNamingIt_AndIsNotKept()
    {
        var speaker = new PretendSpeaker();
        speaker.Answer(new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.Overheated));

        var failure = Assert.ThrowsAsync<PartFailedException>(() => speaker.SpeakAsync("Hello.", 60,
            CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.Speaker));
            Assert.That(failure?.Reason, Is.EqualTo(PartReason.Overheated));
            Assert.That(speaker.Said, Is.Empty);
        });
    }

    /// <summary>A new speaker answers for itself, ok, and then the failure a test sets.</summary>
    [Test]
    public async Task TheSpeaker_AnswersOk_ThenTheFailureSet()
    {
        var speaker = new PretendSpeaker();
        var quiet = new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.Overheated);

        var before = await speaker.CheckHealthAsync(CancellationToken.None);
        speaker.Answer(quiet);
        var after = await speaker.CheckHealthAsync(CancellationToken.None);

        Assert.That(before, Is.EqualTo(new[] { PartHealth.Ok(DevicePart.Speaker) }));
        Assert.That(after, Is.EqualTo(new[] { quiet }));
    }
}
