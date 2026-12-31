using System.Collections.Concurrent;
using Nagwag.Bench.Cli.Photos.Failures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Storage.Closing;
using Nagwag.Storage.Failures;

namespace Nagwag.Bench.Cli.Photos;

/// <summary>
/// Keeps the photos a person asked for while they look at them, in one folder closed to others. They go when the chat
/// ends, or at the next start, and a photo another chat still has open is never touched.
/// </summary>
public sealed class PhotoFolder : IDisposable
{
    private readonly string _path;
    private readonly bool _leavesItsPhotos;
    private readonly TimeProvider _clock;
    private readonly Func<string, Stream> _create;

    /// <summary>This chat's own photos, each held open so no other chat takes it for a leftover.</summary>
    private readonly ConcurrentQueue<FileStream> _held = new();

    /// <summary>A folder that is open, or the reason why no photo can be kept in it.</summary>
    private PhotoFolder(string path, KeepingFault? fault, bool leavesItsPhotos, TimeProvider clock,
        Func<string, Stream> create)
    {
        _path = path;
        Fault = fault;
        _leavesItsPhotos = leavesItsPhotos;
        _clock = clock;
        _create = create;
    }

    /// <summary>Why no photo can be kept, or none when one can.</summary>
    public KeepingFault? Fault { get; }

    /// <summary>
    /// Opens the photo folder and clears what earlier chats left in it. It never throws: a folder that can't be used
    /// says so in <see cref="Fault"/>.
    /// </summary>
    /// <param name="personsData">Where this person's programs keep their files, or none when that isn't known.</param>
    /// <param name="leavesItsPhotos">Whether the photos stay when it closes, for a viewer still opening one.</param>
    /// <param name="clock">What time it is, for the photos' names.</param>
    public static PhotoFolder Open(string? personsData, bool leavesItsPhotos, TimeProvider clock) =>
        Open(personsData, leavesItsPhotos, clock, CreateNew);

    /// <summary>The same, with a way of our own to make a file, so a test can break a write halfway.</summary>
    internal static PhotoFolder Open(string? personsData, bool leavesItsPhotos, TimeProvider clock,
        Func<string, Stream> create)
    {
        // Half a path would be completed by the folder the program runs in, and somebody else's files are there.
        if (personsData is null || !Path.IsPathFullyQualified(personsData))
            return new PhotoFolder("", KeepingFault.NoPlace, leavesItsPhotos, clock, create);

        var path = Path.Combine(personsData, "louis-agent Eye", "bench-photos");
        ClearWhereTheyWere(personsData);
        // The old photos go first, since one of them that lets in others would keep the folder from being private.
        ClearLeftovers(path);
        return new PhotoFolder(path, CloseToOthers(path), leavesItsPhotos, clock, create);
    }

    /// <summary>Keeps this photo, and gives the full path of its file.</summary>
    /// <exception cref="PhotoNotKeptException">It can't be kept, and nothing of it is left on the disk.</exception>
    public string Keep(EyePhoto photo)
    {
        var kept = Write(PhotoName.Of(_clock.GetUtcNow()), photo.Jpeg);
        _held.Enqueue(kept);
        return kept.Name;
    }

    /// <summary>Keeps this photo and a copy with marks on it, and gives the full path of the copy.</summary>
    /// <exception cref="PhotoNotKeptException">One can't be kept, and nothing of either is left.</exception>
    public string KeepMarked(EyePhoto photo, ReadOnlyMemory<byte> marked)
    {
        var name = PhotoName.Of(_clock.GetUtcNow());
        var plain = Write(name, photo.Jpeg);
        FileStream copy;
        try
        {
            copy = Write(PhotoName.OfMarked(name), marked);
        }
        catch (PhotoNotKeptException)
        {
            plain.Dispose();
            Delete(plain.Name);
            throw;
        }

        _held.Enqueue(plain);
        _held.Enqueue(copy);
        return copy.Name;
    }

