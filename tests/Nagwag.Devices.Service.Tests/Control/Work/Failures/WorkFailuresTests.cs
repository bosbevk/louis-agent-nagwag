using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Service.Control.Work.Failures;

namespace Nagwag.Devices.Service.Tests.Control.Work.Failures;

/// <summary>
/// A failed work's code says where it failed: only the head's turn failing is a camera operation, and every other
/// failure, whatever its type or its message, is the controller's own work.
/// </summary>
public class WorkFailuresTests
{
    /// <summary>The head's turn failing is a camera operation that failed.</summary>
    [Test]
    public void TheHeadsTurnFailing_IsACameraOperationFailing() =>
        Assert.That(WorkFailures.Of(new HeadTurnFailedException(new InvalidOperationException("lost its place"))),
            Is.EqualTo(WorkFailure.CameraOperationFailed));

    /// <summary>
    /// Any other failure is the controller's own work, even one of the type a driver throws, with a driver's message,
    /// a refusal past the camera's reach, a timeout or a cancellation.
    /// </summary>
    [TestCaseSource(nameof(OtherFailures))]
    public void AnyOtherFailure_IsTheControllersOwnWork(Exception failure) =>
        Assert.That(WorkFailures.Of(failure), Is.EqualTo(WorkFailure.ControllerWorkFailed));

    /// <summary>Failures that come from anywhere but the head's turn.</summary>
    private static IEnumerable<Exception> OtherFailures() =>
    [
        new InvalidOperationException("the motor driver lost its place"),
        new ArgumentOutOfRangeException(),
        new TimeoutException(),
        new TaskCanceledException()
    ];
}
