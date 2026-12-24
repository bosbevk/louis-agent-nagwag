using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Contract.Testing.Camera.Rigs;

/// <summary>
/// A camera rig whose test says what comes of each picture's focus, and sees what the camera was really asked for. No
/// real lens can be told to find nothing, so the camera on the bench is only an <see cref="ICameraRig"/>.
/// </summary>
public interface ICameraFocusRig : ICameraRig
{
    /// <summary>
    /// What each still the camera began was asked for with, in order, as its hardware heard it; one the camera refused
    /// isn't there.
    /// </summary>
    IReadOnlyList<PictureRequest> Asked { get; }

    /// <summary>Makes every search for focus from now on end this way, with the lens here.</summary>
    void EndSearches(FocusResult result, double? lensDioptres);

    /// <summary>Makes every picture from now on carry this focus score, or none.</summary>
    void SetFocusScore(int? score);
}
