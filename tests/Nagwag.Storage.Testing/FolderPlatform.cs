using Nagwag.Storage.Platform;

namespace Nagwag.Storage.Testing;

/// <summary>
/// A pretend operating system for the durable write: real files in a real folder, no syncs, one writer per folder,
/// and any one call failed or held on a test's word. Its writers are the same <see cref="DurableWriter"/> that runs
/// on Linux.
/// </summary>
/// <remarks>
/// Ports and Adapters: the second adapter at the storage's port. It refuses a held folder at its open, as Linux's
/// flock does, so a test of two writers meets the same refusal the real one would.
/// </remarks>
public sealed class FolderPlatform : IStoragePlatform, IDisposable
{
    private readonly Lock _gate = new();
    private readonly HashSet<string> _openFolders = [];
    private readonly Dictionary<FolderCall, int> _failing = [];
    private readonly Dictionary<string, byte[]?> _unsynced = [];
    private readonly ManualResetEventSlim _held = new();
    private readonly ManualResetEventSlim _released = new();
    private FolderCall? _holding;
    private bool _holdInUse;

    /// <summary>The file system every folder reports: a journaled ext4 unless a test says otherwise.</summary>
    internal FolderFileSystem FileSystem { get; set; } = new(FolderFileSystem.ExtFamily, HasJournal: true);

    /// <summary>A writer that works through this pretend operating system.</summary>
    public DurableWriter CreateWriter() => new(this);

    /// <summary>
    /// The n-th time from now that this call is made, the next one by default, it fails as a failure of I/O; the
    /// others of its kind go through.
    /// </summary>
    public void FailAt(FolderCall call, int nth = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(nth, 1);
        lock (_gate)
        {
            _failing[call] = nth;
        }
    }

    /// <summary>
    /// The next time this call is made, it waits there until <see cref="Release"/>. One hold at a time: another,
    /// before the held writer has been let go and has moved on, is refused.
    /// </summary>
    public void HoldAt(FolderCall call)
    {
        lock (_gate)
        {
            if (_holdInUse)
                throw new InvalidOperationException();

            _holdInUse = true;
            _holding = call;
        }
    }

    /// <summary>Waits until a writer has reached the held call.</summary>
    public bool WaitUntilHeld(TimeSpan wait) => _held.Wait(wait);

    /// <summary>Lets the held writer go on.</summary>
    public void Release() => _released.Set();

    /// <summary>
    /// Stands for a power cut: each target renamed over since its folder last synced goes back to what it held
    /// before, or away if it held nothing, as a disk that never got the rename would leave it.
    /// </summary>
    public void CutPower()
    {
        lock (_gate)
        {
            foreach (var (target, before) in _unsynced)
            {
                if (before is null)
                    File.Delete(target);
                else
                    File.WriteAllBytes(target, before);
            }

            _unsynced.Clear();
        }
    }

    /// <summary>
    /// Frees the hold's two signals. A writer still held when a test ends stays held, its thread lost until the run
    /// ends.
    /// </summary>
    public void Dispose()
    {
        _held.Dispose();
        _released.Dispose();
    }

    /// <inheritdoc />
    IStorageFolder IStoragePlatform.OpenFolder(string folder)
    {
        Pass(FolderCall.OpenFolder);
        var opened = Path.GetFullPath(folder);
        lock (_gate)
        {
            // A folder another writer holds is refused, as flock refuses it with EWOULDBLOCK.
            if (!_openFolders.Add(opened))
            {
                throw new IOException();
            }
        }

        return new FakeFolder(this, opened);
    }

    /// <summary>Makes one call: held there if a test asked, then failed if a test asked.</summary>
    internal void Pass(FolderCall call)
    {
        // Once let go, both signals are set back, and only then is the hold free, so a test can hold the next writer
        // the same way.
        if (TakeHold(call))
        {
            _held.Set();
            _released.Wait();
            _held.Reset();
            _released.Reset();
            lock (_gate)
                _holdInUse = false;
        }

        if (TakeFailure(call))
        {
            throw new IOException();
        }
    }

    /// <summary>
    /// Keeps what a target held before a rename replaces it, unless an earlier rename since its folder's last sync
    /// already did, so a power cut can bring it back.
    /// </summary>
    internal void BeforeRename(string target)
    {
        lock (_gate)
        {
            if (!_unsynced.ContainsKey(target))
                _unsynced[target] = File.Exists(target) ? File.ReadAllBytes(target) : null;
        }
    }

    /// <summary>Forgets the renames in this folder once it has synced: a power cut can no longer undo them.</summary>
    internal void Synced(string folder)
    {
        lock (_gate)
        {
            foreach (var target in _unsynced.Keys.Where(target => Path.GetDirectoryName(target) == folder).ToList())
                _unsynced.Remove(target);
        }
    }

    /// <summary>Lets the folder go when its writer closes it.</summary>
    internal void Close(string folder)
    {
        lock (_gate)
        {
            _openFolders.Remove(folder);
        }
    }

    /// <summary>Takes the hold set on this call, if there is one, so it holds only once.</summary>
    private bool TakeHold(FolderCall call)
    {
        lock (_gate)
        {
            if (_holding != call)
            {
                return false;
            }

            _holding = null;
            return true;
        }
    }

    /// <summary>
    /// Counts this call down toward the failure set on its kind, and takes the failure when the count reaches it, so
    /// it fails only once.
    /// </summary>
    private bool TakeFailure(FolderCall call)
    {
        lock (_gate)
        {
            if (!_failing.TryGetValue(call, out var left))
            {
                return false;
            }

            if (left > 1)
            {
                _failing[call] = left - 1;
                return false;
            }

            _failing.Remove(call);
            return true;
        }
    }
}
