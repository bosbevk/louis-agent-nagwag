using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Accepting;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Accepting;

/// <summary>
/// The real program against the pretend Eye: let in when its tools are on the list the program ships with or are the
/// ones the person's own hash names, and refused when neither holds them.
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
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, new string('1', 64)));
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

    /// <summary>A hash a person set for an older Eye never shuts out one the program ships with.</summary>
    [Test]
    public async Task AStaleOwnHash_DoesntShutOutAShippedEye()
    {
        await using var eye = await PretendEye.StartAsync();
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, new string('1', 64)));

        await RunToItsEndAsync(start, exitCode: 0);

        Assert.That(_chat.ReadLog(), Does.Contain("The yes to this Eye's tools came with this program."));
    }

    [Test]
    public async Task AnOwnHash_LetsInAnEyeThatIsntShipped()
    {
        await using var eye = await PretendEye.StartAsync();
        var copy = CopyWithAList(new string('0', 64));
        var own = await HashOfAsync(hasNoMotors: false);
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, own));
        start.ArgumentList[0] = Path.Combine(copy, Path.GetFileName(BenchProgram.Assembly));
        start.WorkingDirectory = copy;

        await RunToItsEndAsync(start, exitCode: 0);

        Assert.That(_chat.ReadLog(), Does.Contain("The yes to this Eye's tools is your own"));
    }

    /// <summary>The log names the setting, never what stands in it, which may be a key pasted there.</summary>
    [Test]
    public async Task AnOwnValueThatIsNoHash_DoesntStopAShippedEye_AndTheLogSaysSo()
    {
        await using var eye = await PretendEye.StartAsync();
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, "pasted-by-mistake"));

        await RunToItsEndAsync(start, exitCode: 0);

        var log = _chat.ReadLog();
        Assert.Multiple(() =>
        {
            Assert.That(log, Does.Contain($"{EyeTools.MovingHashSetting} holds something that is no hash"));
            Assert.That(log, Does.Not.Contain("pasted-by-mistake"));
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
