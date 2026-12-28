using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Accepting;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Accepting;

/// <summary>
/// The real program, with no yes of the person's own, against the pretend Eye: let in when its tools are on the list
/// the program ships with, and refused when they aren't.
/// </summary>
[TestFixture]
[Category("Integration")]
[NonParallelizable]
public sealed class UnknownEyeTests
{
    private const string Refusal = "This program doesn't know this Eye's version, so it won't use it";

    private ChatProgram _chat = null!;

    [SetUp]
    public void MakeTheProgram() => _chat = new ChatProgram();

    [TearDown]
    public void LetItGo() => _chat.Dispose();

    [Test]
    public async Task AnEyeOnTheList_IsLetIn_WithNothingSetByThePerson()
    {
        await using var eye = await PretendEye.StartAsync();

        var written = await RunToItsEndAsync(_chat.PrepareForTheEye(), exitCode: 0);

        Assert.That(written, Does.Not.Contain(Refusal));
    }

    /// <summary>
    /// A published copy with another list: the person reads one sentence, and the log beside the copy holds the rest.
    /// </summary>
    [Test]
    public async Task AnEyeThatIsntOnTheList_IsRefusedInOneSentence_AndLoggedBesideTheProgram()
    {
        await using var eye = await PretendEye.StartAsync();
        var copy = CopyWithAList(new string('0', 64));
        var start = _chat.PrepareForTheEye();
        start.ArgumentList[0] = Path.Combine(copy, Path.GetFileName(BenchProgram.Assembly));
        start.WorkingDirectory = copy;
        // The published program says for itself where its logs go.
        start.Environment.Remove("Agent__LogDirectory");

        var written = await RunToItsStopAsync(start);

        var logs = Directory.GetFiles(Path.Combine(copy, "logs"), "*.log", SearchOption.AllDirectories);
        var log = string.Concat(logs.Select(File.ReadAllText));
        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain(Refusal));
            Assert.That(written, Does.Not.Contain("dotnet user-secrets"));
            Assert.That(log, Does.Contain("This program ships no yes to this Eye's tools"));
            Assert.That(log, Does.Contain(EyeTools.MovingHashSetting), "what the framework said, whole");
        });
    }

    [Test]
    public async Task APersonsOwnYes_WinsOverTheList()
    {
        await using var eye = await PretendEye.StartAsync();
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, new string('1', 64)));

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain(EyeTools.MovingHashSetting));
            Assert.That(written, Does.Not.Contain(Refusal), "that yes is theirs to mend");
        });
    }

    /// <summary>A copy of the built program with its own settings and a list of this one hash.</summary>
    private string CopyWithAList(string hash)
    {
        var copy = CopyTheProgram(Path.Combine(_chat.Folder, "published"));
        File.Copy(BenchProgram.PathOf("appsettings.json"), Path.Combine(copy, "appsettings.json"), overwrite: true);
        var list = $$"""{ "WithMotors": ["{{hash}}"], "WithoutMotors": ["{{hash}}"] }""";
        File.WriteAllText(Path.Combine(copy, AcceptedEyes.FileName), list);
        return copy;
    }
}
