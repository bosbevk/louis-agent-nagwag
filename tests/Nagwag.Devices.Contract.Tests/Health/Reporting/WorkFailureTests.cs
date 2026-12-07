using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Contract.Tests.Health.Reporting;

/// <summary>Held work's failure travels by a code of its own for each of the two places work can fail.</summary>
public class WorkFailureTests
{
    /// <summary>A camera operation and the controller's own work each travel by a name of their own.</summary>
    [TestCase(WorkFailure.CameraOperationFailed, "camera_operation_failed")]
    [TestCase(WorkFailure.ControllerWorkFailed, "controller_work_failed")]
    public void EachFailure_TravelsByItsOwnName(WorkFailure failure, string name) =>
        Assert.That(
            typeof(WorkFailure).GetField(failure.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name,
            Is.EqualTo(name));

    /// <summary>The two are every failure there is, so a third must be named here too.</summary>
    [Test]
    public void TheTwo_AreEveryFailure() =>
        Assert.That(Enum.GetValues<WorkFailure>(),
            Is.EquivalentTo((WorkFailure[])[WorkFailure.CameraOperationFailed, WorkFailure.ControllerWorkFailed]));
}
