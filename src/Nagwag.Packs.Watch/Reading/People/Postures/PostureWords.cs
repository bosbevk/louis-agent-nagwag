using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.People;

namespace Nagwag.Packs.Watch.Reading.People.Postures;

/// <summary>Our own words for each posture, in a sentence and on a photo.</summary>
public static class PostureWords
{
    /// <summary>The posture in a sentence, such as "bent down"; empty when it can't be told.</summary>
    public static string Tell(this PersonPosture posture) => posture switch
    {
        PersonPosture.Lying => MessageText.Format(PeopleMessage.LyingDown),
        PersonPosture.BentDown => MessageText.Format(PeopleMessage.BentDown),
        PersonPosture.CannotTell => "",
        _ => posture.Wire()
    };

    /// <summary>
    /// The posture as it stands on a photo; empty for what is only ever told, since a photo can't show that somebody
    /// climbs or leaves.
    /// </summary>
    public static string TellOnPhoto(this PersonPosture posture) =>
        posture is PersonPosture.Climbing or PersonPosture.Leaving ? "" : posture.Tell();
}
