using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Failures;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Llm.UsageMapping;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Bench.Cli.Tests.Thinking.Queueing;

/// <summary>
/// With one model on this computer for both agents, the looking and the Manager agent never wait for each other, and
/// each is asked no more at once than it has places.
/// </summary>
public sealed class LineByRoleTests
{
    private static readonly PictureToRead Photo = new(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 0xFF, 0xD9 }, null);

    /// <summary>
    /// Three questions of the Manager agent and two photos come at once. One photo is read beside as many of the
    /// Manager's as the server has places for.
    /// </summary>
    [TestCase(1, true)]
    [TestCase(1, false)]
    [TestCase(2, true)]
    [TestCase(2, false)]
    public async Task EachAgent_HasItsOwnPlaces(int managerAtOnce, bool isManagerFirst)
    {
        using var model = new SilentModel();
        using var stop = new CancellationTokenSource();
        var provider = new UnshownThinkingProvider(new OneModel(model))
        {
            HasOwnServer = true,
            IsMeasured = true,
            ManagerAtOnce = managerAtOnce
        };
        // An address of its own, since the lines of a server live as long as the program.
        using var client = provider.Create(new LlmOptions
        {
            Model = "any",
            Endpoint = $"http://127.0.0.1:{managerAtOnce}{(isManagerFirst ? 1 : 2)}/v1"
        });
        var reader = new PictureReader(client, ReadingLimits.Default, TimeProvider.System);

        var manager = () => Enumerable.Range(0, 3).Select(Task (_) => client.GetResponseAsync("Hi", null, stop.Token));
        var looking = () => Enumerable.Range(0, 2).Select(Task (_) => reader.ReadAsync([Photo], stop.Token));
        List<Task> asked = isManagerFirst ? [.. manager(), .. looking()] : [.. looking(), .. manager()];
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        var atOnce = model.Count;
        await stop.CancelAsync();

        Assert.That(atOnce, Is.EqualTo(managerAtOnce + 1));
        Assert.That(async () => await Task.WhenAll(asked), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A provider with this one model.</summary>
    private sealed class OneModel(IChatClient model) : ILlmProvider
    {
        /// <inheritdoc />
        public string Name => "one";

        /// <inheritdoc />
        public IChatClient Create(LlmOptions options) => model;

        /// <inheritdoc />
        public IUsageMapper CreateUsageMapper() => throw new NotSupportedException();

        /// <inheritdoc />
        public IModelFailures CreateFailures(LlmOptions options) => throw new NotSupportedException();
    }
}
