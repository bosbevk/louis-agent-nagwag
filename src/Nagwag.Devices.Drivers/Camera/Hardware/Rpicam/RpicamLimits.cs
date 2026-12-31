using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

/// <summary>
/// The camera's limits, which no setting reaches: the heaviest still it will hold, what makes a still whole, how much
/// of the utility's errors it keeps, how long a program asked to end and a killed one may take to go, and the range
/// each working number of a still may be tuned in.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record RpicamLimits
{
    /// <summary>The lowest JPEG quality the utility takes.</summary>
    public const int LowestQuality = 1;

    /// <summary>The highest JPEG quality the utility takes.</summary>
    public const int HighestQuality = 100;

    /// <summary>How many bytes a JPEG's start and end markers take together.</summary>
    private const int JpegMarkerBytes = 4;

    /// <summary>Every JPEG starts with its start-of-image marker.</summary>
    private static ReadOnlySpan<byte> JpegStart => [0xFF, 0xD8];

    /// <summary>Every whole JPEG ends with its end-of-image marker.</summary>
    private static ReadOnlySpan<byte> JpegEnd => [0xFF, 0xD9];

    /// <summary>
    /// The provisional limits until the bench measures the Camera Module 3 on the eye's board: the sensor's full size
    /// and the lens's nearest focus are the maker's, and the rest are reasoned from the board and the utility.
    /// </summary>
    // The ceiling is half the frame store's 16 MiB, so the store always holds two. A still the utility writes carries
    // its EXIF and a thumbnail, so none whole is under 1 KiB. A pipe holds 64 KiB and the errors that matter come
    // last, so the last 16 KiB is kept. A killed child frees the camera when it ends, and one stuck in the kernel past
    // 2 s is a module fault. A healthy photo on the Eye took up to 4.1 s, so a program left over from before our own
    // started has 5 s to finish. A kill in a healthy photo may leave the camera stuck, and the slowest of 14 took 4.1 s
    // with a settle of 1 s, so a capture gets at least 4 s beyond its settle or its search, and never more than 30 s.
    // A settle is at least 500 ms, since the lens moves only as the camera starts and a picture taken sooner may catch
    // it on its way, and at most 3 s, the search for focus too. The lens focuses from 10 cm, 10 dioptres, to infinity.
    // A program that can be asked to end reads the asking at its next picture and gets 3 s, until the bench has timed
    // its endings.
    public static RpicamLimits Provisional { get; } = new(
        jpegCeilingBytes: 8 * 1024 * 1024, smallestJpegBytes: 1024, stderrKeptBytes: 16 * 1024,
        askBound: TimeSpan.FromSeconds(3), reapBound: TimeSpan.FromSeconds(2), leftoverWait: TimeSpan.FromSeconds(5),
        largestWidth: 4608, largestHeight: 2592,
        smallestJpegCapBytes: 64 * 1024, timeoutMargin: TimeSpan.FromSeconds(4),
        longestTimeout: TimeSpan.FromSeconds(30),
        shortestSettle: TimeSpan.FromMilliseconds(500), longestSettle: TimeSpan.FromMilliseconds(3000),
        nearestLensDioptres: 10);

    /// <summary>Limits that hold together, or a refusal naming the one that doesn't.</summary>
    public RpicamLimits(int jpegCeilingBytes, int smallestJpegBytes, int stderrKeptBytes, TimeSpan askBound,
        TimeSpan reapBound, TimeSpan leftoverWait, int largestWidth, int largestHeight, int smallestJpegCapBytes,
        TimeSpan timeoutMargin, TimeSpan longestTimeout, TimeSpan shortestSettle, TimeSpan longestSettle,
        double nearestLensDioptres)
    {
        // A whole still holds at least its two markers, and the smallest cap leaves room for one, under the ceiling.
        if (smallestJpegBytes < JpegMarkerBytes) throw new ArgumentOutOfRangeException(nameof(smallestJpegBytes));
        if (smallestJpegCapBytes <= smallestJpegBytes)
            throw new ArgumentOutOfRangeException(nameof(smallestJpegCapBytes));
        if (jpegCeilingBytes < smallestJpegCapBytes) throw new ArgumentOutOfRangeException(nameof(jpegCeilingBytes));

        if (stderrKeptBytes <= 0) throw new ArgumentOutOfRangeException(nameof(stderrKeptBytes));
        if (askBound <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(askBound));
        if (reapBound <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(reapBound));
        if (leftoverWait <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(leftoverWait));
        if (largestWidth <= 0) throw new ArgumentOutOfRangeException(nameof(largestWidth));
        if (largestHeight <= 0) throw new ArgumentOutOfRangeException(nameof(largestHeight));
        if (!(nearestLensDioptres > 0) || double.IsInfinity(nearestLensDioptres))
            throw new ArgumentOutOfRangeException(nameof(nearestLensDioptres));

        // A capture is allowed at least its settle and the margin, so the longest settle with its margin must fit.
        if (timeoutMargin <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeoutMargin));
        if (longestTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(longestTimeout));
        if (longestSettle < TimeSpan.Zero || longestSettle + timeoutMargin > longestTimeout)
            throw new ArgumentOutOfRangeException(nameof(longestSettle));
        if (shortestSettle <= TimeSpan.Zero || shortestSettle > longestSettle)
            throw new ArgumentOutOfRangeException(nameof(shortestSettle));

        JpegCeilingBytes = jpegCeilingBytes;
        SmallestJpegBytes = smallestJpegBytes;
        StderrKeptBytes = stderrKeptBytes;
        AskBound = askBound;
        ReapBound = reapBound;
        LeftoverWait = leftoverWait;
        LargestWidth = largestWidth;
        LargestHeight = largestHeight;
        SmallestJpegCapBytes = smallestJpegCapBytes;
        TimeoutMargin = timeoutMargin;
        LongestTimeout = longestTimeout;
        ShortestSettle = shortestSettle;
        LongestSettle = longestSettle;
        NearestLensDioptres = nearestLensDioptres;
    }

    /// <summary>The heaviest still the camera will ever hold, whatever its working cap.</summary>
    public int JpegCeilingBytes { get; }

    /// <summary>The lightest a whole still can be.</summary>
    public int SmallestJpegBytes { get; }

    /// <summary>How much of the end of the utility's errors is kept; the rest is read and counted.</summary>
    public int StderrKeptBytes { get; }

    /// <summary>How long a program that was asked to end may take to go before it is killed.</summary>
    public TimeSpan AskBound { get; }

    /// <summary>How long a killed child may take to end before it counts as unreapable.</summary>
    public TimeSpan ReapBound { get; }

    /// <summary>
    /// How long the first still since our program started may wait for a camera program that still runs to finish.
    /// </summary>
    public TimeSpan LeftoverWait { get; }

    /// <summary>The widest still the sensor takes.</summary>
    public int LargestWidth { get; }

    /// <summary>The tallest still the sensor takes.</summary>
    public int LargestHeight { get; }

    /// <summary>The lowest a still's working cap may be set.</summary>
    public int SmallestJpegCapBytes { get; }

    /// <summary>How much longer than its settle, or its search for focus, a capture must at least be allowed.</summary>
    public TimeSpan TimeoutMargin { get; }

    /// <summary>The longest a capture may be allowed, warm, cold or looking for focus.</summary>
    public TimeSpan LongestTimeout { get; }

    /// <summary>The shortest the exposure may settle, or the camera look for focus, before a still.</summary>
    public TimeSpan ShortestSettle { get; }

    /// <summary>The longest the exposure may settle, or the camera look for focus, before a still.</summary>
    public TimeSpan LongestSettle { get; }

    /// <summary>The nearest the lens focuses, in dioptres; zero is infinity.</summary>
    public double NearestLensDioptres { get; }

    /// <summary>
    /// The name of the first setting outside these limits, or none when every one is inside, so the adapter and the
    /// program's own check refuse the same settings.
    /// </summary>
    public string? FindSettingOutside(StillSettings settings) => settings switch
    {
        { Width: var width } when !AllowsSide(width, LargestWidth) => nameof(StillSettings.Width),
        { Height: var height } when !AllowsSide(height, LargestHeight) => nameof(StillSettings.Height),
        { Quality: < LowestQuality or > HighestQuality } => nameof(StillSettings.Quality),
        { JpegCapBytes: var cap } when cap < SmallestJpegCapBytes || cap > JpegCeilingBytes =>
            nameof(StillSettings.JpegCapBytes),
        { Settle: var settle } when !AllowsSettle(settle) => nameof(StillSettings.Settle),
        _ when !AllowsTimeout(settings.WarmTimeout, settings.Settle) => nameof(StillSettings.WarmTimeout),
        _ when !AllowsTimeout(settings.ColdTimeout, settings.Settle) => nameof(StillSettings.ColdTimeout),
        { LensDioptres: { } lens } when !AllowsLens(lens) => nameof(StillSettings.LensDioptres),
        { FocusSettle: var search } when !AllowsSettle(search) => nameof(StillSettings.FocusSettle),
        _ when !AllowsTimeout(settings.FocusTimeout, settings.FocusSettle) => nameof(StillSettings.FocusTimeout),
        _ => null
    };

    /// <summary>
    /// Whether a picture may be asked for like this: inside every limit of a picture, and the lens never sent past what
    /// it reaches.
    /// </summary>
    public bool Allows(PictureRequest request) =>
        new PictureLimits(new LensReach(NearestLensDioptres)).Allows(request);

    /// <summary>Whether these bytes are a whole still: long enough, and starting and ending as a JPEG does.</summary>
    public bool IsWholeJpeg(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= SmallestJpegBytes && bytes.StartsWith(JpegStart) && bytes.EndsWith(JpegEnd);

    /// <summary>
    /// The longest a capture allowed this long may hold its caller: its time, then the time a killed child may take.
    /// </summary>
    public TimeSpan LongestCapture(TimeSpan timeout) => timeout + ReapBound;

    /// <summary>
    /// The longest the first capture since our program started may hold its caller: the wait for a camera program that
    /// is still finishing, then what any capture allowed this long may take.
    /// </summary>
    public TimeSpan LongestFirstCapture(TimeSpan timeout) => LeftoverWait + LongestCapture(timeout);

    /// <summary>
    /// The longest the program of an open camera may take to go: the time it has once it was asked, then the time a
    /// killed one may take.
    /// </summary>
    public TimeSpan LongestEnding => AskBound + ReapBound;

    /// <summary>
    /// The longest the first opening since our program started may hold its caller, closed again after it: the wait for
    /// a camera program that is still finishing, an opening allowed this long, and the ending.
    /// </summary>
    public TimeSpan LongestFirstOpening(TimeSpan opening) => LeftoverWait + opening + LongestEnding;

    /// <summary>Whether a still may have a side this long: even, since the utility refuses an odd one.</summary>
    private static bool AllowsSide(int pixels, int largest) =>
        pixels >= 1 && pixels <= largest && int.IsEvenInteger(pixels);

    /// <summary>Whether the lens may be sent here, both ends allowed. A number that isn't one never is.</summary>
    private bool AllowsLens(double lensDioptres) => lensDioptres >= 0 && lensDioptres <= NearestLensDioptres;

    /// <summary>Whether a still may settle this long: whole milliseconds, from the shortest to the longest.</summary>
    private bool AllowsSettle(TimeSpan settle) =>
        settle >= ShortestSettle && settle <= LongestSettle && settle.Ticks % TimeSpan.TicksPerMillisecond == 0;

    /// <summary>Whether a capture may be allowed this long after this settle.</summary>
    private bool AllowsTimeout(TimeSpan timeout, TimeSpan settle) =>
        timeout >= settle + TimeoutMargin && timeout <= LongestTimeout;
}
