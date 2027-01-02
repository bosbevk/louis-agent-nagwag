# Nagwag.Spotter.RfDetr

> **Explanation.** How the start of the RF-DETR spotter works, and where to look in it. **Elsewhere:** what a spotter is,
> with its limits and the pretend one, is in [the watch pack's page](Nagwag.Packs.Watch.md#19-boxes-round-people-and-animals).

![Nagwag.Spotter.RfDetr at a glance: a library the chat has look at the watch's photos, with PinnedFiles, which names the model's file and the files that run it in code, PinnedFileReader, which reads a file and hands it out only when it is that one, HeldFiles, which checks a folder of files and holds them open, RuntimeLibraries, which loads a runtime's checked files in their order, CardEngine, which looks on the graphics card while that works, LoadedModel, which runs the model, FoundSplit, which makes boxes of what the runs found, RfDetrSpotter, which looks at one photo, and PinnedFileException, which says why a file couldn't be had](diagrams/Nagwag.Spotter.RfDetr.svg)

A spotter draws boxes round the people and animals on a photo. This project is where one that does it with the model
RF-DETR lives. It's a library. It takes one package, Microsoft's C# for ONNX Runtime, and of Nagwag's projects the watch
pack, for the port it answers, and the picture library, to open a photo. The chat makes one and has it look at each photo
of the watch, and [what it finds helps to decide what you are told](Nagwag.Packs.Watch.md#the-finder-looks-first). The
library checks the files, loads the ones that run the model, and finds people and animals on a photo with it.

## Purpose

A model is a big file that decides what a program sees, and the files that run it are code the program loads into itself.
If somebody swaps one, or it gets damaged on the way, the program would still load it and believe whatever it says. So the
first thing here is the check that each file is the very one we know, before anything is made of it.

## How it works

### 1. What we know the files by

The code names each file by three things: its name, its length and its SHA-256, a fingerprint of the bytes that changes
when any one of them does. None of them is a setting, since a setting could be changed to let another file through.

The model is `rfdetr-nano.onnx`, 116,622,229 bytes, and in the code `PinnedFiles.Model`. It is the Nano size, and Atto,
Femto, Pico, XL and 2XL have another licence, so none of them may take its place. What runs it on the processor is five
files of Intel's OpenVINO 2026.5.1 for 64-bit Windows, in `PinnedFiles.Runtime`, in the order they are loaded:
`tbb12.dll`, `openvino.dll`, `openvino_c.dll`, `openvino_onnx_frontend.dll` and `openvino_intel_cpu_plugin.dll`. There is
no such list for another system. The graphics card has three files of its own, which [part 8](#8-on-the-graphics-card)
tells of.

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

The folder may not be a link, nor lie under one, and none of the files may be one. A held file can't be swapped, but a
link on the way to it can be led to another folder after the check, and the system would then load what lies there.

### 4. Loading the five

`RuntimeLibraries.LoadAsync` takes the folder, a loader and a `RuntimeFiles`: the list, and whose imports are answered
with which of the files. On anything but Windows on x64 it stops before it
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

Nothing is locked while Intel's library works, so a run that hangs keeps no other model from being loaded or run. That is
what lets another spotter take a hung one's place. It has one small price: Intel keeps one text of the last fault for the
whole program, so when two models fail in the same moment, one may tell the other's words.

### 6. From numbers to boxes

Before a run, `InputNumbers` turns pressed pixels into what the maker's model takes: each colour as a share of white,
less the maker's mean for that colour, over the maker's spread.

`LookPieces` names the places one look takes: the whole view, and pieces as high as it is. Somebody small is larger in a
piece, and so easier to find. The graphics card is quick enough for six runs: the view, and five pieces a third of its
width, each starting a sixth of the view after the one before. The processor does three: the view, and two pieces 0.55
of its width, the left one from 0 to 0.55 and the right one from 0.45 to 1. Pieces that lie beside each other share a
part, half a piece on the card and a tenth of the view on the processor, so somebody small who stands there is whole in
one of them.

`FoundNumbers` reads a run's two outputs. There are 300 rows, each with a box and a score for each of 91 classes, and we
use 29 of them: a person, ten animals, a bicycle, car, motorcycle, bus and truck, and thirteen other things. The
vehicles come out of the
same run and are kept apart: they get no box in the chat and call for no look, and only
[bear out what a model calls a vehicle](Nagwag.Packs.Watch.md). For that a faint one is enough. Each has the model's own
word as its `Name`, such as "car", a `ThingKind`. A box in a piece is set back into the whole view at once. An output of
another shape, or with one number that isn't finite, is a fault, so it can't pass for an empty photo. One box that lies wholly outside the view is no reason to lose the whole photo. That row
is left out, and the look asks for a closer one.

`FoundThings` reads the other things from the same outputs, apart from the people, so none takes anybody's place: a
bench, backpack, umbrella, handbag, suitcase, baseball bat, bottle, knife, chair, potted plant, television, laptop and
phone, and the vehicles too. `ThingLimits` says which count and from what score, 0.5 unless it is given another. A knife
or a bat counts only near a person, since one lying alone is most often something else of that shape. They go along as
`Spotted.Things`, and none asks for a closer look.

`FoundSplit` holds the two thresholds. A person whose score reaches the higher one is a box, whatever else scores higher in
that row. The model scores each class on its own, so a person at 0.6 is just as sure a find beside an animal at 0.7. An
animal needs both: the score, and nothing above it in its row. So a person can now and then get a box where there is only
an animal, and that costs a read. The other way round somebody who sits still would call once and then go quiet for ten
minutes, and that is worse.

What reaches only the lower threshold is not a box. It says yes to "is this worth a closer look?", once while it stays
where it is, and yes to "may this be a person?" on every photo. Its place and score go no further, so nobody can take it
for a box.

The same person is often found by two runs, and `PieceJoiner` makes them one. Every rule of it follows one more: where a
find might be a person, doubt keeps it. It looks first at boxes that a piece's side cut in two, and drops one only when
a box of another run that stays covers more than half of it, and for a person that box has to be a person's. Then two
boxes of one kind from two runs are one when both cover half of what they cover together, and two from one run only at
four fifths, since two people can stand behind each other. Somebody who stands across the sides of
pieces can be cut by several at once. What two of them show of the strip they share is then the same, and at four fifths
they are one. Somebody wide is followed that way from one piece to the next, since the outer ones hardly share any of
them. Each find knows the place it was seen on, so the joining fits whichever pieces were used. An animal
in a person's place, at four fifths, is that person. The box that stays keeps its own place and score. A small box
inside a large one stays, so a dog held by a person keeps its box. A faint find that a box already stands for asks for
nothing.

A cut person who goes that way may still have been somebody else, half behind the one who stays. So the look asks for a
closer one, unless the cut box is plainly the other person again: the same place, or just the part of them that the piece
shows. This asking never goes quiet, since it is about somebody the model was sure of. Somebody large who stands across
the side of a piece can therefore make look after look ask.

Something that never moves, a picture on a shelf, would ask for a look for ever. `StillSpots` remembers where each faint
find was first seen, and it asks again only when it is new or has moved from there. A spot an animal made keeps no person
quiet who turns up in its place. It forgets a spot not seen for ten minutes and keeps at most fifty. It never takes a box
away, and it never hears of a person sure enough for one. For a new watch, or a camera that was turned, call the
spotter's `Forget`, and everything still there asks once more.

### 7. The spotter itself

`RfDetrSpotterMaker.MakeAsync` takes the folder and the limits. It loads the runtime from the folder's `runtime` folder,
reads the model, compiles it and runs it once to see that it runs. Then the new spotter looks at an empty grey picture
the size of the Eye's, the way a photo goes: opened, pressed, and run on the whole view and the processor's pieces. What it
finds there is thrown away and forgotten. That look gets 30 seconds, since a busy PC is slow. `hear` is told how long it
took and, when it failed or ran out of its time, why. Then `MakeAsync` throws and you get no spotter. On a quiet PC the
first photo is no slower than the next one even without it, so what it saves there is about 0.05 seconds. The runtime is
loaded once in a program, however many spotters you make, and the folder it first came from is the one that stays.

`RfDetrSpotter` is what you get, and it is an `ISpotter` like the pretend one. One look runs at a time. A look presses
the places it needs out of the photo, runs the model on each, joins what they found and splits it into boxes and the one
yes or no. It gives all of that or nothing: a run that fails throws, and a look that is called off says so between two
runs, before anything is noted as still.

Every look runs the whole view and every piece, which is what `AllPieces` says in the answer. There is no quicker
look.

The answer says where it looked. In `Looked` each place that was run has the narrowest box it can be trusted to find: 16
of the model's 384 pixels across. In the whole view that is about a twenty-fourth of its width, in a piece of the
processor's a forty-fourth, and in one of the card's a seventy-second. The 16 is a first guess, from four people on the
night pictures made smaller and smaller.

Letting it go waits two seconds at most for a look that is running. A look that still hangs keeps the model, and nothing
is freed under it. When it ends after all, the model is freed then, once.

Put `BoundedSpotter` round it for the time limit and the photo that comes too soon, or `RecoveringSpotter`, which has that
in it and also makes a new spotter when one hangs. Both are in the watch pack.

### 8. On the graphics card

`RfDetrSpotterMaker.MakeWithCardAsync` first makes the spotter on the processor, just as above, and then starts the card.
So the processor is always there and warm, ready to take over at any photo.

`CardMaker` makes the card's half, a `LookEngine`. It loads three files of Microsoft's from the `card` folder, checked,
held and loaded by their full paths like Intel's five: DirectML, which reaches any maker's card through Windows, and ONNX
Runtime with its one helper. They are in `PinnedFiles.Card`. A library of one of those names that something else loaded
first is refused, since Windows would hand that one to its neighbours. We call ONNX Runtime through Microsoft's own C#
package, and its imports are answered with the library we loaded. Then the model is opened on the card, and a step the
card can't do is refused there, so none is quietly done by the processor. Last it looks at an empty picture once.

Microsoft's runtime can send facts about the program and the card to Microsoft. `OnnxCalls` switches that off before the
model is opened and again after it, as far as it can be switched off. With it off a few
events were still recorded on the computer, none with a photo, a box or the model's name in it. DirectML is closed, we
know of no switch for it, and what it may send was not recorded.
[Record 0016](../adr/0016-camera-captures-are-returned-by-reference.md) holds the rule.

`CardEngine` holds the card for as long as it works. Each look gets 0.6 seconds on it. When a run fails, gives numbers
that aren't finite or takes longer, the processor looks at that same photo from the start, within the same look, so no
photo is lost. From then on no photo waits for the card. A run that hangs can't be ended, so nothing new is opened on the
card until it ends by itself. A photo that can't be opened, or a look that is called off, is no fault of the card's.

Then it is tried again beside the looks, by making the whole half anew with its look at the empty picture: after 10
seconds when it had worked for a minute, and else after a minute, and after that each minute. That way a card that fails
at every photo doesn't come and go in the chat every few seconds. Files that are missing or aren't ours stay so, and
aren't tried again until the program starts anew. Whoever made the spotter hears each change as `CardNews`, with the
cause. ONNX Runtime's own words can hold paths, so show only the fault's name.

### 9. When it can't

You get a `PinnedFileException` with one of six faults, and the file's name where one file is at fault. `Missing` is no
file, or no folder. `Unreadable` is something there that can't be read or loaded, and a folder standing where the file
should be is one way to that. `OtherFile` is another length or another fingerprint, or a library that came from another
place. `ExtraFile` is something that lies beside the listed files, and then the name is that stranger's. `Linked` is a
link where the folder, one above it or a file should be the thing itself. `OtherSystem` is
a computer the files aren't made for, and names no file. The exception never holds the folder, so what is said of it
can't give away where a person keeps things. It holds nothing of the system's own error either, since that names the
path.

A matching fingerprint proves that it is the same file, not that it is a good one. That rests on where the file came from.

### 10. Where the files come from

Intel's five come out of its own wheel on PyPI, `openvino-2026.5.1-23908-cp313-cp313-win_amd64.whl`. A wheel is a zip file.
You fetch it yourself, and then run one command from the repository's root:

```
dotnet run --project tests/Nagwag.Bench.Checks -- runtime <wheel>
```

It checks the wheel's SHA-256 before it opens it, and takes the five files by our own names for them. It writes them into
`runtime.new` in your `louis-agent Eye\spotter` folder, checks them there, and only then names that folder `runtime`. A
`runtime` folder that is already there is never written over: move it away by hand first. The command asks no model,
downloads nothing and runs nothing out of the wheel.

The card's three come out of two packages of Microsoft's on nuget.org, which are zip files too:
`microsoft.ml.onnxruntime.directml.1.24.4.nupkg` and `microsoft.ai.directml.1.15.4.nupkg`. You fetch both, and the same
command puts them in the `card` folder beside `runtime`, in the same careful way:

```
dotnet run --project tests/Nagwag.Bench.Checks -- runtime card <onnxruntime> <directml>
```

Without that folder RF-DETR looks on the processor.

Intel's five also need the Visual C++ runtime for 64-bit Windows, Microsoft's own redistributable, installed on the computer.
They ask for `MSVCP140.dll`, `VCRUNTIME140.dll` and `VCRUNTIME140_1.dll`, and may find them only in Windows' own folder.
Nagwag doesn't check that they are there. Without them the first library that asks can't be loaded, and you hear
`Unreadable`.

The licence texts of those files and of the model are in the project's `Licences` folder, letter for letter as their
makers ship them. A program that takes this library gets that folder beside it when it is published.

The model's file goes in the `spotter` folder itself, beside `runtime`. Where it came from was never written down, not
here and not in the repository's history, so this page can't say where to fetch it. The code only knows it by its name,
its length and its SHA-256.

## Structure

| File | What to look for |
|---|---|
| `Files/PinnedFile.cs` | A file we know: name, length and SHA-256 in small letters |
| `Files/PinnedFiles.cs` | `Model`, the model's file, `Runtime`, the five that run it on the processor, and `Card`, the three for the graphics card |
| `Files/PinnedFileReader.cs` | `ReadAsync(folder, file, cancellationToken)`, the check and the bytes |
| `Files/HeldFiles.cs` | `HoldAsync(folder, files, cancellationToken)`, the check of a whole folder; its `Paths`, and `Dispose` to let go |
| `Files/PinnedFileFault.cs` | `Missing`, `Unreadable`, `OtherFile`, `ExtraFile`, `Linked` or `OtherSystem` |
| `Files/PinnedFileException.cs` | The `Fault` and the `FileName` |
| `Loading/RuntimeLibraries.cs` | `LoadAsync`, the order, the check of where each came from, and what answers our imports |
| `Loading/RuntimeFiles.cs` | `Processor` and `Card`: a list of files, and whose imports they answer |
| `Loading/HeldRuntime.cs` | The system check, then the files held |
| `Loading/IRuntimeLoader.cs` | What loading asks of the system, which a test stands in for |
| `Loading/WindowsRuntimeLoader.cs` | The real loader |
| `Native/OpenVinoCalls.cs` | The nineteen imports, as Intel's headers declare them |
| `Native/IOpenVinoCalls.cs`, `NativeOpenVino.cs` | What we ask of the library, and that asked of the library itself |
| `Native/Handles/`, `Native/Layouts/` | A handle for each thing that is ours to free, and Intel's two small structs |
| `Running/IRunningModel.cs`, `LoadedModel.cs` | A model that can be run, and the processor's: `Load`, `Run` and the order of letting go |
| `Onnx/` | `ICardCalls`, what we ask of Microsoft's runtime, `OnnxCalls`, the runtime itself, and `OnnxModel`, the card's model |
| `Engines/LookEngine.cs`, `PhotoFinds.cs` | A model with its own places, and all that its runs on one photo gave |
| `Engines/CardMaker.cs`, `CardEngine.cs` | The card's half made, and held for as long as the card works |
| `Engines/CardLimits.cs`, `CardNews.cs` | How long the card gets and when it is tried again, and what is told of it |
| `Running/OpenVinoCheck.cs`, `TensorReader.cs` | A failed call thrown with its words, and an output read with care |
| `Numbers/` | The pixels made into numbers, the outputs made into finds, and the classes we use |
| `Pieces/` | The places one look takes, how small a box each can find, and the joining |
| `Things/` | The things beside people and animals: which count, and each made one |
| `Faint/` | The two thresholds, and the still spots |
| `Licences/` | The texts that go along with the runtime and the model |
| `RfDetrSpotterMaker.cs`, `RuntimeOnce.cs` | A spotter made from its folder, the runtime loaded once |
| `Warming/` | The first look, at an empty picture, and how it ended |
| `RfDetrSpotter.cs` | One look, and the letting go |
| `RfDetrLimits.cs`, `RfDetrRanges.cs` | What a person may set, with `JoinLimits` in `Pieces/` and `StillLimits` in `Faint/`, and how far each number may go |

## Configuration

The library reads no settings itself. Whoever calls gives the folder and the numbers in `RfDetrLimits`, each refused
outside its range. The chat fills
the folder, the threads and the box score from [its `Spotter` settings](Nagwag.Bench.Cli.md#configuration).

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
file, a missing one, a stranger beside them or a link on the way refuses them all, and, on Windows, that a held file
can't be changed or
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
no runtime: which places a look runs and says it ran, what a stop, a failure and forgetting do, and what is freed when.
They also hold that a new one loads and looks while another hangs. The spotter also keeps the contract every spotter
keeps, from `Nagwag.Packs.Watch.Testing`.

`LookEngineTests`, `CardMakerTests` and `CardEngineTests` hold the card's half with no card: what each engine looks at, the
files and the usage data, and that a fault, a hang or twenty faults in a row lose no photo. `CardOnTheRuntimeTests`, in
the integration tests, runs the real card and holds it to what the processor finds on the same six places. Don't run it
while an Eye looks.

`Nagwag.Spotter.RfDetr.IntegrationTests` runs the real library on the real model, by hand, on a computer that has both:

```
dotnet test tests/Nagwag.Spotter.RfDetr.IntegrationTests
```

Elsewhere it skips itself and says so. `RealPeopleTests` is the one that shows the model finds anybody: the person on the
second night picture, and four people in the crowd on the third, one of them small and far off, each about where somebody
reading the picture sees them.

### How long a look takes

You can time whole looks on your own computer, at photos of your own. Close the chat with the Eye first: while it runs,
nothing is timed, since a timing would slow it down. Then, from the repository's root:

```
dotnet run -c Release --project tests/Nagwag.Bench.Checks -- timing <photos> <finder> <threads>
```

`<photos>` is a folder outside the repository, and the first six `.jpg` files by name are looked at. They are only read:
none is kept, sent or named. `<finder>` is the folder with the model's file and the `runtime` folder. `<threads>` is up to
three numbers, such as `4,6`, and without it you get the library's own.

`TimingRun` spends 50 seconds on the looks. It makes the finder for each number of threads, looks at each photo once
without counting it, and then times looks one after the other, and looks at a photo that comes each half second, as the
Eye's do. At the end it does the first row once more. When that one got slower, the computer did, and the rows can't be
set side by side. Each row says the middle look, the one that 95 in 100 stay within, the slowest, and how many cores this
program and all others kept busy. It asks the finder only through `ISpotter`, as the chat does, but it times the processor
alone, never the graphics card.

## Limits and plans

The chat uses it, but no photo of the Eye's has gone through it in a test here. You hear nothing of what it finds yet.

The card's half has not been through a restart of the card's driver, nor a long watch on the real Eye. In a trial on an
AMD Radeon RX 7600, outside this repository, one run of the model took 10 to 14 milliseconds in the middle.

`BesideOtherWorkTests` gives the spotter 60 photos, one each half second, and writes out how long each waited for its
answer. On that same card the slowest waited 0.17 seconds, and 0.32 while the whole solution was being built beside it.
On the processor, with its two pieces, the slowest waited 0.44 seconds, and 14 beside a build. Each was run once, on one
pretend night photo, and the builds beside them weren't equally heavy. So the card keeps up where the processor can't,
but how much better it is isn't known that exactly. A person starts that test by hand:

```
dotnet test -c Release tests/Nagwag.Spotter.RfDetr.IntegrationTests --filter Name~SixtyPhotos -- NUnit.ExplicitMode=Relaxed
```

The environment variable `NAGWAG_SPOTTER_FILES` has the integration tests take their files from another folder than the
program's, so new ones can be tried first.

How long a look with two pieces takes, and whom it misses, isn't measured yet. With three pieces of four tenths, which
is one run more, it kept up with a photo each half second with little to spare. On a desktop with a six-core Ryzen 5
5600XT and 4 threads, 40 photos of an Eye took 0.36 seconds in the middle and 0.45 at the slowest. While the computer
was busy with a build the slowest took 1.2 seconds, and then photos wait their turn. The whole view and five pieces of a
third took 0.56 seconds. On 232 photos those five found 53 people and the three 49. Six only the five found and two only
the three, all at a score of 0.45 or less.

Getting it ready took under 3 seconds. The program held about 525 MB once loaded and about 1 GB at its highest while looking.
Over 3000 runs of the model on one input its own memory didn't grow.

How often it is right, by day or by night, isn't known. The numbers for joining, for still spots and for how small
somebody may be are first guesses, to be measured on real photos.

A look can go on asking for a closer one when nothing changes. On two of the ten night pictures one large person beside an
animal makes every careful look ask, since a piece shows a smaller box inside theirs that could be somebody else.

## Related docs

[The watch pack](Nagwag.Packs.Watch.md), which holds the spotter's port.

---
[Docs index](../README.md) · [Projects](README.md)
