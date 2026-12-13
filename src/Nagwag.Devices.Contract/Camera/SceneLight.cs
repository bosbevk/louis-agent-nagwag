namespace Nagwag.Devices.Contract.Camera;

/// <summary>
/// How lit the scene in front of a camera is, as the camera judges it from one frame: dark enough to need the
/// infrared lights, light enough not to, or a frame it can't judge.
/// </summary>
public enum SceneLight
{
    /// <summary>The scene is too dark for the camera to see by.</summary>
    Dark,

    /// <summary>The scene is lit enough to see by.</summary>
    Light,

    /// <summary>The camera can't tell from its frame, so nothing is switched on its word.</summary>
    Unknown
}
