using System.Globalization;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping.Finding;

/// <summary>Which events fit the time and the words somebody looks for.</summary>
public sealed class EventSearchTests
{
    /// <summary>A Friday, before the sun is up.</summary>
    private static readonly DateTime Now = new(2027, 1, 1, 4, 50, 0);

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
        Assert.That(EventSearch.TryParse((day, from, to), [], PeopleWanted.Any, Now, out var search), Is.True);

        var began = new DateTime(2026, 12, 30, 23, 50, 0);
        Assert.That(search.Covers(began, began.AddMinutes(20)), Is.EqualTo(fits));
    }

    /// <summary>A model writes a day and a time in its own way, and "today" is the person's own day.</summary>
    [TestCase("today", "", "", "2027-01-01 03:40", "2026-12-31 21:10")]
    [TestCase("Yesterday", "", "", "2026-12-31 21:10", "2027-01-01 03:40")]
    [TestCase("last night", "", "", "2026-12-31 21:10, 2027-01-01 04:32", "2026-12-31 12:00, 2027-01-01 07:00")]
    [TestCase("tonight", "", "", "2026-12-31 21:10, 2027-01-01 04:32", "2027-01-01 12:00")]
    [TestCase("last night", "22:00", "", "2027-01-01 04:32", "2026-12-31 21:10")]
    [TestCase("thursday", "", "", "2026-12-31 21:10", "2027-01-01 03:40")]
    [TestCase("friday", "", "", "2027-01-01 03:40", "2026-12-25 12:00")]
    [TestCase("last friday", "", "", "2026-12-25 12:00", "2027-01-01 03:40")]
    [TestCase("2026-12-31 00:00:00", "", "", "2026-12-31 21:10", "2027-01-01 03:40")]
    [TestCase("31 December", "", "", "2026-12-31 21:10", "2027-01-01 03:40")]
    [TestCase("today", "00:00", "00:00", "2027-01-01 03:40", "2026-12-31 21:10")]
    [TestCase("today", "", "24:00", "2027-01-01 03:40", "2026-12-31 21:10")]
    [TestCase("", "", "today", "2027-01-01 03:40", "2026-12-31 21:10")]
    [TestCase("", "yesterday", "22:00", "2026-12-31 21:10", "2026-12-31 23:00, 2027-01-01 03:40")]
    [TestCase("today", "3am", "2027-01-01 04:00:00", "2027-01-01 03:40", "2027-01-01 04:32")]
    public void ADayAndATime_AreReadAsTheyAreSaid(string day, string from, string to, string fits, string others)
    {
        Assert.That(EventSearch.TryParse((day, from, to), [], PeopleWanted.Any, Now, out var search), Is.True);

        Assert.That(fits.Split(", ").Select(Covers), Is.All.True);
        Assert.That(others.Split(", ").Select(Covers), Is.All.False);

        bool Covers(string time)
        {
            var at = DateTime.ParseExact(time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            return search.Covers(at, at);
        }
    }

    /// <summary>What is no day or no time is refused, never guessed.</summary>
    [TestCase("someday", "", "")]
    [TestCase("31-12-2026", "", "")]
    [TestCase("", "evening", "")]
    [TestCase("", "", "25:00")]
    [TestCase("", "yesterday", "today")]
    public void WhatIsNoTime_IsRefused(string day, string from, string to) =>
        Assert.That(EventSearch.TryParse((day, from, to), [], PeopleWanted.Any, Now, out _), Is.False);

    /// <summary>A colour finds clothes, and never somebody by their skin or origin.</summary>
    [TestCase("black man", false)]
    [TestCase("dark skin", false)]
    [TestCase("african woman, black man", false)]
    [TestCase("black man, man in black", true)]
    [TestCase("black jacket", true)]
    public void WordsOfSkinOrOrigin_FindNobody(string words, bool fits)
    {
        EventSearch.TryParse(("", "", ""), words.Split(','), PeopleWanted.Any, Now, out var search);

        Assert.That(search.Words.Count > 0 && search.Fits("man in black jacket dark skin"), Is.EqualTo(fits));
    }

    /// <summary>A person's own words find what an event calls otherwise, and who goes with the clothes.</summary>
    [TestCase("guy with the blue shirt", "man 1 man blue shirt", "woman 1 woman blue shirt")]
    [TestCase("guy,blue shirt", "man 1 man blue shirt", "man 2 man red shirt")]
    [TestCase("man,woman,blue shirt", "woman 1 woman blue shirt", "man 2 man red shirt")]
    [TestCase("pictures of the lady in a dress", "woman 2 woman red dress", "man 1 man blue shirt")]
    [TestCase("people", "child 1 child red shirt", "van white parked")]
    [TestCase("man,dog", "dog brown walking", "woman 2 woman red dress")]
    public void APersonsOwnWords_FindWhatAnEventHas(string words, string fits, string other)
    {
        EventSearch.TryParse(("", "", ""), words.Split(','), PeopleWanted.Any, Now, out var search);

        Assert.That((search.Fits(fits), search.Fits(other)), Is.EqualTo((true, false)));
    }

    /// <summary>A garment goes by any of its everyday names; the colour and who wore it still have to fit.</summary>
    [TestCase("woman in the blue top", "woman 1 woman blue shirt shoes", "woman 1 woman red shirt")]
    [TestCase("woman,top", "woman 1 woman blue shirt", "man 1 man blue shirt")]
    [TestCase("blue T-shirt", "man 1 man blue shirt", "man 1 man blue jacket")]
    [TestCase("blue tshirt", "a lady in a blue blouse", "a lady in a blue coat")]
    [TestCase("blue shirt", "a boy in a blue t-shirt", "a boy with a blue bag")]
    [TestCase("guy with a black jersey", "man 1 man black hoodie", "man 1 man black trousers")]
    [TestCase("red coat", "woman 1 woman red jacket", "woman 1 woman red dress")]
    [TestCase("jeans", "a man in dark trousers", "a man in a dark jacket")]
    [TestCase("black pants", "a man in black jeans", "a man in blue jeans")]
    public void AGarment_IsFoundByAnyOfItsNames(string words, string fits, string other)
    {
        EventSearch.TryParse(("", "", ""), words.Split(','), PeopleWanted.Any, Now, out var search);

        Assert.That((search.Fits(fits), search.Fits(other)), Is.EqualTo((true, false)));
    }

    /// <summary>Asked for more loosely it is the clothes, then the colour; a colour has nothing looser.</summary>
    [TestCase("man blue shirt", "blue shirt|blue")]
    [TestCase("blue shirt", "blue")]
    [TestCase("man shirt", "shirt")]
    [TestCase("blue", "")]
    [TestCase("car", "")]
    public void AskedMoreLoosely_TheNearestComesFirst(string words, string looser)
    {
        EventSearch.TryParse(("", "", ""), [words], PeopleWanted.Any, Now, out var search);

        Assert.That(string.Join('|', search.Loosen().SelectMany(one => one.Words)), Is.EqualTo(looser));
    }

    /// <summary>The finder may take a small dog for a cat, so an animal more loosely is any animal it found.</summary>
    [TestCase("dog")]
    [TestCase("small white dogs")]
    public void AnAnimalMoreLoosely_IsAnyAnimal(string words)
    {
        EventSearch.TryParse(("", "", ""), [words], PeopleWanted.Any, Now, out var search);

        var looser = search.Loosen().First();

        Assert.That((looser.Fits("cat animal"), looser.Fits("a white car")), Is.EqualTo((true, false)));
    }

    /// <summary>One of the entries is enough, with all of its words, whole ones, in any order.</summary>
    [TestCase("a man, blue SHIRT, bag", true)]
    [TestCase("shirt of dark blue", true)]
    [TestCase("a hooded_top", true)]
    [TestCase("a blue van", false)]
    [TestCase("blueish stop, shirtless", false)]
    public void AnyEntry_WithAllItsWholeWords_Fits(string text, bool fits)
    {
        EventSearch.TryParse(("", "", ""), ["blue shirt", "top", " "], PeopleWanted.Any, Now, out var search);

        Assert.That(search.Fits(text), Is.EqualTo(fits));
    }
}
