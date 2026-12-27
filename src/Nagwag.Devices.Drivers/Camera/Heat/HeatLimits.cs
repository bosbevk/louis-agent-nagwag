using Nagwag.Devices.Drivers.Board.Heat;

namespace Nagwag.Devices.Drivers.Camera.Heat;

/// <summary>
/// How warm the Pi's chip and the camera's may get while the Eye takes pictures, stated in code, so no setting reaches
/// it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record HeatLimits
{
    // The camera gives whole degrees, and one that can't say prints 0 or less. Above 127 no such chip can count.
    private const double CameraLowestCelsius = 1;
    private const double CameraHighestCelsius = 127;

    /// <summary>These limits, which nobody but this type makes.</summary>
    private HeatLimits(ChipLimits pi, ChipLimits camera) => (Pi, Camera) = (pi, camera);

    /// <summary>The highest limits there are, and the ones an Eye keeps.</summary>
    public static HeatLimits Highest { get; } = new(pi: new ChipLimits(Back: 65, Warm: 70, Stop: 75),
        camera: new ChipLimits(Back: 45, Warm: 48, Stop: 50));

    /// <summary>How long a read of the camera's power may take. One that is still out by then has no answer.</summary>
    public static TimeSpan PowerReadDeadline { get; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How often the heat watch reads how warm the Pi's chip is and looks at the camera's power. Three of these and one
    /// read are how old the Pi's last number may get.
    /// </summary>
    public static TimeSpan WatchPeriod { get; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long a start waits for the heat watch's first round to end before it takes its photo. After that it goes on,
    /// and the photo asks what is known by then.
    /// </summary>
    public static TimeSpan FirstRoundDeadline { get; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How long after the heat watch's last finished round the camera still counts as watched: three of its rounds and
    /// one read, as long as the Pi's last number counts.
    /// </summary>
    public static TimeSpan LongestUnwatched { get; } = 3 * WatchPeriod + PiTemperatureLimits.ReadDeadline;

    /// <summary>How often an open camera checks whether it may stay open, from the moment its opening begins.</summary>
    public static TimeSpan OpenCameraCheckPeriod { get; } = TimeSpan.FromSeconds(1);

    /// <summary>How long the heat watch's stop waits for a round that is under way.</summary>
    public static TimeSpan WatchStopDeadline { get; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How long a chip that was too warm must stay cool before that counts. A rest this long counts the same for the
    /// camera, which says nothing while it rests.
    /// </summary>
    public static TimeSpan CoolingTime { get; } = TimeSpan.FromMinutes(2);

    /// <summary>
    /// How long the pictures of an open camera may come without a number. After that nobody can tell how warm it is.
    /// </summary>
    public static TimeSpan LongestWithoutNumber { get; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// How long the camera may stay on with no program of it there. A healthy one goes off about 5 seconds after its
    /// last photo.
    /// </summary>
    public static TimeSpan LongestLeftOn { get; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long a camera that is slowed rests after one photo before the next, whoever asks for it.
    /// </summary>
    public static TimeSpan RestBetweenSlowedPhotos { get; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long a camera that was stopped, too hot or with nobody able to tell, must have rested before it takes one
    /// photo to read how warm it is, and again after each such photo that didn't end the stop.
    /// </summary>
    public static TimeSpan RestAfterStop { get; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// How many photos in a row may fail without a number while the Pi's chip can't be read. After that nothing says
    /// how warm the tries make the camera, so it rests between them as a stopped one does.
    /// </summary>
    public static int MostSilentFailures { get; } = 2;

    /// <summary>What the chip in the Eye's small computer is held to.</summary>
    public ChipLimits Pi { get; }

    /// <summary>What the chip in the camera is held to.</summary>
    public ChipLimits Camera { get; }

    /// <summary>
    /// Whether the camera's chip can give this number: from 1 °C to 127, both included. Any other is a fault, never a
    /// reading.
    /// </summary>
    public static bool CameraCanGive(double celsius) =>
        celsius is >= CameraLowestCelsius and <= CameraHighestCelsius;
}