    /// <summary>Keeps a page with several photos on it, and gives the full path of its file.</summary>
    /// <exception cref="PhotoNotKeptException">It can't be kept, and nothing of it is left on the disk.</exception>
    public string KeepPage(ReadOnlyMemory<byte> page)
    {
        var kept = Write(PhotoName.OfPage(_clock.GetUtcNow()), page);
        _held.Enqueue(kept);
        return kept.Name;
    }

    /// <summary>Lets go of this chat's own photos, and deletes them unless they are to stay.</summary>
    public void Dispose()
    {
        while (_held.TryDequeue(out var photo))
        {
            photo.Dispose();
            if (!_leavesItsPhotos) Delete(photo.Name);
        }
    }

    /// <summary>Writes one file of ours, and gives it held open. Nothing of one that fails is left.</summary>
    private FileStream Write(string name, ReadOnlyMemory<byte> jpeg)
    {
        if (Fault is { } fault) throw new PhotoNotKeptException(fault);

        var path = Path.Combine(_path, name);
        try
        {
            using var file = _create(path);
            file.Write(jpeg.Span);
            // Held before the write lets go, so there is no moment when another chat could take it for a leftover.
            return Hold(path);
        }
        catch (Exception failure) when (IsOfTheDisk(failure))
        {
            Delete(path);
            throw new PhotoNotKeptException(KeepingFault.NotWritten, failure);
        }
    }

    /// <summary>Closes the folder to others, and says what is wrong when it can't.</summary>
    private static KeepingFault? CloseToOthers(string path)
    {
        try
        {
            PrivateFolder.Make(path);
            return null;
        }
        catch (FolderNotPrivateException)
        {
            return KeepingFault.NotPrivate;
        }
    }

    /// <summary>
    /// Clears the folder the photos were kept in before it moved, and takes that folder away once it is empty. Nothing
    /// else under its old name is touched.
    /// </summary>
    private static void ClearWhereTheyWere(string personsData)
    {
        var above = Path.Combine(personsData, "Nagwag");
        // A link one folder up leads elsewhere just as well.
        if (PrivateFolder.IsLink(above)) return;

        var old = Path.Combine(above, "bench-photos");
        ClearLeftovers(old);
        if (PrivateFolder.IsLink(old)) return;

        try
        {
            Directory.Delete(old, recursive: false);
        }
        catch (Exception failure) when (IsOfTheDisk(failure))
        {
            // It isn't there, or something is still in it.
        }
    }

    /// <summary>Deletes each photo of ours that no chat and no viewer has open.</summary>
    private static void ClearLeftovers(string path)
    {
        // Where a link leads isn't our folder, whatever the files in it are called.
        if (PrivateFolder.IsLink(path)) return;

        try
        {
            foreach (var file in Directory.EnumerateFiles(path).Where(file => PhotoName.IsOurs(Path.GetFileName(file))))
                DeleteUnlessHeld(file);
        }
        catch (Exception failure) when (IsOfTheDisk(failure))
        {
            // There is no folder yet, or it can't be looked into. Neither keeps the program from starting.
        }
    }

    /// <summary>Deletes this file if it can be had alone. One somebody else has open stays as it is.</summary>
    private static void DeleteUnlessHeld(string file)
    {
        try
        {
            // Shared with nobody, so it only opens when nobody else has it, and closing it deletes it.
            using var alone = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None, bufferSize: 0,
                FileOptions.DeleteOnClose);
        }
        catch (Exception failure) when (IsOfTheDisk(failure))
        {
            // Another chat or a viewer has it, and a later start tries again.
        }
    }

    /// <summary>Deletes a photo of this chat's own. One a viewer won't let go of waits for the next start.</summary>
    private static void Delete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception failure) when (IsOfTheDisk(failure))
        {
        }
    }

    /// <summary>Makes a new file that only this chat writes, with nothing kept back to write later.</summary>
    private static FileStream CreateNew(string path) =>
        new(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0);

    /// <summary>Keeps a photo open for reading. It is still being written then, so writing is shared too.</summary>
    private static FileStream Hold(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 0);

    /// <summary>Whether this is the disk's failure, and no mistake of ours.</summary>
    private static bool IsOfTheDisk(Exception failure) => failure is IOException or UnauthorizedAccessException;
}
