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
public sealed class FolderPlatform : IStoragePlatform
{
    private readonly Lock _gate = new();
    private readonly HashSet<string> _openFolders = [];
    private readonly HashSet<FolderCall> _failing = [];
    private readonly ManualResetEventSlim _held = new();
    private readonly ManualResetEventSlim _released = new();
    private FolderCall? _holding;

    /// <summary>The file system every folder reports: a journaled ext4 unless a test says otherwise.</summary>
    public FolderFileSystem FileSystem { get; set; } = new(FolderFileSystem.ExtFamily, HasJournal: true);

    /// <summary>A writer that works through this pretend operating system.</summary>
    public DurableWriter CreateWriter() => new(this);

    /// <summary>The next time this call is made, it fails as a failure of I/O.</summary>
    public void FailAt(FolderCall call)
    {
        lock (_gate)
        {
            _failing.Add(call);
        }
    }

    /// <summary>The next time this call is made, it waits there until <see cref="Release"/>.</summary>
    public void HoldAt(FolderCall call)
    {
        lock (_gate)
        {
            _holding = call;
        }
    }

    /// <summary>Waits until a writer has reached the held call.</summary>
    public bool WaitUntilHeld(TimeSpan wait) => _held.Wait(wait);

    /// <summary>Lets the held writer go on.</summary>
    public void Release() => _released.Set();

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
        if (TakeHold(call))
        {
            _held.Set();
            _released.Wait();
        }

        if (TakeFailure(call))
        {
            throw new IOException();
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

    private bool TakeFailure(FolderCall call)
    {
        lock (_gate)
        {
            return _failing.Remove(call);
        }
    }
}
