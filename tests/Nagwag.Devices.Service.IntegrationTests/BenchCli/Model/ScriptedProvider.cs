using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Providers;
using Microsoft.Extensions.AI;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Model;

/// <summary>Hands the framework the test's own model, so nothing is asked of a real one.</summary>
internal sealed class ScriptedProvider(ScriptedModel model) : ILlmProvider
{
    /// <summary>The name the settings pick it by.</summary>
    public const string ProviderName = "scripted";

    /// <inheritdoc />
    public string Name => ProviderName;

    /// <summary>The test's model, whatever the settings say of it.</summary>
    public IChatClient Create(LlmOptions options) => model;
}
