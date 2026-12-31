using Nagwag.Devices.Drivers.Camera.Feed;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;

/// <summary>
/// The open camera of a rig, at rest until it is opened, with what counts its pictures and its programs, and the clock
/// all of it is on. The rig stops it.
/// </summary>
internal sealed record WatchedCamera(FedCameraHardware Hardware, WatchedFeedPort Port, WatchedPrograms Programs,
    TimeProvider Clock);
