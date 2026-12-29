# Nagwag.Spotter.RfDetr

> **Explanation.** How the start of the RF-DETR spotter works, and where to look in it. **Elsewhere:** what a spotter is,
> with its limits and the pretend one, is in [the watch pack's page](Nagwag.Packs.Watch.md#19-boxes-round-people-and-animals).

![Nagwag.Spotter.RfDetr at a glance: a library the bench's command line takes, with PinnedFiles, which names the model's file and the five files that run it in code, PinnedFileReader, which reads a file and hands it out only when it is that one, HeldFiles, which checks a folder of files and holds them open, RuntimeLibraries, which loads the five checked files in their order, LoadedModel, which runs the model, FoundSplit, which makes boxes of what the runs found, RfDetrSpotter, which looks at one photo, and PinnedFileException, which says why a file couldn't be had](diagrams/Nagwag.Spotter.RfDetr.svg)

A spotter draws boxes round the people and animals on a photo. This project is where one that does it with the model
RF-DETR lives. It's a library. It takes no package of its own, and of Nagwag's projects the watch pack, for the port it
answers, and the picture library, to open a photo. The bench's command line makes one at its start when `Spotter:On` is
`true`, and [doesn't show it photos yet](Nagwag.Bench.Cli.md#15-the-spotter-a-third-agent). The library checks the files,
loads the ones that run the model, and finds people and animals on a photo with it.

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

Those two copies go into two arrays the model keeps, so read what you need before the next run writes over them. The
scores alone are 109,200 bytes, and .NET keeps an array that large until it next does a full collection, which can be
thousands of runs away. A new one for every run looked like a leak.

One thread at a time may run it. Letting it go frees what it made, newest first, and keeps the model until the compiled
one is gone, since nobody has tried freeing it sooner. A call that fails is an `OpenVinoException` with Intel's own
words. Those may hold a path, so they are for the log and never for the chat.

### 6. From numbers to boxes

Before a run, `InputNumbers` turns pressed pixels into what the maker's model takes: each colour as a share of white,
less the maker's mean for that colour, over the maker's spread.

One look can be up to six runs. `LookPieces` names the places: the whole view, and five pieces a third of its width and
as high as it is, each half a piece further on. Somebody small is larger in a piece, and so easier to find.

`FoundNumbers` reads a run's two outputs. There are 300 rows, each with a box and a score for each of 91 classes, and we
use eleven of them: a person, and ten animals. A box in a piece is set back into the whole view at once. An output of
another shape, or with one number that isn't finite, is a fault, so it can't pass for an empty photo.

`FoundSplit` holds the two thresholds. A find is a box when nothing in its row scores higher and its score reaches the
higher one. A person or an animal that reaches only the lower one is not a box. All it does is say yes to "is this worth a
closer look?", and its place, kind and score go no further, so nobody can take it for a box. The same goes for a person's
score in a row an animal wins: it could be a person, so it asks for that look.

The same person is often found by two runs, and `PieceJoiner` makes them one. Every rule of it follows one more: where a
find might be a person, doubt keeps it. It looks first at boxes that a piece's side cut in two, and drops one only when a
box of another run that stays covers more than half of it, and for a person that box has to be a person's. Then two boxes
of one kind from two runs are one when both cover half of what they cover together, and two from one run only at four
fifths, since two people can stand behind each other. An animal in a person's place, at four fifths, is that person. The
box that stays keeps its own place and score. A small box inside a large one stays, so a dog held by a person keeps its
box. A faint find that a box already stands for asks for nothing.

Something that never moves, a picture on a shelf, would ask for a look for ever. `StillSpots` remembers where each faint
find was first seen, and it asks again only when it is new or has moved from there. A spot an animal made keeps no person
quiet who turns up in its place. It forgets a spot not seen for ten minutes and keeps at most fifty. It never takes a box
away.

### 7. The spotter itself

`RfDetrSpotterMaker.MakeAsync` takes the folder and the limits. It loads the runtime from the folder's `runtime`
folder, reads the model, compiles it and runs it once on an empty picture, so that the first photo isn't slow. The runtime
is loaded once in a program, however many spotters you make, and the folder it first came from is the one that stays.

`RfDetrSpotter` is what you get, and it is an `ISpotter` like the pretend one. One look runs at a time. A look presses
the places it needs out of the photo, runs the model on each, joins what they found and splits it into boxes and the one
yes or no. It gives all of that or nothing: a run that fails throws, and a look that is called off says so between two
runs, before anything is noted as still.

You say how careful to be. With `AllPieces`, the default, a look runs the whole view and all five pieces. With
`NextPiece`, for photos that come fast, it runs the whole view and one piece, 1, 3, 5, 2 and 4 in turn, so three photos
cover the whole width once.

Letting it go waits two seconds at most for a look that is running. A look that still hangs keeps the model, and nothing
is freed under it. Put `BoundedSpotter` round it for the time limit and the photo that comes too soon.

### 8. When it can't

You get a `PinnedFileException` with one of five faults, and the file's name where one file is at fault. `Missing` is no
file, or no folder. `Unreadable` is something there that can't be read or loaded, and a folder standing where the file
should be is one way to that. `OtherFile` is another length or another fingerprint, or a library that came from another
place. `ExtraFile` is something that lies beside the listed files, and then the name is that stranger's. `OtherSystem` is
a computer the files aren't made for, and names no file. The exception never holds the folder, so what is said of it
can't give away where a person keeps things. It holds nothing of the system's own error either, since that names the
path.

A matching fingerprint proves that it is the same file, not that it is a good one. That rests on where the file came from.

### 9. Where the five come from

They come out of Intel's own wheel on PyPI, `openvino-2026.5.1-23908-cp313-cp313-win_amd64.whl`. A wheel is a zip file.
You fetch it yourself, and then run one command from the repository's root:

```
dotnet run --project tests/Nagwag.Bench.Checks -- runtime <wheel>
```

It checks the wheel's SHA-256 before it opens it, and takes the five files by our own names for them. It writes them into
`runtime.new` in your `louis-agent Eye\spotter` folder, checks them there, and only then names that folder `runtime`. A
`runtime` folder that is already there is never written over: move it away by hand first. The command asks no model,
downloads nothing and runs nothing out of the wheel.

The licence texts of those files and of the model are in the project's `Licences` folder, letter for letter as their
makers ship them. A program that takes this library gets that folder beside it when it is published.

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
| `Numbers/` | The pixels made into numbers, the outputs made into finds, and the classes we use |
| `Pieces/` | The places one look takes, and the joining |
| `Faint/` | The two thresholds, and the still spots |
| `Licences/` | The texts that go along with the runtime and the model |
| `RfDetrSpotterMaker.cs`, `RuntimeOnce.cs` | A spotter made from its folder, the runtime loaded once |
| `RfDetrSpotter.cs` | One look, and the letting go |
| `RfDetrLimits.cs`, `RfDetrRanges.cs` | What a person may set, with `JoinLimits` in `Pieces/` and `StillLimits` in `Faint/`, and how far each number may go |

## Configuration

The library reads no settings itself. Whoever calls gives the folder and the numbers in `RfDetrLimits`, each refused
outside its range. The bench's command line fills them from its
[settings of the same names](../guides/the-settings.md#a-second-pair-of-eyes).

| Limit | Default | Range |
|---|---|---|
| `Threads` | 4 | 1 or more |
| `BoxScore` | 0.3 | 0.3 to 0.9 |
| `FaintScore` | 0.15 | 0.05 to under `BoxScore` |
| `Join.CutEdge` | 0.01 | 0 to 0.01 |
| `Join.CutCovered` | 0.5 | 0.5 to 1 |
| `Join.SameAcrossRuns` | 0.5 | 0.5 to 1 |
| `Join.SameInOneRun` | 0.8 | 0.8 to 1 |
| `Join.SameAsPerson` | 0.8 | 0.8 to 1 |
| `Still.SameSpot` | 0.8 | 0.8 to 1 |
| `Still.ForgottenAfter` | 10 minutes | 1 to 10 minutes |
| `Still.MostSpots` | 50 | 1 to 50 |

The last eight go one way only. A looser number there could make two people one, or keep somebody quiet as a still thing,
so each default is also the loosest it may be.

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

`InputNumbersTests` and `FoundNumbersTests` hold the numbers in and out, worked out by hand. `PieceJoinerTests` holds who
is one and who stays two, and `FoundSplitTests` and `StillSpotsTests` what is a box, what only asks for a look and when it
asks again. The licence texts and their way into a published program are held by a test in `Nagwag.Rules.Tests`.

`RfDetrSpotterTests`, `RfDetrSpotterLettingGoTests` and `RfDetrSpotterMakerTests` hold the spotter over an interface with
no runtime: which places a look runs, what a stop and a failure do, and what is freed when. The spotter also keeps the
contract every spotter keeps, from `Nagwag.Packs.Watch.Testing`.

`Nagwag.Spotter.RfDetr.IntegrationTests` runs the real library on the real model, by hand, on a computer that has both:

```
dotnet test tests/Nagwag.Spotter.RfDetr.IntegrationTests
```

Elsewhere it skips itself and says so.

## Limits and plans

Nothing in the chat shows it a photo yet; [a command by hand](Nagwag.Bench.Cli.md#the-spotter-on-a-folder-of-photos) does,
once its files are there. On the real files the program's memory grew by 109 MB over a thousand runs, and whether that is
a leak isn't known yet. So the spotter stays off by default, however fast it turns out to be. That same command, with a
number of rounds, shows how the memory goes. The numbers for joining and for still spots are first guesses, to be
measured on real photos.

## Related docs

[The watch pack](Nagwag.Packs.Watch.md), which holds the spotter's port.

---
[Docs index](../README.md) · [Projects](README.md)
