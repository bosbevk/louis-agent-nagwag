namespace Nagwag.Spotter.RfDetr.Loading;

/// <summary>What loading a library asks of the system, so that order and checks are tested without one.</summary>
internal interface IRuntimeLoader
{
    /// <summary>Whether the files we know are made for this computer.</summary>
    bool SuitsThisSystem { get; }

    /// <summary>Loads the library at this full path, and gives its handle. It is never unloaded.</summary>
    nint Load(string path);

    /// <summary>The full path of the file a loaded library came from.</summary>
    string PathOf(nint library);

    /// <summary>Has this asked for every library that our own code's imports name.</summary>
    void AnswerImports(Func<string, nint> answer);
}
