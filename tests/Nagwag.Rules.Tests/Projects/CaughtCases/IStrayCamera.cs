using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Rules.Tests.Projects.CaughtCases;

/// <summary>
/// A caught case for the drivers' wall: a camera's interface of its own, behind which a driver could hide.
/// </summary>
internal interface IStrayCamera : ICamera;
