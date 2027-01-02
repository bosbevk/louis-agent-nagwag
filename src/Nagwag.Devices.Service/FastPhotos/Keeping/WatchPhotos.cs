using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.Kept;

namespace Nagwag.Devices.Service.FastPhotos.Keeping;

/// <summary>
/// Keeps a watch's photos with what is known as each comes, and counts the missing ones. A photo that comes when the
/// Eye's state allows none any more is kept by nobody.
/// </summary>
internal sealed class WatchPhotos(KeptPictures kept, WatchSenses senses, EyeConditions conditions, StripWorker strips)
{
    /// <summary>Keeps this photo, and has its strip drawn beside whatever goes on.</summary>
    public void Keep(CameraFrame frame)
    {
        if (!conditions.IsAllowedNow) return;

        kept.Add(new KeptShot(frame, conditions.ReadCameraCelsius(), senses.Movement, !frame.IsLightUnsettled));
        strips.Wake();
    }

    /// <summary>Counts this many photos that were due and didn't come.</summary>
    public void NoteMissing(int count, GapReason reason)
    {
        for (var missing = 0; missing < count; missing++) kept.NoteMissing(reason);
    }
}
