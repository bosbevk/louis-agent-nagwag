using Nagwag.Bench.Cli.Starting.Accepting;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Accepting;

/// <summary>A published program's screen is the chat's alone: every log line goes to its log, and none shows.</summary>
[TestFixture]
[Category("Integration")]
[NonParallelizable]
public sealed class PublishedScreenTests
{
    private ChatProgram _chat = null!;

    [SetUp]
    public void MakeTheProgram() => _chat = new ChatProgram();

    [TearDown]
    public void LetItGo() => _chat.Dispose();

    [Test]
    public async Task APublishedProgram_ShowsNoLogLine_AndKeepsItsWarningsInTheLog()
    {
        await using var eye = await PretendEye.StartAsync();
        var copy = CopyTheProgram(Path.Combine(_chat.Folder, "published"));
        foreach (var file in new[] { "appsettings.json", AcceptedEyes.FileName })
            File.Copy(BenchProgram.PathOf(file), Path.Combine(copy, file), overwrite: true);
        var start = _chat.PrepareForTheEye();
        start.ArgumentList[0] = Path.Combine(copy, Path.GetFileName(BenchProgram.Assembly));
        start.WorkingDirectory = copy;

        var written = await RunToItsEndAsync(start, exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Match("=== louis-agent Eye Version .+ ==="));
            // The exchange rates' address is a closed one here, which the framework warns about.
            Assert.That(written, Does.Not.Match(@"\[(INFO|WARN|ERROR|FATAL)\]"));
            Assert.That(_chat.ReadLog(), Does.Contain("[WARN]"));
        });
    }
}
