namespace Nagwag.Bench.Cli.Tests.ModelView.Claims.Words;

/// <summary>What a small model leaves out now and then, and the program adds to its answer.</summary>
public sealed class OwedWordsTests
{
    private const string LastSeen = "I last saw the woman in the blue dress at 07:29.";

    /// <summary>Who was last seen goes with the sensors, before a question, unless the answer has that time.</summary>
    [TestCase("The radar notices movement.", $"The radar notices movement. {LastSeen}")]
    [TestCase("The radar notices movement. Want a photo?", $"The radar notices movement. {LastSeen} Want a photo?")]
    [TestCase("The radar notices movement. I last saw a woman at 07:29.",
        "The radar notices movement. I last saw a woman at 07:29.")]
    [TestCase("I can tell you what I saw at 07:29.", $"I can tell you what I saw at 07:29. {LastSeen}")]
    public async Task WhoWasLastSeen_IsSaidBesideTheSensors(string answer, string read)
    {
        using var chat = new GuardedChat("CALL", answer) { LastSeen = LastSeen };

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
    }

    /// <summary>With nothing read of now, nobody asked who was there.</summary>
    [Test]
    public async Task WithNoReading_NobodyIsAdded()
    {
        using var chat = new GuardedChat("You're welcome.") { Line = "thanks", LastSeen = LastSeen };

        Assert.That(await chat.AskAsync(), Is.EqualTo("You're welcome."));
    }

    /// <summary>What the person read before the tool was called isn't added behind it once more.</summary>
    [Test]
    public async Task WhatWasReadBeforeTheCall_IsNotOwed()
    {
        using var chat = new GuardedChat("This is a pretend Eye. It's 40 degrees in there.", "All is on.")
        {
            Line = "tell me more",
            Health = "Pretend, so nothing real happens there: the camera."
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo("This is a pretend Eye. All is on."));
    }

    /// <summary>A pretend camera makes it a pretend Eye, and a pretend siren beside a real one doesn't.</summary>
    [TestCase("Pretend, so nothing real happens there: the camera, the radar.", "All good.",
        "All good. This is a pretend Eye.")]
    [TestCase("Pretend, so nothing real happens there: the camera.", "All good on this pretend Eye.",
        "All good on this pretend Eye.")]
    [TestCase("Pretend, so nothing real happens there: the heat camera.", "All good.", "All good.")]
    [TestCase("No part of it is pretend.", "All good.", "All good.")]
    public async Task APretendEye_IsSaidToBeOne(string health, string answer, string read)
    {
        using var chat = new GuardedChat("Fine.", answer) { Line = "how are you", Health = health };

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
    }

    /// <summary>That a dress was opened for a top is the program's to say, and "I found none" is wrong then.</summary>
    [TestCase("I did not find any photos of a woman in a blue top. I opened two photos.")]
    [TestCase("I opened two photos.")]
    public async Task AGarmentTakenAlong_IsToldByTheProgram(string answer)
    {
        using var chat = new GuardedChat("None.", answer)
        {
            Line = "all pics of the woman in the blue top",
            Photos = "These photos were handed over.\nGarments with another name that were taken along: dress. The " +
                     "program tells the person so itself, so don't."
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo(
            "I opened two photos. I also opened what I had noted as a dress."));
    }

    /// <summary>How many photos more fit is the program's to say, and never the model's.</summary>
    [TestCase("I found a man. There are no more photos of him.")]
    [TestCase("I found a man.")]
    [TestCase("I found a man. I have shown you all the pictures that match.")]
    [TestCase("There are no pictures of a guy in blue. I found a man.")]
    [TestCase("I found a man. Name a day or a time and I'll show others.")]
    public async Task MorePhotos_AreCountedByTheProgram(string answer)
    {
        using var chat = new GuardedChat("None.", answer)
        {
            Line = "all pics of the man in blue",
            Photos = "These photos were handed over.\nPhotos that fit too and weren't opened: 14. Moments: 2."
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo(
            "I found a man. More photos fit that I didn't open: 14. Name a day or a time and I'll show others."));
    }
}
