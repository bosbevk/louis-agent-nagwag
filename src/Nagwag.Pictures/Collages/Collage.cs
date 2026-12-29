using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Collages;

/// <summary>Several photos of one visit as one picture, and what became of each.</summary>
/// <param name="Jpeg">The picture.</param>
/// <param name="Size">Its width and height.</param>
/// <param name="Whole">The numbers of the photos shown whole, oldest first.</param>
/// <param name="LeftOut">The numbers of the photos that couldn't be read and are not in it, oldest first.</param>
public sealed record Collage(byte[] Jpeg, PictureSize Size, IReadOnlyList<long> Whole, IReadOnlyList<long> LeftOut);
