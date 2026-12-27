using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Tests;

/// <summary>
/// Puts the cause of a failed capture in the words of every test that goes red over one, since the failure's own text
/// doesn't say it.
/// </summary>
[SetUpFixture]
public sealed class CauseInTheWords
{
    /// <summary>Has each failed capture written with its cause before the rest.</summary>
    [OneTimeSetUp]
    public void SayTheCause() =>
        TestContext.AddFormatter<CaptureFailedException>(value =>
            value is CaptureFailedException failed ? $"<{failed.Cause}: {failed}>" : $"<{value}>");
}
