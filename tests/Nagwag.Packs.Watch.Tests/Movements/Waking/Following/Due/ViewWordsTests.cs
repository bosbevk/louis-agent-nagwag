using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due;

/// <summary>The person reads of their own place, and never of the picture a model looked at.</summary>
public sealed class ViewWordsTests
{
    /// <summary>The picture goes, and what was seen in it stays.</summary>
    [TestCase("She is on the right side of the frame.", "She is on the right.")]
    [TestCase("A van stands in the left corner of the image.", "A van stands on the left.")]
    [TestCase("He is walking away from viewer.", "He is walking away.")]
    [TestCase("He is walking away from the viewer.", "He is walking away.")]
    [TestCase("He walks towards viewer.", "He walks towards the camera.")]
    [TestCase("In the image, a man waits.", "A man waits.")]
    [TestCase("The image shows a man at the van.", "A man at the van.")]
    [TestCase("There are two people in the scene.", "There are two people.")]
    [TestCase("Nobody is in the scene.", "Nobody is there.")]
    [TestCase("A man is still in the frame, waiting.", "A man is still there, waiting.")]
    [TestCase("She is gone from the view.", "She is gone.")]
    [TestCase("She has left the frame.", "She has left.")]
    [TestCase("Now the scene is quiet.", "Now the place is quiet.")]
    public void ThePicture_IsNeverNamed(string words, string told) =>
        Assert.That(ViewWords.Mend(words), Is.EqualTo(told));

    /// <summary>A frame that is a thing in the place is no picture.</summary>
    [TestCase("He leans on the frame of the door.")]
    [TestCase("He leans on the door frame.")]
    [TestCase("She is on the right side of the gate.")]
    [TestCase("She has left the gate.")]
    public void AThingOfThePlace_Stays(string words) => Assert.That(ViewWords.Mend(words), Is.EqualTo(words));
}
