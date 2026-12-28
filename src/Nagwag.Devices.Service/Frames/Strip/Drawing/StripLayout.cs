using System.Globalization;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Frames.Strip.Words;

namespace Nagwag.Devices.Service.Frames.Strip.Drawing;

/// <summary>
/// Where everything on a photo's strip stands: its height and hairline by the photo's size, and its letters, the name
/// at the left and the time at the right, from the largest sheet that fits both the strip and the width.
/// </summary>
internal sealed record StripLayout(
    int Height,
    int HairlineRows,
    LetterSheet Sheet,
    IReadOnlyList<StripLayout.PlacedLetter> Letters)
{
    private const double HeightShare = 0.047;
    private const double SideShare = 0.021;
    private const int LeastHeight = 24;
    private const int LeastSide = 10;

    /// <summary>The strip heights the sheets are made for, largest first. The last is the least a strip is.</summary>
    private static ReadOnlySpan<int> SheetHeights => [61, 34, 27, LeastHeight];

    /// <summary>
    /// The layout for a photo of this size. A photo too narrow for the words at their smallest, or one whose strip
    /// would be twice as high as the largest letters are made for, gives <see cref="UnknownPhotoException"/>.
    /// </summary>
    public static StripLayout Measure(int width, int height, StripWords words, Func<int, LetterSheet> sheetFor)
    {
        // Every size is a share of the photo's height, or of less where the photo is taller than 16 by 9.
        var measured = Math.Min(height, width * 9 / 16.0);
        var strip = Share(measured, HeightShare, LeastHeight);
        var side = Share(measured, SideShare, LeastSide);
        UnknownPhotoException.ThrowUnless(strip < 2 * SheetHeights[0]);

        var time = SpellOut(words.TakenAt);
        foreach (var size in SheetHeights)
        {
            if (size > strip)
                continue;

            var sheet = sheetFor(size);
            var letters = new List<PlacedLetter> { new(StripLetter.Dot, side), new(StripLetter.Name, side) };
            var after = side + sheet.AdvanceOf(StripLetter.Name);
            if (words.IsPretend)
            {
                letters.Add(new PlacedLetter(StripLetter.Chip, after));
                after += sheet.AdvanceOf(StripLetter.Chip);
            }

            var x = width - side;
            foreach (var letter in time)
                x -= sheet.AdvanceOf(letter);

            // One side's space stays between the two, or the smaller letters are tried.
            if (x - after < side)
                continue;

            foreach (var letter in time)
            {
                letters.Add(new PlacedLetter(letter, x));
                x += sheet.AdvanceOf(letter);
            }

            var hairline = Math.Max(1, (int)Math.Round(strip / 30.0, MidpointRounding.AwayFromZero));
            return new StripLayout(strip, hairline, sheet, letters);
        }

        throw new UnknownPhotoException();
    }

    /// <summary>This share of the measure, rounded and never under its least.</summary>
    private static int Share(double measured, double share, int least) =>
        Math.Max(least, (int)Math.Round(measured * share, MidpointRounding.AwayFromZero));

    /// <summary>The time's words as the letters a sheet holds: a month as one, the rest one by one.</summary>
    private static List<StripLetter> SpellOut(string takenAt)
    {
        var months = CultureInfo.InvariantCulture.DateTimeFormat.MonthNames;
        var letters = new List<StripLetter>();
        var at = 0;
        while (at < takenAt.Length)
        {
            if (FindMark(takenAt[at]) is { } mark)
            {
                letters.Add(mark);
                at++;
                continue;
            }

            var month = FindMonth(months, takenAt.AsSpan(at));
            letters.Add(StripLetter.January + month);
            at += months[month].Length;
        }

        return letters;
    }

    /// <summary>The letter for a digit or a mark, which a sheet holds one by one.</summary>
    private static StripLetter? FindMark(char one) => one switch
    {
        >= '0' and <= '9' => StripLetter.Zero + (one - '0'),
        ' ' => StripLetter.Space,
        ',' => StripLetter.Comma,
        ':' => StripLetter.Colon,
        _ => null
    };

    /// <summary>Which English month the words start with. Any other word has no letters, so it is refused.</summary>
    private static int FindMonth(string[] months, ReadOnlySpan<char> words)
    {
        for (var month = 0; month < 12; month++)
        {
            if (words.StartsWith(months[month]))
                return month;
        }

        throw new InvalidDataException();
    }

    /// <summary>A letter and the place its cell starts at, its room not counted.</summary>
    internal sealed record PlacedLetter(StripLetter Letter, int X);
}
