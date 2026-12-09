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

    private const string AuditPrefix = "lights-history.";
    private const string AuditSuffix = ".audit.json";

    private DurableWriter? _writer;

    /// <summary>Whether a folder was named for the history at all.</summary>
    public bool IsNamed => location.IsNamed;

    /// <summary>
    /// Whether the folder holds anything of the lights at all, an audit file included, so only a truly empty folder
    /// is installed.
    /// </summary>
    public bool HasAny =>
        location.IsNamed && (File.Exists(PathOf(HistoryName)) || File.Exists(PathOf(CommitName)) ||
                             AuditGenerations().Any());

    /// <summary>The name of the audit file that keeps the history of this generation, once it was replaced.</summary>
    public static string AuditName(int generation) => $"{AuditPrefix}{generation}{AuditSuffix}";

    /// <summary>
    /// The newest generation anything in the folder speaks of: the history's, the record's, or the one after an
    /// audit's, so a new generation never repeats an old one.
    /// </summary>
    public int LastGeneration()
    {
        var known = AuditGenerations().Select(audited => audited + 1).ToList();
        if (TryRead(HistoryName, out ProtectionHistory? history))
            known.Add(history.Generation);
        if (TryRead(CommitName, out CommitRecord? record))
            known.Add(record.Generation);
        return known.Count == 0 ? 0 : known.Max();
    }

    /// <summary>The history as it is on the disk, whole and checked, whether or not a start may trust it.</summary>
    public bool TryReadHistory([NotNullWhen(true)] out ProtectionHistory? history) =>
        TryRead(HistoryName, out history);

    /// <summary>Keeps the history file, byte for byte, in the audit file of the generation being replaced.</summary>
    public void SaveAudit(int generation)
    {
        if (File.Exists(PathOf(HistoryName)))
            Replace(AuditName(generation), File.ReadAllBytes(PathOf(HistoryName)));
    }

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

    /// <summary>The generations the folder's audit files keep, read from their names.</summary>
    private IEnumerable<int> AuditGenerations()
    {
        if (!location.IsNamed || !Directory.Exists(location.Folder))
            return [];

        return Directory.EnumerateFiles(location.Folder, $"{AuditPrefix}*{AuditSuffix}")
            .Select(Path.GetFileName)
            .Select(name => name![AuditPrefix.Length..^AuditSuffix.Length])
            .Select(middle => int.TryParse(middle, out var generation) ? generation : (int?)null)
            .OfType<int>();
    }

    /// <summary>A file's full path in the history's folder.</summary>
    private string PathOf(string name) => Path.Combine(Path.GetFullPath(location.Folder), name);
}
