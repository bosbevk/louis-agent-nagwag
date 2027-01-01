using Nagwag.Packs.Watch.Movements.Keeping.Finding;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping.Finding;

/// <summary>Which events fit the time and the words somebody looks for.</summary>
public sealed class EventSearchTests
{
    /// <summary>An event from 23:50 to 00:10 fits each time it was going on in, and no other.</summary>
    [TestCase("", "", "", true)]
    [TestCase("2026-12-30", "", "", true)]
    [TestCase("2026-12-31", "", "", true)]
    [TestCase("2026-12-29", "", "", false)]
    [TestCase("2026-12-31", "00:10", "", true)]
    [TestCase("2026-12-31", "00:11", "", false)]
    [TestCase("2026-12-30", "", "23:49", false)]
    [TestCase("2026-12-30", "", "23:50", true)]
    [TestCase("2026-12-30", "23:55", "02:00", true)]
    [TestCase("2026-12-29", "22:00", "06:00", false)]
    [TestCase("", "00:05", "01:00", true)]
    [TestCase("", "22:00", "00:01", true)]
    [TestCase("", "08:00", "17:00", false)]
    public void AnEventOverMidnight_FitsBothDays(string day, string from, string to, bool fits)
    {
        Assert.That(EventSearch.TryParse(day, from, to, [], PeopleWanted.Any, out var search), Is.True);

        var began = new DateTime(2026, 12, 30, 23, 50, 0);
        Assert.That(search.Covers(began, began.AddMinutes(20)), Is.EqualTo(fits));
    }

    /// <summary>Anything but a day and a time as we ask for them is refused, never guessed.</summary>
    [TestCase("yesterday", "", "")]
    [TestCase("31-12-2026", "", "")]
    [TestCase("", "8pm", "")]
    [TestCase("", "", "25:00")]
    public void AnotherWayToWriteATime_IsRefused(string day, string from, string to) =>
        Assert.That(EventSearch.TryParse(day, from, to, [], PeopleWanted.Any, out _), Is.False);

    /// <summary>A colour finds clothes, and never somebody by their skin or origin.</summary>
    [TestCase("black man", false)]
    [TestCase("dark skin", false)]
    [TestCase("african woman, black man", false)]
    [TestCase("black man, man in black", true)]
    [TestCase("black jacket", true)]
    public void WordsOfSkinOrOrigin_FindNobody(string words, bool fits)
    {
        EventSearch.TryParse("", "", "", words.Split(','), PeopleWanted.Any, out var search);

        Assert.That(search.Words.Count > 0 && search.Fits("man in black jacket dark skin"), Is.EqualTo(fits));
    }

    /// <summary>One of the entries is enough, with all of its words, whole ones, in any order.</summary>
    [TestCase("a man, blue SHIRT, bag", true)]
    [TestCase("shirt of dark blue", true)]
    [TestCase("a hooded_top", true)]
    [TestCase("a blue van", false)]
    [TestCase("blueish shirts", false)]
    public void AnyEntry_WithAllItsWholeWords_Fits(string text, bool fits)
    {
        EventSearch.TryParse("", "", "", ["blue shirt", "top", " "], PeopleWanted.Any, out var search);

        Assert.That(search.Fits(text), Is.EqualTo(fits));
    }
}
