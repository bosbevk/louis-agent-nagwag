using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Stops;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>The pretend Eye is the same Eye wherever the program that holds it was started.</summary>
[Category("Integration")]
[NonParallelizable]
public class PretendEyeTests
{
    /// <summary>
    /// A settings file in the folder a person happens to be in is never read as the Eye's own. This one can't be read
    /// at all, so an Eye that looked at it wouldn't start.
    /// </summary>
    [Test]
    public async Task ItReadsItsOwnSettings_NeverThoseOfTheFolderItIsStartedIn()
    {
        var before = Environment.CurrentDirectory;
        var elsewhere = Directory.CreateTempSubdirectory("elsewhere-").FullName;
        await File.WriteAllTextAsync(Path.Combine(elsewhere, "appsettings.json"), "not settings");
        try
        {
            Environment.CurrentDirectory = elsewhere;

            Assert.That(async () => await (await PretendEye.StartAsync()).DisposeAsync(), Throws.Nothing);
        }
        finally
        {
            Environment.CurrentDirectory = before;
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    /// <summary>
    /// A stop key is for the program that holds the Eye. An Eye that heard it as well could break off its own start
    /// before the program knows that a person asked for the stop.
    /// </summary>
    [Test]
    public async Task ItsHost_LeavesTheStopKeyToTheProgram()
    {
        await using var eye = await PretendEye.StartAsync();

        Assert.That(eye.HostLifetime, Is.TypeOf<KeylessLifetime>());
    }
}
