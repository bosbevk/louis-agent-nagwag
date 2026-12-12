using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Health;

namespace Nagwag.Devices.Emulators.Camera;

/// <summary>
/// A camera with no hardware behind it. It starts at home, aims at once within its reach of -35 to 35 on each axis,
/// refuses past it, and takes its pictures from a folder: the first by name, until a test shows another. Its camera
/// module and head's position answer ok, until a test sets a failure; with its head failed, it can't aim. It judges
/// the scene's light as a test sets it, and counts each read.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here an aim kept in memory instead of a motor and a
/// picture read from a file instead of a sensor. It keeps the same contract as the real camera's driver, so the tools
/// and their tests are proved before any hardware exists, and the same tests later run on the real one.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed class PretendCamera : ICamera
{
    /// <summary>The only kind of picture the camera takes.</summary>
    private const string JpegExtension = ".jpg";

    private readonly Lock _gate = new();
    private readonly PretendHealth _health = new(DevicePart.CameraModule, DevicePart.HeadPosition);
    private readonly Lazy<IReadOnlyList<string>> _pictures;
    private string? _shown;
    private int _sceneReads;

    /// <summary>A camera that faces home and shows the first of its pictures.</summary>
    public PretendCamera() => _pictures = new Lazy<IReadOnlyList<string>>(ListPictures);

    /// <summary>The folder it takes its pictures from: its own night pictures beside the program, unless set.</summary>
    public string PicturesFolder { get; init; } = Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures");

    /// <summary>The clock a picture is stamped with.</summary>
    public TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <inheritdoc />
    public AimAngles Aim { get; private set; } = AimAngles.Home;

    /// <inheritdoc />
    public AimReach Reach { get; } = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <summary>
    /// Shows this picture from the folder at the next capture. Only the exact name of one of its pictures is taken.
    /// </summary>
    public void Show(string fileName)
    {
        // Only a name from the folder's own list, so no path can lead the camera out of its folder.
        if (!_pictures.Value.Contains(fileName, StringComparer.Ordinal))
            throw new ArgumentException(null, nameof(fileName));

        lock (_gate)
            _shown = fileName;
    }

    /// <summary>Makes the camera module or the head's position answer this health from now on.</summary>
    public void Answer(PartHealth health) => _health.Answer(health);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _health.CheckAsync(cancellationToken);

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        // A caller that has already given up gets no aim: the camera stays where it is.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        // A head a test failed can't move: every aim fails as a real driver's does, naming the head and why, a lost
        // position too, before its reach is asked, and the health a test set goes on being answered.
        if (_health.FaultOf(DevicePart.HeadPosition) is { } headFault)
            return Task.FromException(headFault);

        // Past its reach on either axis the camera refuses on its own, whatever was checked before it was asked.
        if (!Reach.Allows(aim))
            return Task.FromException(new ArgumentOutOfRangeException(nameof(aim), aim, null));

        // Both axes change as one value, so a reader never sees half an aim.
        Aim = aim;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task<CameraFrame> CaptureAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A module a test failed takes no picture: the capture fails as a real driver's does, naming the module.
        if (_health.FaultOf(DevicePart.CameraModule) is { } moduleFault)
            throw moduleFault;

        var jpeg = await File.ReadAllBytesAsync(Path.Combine(PicturesFolder, Shown()), cancellationToken);
        return new CameraFrame(jpeg, Clock.GetUtcNow());
    }

    /// <summary>How lit the scene is, as the camera answers it: what a test sets, unknown until then.</summary>
    public SceneLight Scene { get; set; } = SceneLight.Unknown;

    /// <summary>How many scene reads the camera has answered.</summary>
    public int SceneReads => Volatile.Read(ref _sceneReads);

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken)
    {
        // A caller that has already given up gets no answer, and the read isn't counted.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<SceneLight>(cancellationToken);

        // A module a test failed gives no frame to judge: the read fails as a capture does, naming the module.
        if (_health.FaultOf(DevicePart.CameraModule) is { } moduleFault)
            return Task.FromException<SceneLight>(moduleFault);

        Interlocked.Increment(ref _sceneReads);
        return Task.FromResult(Scene);
    }

    /// <summary>
    /// The picture a capture takes: the one shown, or the first by name. A folder with none is refused.
    /// </summary>
    private string Shown()
    {
        var pictures = _pictures.Value;
        if (pictures.Count == 0)
            throw new InvalidOperationException();

        lock (_gate)
            return _shown ?? pictures[0];
    }

    /// <summary>The folder's pictures, by name, read once on first use.</summary>
    private IReadOnlyList<string> ListPictures() =>
    [
        .. Directory.EnumerateFiles(PicturesFolder)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => name.EndsWith(JpegExtension, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
    ];
}
