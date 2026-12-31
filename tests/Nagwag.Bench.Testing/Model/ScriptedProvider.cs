using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Providers;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.ModelView;

namespace Nagwag.Bench.Testing.Model;

/// <summary>Hands the framework the test's own model, so nothing is asked of a real one.</summary>
public sealed class ScriptedProvider(ScriptedModel model) : ILlmProvider
{
    /// <summary>The name the settings pick it by.</summary>
    public const string ProviderName = "scripted";

    /// <inheritdoc />
    public string Name => ProviderName;

    /// <summary>
    /// The test's model, under the name the settings choose; it keeps what else they say of it. It is given the tools
    /// and their answers as the program gives a real model them.
    /// </summary>
    public IChatClient Create(LlmOptions options)
    {
        var asked = model.Looking is { } looking && looking.Name == options.Model ? looking : model;
        asked.Name = options.Model;
        asked.Requests.KeepSettings(options);
        return new ModelViewClient(asked, TimeProvider.System);
    }
}
