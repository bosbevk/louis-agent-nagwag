using Microsoft.Extensions.Configuration;

namespace Nagwag.Bench.Cli.Starting.Parts;

/// <summary>Lays a list over the settings whole, so that nothing of the list under it shows past its end.</summary>
// .NET merges two lists place by place, so a shorter one laid the usual way would keep the longer one's last places,
// and the framework refuses a place left blank.
internal sealed class WholeList : ConfigurationProvider, IConfigurationSource
{
    private readonly string _setting;
    private readonly IReadOnlyList<string> _places;

    /// <summary>The list of this setting, which from now on is these items and no others.</summary>
    public WholeList(string setting, IReadOnlyList<string> items)
    {
        _setting = setting;
        _places = [.. items.Index().Select(item => $"{item.Index}")];
        foreach (var (place, item) in items.Index()) Data[ConfigurationPath.Combine(setting, $"{place}")] = item;
    }

    /// <summary>It is its own provider, since its values are there from the start.</summary>
    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;

    /// <summary>Under the list itself only its own places count; anywhere else it adds nothing.</summary>
    public override IEnumerable<string> GetChildKeys(IEnumerable<string> earlierKeys, string? parentPath) =>
        _setting.Equals(parentPath, StringComparison.OrdinalIgnoreCase)
            ? _places
            : base.GetChildKeys(earlierKeys, parentPath);
}
