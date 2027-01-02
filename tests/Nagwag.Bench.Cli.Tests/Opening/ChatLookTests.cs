using LouisAgent.Cli.Looks;
using LouisAgent.Core.Config.Choices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>
/// What the chat's card and its table say: whose chat it is, how the Eye's camera is as far as the opening read it,
/// and which model each agent is on.
/// </summary>
public sealed class ChatLookTests
{
    /// <summary>The card names the program and what it is for, and claims no version or web address.</summary>
    [Test]
    public void TheCard_SaysWhoseChatItIs()
    {
        var look = LookOf(Read(PartHealth.Ok(DevicePart.CameraModule)));

        Assert.Multiple(() =>
        {
            Assert.That(look.Name, Is.EqualTo("louis-agent Eye"));
            Assert.That(look.Purpose, Is.EqualTo("A security camera you can talk to. Still being built."));
            Assert.That(look.Version, Is.Null);
            Assert.That(look.Address, Is.Null);
        });
    }

    /// <summary>
    /// The camera's row has the health's own word for it, coloured by whether it works.
    /// </summary>
    [TestCase(PartCondition.Ok, null, "ok", CliStatusLevel.Good)]
    [TestCase(PartCondition.Degraded, PartReason.NoResponse, "degraded", CliStatusLevel.Warning)]
    [TestCase(PartCondition.Unavailable, PartReason.NoResponse, "unavailable", CliStatusLevel.Bad)]
    public void TheCamera_HasARow(PartCondition condition, PartReason? reason, string word, CliStatusLevel level)
    {
        var rows = CameraRowsOf(Read(new PartHealth(DevicePart.CameraModule, condition, reason)));

        var camera = new CliStatus("Camera", word)
        {
            Level = level,
            Note = "real"
        };
        Assert.That(rows, Is.EqualTo(new[] { camera }));
    }

    /// <summary>
    /// A camera that isn't there, or that nobody looks at, is not called real: its health says no more than that.
    /// </summary>
    [TestCase(PartCondition.NotFitted, PartReason.NotFitted, "not_fitted")]
    [TestCase(PartCondition.NotMonitored, PartReason.NoDriver, "not_monitored")]
    public void ACameraNobodySees_IsNotCalledReal(PartCondition condition, PartReason reason, string word)
    {
        var rows = CameraRowsOf(Read(new PartHealth(DevicePart.CameraModule, condition, reason)));

        Assert.That(rows, Is.EqualTo(new[] { new CliStatus("Camera", word) }));
    }

    /// <summary>A pretend camera that works is never told as a real one.</summary>
    [Test]
    public void APretendCamera_IsCalledPretend()
    {
        var read = Read([DevicePart.CameraModule], PartHealth.Ok(DevicePart.CameraModule));

        Assert.That(CameraRowsOf(read).Select(row => row.Note), Is.EqualTo(new[] { "pretend" }));
    }

    /// <summary>
    /// Nothing is claimed of a camera the opening knows nothing of: the health wasn't read, says nothing of it, or the
    /// Eye itself can't see it now.
    /// </summary>
    [Test]
    public void ACameraNotKnownAbout_HasNoRow()
    {
        var unseen = new MonitoringFault(MonitoringKind.HealthCheck, [DevicePart.CameraModule]);
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready,
            [PartHealth.Ok(DevicePart.CameraModule)], null, [unseen], [], SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread);

