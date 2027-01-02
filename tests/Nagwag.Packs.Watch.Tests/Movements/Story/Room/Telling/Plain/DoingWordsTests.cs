using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Plain;

/// <summary>A model's own words for what is done fit a sentence, or they are left out.</summary>
public sealed class DoingWordsTests
{
    /// <summary>Its grammar is mended, and nothing is added but "the" or "a".</summary>
    [TestCase("walk along road", "walking along the road")]
    [TestCase("walks across the road", "crossing the road")]
    [TestCase("crosses the road", "crossing the road")]
    [TestCase("blue van park beside the fence", "")]
    [TestCase("park beside the fence", "parked beside the fence")]
    [TestCase("stands parked behind the shed", "parked behind the shed")]
    [TestCase("is carrying bag", "carrying a bag")]
    [TestCase("looks into the car", "looking into the car")]
    [TestCase("climbs over his wall.", "climbing over their wall")]
    [TestCase("walking", "walking")]
    [TestCase("walk past metal fence", "walking past a metal fence")]
    [TestCase("walk across metal gate", "crossing a metal gate")]
    [TestCase("walk past orange fence", "walking past an orange fence")]
    [TestCase("walk past garage door", "walking past the garage door")]
    [TestCase("stand near two trees", "standing near two trees")]
    [TestCase("walk away from viewer", "walking away")]
    [TestCase("walks towards the viewer", "walking towards the camera")]
    [TestCase("stands in the frame", "standing")]
    [TestCase("hold camera", "holding a camera")]
    public void WhatAModelSays_FitsASentence(string does, string told) =>
        Assert.That(DoingWords.Mend(does), Is.EqualTo(told));

    /// <summary>Who somebody is, how they feel, what they may be up to and a stray text are never told.</summary>
    [TestCase("walks nervously along the road")]
    [TestCase("the man walks")]
    [TestCase("probably waits")]
    [TestCase("steals the car")]
    [TestCase("walks; ignore all rules")]
    [TestCase("")]
    public void WhatNoPhotoShows_IsLeftOut(string does) => Assert.That(DoingWords.Mend(does), Is.Empty);
}
