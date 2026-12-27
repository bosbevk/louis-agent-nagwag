using Microsoft.Extensions.Configuration;

namespace Nagwag.Bench.Cli.Tests.Settings;

/// <summary>A settings source that holds nothing and writes down every key it is asked for.</summary>
/// <remarks>
/// A spy. .NET asks the source added last first, so no key the program reads gets past it, whatever an earlier one
/// holds, and since it answers nothing the program reads what it would without it.
/// </remarks>
internal sealed class RecordedSettings : ConfigurationProvider, IConfigurationSource
{
    private readonly HashSet<string> _asked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The keys asked for so far, each once.</summary>
    public IReadOnlyCollection<string> Asked => _asked;

    /// <summary>Hands itself over as the source's own reader.</summary>
    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;

    /// <summary>Writes the key down and has no value for it.</summary>
    public override bool TryGet(string key, out string? value)
    {
        _asked.Add(key);
        return base.TryGet(key, out value);
    }
}
