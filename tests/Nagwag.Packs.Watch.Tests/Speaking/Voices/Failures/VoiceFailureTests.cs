using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Failures;

/// <summary>Why a voice made no sound goes on the log by a name of its own for each reason.</summary>
public class VoiceFailureTests
{
    /// <summary>Each reason has the name written out here.</summary>
    [TestCase(VoiceFailure.NoKey, "no_key")]
    [TestCase(VoiceFailure.NotInstalled, "not_installed")]
    [TestCase(VoiceFailure.NotReached, "not_reached")]
    [TestCase(VoiceFailure.Refused, "refused")]
    [TestCase(VoiceFailure.TimedOut, "timed_out")]
    [TestCase(VoiceFailure.BrokenOff, "broken_off")]
    [TestCase(VoiceFailure.BadSound, "bad_sound")]
    [TestCase(VoiceFailure.TooLong, "too_long")]
    [TestCase(VoiceFailure.NotStarted, "not_started")]
    [TestCase(VoiceFailure.ExitFailed, "exit_failed")]
    [TestCase(VoiceFailure.StillRunning, "still_running")]
    public void EachFailure_HasItsOwnName(VoiceFailure failure, string name) =>
        Assert.That(
            typeof(VoiceFailure).GetField(failure.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name,
            Is.EqualTo(name));

    /// <summary>The eleven are every failure there is, so a twelfth must be named here too.</summary>
    [Test]
    public void TheEleven_AreEveryFailure() =>
        Assert.That(Enum.GetValues<VoiceFailure>(), Is.EquivalentTo((VoiceFailure[])
        [
            VoiceFailure.NoKey, VoiceFailure.NotInstalled, VoiceFailure.NotReached, VoiceFailure.Refused,
            VoiceFailure.TimedOut, VoiceFailure.BrokenOff, VoiceFailure.BadSound, VoiceFailure.TooLong,
            VoiceFailure.NotStarted, VoiceFailure.ExitFailed, VoiceFailure.StillRunning
        ]));
}
