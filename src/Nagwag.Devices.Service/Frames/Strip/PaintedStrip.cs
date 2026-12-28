namespace Nagwag.Devices.Service.Frames.Strip;

/// <summary>
/// A photo with its strip under it, as JPEG bytes, with how many of its rows are the strip's and how many the photo's.
/// </summary>
public sealed record PaintedStrip(ReadOnlyMemory<byte> Jpeg, int StripRows, int PhotoRows);
