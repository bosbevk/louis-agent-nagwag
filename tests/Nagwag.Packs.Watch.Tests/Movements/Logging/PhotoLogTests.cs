using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Logging;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Movements.Logging;

/// <summary>What the chat's log says of each photo the camera was asked for, in its own words.</summary>
public sealed class PhotoLogTests
{
    /// <summary>
    /// Each end has words of its own, with the movement's time in UTC, and none is a warning, which would land on the
    /// person's screen.
    /// </summary>
    [Test]
    public void EachEnd_HasItsOwnWords()
    {
        var log = new KeptLog<PhotoLogTests>();
        var here = new DateTimeOffset(2027, 1, 10, 20, 0, 7, 250, TimeSpan.FromHours(2));

        foreach (var end in Enum.GetValues<PhotoEnd>())
            new PhotoLog(log).Write(new PhotoUse(here, end, Tries: 1, here.AddSeconds(3)));

        const string photo = "The photo by itself for the movement of 2027-01-10T18:00:07.250Z:";
        Assert.That(log.Lines, Is.EqualTo(new[]
        {
            (LogLevel.Information, $"{photo} opened."),
            (LogLevel.Information, $"{photo} the camera was asked, but no photo arrived."),
            (LogLevel.Information, $"{photo} the camera was asked, and the Eye said no."),
            (LogLevel.Information, $"{photo} the camera was asked, but the Eye broke it off since its state changed."),
            (LogLevel.Information, $"{photo} it came, but couldn't be opened here.")
        }));
    }
}
