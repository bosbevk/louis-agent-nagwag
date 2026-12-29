using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading;

/// <summary>
/// What a model that may not see pictures at all is believed to have seen, and what the AI hears of one that can't.
/// </summary>
public sealed class PictureSightTests
{
    /// <summary>A form filled in with nothing seen and nobody there, which a blind model can fill in too.</summary>
    private const string NothingThere = """
        {"seen":[],"cannot_tell":["The rest."],"people":"none","writing_to_you":false}
        """;

    /// <summary>A form that names something beside nobody there.</summary>
    private const string AGate = """
        {"seen":[{"what":"A gate.","pictures":[1]}],"cannot_tell":[],"people":"none","writing_to_you":false}
        """;

    /// <summary>
    /// An untried model that saw nothing at all is not believed when it says nobody is there. One that sees, or one
    /// that named something, is.
    /// </summary>
    [TestCase(PictureSight.Untried, NothingThere, PeopleSeen.CannotTell)]
    [TestCase(PictureSight.Untried, AGate, PeopleSeen.None)]
    [TestCase(PictureSight.Yes, NothingThere, PeopleSeen.None)]
    public async Task AnEmptyList_FromAnUntriedModel_IsNeverNobody(PictureSight sight, string form, PeopleSeen people)
    {
        var reader = new PictureReader(PretendModel.Saying(form), ReadingLimits.Default, TimeProvider.System, sight);

        var reading = await reader.ReadAsync(ReadingTry.Jpegs(1), CancellationToken.None);

        Assert.That(reading.People, Is.EqualTo(people));
    }

    /// <summary>With a model that can't see, the AI hears that, and no picture is taken for it.</summary>
    [Test]
    public async Task AModelThatCantSee_IsSaid_AndNoPictureIsTaken()
    {
        var taken = false;
        var photographer = new EyePhotographer(null, PhotoLimits.Default);
        var tools = new ViewTools(photographer, screen: null!, reader: null, () => taken = true,
            new PeopleInThisChat(PeopleLimits.Default), PictureSight.No);

        var told = await tools.DescribeView(CancellationToken.None);

        Assert.That(told, Is.EqualTo("The AI model in use can't see pictures, so no picture was taken and none was " +
                                     "sent. What the camera sees isn't known."));
        Assert.That(taken, Is.False);
    }
}
