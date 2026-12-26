using Nagwag.Devices.Contract.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Contract.Tests.State;

/// <summary>Which of the nine states an event can drive the camera in.</summary>
public sealed class DrivingStatesTests
{
    /// <summary>From the first look to the talk with a visitor, and in no other state.</summary>
    [Test]
    public void AnEventDrives_InFourStates_AndNoOther() =>
        Assert.That(Enum.GetValues<OperatingState>().Where(DrivingStates.Includes),
            Is.EqualTo(new[] { Detection, Verification, Tracking, Interaction }));
}
