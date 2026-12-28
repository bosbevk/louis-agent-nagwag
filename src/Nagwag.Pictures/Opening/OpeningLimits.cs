namespace Nagwag.Pictures.Opening;

/// <summary>How much of a JPEG the cutter will open, and how large a cut it will give back.</summary>
public static class OpeningLimits
{
    public const int MaxBytes = 8 * 1024 * 1024;
    public const int MaxWidth = 4608;
    public const int MaxHeight = 2592;
    public const int MaxStripHeight = 128;
    public const int MaxLongSide = 2576;
    public const int Quality = 90;
}
