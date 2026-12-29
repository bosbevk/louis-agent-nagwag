using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Pictures.Collages;

/// <summary>One photo of a visit, as it goes into a collage.</summary>
/// <param name="Number">Its number in the visit; a lower number is an older photo.</param>
/// <param name="Time">When it was taken, in the words the reader sees.</param>
/// <param name="Jpeg">The photo, with none of our marks on it.</param>
/// <param name="StripHeight">The height of the strip at its bottom.</param>
/// <param name="Boxes">Where people and animals are on it, in shares of the photo above its strip; maybe none.</param>
public sealed record CollagePhoto(
    long Number, string Time, byte[] Jpeg, int StripHeight, IReadOnlyList<ViewArea> Boxes);
