using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests.Hosting.Logging;

/// <summary>
/// A log that can't write one line and then hangs still holds nobody who logs. The service runs as its program runs it,
/// with .NET's own console logger, over a console of the test's.
/// </summary>
[NonParallelizable]
public sealed class FailedLogWriteTests
{
    /// <summary>How long anything here may take, far longer than it does.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// .NET's logger gives up its queue at the first failed write it hears of, and then has each line written by
    /// whoever logs it. Its word of dropped lines goes to the errors, so a failure there counts as much.
    /// </summary>
    [TestCase("None", TestName = "AfterAFailedWrite_ALogThatHangs_HoldsNobodyWhoLogs_InTheOutput")]
    [TestCase("Trace", TestName = "AfterAFailedWrite_ALogThatHangs_HoldsNobodyWhoLogs_InTheErrors")]
    public async Task AfterAFailedWrite_ALogThatHangs_HoldsNobodyWhoLogs(string leastLevelForTheErrors)
    {
        var threshold = $"--Logging:Console:LogToStandardErrorThreshold={leastLevelForTheErrors}";
        var (output, errors) = (Console.Out, Console.Error);
        var console = new FailingThenHangingOutput();
        Console.SetOut(console);
        Console.SetError(console);
        try
        {
            // Built inside the run, as the program does it, so what the run does to the console first counts too.
            var built = new TaskCompletionSource<DeviceHost>(TaskCreationOptions.RunContinuationsAsynchronously);
            var running = Task.Run(() => DeviceRun.RunToItsEndAsync(() =>
            {
                try
                {
                    var device = CompleteCamera.Create(new PretendCamera(), threshold)
                        .WithWebHost(web => web.UseTestServer())
                        .Build();
                    InMemoryDeviceHost.TellAddresses(device, InMemoryDeviceHost.LoopbackAddresses);
                    built.SetResult(device);
                    return device;
                }
                catch (Exception failure)
                {
                    // The run would end the tests' own program over this console, so the test is told instead, and
                    // the run never hears of it: this background thread waits until the program ends.
                    built.SetException(failure);
                    Thread.Sleep(Timeout.Infinite);
                    throw;
                }
            }));
            var services = (await built.Task.WaitAsync(Patience)).Services;
            var logger = services.GetRequiredService<ILogger<FailedLogWriteTests>>();
            try
            {
                // The service's first line fails and its next one hangs. Only then does somebody log one more.
                await console.Hangs.WaitAsync(Patience);
                var logging = Task.Run(() => logger.LogInformation("one more line"));

                await Task.WhenAny(logging, Task.Delay(Patience));
                Assert.That(logging.IsCompletedSuccessfully, Is.True, "Whoever logs waited for a log that hangs.");
            }
            finally
            {
                // Whatever came of it, the log is let go and the service stopped, and only once it has fully started,
                // since a run that fails would end the tests' own program.
                console.LetGo();
                var started = services.GetRequiredService<StartupSignal>().WaitUntilOpenAsync(CancellationToken.None);
                await started.WaitAsync(Patience);
                services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
                await running.WaitAsync(Patience);
            }
        }
        finally
        {
            Console.SetOut(output);
            Console.SetError(errors);
        }
    }

    /// <summary>A console whose first write fails and whose next one hangs until the test lets it go.</summary>
    private sealed class FailingThenHangingOutput : TextWriter
    {
        private readonly TaskCompletionSource _hangs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ManualResetEventSlim _letGo = new();
        private int _writes;

        /// <summary>Any encoding does, since nothing is kept.</summary>
        public override Encoding Encoding => Encoding.UTF8;

        /// <summary>Ends once a write hangs.</summary>
        public Task Hangs => _hangs.Task;

        /// <summary>Lets the hanging write go, and every later one through.</summary>
        public void LetGo() => _letGo.Set();

        /// <summary>One character is a write like any other.</summary>
        public override void Write(char value) => Take();

        /// <summary>One text is one write, as on the real console.</summary>
        public override void Write(string? value) => Take();

        /// <summary>One run of characters is one write too.</summary>
        public override void Write(ReadOnlySpan<char> buffer) => Take();

        /// <summary>Fails the first write, and holds any later one until it is let go.</summary>
        private void Take()
        {
            if (Interlocked.Increment(ref _writes) == 1)
                throw new IOException("no memory for this write");

            _hangs.TrySetResult();
            _letGo.Wait();
        }
    }
}
