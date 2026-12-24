# Nagwag.DocDiagrams

> **Explanation.** How the tool that draws the docs' pictures works, and where to look in it. **Elsewhere:** how to
> draw a picture is [`/draw-a-diagram`](../../.claude/skills/draw-a-diagram/SKILL.md), and why it takes the
> framework only as packages is [decision record 0015](../adr/0015-the-framework-only-as-released-packages.md).

![Nagwag.DocDiagrams at a glance: find each picture's JSON, draw it with the framework's packages, and write or check its SVG](diagrams/Nagwag.DocDiagrams.svg)

It's a console tool. It runs by hand on a developer's machine, and never on one of Nagwag's boards, so it isn't one
of the five programs `hosts.md` names.

## Purpose

Every picture in Nagwag's docs is a JSON file, and the SVG beside it is what the JSON draws. Nobody edits an SVG by
hand. You change the JSON, run this tool, and commit what it writes. A review runs it with `--check`, which writes
nothing and fails on any picture whose SVG isn't what its JSON draws, so a picture can't quietly drift from its data.

The drawing itself isn't Nagwag's code. It comes from the framework's `LouisAgent.Diagrams` and
`LouisAgent.Diagrams.Engine` packages, at `0.2.0`, restored from the framework's GitHub Packages feed. So Nagwag's
pictures look exactly like the framework's, and a fault in the drawing is fixed in louis-agent and released as a new
version, never patched here.

## How it works

![Nagwag.DocDiagrams, one run: find the repository, draw each JSON, compare it with its SVG, then write it or name it stale](diagrams/Nagwag.DocDiagrams-flow.svg)

### 1. Finding the pictures

You run `dotnet run --project src/Nagwag.DocDiagrams` from anywhere in the repository. The tool walks up from where
it runs until it finds the folder holding `Nagwag.slnx`, and that's the repository's root. Run outside the repository,
it finds none, says so with the folder it started from, and exits 1. Under its `docs` folder it
finds every folder called `diagrams`, at any depth, and takes every `.json` file in them, in order of path.

A plan's pictures don't live in this repository: they sit beside the plan in the private planning repository. So
the tool can be given another folder to draw instead, with `--docs <folder>`, as in
`dotnet run --project src/Nagwag.DocDiagrams -- --docs ../louis-planning/nagwag/docs`. A relative folder is taken
from where the tool runs, and its pictures are named from the folder's parent, so they read `docs/diagrams/…` the way
Nagwag's own do. `--docs` with no folder after it, and a folder that doesn't exist, are each refused with their own
text, naming the folder, and the run exits 1 before it draws anything. `--check` works the same with a given folder.

On a Windows machine, Smart App Control can block the tool when it runs from its own build folder (it logs Code
Integrity events 3033 and 3077). The copy built into `tests/Nagwag.Rules.Tests/bin/<configuration>/<framework>/`
does run, so the docs are drawn and checked with that copy. If a rebuild is blocked again, it goes back to Louis.

### 2. Drawing one

For each JSON, `DiagramSync.Sync` reads it with the framework's `DiagramReader` and draws it in the docs' frame,
with its title bar and its note bar, through `DiagramRenderers.RenderTitled`. Then it compares the drawing with the
SVG beside the JSON, the same name with `.svg` on the end. The line endings are left out of that comparison, since a
Windows checkout keeps its own.

When they match, nothing happens. When they don't, a normal run writes the new SVG and says so. A run with
`-- --check` writes nothing and names the SVG as stale instead, on the error output.

### 3. A picture that can't be drawn

The framework's reader refuses a JSON it can't draw and says why, such as an icon it doesn't know. The tool prints
that reason with the file's path and carries on with the rest, so one bad picture doesn't hide the others.

### 4. The end of a run

The last line counts what happened: so many written, unchanged, stale, and that can't be drawn. The tool exits 1
when any picture was stale or couldn't be drawn, and 0 otherwise. So a clean check ends
"0 stale, 0 that can't be drawn" and exits 0.

## Structure

![Nagwag.DocDiagrams, its types: the program, DiagramSync, SyncOutcome, and its texts with their holes records](diagrams/Nagwag.DocDiagrams-classes.svg)

| File | What it is |
|---|---|
| `Program.cs` | Asks `DrawnFolder` which folder to draw, runs every picture, reports each and the counts, and sets the exit code |
| `DrawnFolder.cs` | The folder the tool draws, and the folder its pictures are named from: Nagwag's `docs/` found upward, or the folder given with `--docs`, refusing a missing or absent one |
| `DiagramSync.cs` | Finds the pictures' JSON under `docs/`, and draws and compares one, writing it unless it's a check |
| `SyncOutcome.cs` | What happened to one picture: written, unchanged or stale |
| `Messages/DocDiagramsUserText.cs` | The tool's seven texts, each a `[Description]` filled by the framework's `MessageText` |
| `Messages/Holes/` | One record for each text's holes: `WrittenHoles`, `StaleHoles`, `UnreadableHoles`, `NoSolutionHoles`, `NoDocsFolderHoles`, `SummaryHoles` |

## Configuration

It has no settings. Restoring it needs the framework's feed, which the repository's `nuget.config` names beside
nuget.org. That file also maps each package to its one feed: a `LouisAgent.*` package is fetched only from the
framework's feed, and every other package only from nuget.org, so a package of the same name on nuget.org is never
taken in its place ([decision record 0019](../adr/0019-one-package-list-its-sources-mapped.md)).

GitHub's feed takes only a personal account and a classic personal access token, so each developer sets two
environment variables of their own before the first restore, and neither is ever in the repository.
`GITHUB_PACKAGES_USERNAME` is your GitHub account's name. `GITHUB_PACKAGES_TOKEN` is a classic token with at least
the `read:packages` scope, made under GitHub's *Settings*, *Developer settings*, by an account that can read the
framework's packages. On Windows, `setx` sets each one for every new terminal and for Rider after a restart.
GitHub's own page is [Working with the NuGet registry](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry).

The project takes `LouisAgent.Abstractions` at `0.4.0`, for `MessageText`, and the two drawing packages at `0.2.0`.
Its project file names them with no version: each version sits on its line of the repository's one package list,
`Directory.Packages.props`, and changes only there (decision record 0019).

## Extending it

A new kind of picture, a new icon or a new layout is the framework's work: it is added in louis-agent's drawing
packages, released as a new version, and that version is then set on its line of `Directory.Packages.props`
(decision records 0015 and 0019). A version moves only to one already on the feed.

## Tests

`tests/Nagwag.DocDiagrams.Tests` holds `DrawnFolderTests`: the default folder found upward, no repository above, a
given folder and a relative one, and the two refusals, `--docs` with no folder and a folder that doesn't exist, each
with a case beside it that must pass. The drawing itself is still checked by hand in each review that touches a
picture: a run of `-- --check` that ends "0 stale, 0 that can't be drawn".

## Limits and plans

It draws only under `docs/`, or under the folder given with `--docs`, and only JSON in a folder named `diagrams`. Whether a cloud thread can restore from the
framework's feed hasn't been tried yet. What comes next is in [the work log](../work-log.md).

## Related docs

[`/draw-a-diagram`](../../.claude/skills/draw-a-diagram/SKILL.md), how a picture is drawn, its kinds and which pictures each doc shows;
[decision record 0015](../adr/0015-the-framework-only-as-released-packages.md), the framework only as released
packages; [decision record 0019](../adr/0019-one-package-list-its-sources-mapped.md), one package list, its sources
mapped; [the building block view](../architecture/05-building-block-view.md), where it sits among Nagwag's projects.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
