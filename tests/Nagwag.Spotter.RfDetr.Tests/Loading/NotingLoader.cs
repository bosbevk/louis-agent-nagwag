using System.Reflection;
using Nagwag.Spotter.RfDetr.Loading;

namespace Nagwag.Spotter.RfDetr.Tests.Loading;

/// <summary>A loader that loads nothing and notes what it was asked. A handle is a place in that order.</summary>
internal sealed class NotingLoader : IRuntimeLoader
{
    private readonly List<string> _loaded = [];

    /// <inheritdoc />
    public bool SuitsThisSystem { get; init; } = true;

    /// <summary>Where it says every library came from, instead of where it was asked to load it.</summary>
    public string? CameFrom { get; init; }

    /// <summary>What loading throws instead, or none when it loads.</summary>
    public Exception? Failure { get; init; }

    /// <summary>The paths it was asked to load, in order.</summary>
    public IReadOnlyList<string> Loaded => _loaded;

    /// <summary>The name of a library that something else loaded first, or none.</summary>
    public string? Another { get; init; }

    /// <summary>What was set to answer the imports, or none.</summary>
    public Func<string, nint>? Answer { get; private set; }

    /// <summary>Whose imports it answers, or none.</summary>
    public Assembly? Importer { get; private set; }

    /// <inheritdoc />
    public bool HasAnother(string path) => Path.GetFileName(path) == Another;

    /// <inheritdoc />
    public nint Load(string path)
    {
        _loaded.Add(path);
        if (Failure is { } failure)
            throw failure;

        return _loaded.Count;
    }

    /// <inheritdoc />
    public string PathOf(nint library) => CameFrom ?? _loaded[(int)library - 1];

    /// <inheritdoc />
    public void AnswerImports(Assembly importer, Func<string, nint> answer) => (Importer, Answer) = (importer, answer);
}
