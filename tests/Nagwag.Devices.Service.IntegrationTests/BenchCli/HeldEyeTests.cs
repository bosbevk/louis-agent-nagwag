using System.Diagnostics;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// A pretend Eye for a person to order by hand from the bench's program: it has noticed someone, so it allows a
/// picture and a turn, which the plain one never does. It runs only when it is asked for by its name, and only alone,
/// so no other test may hold HeldEye in its name.
/// </summary>
[Category("Integration")]
[Explicit("It holds port 5100 for ten minutes, for a person to order the Eye by hand.")]
[NonParallelizable]
public class HeldEyeTests
{
    /// <summary>How long the Eye is held.</summary>
    private static readonly TimeSpan HeldFor = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Where the head faces at first. Ten to its left is -27, and each way to get that sum wrong ends somewhere else.
    /// </summary>
    private static readonly AimAngles FacesAtFirst = new(-17, 0);

    /// <summary>
    /// Holds the Eye where it allows a turn, and prints each order as its head gets it, whoever gave it. So what is
    /// printed is what reached the head, whatever an answer in the chat says.
    /// </summary>
    [Test]
    public async Task AnEyeThatNoticedSomeone_IsHeld_AndItsOrdersArePrinted()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        await eye.Camera.FaceAsync(FacesAtFirst);
        Print($"The held Eye is ready for {HeldFor.TotalMinutes} minutes, facing {Written(FacesAtFirst)}.");

        var printed = 0;
        var held = Stopwatch.StartNew();
        while (held.Elapsed < HeldFor)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            Assert.That(eye.State, Is.EqualTo(OperatingState.Detection), "It left the state that allows a turn.");

            foreach (var order in eye.Camera.Orders.Skip(printed))
                Print($"Order {++printed} to the head: {Written(order)}.");
        }

        Print($"The held Eye stops. Orders its head got: {printed}.");
    }

    /// <summary>An aim in words.</summary>
    private static string Written(AimAngles aim) => $"pan {aim.PanDegrees}, tilt {aim.TiltDegrees}";

    /// <summary>
    /// Shows a line at once. Of all a test may write, <c>dotnet test</c> shows only its errors before it ends.
    /// </summary>
    private static void Print(string line) => TestContext.Error.WriteLine(line);
}
