using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Cutting;

/// <summary>The new JPEG, its size, where it came from and whether its tones were lifted.</summary>
public sealed record PictureCut(byte[] Jpeg, PictureSize Size, PictureBox Box, bool Brighter);