        Assert.Multiple(() =>
        {
            Assert.That(CameraRowsOf(HealthRead.Unread(new TimeoutException())), Is.Empty);
            Assert.That(CameraRowsOf(Read(PartHealth.Ok(DevicePart.Radar))), Is.Empty);
            Assert.That(CameraRowsOf(HealthRead.Of(health)), Is.Empty);
        });
    }

    /// <summary>
    /// The person finder has its row under the camera's, and none where nothing looks by itself.
    /// </summary>
    [Test]
    public void ThePersonFinder_HasARow_WhereItIsNeeded()
    {
        var read = Read(PartHealth.Ok(DevicePart.CameraModule));
        var (ok, broken) = (new CliStatus("RF-DETR", "ok") { Level = CliStatusLevel.Good },
            new CliStatus("RF-DETR", "not working") { Level = CliStatusLevel.Bad });

        Assert.Multiple(() =>
        {
            Assert.That(ChatLook.Of(read, Models, true, finderWorks: true).Status[1], Is.EqualTo(ok));
            Assert.That(ChatLook.Of(read, Models, true, finderWorks: false).Status[1], Is.EqualTo(broken));
            Assert.That(CameraRowsOf(read).Count(), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Each agent has a row under the camera's, with its model and how hard it thinks. Where nobody set that, the row
    /// ends after the model.
    /// </summary>
    [Test]
    public void EachAgent_HasARow()
    {
        var look = LookOf(Read(PartHealth.Ok(DevicePart.CameraModule)));

        Assert.That(look.Status.Skip(1), Is.EqualTo(new[]
        {
            new CliStatus("Looking agent", "a-model") { Note = "effort low" },
            new CliStatus("Manager agent", "another")
        }));
    }

    /// <summary>
    /// The Manager agent's row says what it really uses, by the shipped files and by what a person wrote over them:
    /// first as the watchman, then in the chat where that is another.
    /// </summary>
    [TestCase("haiku-gemma", null, null, "effort low, chat medium")]
    [TestCase("haiku-haiku", null, null, "effort low, chat medium")]
    [TestCase("haiku-sonnet", null, null, "effort low, chat medium")]
    [TestCase("gemma-gemma", null, null, null)]
    [TestCase("gemma-haiku", null, null, null)]
    [TestCase("haiku-gemma", "Agents:ManagerAgent:Effort", "low", "effort low")]
    [TestCase("haiku-gemma", "Agents:ManagerAgent:Effort", "high", "effort low, chat high")]
    [TestCase("haiku-gemma", "Awake:ManagerThinking", "", "effort off, chat medium")]
    [TestCase("haiku-gemma", "Llm:Profiles:anthropic:Thinking", "", "effort low, chat medium")]
    [TestCase("haiku-gemma", "Pictures:LookByThemselves", "false", "effort medium")]
    [TestCase("gemma-gemma", "Awake:ManagerThinking", "low", "effort low, chat off")]
    public void TheManagersRow_SaysTheEffortItUses(string pair, string? setting, string? value, string? note)
    {
        var settings = new ConfigurationBuilder().AddJsonFile(PathOf("appsettings")).AddJsonFile(PathOf(pair));
        if (setting is not null)
            settings.AddInMemoryCollection(new Dictionary<string, string?> { [setting] = value });
        var models = AgentModels.From(settings.Build(), prices: null);

        var rows = ChatLook.Of(Read(), models, picturesGoToTheAi: true).Status;

        Assert.That(rows.Select(row => row.Note), Is.EqualTo(new[] { null, note }));
    }

    /// <summary>
    /// With the photos kept at home, or a model that can't see, the Looking agent's row says that it gets none.
    /// </summary>
    [TestCase(false, PictureSight.Yes)]
    [TestCase(true, PictureSight.No)]
    public void ALookingAgentWithNoPhotos_IsSaidToGetNone(bool picturesGo, PictureSight sight)
    {
        var models = Models with { Looking = Models.Looking with { Sight = sight } };

        var look = ChatLook.Of(Read(), models, picturesGo);

        Assert.That(look.Status.Select(row => row.Note), Is.EqualTo(new[] { "gets no photo", null }));
    }

    /// <summary>Two agents on two models, the first told to think a little.</summary>
    private static AgentModels Models { get; } = new(
        new ChosenModel("a-model", "at a-place", PictureSight.Yes, HasPrice: true) { Effort = ThinkingEffort.Low },
        new ChosenModel("another", "at another-place", PictureSight.Untried, HasPrice: true));

    /// <summary>A settings file the program is committed with.</summary>
    private static string PathOf(string file) => RepositoryFolder.PathOf($"src/Nagwag.Bench.Cli/{file}.json");

    /// <summary>The look of a chat with these two agents, whose photos may go out.</summary>
    private static CliLook LookOf(HealthRead read) => ChatLook.Of(read, Models, picturesGoToTheAi: true);

    /// <summary>What its table says above the two agents.</summary>
    private static IEnumerable<CliStatus> CameraRowsOf(HealthRead read) => LookOf(read).Status.SkipLast(2);

    /// <summary>A read of an Eye with these parts, none of them pretend.</summary>
    private static HealthRead Read(params IReadOnlyList<PartHealth> parts) => Read([], parts);

    /// <summary>A read of an Eye with these parts, and these of them pretend.</summary>
    private static HealthRead Read(IReadOnlyList<DevicePart> pretend, params IReadOnlyList<PartHealth> parts)
    {
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready, parts, null, [], pretend,
            SwitchState.Off, NewestEvent: null, PiWarmth.Unread);
        return HealthRead.Of(health);
    }
}
