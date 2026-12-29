# Nagwag.Spotter.RfDetr

> **Explanation.** How the start of the RF-DETR spotter works, and where to look in it. **Elsewhere:** what a spotter is,
> with its limits and the pretend one, is in [the watch pack's page](Nagwag.Packs.Watch.md#19-boxes-round-people-and-animals).

![Nagwag.Spotter.RfDetr at a glance: a library that nothing uses yet, with PinnedFiles, which names the model's file and the five files that run it in code, PinnedFileReader, which reads a file and hands it out only when it is that one, HeldFiles, which checks a folder of files and holds them open, and PinnedFileException, which says why it couldn't](diagrams/Nagwag.Spotter.RfDetr.svg)

A spotter draws boxes round the people and animals on a photo. This project is where one that does it with the model
RF-DETR will live. It's a library. It takes no package and none of Nagwag's projects, and nothing uses it yet. No model is
run here today.

## Purpose

A model is a big file that decides what a program sees, and the files that run it are code the program loads into itself.
If somebody swaps one, or it gets damaged on the way, the program would still load it and believe whatever it says. So the
first thing here is the check that each file is the very one we know, before anything is made of it.

## How it works

### 1. What we know the files by

The code names each file by three things: its name, its length and its SHA-256, a fingerprint of the bytes that changes
when any one of them does. None of them is a setting, since a setting could be changed to let another file through.

The model is `rfdetr-nano.onnx`, 116,622,229 bytes, and in the code `PinnedFiles.Model`. What runs it is five files of
Intel's OpenVINO 2026.5.1 for 64-bit Windows, in `PinnedFiles.Runtime`: `openvino.dll`, `openvino_c.dll`,
`openvino_intel_cpu_plugin.dll`, `openvino_onnx_frontend.dll` and `tbb12.dll`. There is no such list for another system.

### 2. Reading the model

You give `PinnedFileReader.ReadAsync` the folder, by its full path, and the file you expect. A folder told from wherever
the program happens to stand is refused. It opens the file once, sharing it for reading alone, so nobody can write it
while it is open. It looks at the length before it reads a byte. Then it reads the whole file into one array, makes the
SHA-256 of that array, and hands you that same array.

Use those bytes and don't open the path again. A second read could find another file there.

### 3. Holding the files that run it

The system loads a library from a path, not from bytes in memory, so those five need another way.
`HeldFiles.HoldAsync` takes the folder and the list. It opens each file for reading alone, checks its length, makes the
SHA-256 through the handle it opened, and keeps the file open. On Windows nobody can then write, rename or delete one
until you let the `HeldFiles` go. Another system only advises against it.

The folder has to hold those files and nothing else, not even a folder of its own, since a planted neighbour could be
loaded along. That is looked at last, when none of the listed files can change any more. Windows does let a new file be
added beside them afterwards, which this check can't see. If anything is wrong, nothing stays held.

### 4. When it can't

You get a `PinnedFileException` with the file's name and one of three faults. `Missing` is no file, or no folder.
`Unreadable` is something there that can't be read, and a folder standing where the file should be is one way to that.
`OtherFile` is another length or another fingerprint, or something that lies beside the listed files, and then the name
is that stranger's. The exception never holds the folder, so what is said of it can't
give away where a person keeps things. It holds nothing of the system's own error either, since that names the path.

A matching fingerprint proves that it is the same file, not that it is a good one. That rests on where the file came from.

## Structure

| File | What to look for |
|---|---|
| `Files/PinnedFile.cs` | A file we know: name, length and SHA-256 in small letters |
| `Files/PinnedFiles.cs` | `Model`, the model's file, and `Runtime`, the five that run it |
| `Files/PinnedFileReader.cs` | `ReadAsync(folder, file, cancellationToken)`, the check and the bytes |
| `Files/HeldFiles.cs` | `HoldAsync(folder, files, cancellationToken)`, the check of a whole folder; its `Paths`, and `Dispose` to let go |
| `Files/PinnedFileFault.cs` | `Missing`, `Unreadable` or `OtherFile` |
| `Files/PinnedFileException.cs` | The `Fault` and the `FileName` |

## Configuration

There are no settings. Whoever calls gives the folder.

## Extending it

A new release of a file is a new length and SHA-256 in `PinnedFiles`, in a commit somebody reviews. A file read into
memory goes through `PinnedFileReader`, and one the system loads from a path goes into the list `HeldFiles` takes.

## Tests

`PinnedFileReaderTests` holds that the right file comes back byte for byte, and that one byte changed, a longer file, a
missing one, a folder in its place and a folder that isn't a full path are refused. It also holds that no word of a
refusal has the folder in it. `HeldFilesTests` holds that the right files are held by their full paths, that one other
file, a missing one or a stranger beside them refuses them all, and, on Windows, that a held file can't be changed or
deleted. Both use small files of their own in a temporary folder, and both write out the real pins. No model and no
library is loaded.

## Limits and plans

Nothing here reads a photo, loads a library or runs a model, and nothing calls either check. So nobody has timed them on
the real files.

## Related docs

[The watch pack](Nagwag.Packs.Watch.md), which holds the spotter's port.

---
[Docs index](../README.md) · [Projects](README.md)
