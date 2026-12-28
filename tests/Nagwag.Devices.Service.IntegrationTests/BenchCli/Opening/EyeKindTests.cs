using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

/// <summary>
/// The bench's command line, a real process, on an Eye with motors and on one without: which tools the agent gets, and
/// whose yes each kind needs. No model is asked.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EyeKindTests
{
    /// <summary>The port the committed settings look for the Eye on.</summary>
    private const int EyesPort = 5100;

    /// <summary>What the chat's own list of its tools names on an Eye that turns.</summary>
    private static readonly string[] Turns = ["`eye_camera_set_pan`", "`eye_camera_set_tilt`"];

    /// <summary>What an Eye without motors says of its head.</summary>
    private static readonly PartHealth NoHead =
        new(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted);

    /// <summary>What an Eye may answer that doesn't say it has no motors.</summary>
    private static readonly TestCaseData[] NotWithoutMotors =
    [
        new TestCaseData(Write(PartHealth.Ok(DevicePart.HeadPosition))).SetArgDisplayNames("a head that works"),
        new TestCaseData(Write(Down(PartReason.HardwareFault))).SetArgDisplayNames("a head that failed"),
        new TestCaseData(Write(Down(PartReason.NotCheckedYet))).SetArgDisplayNames("a head not checked yet"),
        new TestCaseData(Write()).SetArgDisplayNames("no word of a head")
    ];

    private ChatProgram _chat = null!;

    /// <summary>The program, in an empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheProgramReady() => _chat = new ChatProgram();

    /// <summary>The folder goes once the test is done, with any logs in it.</summary>
    [TearDown]
    public void RemoveItsFolder() => _chat.Dispose();

    /// <summary>
    /// A person accepts each kind's tools once. Then an Eye with motors, one without and the first kind again each open
    /// with no new question, and only the one with motors offers a turn.
    /// </summary>
    [Test]
    public async Task EachKind_OpensWithItsOwnAcceptedTools()
    {
        (string, string)[] accepted =
        [
            (EyeTools.HashSettingFor(hasNoMotors: false), await HashOfARunningEyeAsync(hasNoMotors: false)),
            (EyeTools.HashSettingFor(hasNoMotors: true), await HashOfARunningEyeAsync(hasNoMotors: true))
        ];

        foreach (var hasNoMotors in new[] { false, true, false })
        {
            await using var eye = await PretendEye.StartAsync(hasNoMotors: hasNoMotors);
            var written = await ChatProgram.RunToItsEndAsync(_chat.PrepareForTheEye(accepted), exitCode: 0,
                typing => typing.WriteLineAsync("/tools"));

            Assert.Multiple(() =>
            {
                Assert.That(written, Does.Contain("`eye_camera_capture_frame`"));
                foreach (var turn in Turns)
                    Assert.That(written.Contains(turn), Is.EqualTo(!hasNoMotors), written);
            });
        }
    }

    /// <summary>
    /// An Eye without motors nobody accepted yet doesn't open on the yes to the other kind, and each name the person is
    /// told to type is its own setting.
    /// </summary>
    [Test]
    public async Task AnEyeWithoutMotors_NotAcceptedYet_DoesntOpen_AndNamesItsOwnSetting()
    {
        var movingHash = await HashOfARunningEyeAsync(hasNoMotors: false);
        await using var eye = await PretendEye.StartAsync(hasNoMotors: true);
        var fixedHash = await ChatProgram.HashOfAsync(hasNoMotors: true);

        // A copy that ships no yes of its own, so the person's is the only one there is.
        var written = await ChatProgram.RunToItsStopAsync(
            _chat.FromACopyWithNoList(_chat.PrepareForTheEye((EyeTools.MovingHashSetting, movingHash))));

        var reason = written.IndexOf("EyeWithoutMotors:Hash isn't set", StringComparison.Ordinal);
        Assert.That(reason, Is.Not.Negative, written);
        // What the program says itself, past the framework's log.
        var said = written[reason..];
        Assert.Multiple(() =>
        {
            Assert.That(said, Does.Contain($"then set the key to {fixedHash}"));
            Assert.That(said, Does.Contain("dotnet user-secrets set \"EyeWithoutMotors:Hash\" \"<the hash>\""));
            Assert.That(said, Does.Contain("so use the name below"));
            Assert.That(said, Does.Not.Contain("McpServers"));
        });
    }

    /// <summary>
    /// The one answer that makes an Eye one without motors is its head's, that it isn't fitted. Such an Eye opens on
    /// the tools it lists, once a person accepted them.
    /// </summary>
    [Test]
    public async Task AHeadThatIsntFitted_OpensOnTheToolsWithoutTurns()
    {
        await using var eye = new AnsweringEye(Write(NoHead), EyesPort, ToolsWithoutTurns());
        await eye.StartAsync();

        await ChatProgram.RunToItsEndAsync(await BenchWithBothAcceptedAsync(), exitCode: 0);
    }

    /// <summary>
    /// An Eye that lost its turning tools isn't taken for one that never had them, though a person's yes to either kind
    /// would fit what it lists: it never said that its head isn't fitted.
    /// </summary>
    /// <param name="health">What it answers when it is asked how it is.</param>
    [TestCaseSource(nameof(NotWithoutMotors))]
    public async Task AnEyeThatLostItsTurns_IsRefused(string health)
    {
        await using var eye = new AnsweringEye(health, EyesPort, ToolsWithoutTurns());
        await eye.StartAsync();

        var written = await ChatProgram.RunToItsStopAsync(await BenchWithBothAcceptedAsync());

        Assert.That(written,
            Does.Contain("names camera_set_pan, camera_set_tilt, which the server eye doesn't list"));
    }

    /// <summary>An Eye whose health nobody can read is taken for neither kind, so no chat opens on it.</summary>
    [Test]
    public async Task AHealthNobodyCanRead_StartsNothing()
    {
        await using var eye = new AnsweringEye("This Eye has no motors.", EyesPort, ToolsWithoutTurns());
        await eye.StartAsync();

        var written = await ChatProgram.RunToItsStopAsync(await BenchWithBothAcceptedAsync());

        Assert.That(written, Does.Contain("Your Eye answered with something I don't understand"));
    }

    /// <summary>
    /// The other kind of Eye takes the place of the one the chat opened on, with the same parts pretend. The next line
    /// goes to nobody: the program says that the Eye changed, and ends.
    /// </summary>
    [Test]
    public async Task TheOtherKind_AtTheSameAddress_EndsTheChat([Values] bool startsWithoutMotors)
    {
        await using var eye = await PretendEye.StartAsync(hasNoMotors: startsWithoutMotors);
        var before = (await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default)).Health!;
        PartHealth[] otherParts =
        [
            .. before.Parts.Where(part => part.Part != DevicePart.HeadPosition),
            startsWithoutMotors ? PartHealth.Ok(DevicePart.HeadPosition) : NoHead
        ];
        // The same Eye in all it says but its head.
        var health = JsonSerializer.Serialize(before with { Parts = otherParts }, McpJsonUtilities.DefaultOptions);
        await using var other = new AnsweringEye(health, EyesPort);
        var accepted = (EyeTools.HashSettingFor(startsWithoutMotors),
            await ChatProgram.HashOfAsync(startsWithoutMotors));

        var written = await ChatProgram.RunToItsEndAsync(_chat.PrepareForTheEye(accepted), exitCode: 1, async typing =>
        {
            await eye.DisposeAsync();
            await other.StartAsync();
            await typing.WriteLineAsync("what do you see?");
        });

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Another Eye answers now, so I've stopped listening."));
            Assert.That(written, Does.Not.Contain("Assistant: "));
        });
    }

    /// <summary>The hash a person would accept for an Eye of this kind.</summary>
    private static async Task<string> HashOfARunningEyeAsync(bool hasNoMotors)
    {
        await using var eye = await PretendEye.StartAsync(hasNoMotors: hasNoMotors);
        return await ChatProgram.HashOfAsync(hasNoMotors);
    }

    /// <summary>The program of a person whose yes to either kind fits the tools the Eye running now lists.</summary>
    private async Task<ProcessStartInfo> BenchWithBothAcceptedAsync()
    {
        var hash = await ChatProgram.HashOfAsync(hasNoMotors: true);
        return _chat.PrepareForTheEye((EyeTools.MovingHashSetting, hash), (EyeTools.FixedHashSetting, hash));
    }

    /// <summary>The names of the tools every Eye lists.</summary>
    private static IReadOnlyList<string> ToolsWithoutTurns() =>
        EyeTools.FindNames(ChatProgram.Committed, hasNoMotors: true);

    /// <summary>A head that doesn't answer, for this reason.</summary>
    private static PartHealth Down(PartReason reason) =>
        new(DevicePart.HeadPosition, PartCondition.Unavailable, reason);

    /// <summary>A true health of a watching Eye with these parts, as it travels.</summary>
    private static string Write(params PartHealth[] parts) =>
        $$"""
        {"state":"watching","readiness":"ready","heldWork":null,"monitoring":[],"pretendParts":[],
        "parts":{{JsonSerializer.Serialize(parts, McpJsonUtilities.DefaultOptions)}},
        "picturesInWatching":"off","newestEvent":null,{{AnsweringEye.UnreadWarmth}}}
        """;
}
