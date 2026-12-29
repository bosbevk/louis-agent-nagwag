# Nagwag.Spotter.RfDetr

> **Explanation.** How the start of the RF-DETR spotter works, and where to look in it. **Elsewhere:** what a spotter is,
> with its limits and the pretend one, is in [the watch pack's page](Nagwag.Packs.Watch.md#19-boxes-round-people-and-animals).

![Nagwag.Spotter.RfDetr at a glance: a library that no program uses yet, with PinnedFiles, which names the model's file and the five files that run it in code, PinnedFileReader, which reads a file and hands it out only when it is that one, HeldFiles, which checks a folder of files and holds them open, RuntimeLibraries, which loads the five checked files in their order, LoadedModel, which runs the model, and PinnedFileException, which says why a file couldn't be had](diagrams/Nagwag.Spotter.RfDetr.svg)

A spotter draws boxes round the people and animals on a photo. This project is where one that does it with the model
RF-DETR will live. It's a library. It takes no package and none of Nagwag's projects, and no program uses it yet. What is
here checks the files, loads the ones that run the model, and runs the model on numbers it is handed. It doesn't yet
press a photo into numbers or read boxes out of them.

## Purpose

A model is a big file that decides what a program sees, and the files that run it are code the program loads into itself.
If somebody swaps one, or it gets damaged on the way, the program would still load it and believe whatever it says. So the
first thing here is the check that each file is the very one we know, before anything is made of it.

## How it works

### 1. What we know the files by

The code names each file by three things: its name, its length and its SHA-256, a fingerprint of the bytes that changes
when any one of them does. None of them is a setting, since a setting could be changed to let another file through.

The model is `rfdetr-nano.onnx`, 116,622,229 bytes, and in the code `PinnedFiles.Model`. It is the Nano size, and Atto,
Femto, Pico, XL and 2XL have another licence, so none of them may take its place. What runs it is five files of Intel's
OpenVINO 2026.5.1 for 64-bit Windows, in `PinnedFiles.Runtime`, in the order they are loaded: `tbb12.dll`,
`openvino.dll`, `openvino_c.dll`, `openvino_onnx_frontend.dll` and `openvino_intel_cpu_plugin.dll`. There is no such list
for another system.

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

### 4. Loading the five

`RuntimeLibraries.LoadAsync` takes the folder, the list and a loader. On anything but Windows on x64 it stops before it
opens a file. Otherwise it holds the five as above, and only when every one is right does it load the first. It loads all
five itself, each by its full path and in the list's order, and lets a library find its neighbours only in its own folder
or in Windows' own. After each load it asks which file the library came from, and refuses any but ours.

Then it sets what answers our own code's imports. The name `openvino_c` gets the library we loaded, and any other name is
thrown at. Passing a name on would let the system search for it, and it might find another copy somewhere on the
computer.

A loaded library is never unloaded, since it has threads of its own, and the files stay held until the program ends.
`WindowsRuntimeLoader` is the one place that asks the system to load anything.

### 5. Calling Intel's library

`OpenVinoCalls` holds the nineteen calls we make to Intel's C interface, and nothing else in the project imports
anything. None of them adds an extension, which is the one way to have the library load another one by its path.
`NativeOpenVino` turns C#'s texts and arrays into what those calls take, and behind `IOpenVinoCalls` a test stands in for
the whole of it.

`LoadedModel.Load` reads the model from the bytes you checked, compiles it for the processor on the threads you give,
and makes the one request and input tensor it runs with. It asks to answer soon rather than often. `Run` takes the
numbers of a square of 384 pixels, red for every pixel, then green, then blue, and gives back the two outputs, `dets`
and `labels`, copied into your own memory. An output is read only after its kind and its size are found possible.

One thread at a time may run it. Letting it go frees what it made, newest first, and keeps the model until the compiled
one is gone, since nobody has tried freeing it sooner. A call that fails is an `OpenVinoException` with Intel's own
words. Those may hold a path, so they are for the log and never for the chat.

### 6. When it can't

You get a `PinnedFileException` with one of five faults, and the file's name where one file is at fault. `Missing` is no
file, or no folder. `Unreadable` is something there that can't be read or loaded, and a folder standing where the file
should be is one way to that. `OtherFile` is another length or another fingerprint, or a library that came from another
place. `ExtraFile` is something that lies beside the listed files, and then the name is that stranger's. `OtherSystem` is
a computer the files aren't made for, and names no file. The exception never holds the folder, so what is said of it
can't give away where a person keeps things. It holds nothing of the system's own error either, since that names the
path.

A matching fingerprint proves that it is the same file, not that it is a good one. That rests on where the file came from.

### 7. Where the five come from

They come out of Intel's own wheel on PyPI, `openvino-2026.5.1-23908-cp313-cp313-win_amd64.whl`. A wheel is a zip file.
You fetch it yourself, and then run one command from the repository's root:

```
dotnet run --project tests/Nagwag.Bench.Checks -- runtime <wheel>
```

It checks the wheel's SHA-256 before it opens it, and takes the five files by our own names for them. It writes them into
`runtime.new` in your `louis-agent Eye\spotter` folder, checks them there, and only then names that folder `runtime`. A
`runtime` folder that is already there is never written over: move it away by hand first. The command asks no model,
downloads nothing and runs nothing out of the wheel.

The licences that go along with these files are not in the repository yet.

## Structure

| File | What to look for |
|---|---|
| `Files/PinnedFile.cs` | A file we know: name, length and SHA-256 in small letters |
| `Files/PinnedFiles.cs` | `Model`, the model's file, and `Runtime`, the five that run it |
| `Files/PinnedFileReader.cs` | `ReadAsync(folder, file, cancellationToken)`, the check and the bytes |
| `Files/HeldFiles.cs` | `HoldAsync(folder, files, cancellationToken)`, the check of a whole folder; its `Paths`, and `Dispose` to let go |
| `Files/PinnedFileFault.cs` | `Missing`, `Unreadable`, `OtherFile`, `ExtraFile` or `OtherSystem` |
| `Files/PinnedFileException.cs` | The `Fault` and the `FileName` |
| `Loading/RuntimeLibraries.cs` | `LoadAsync`, the order, the check of where each came from, and what answers our imports |
| `Loading/HeldRuntime.cs` | The system check, then the five held |
| `Loading/IRuntimeLoader.cs` | What loading asks of the system, which a test stands in for |
| `Loading/WindowsRuntimeLoader.cs` | The real loader |
| `Native/OpenVinoCalls.cs` | The nineteen imports, as Intel's headers declare them |
| `Native/IOpenVinoCalls.cs`, `NativeOpenVino.cs` | What we ask of the library, and that asked of the library itself |
| `Native/Handles/`, `Native/Layouts/` | A handle for each thing that is ours to free, and Intel's two small structs |
| `Running/LoadedModel.cs` | `Load`, `Run` and the order of letting go |
| `Running/OpenVinoCheck.cs`, `TensorReader.cs` | A failed call thrown with its words, and an output read with care |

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
deleted. It writes out the real pins too.

`RuntimeLibrariesTests` holds the loading with a loader that only notes what it is asked: nothing is loaded when the last
file is one byte off, the five go in their order, and no other name is answered. `RuntimeUnpackerTests` and
`RuntimeCommandTests` hold the command, with small wheels the tests make. All of these use stand-in files in a temporary
folder, and none reads a model or loads a library.

`OpenVinoCallsTests` holds that the project's imports are exactly the nineteen. `OpenVinoHandleTests` and
`LoadedModelTests` run over an interface with no runtime behind it: the order of the calls, a failed one with its text,
and what is freed when.

`Nagwag.Spotter.RfDetr.IntegrationTests` runs the real library on the real model, by hand, on a computer that has both:

```
dotnet test tests/Nagwag.Spotter.RfDetr.IntegrationTests
```

Elsewhere it skips itself and says so.

## Limits and plans

Nothing here reads a photo, and no program uses any of it yet. The real loader, the calls on Intel's library and the real
wheel have not been run, so nobody has seen these five load or the model run through our code.

## Related docs

[The watch pack](Nagwag.Packs.Watch.md), which holds the spotter's port.

---
[Docs index](../README.md) · [Projects](README.md)
