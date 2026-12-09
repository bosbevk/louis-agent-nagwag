using System.Diagnostics.CodeAnalysis;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Storage;

namespace Nagwag.Devices.Drivers.InfraredLights.History;

/// <summary>
/// The lights' history and its commit record on the disk: each read whole and checked, each saved whole through the
/// durable write, so a power cut leaves the file before or the file after, never a mix.
/// </summary>
public sealed class HistoryStore(HistoryLocation location)
{
    /// <summary>The history's file name in its folder.</summary>
    public const string HistoryName = "lights-history.json";

    /// <summary>The commit record's file name in its folder.</summary>
    public const string CommitName = "lights-commit.json";

    private DurableWriter? _writer;

    /// <summary>Whether a history or a commit record is on the disk at all.</summary>
    public bool HasAny => location.IsNamed && (File.Exists(PathOf(HistoryName)) || File.Exists(PathOf(CommitName)));

    /// <summary>
    /// Reads the history a start may trust: only one that is whole and checks, beside a committed record of its own
    /// generation. Anything else answers the lockout's cause.
    /// </summary>
    public bool TryReadTrusted([NotNullWhen(true)] out ProtectionHistory? history, out ProtectionCause failure)
    {
        history = null;
        failure = ProtectionCause.HistoryUnreadable;
        if (!location.IsNamed || !TryRead(CommitName, out CommitRecord? record) ||
            !TryRead(HistoryName, out ProtectionHistory? read))
            return false;

        if (!record.Committed || record.Generation != read.Generation)
        {
            failure = ProtectionCause.RecommissioningUnconfirmed;
            return false;
        }

        history = read;
        return true;
    }

    /// <summary>Saves the history whole; any failure of the disk throws, naming where.</summary>
    public void Save(ProtectionHistory history) => Replace(HistoryName, SealedFile.Seal(history));

    /// <summary>Saves the commit record whole; any failure of the disk throws, naming where.</summary>
    public void Save(CommitRecord record) => Replace(CommitName, SealedFile.Seal(record));

    /// <summary>Replaces one file in the folder, asking for the writer the first time one is needed.</summary>
    private void Replace(string name, byte[] content)
    {
        if (!location.IsNamed)
            throw new InvalidOperationException();

        _writer ??= location.WriterSource();
        _writer.Replace(PathOf(name), content);
    }

    /// <summary>Reads one sealed file, or answers no when it is missing, unreadable or doesn't check.</summary>
    private bool TryRead<T>(string name, [NotNullWhen(true)] out T? record) where T : class
    {
        record = null;
        try
        {
            return SealedFile.TryOpen(File.ReadAllBytes(PathOf(name)), out record);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>A file's full path in the history's folder.</summary>
    private string PathOf(string name) => Path.Combine(Path.GetFullPath(location.Folder), name);
}
