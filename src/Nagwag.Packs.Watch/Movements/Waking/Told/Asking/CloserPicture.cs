using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Cutting;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Movements.Waking.Told.Asking;

/// <summary>
/// What a model gets for one question about a photo. Of somebody's hands or clothes it is that one person, cut out and
/// larger, since hands are only a few dots on the whole photo.
/// </summary>
internal static partial class CloserPicture
{
    /// <summary>The longest a cut may take. After that the whole photo goes.</summary>
    private static readonly TimeSpan LongestCut = TimeSpan.FromSeconds(2);

    /// <summary>Whether a question is of somebody, such as what their hands hold.</summary>
    public static bool IsOfSomebody(string question) => OfSomebody.IsMatch(question);

    /// <summary>This one person on it; the whole photo when it is about nobody alone or can't be cut.</summary>
    public static async Task<PictureToRead> PickAsync(EyePhoto photo, LabelledMark? one, CancellationToken stop)
    {
        if (one is null) return photo.ToPictureToRead();

        try
        {
            return await Task.Run(() => HandsCloseUp.Cut(photo, one.Mark.Area), stop).WaitAsync(LongestCut, stop);
        }
        catch (Exception failure) when (failure is PictureRefusedException or TimeoutException)
        {
            return photo.ToPictureToRead();
        }
    }

    [GeneratedRegex(
        @"\b(?:hands?|hold(?:s|ing)?|carr(?:y|ies|ying)|wear(?:s|ing)?|face|clothes|he|she|they|his|her|their|them|" +
        @"man|woman|person|child)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OfSomebody { get; }
}
