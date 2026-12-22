---
name: plan-a-feature
description: Writes, changes or finishes a plan for a part, a fix or a cleanup in Nagwag's repository. Use before the first step of a part, a cleanup or a fix of more than one step, when Louis asks for a plan, when a plan grows past ten steps, or when he approves a change during the build. Holds the research first, Nagwag's own questions (the model table, the bench, the pretend twin first, hosts.md, the boundary review, parts bought in South Africa), where the plan goes, its sections and pictures, and its task in GitHub Issues. The main session never writes a plan: the product manager drafts it and each part another agent owns goes to that owner.
---

# Plan a feature

Nothing is built before its plan is approved. Six stops come first.

1. **The main session never writes a plan.** It orchestrates (Louis, 2026-12-19: "planning must go to the correct
   agent", "you do not plan", "certain parts of planning must go to other agents"). The product manager drafts it,
   and each part another agent owns goes to that owner (*Who writes which part*). The main session never writes
   the work. It saves each owner's draft word for word, records each pick with the date, Louis's in his words, and
   shows the plan to Louis.
2. **Research before you write it.** A plan written from memory is a guess. The part below says what to look
   up. Nothing in a plan is assumed.
3. **No step before Louis approves the plan.** Show it to him as one page, with its pictures drawn in place, and
   wait for his word.
4. **An approved plan is not rewritten.** A change he approves during the build, and an owner's pick taken under rule
   10, go under *Approved during the build*, dated, his in his words. The rest the build learns goes in the commit.
5. **At most about ten steps, a step's sub-commits (4a to 4f) counted too.** Bigger work is a parent with dotted
   children (`N4.1`, `N4.2`), each with its own plan, branch, pull request to `main`, done-when and write-up, written
   when the child starts. A step that waits on another part's work is a child of its own ([parents.md](parents.md)).
   Where the draft doesn't group its steps, where to cut is a finding for [`/put-a-finding`](../put-a-finding/SKILL.md).
6. **Read the code before you draw it.** The interface picture and the namespace map are written from the real
   signatures, never from memory.

## Who writes which part

Louis, 2026-12-19, of this skill: "yes but plan a feature must have this", and "send the design parts to the
architects". The product manager leaves a named stub for every part below that another agent owns: the part's heading,
the facts it needs (what was read, the constraints, the steps it must cover), and a mark naming its owner, never its
content.

| Part of the plan | Written by |
|---|---|
| Scope, steps, the cut into children and their order, *Context*, *Waiting for you*, *Your answers*, *Sources* | product-manager, which preloads this skill |
| *Design*, its pictures, *Which model does which work* | software-architect; systems-architect where the design crosses software, hardware and docs |
| *Verification*, the **Done when**, and which test proves each step | test-engineer, which preloads `/plan-verification` |
| What a hardware builder may and may not do, and a hardware part's bench proof | mechanical-engineer for printed parts, electronics-engineer for circuits |
| *Concepts*, and how the plan reads | technical-writer |

Each design choice a part raises goes to its owner on its own with `/put-a-finding`, and the owner's pick is taken
and reported to Louis; only a hard stop, or a tool, an agent file or a hook changed, goes to him on a card, by rule
10 of [docs/CLAUDE.md](../../../docs/CLAUDE.md); the model table follows its rule 3 and its model line under "The main session orchestrates".

The agents are read-only and hand text back, and none dispatches another. Each is started with a model and an
effort, and the model hook refuses a domain owner without both. The product manager fits the parts to the
picks. The main session saves each draft word for word in the planning repository and records each pick with the
date, Louis's in his words, and Louis reviews the plan before step 1.

## A draft that isn't yours, and a parent's extra parts

An unapproved draft another session wrote is added to and never rewritten. A parent's children table, a hardware
part's long runs and adapter stub, where a decision's work goes, an architect's open points and evidence kept on
Louis's machine, the step numbers a child already uses, and a long plan or Verification are in [parents.md](parents.md).
When a pick lands in one draft of a family, sweep its sibling drafts for the same point. Each draft's header carries
a one-line review ledger. A step's tests are listed in the plan or a committed picks file, never only in a scratchpad.

## Research before you write it

Read the master plan's evidence row for this part. Name the largest uncertainty, prediction, acceptance limit
and existing test that can settle it. Mark work embedded, parallel with confirmed capacity, or deferred to a named
part. Keep the agreed demo scope. For hardware use /buy-the-hardware, /design-a-printed-part or
/review-the-electronics where relevant. Budget extra runs explicitly.

Do this first, and write the plan from what you found. Each writer does it for its own part.

- **What is there already.** Read the code the work will touch, and how the repo solved the nearest problem. The
  repo may hold the thing the plan was about to build, and then the plan uses it.
- **Which rules reach it.** Read Nagwag's decision records in [docs/adr/](../../../docs/adr/README.md) and the rules
  in [.claude/rules/](../../rules/) for each kind of file the work touches, then the framework's decisions Nagwag
  keeps by their links in [design-rules.md](../../rules/design-rules.md). Count the files each new or grown folder
  will hold against `csharp.md`'s six, which `FolderSizeTests` holds, listing them from the tree with `ls <folder>`,
  never from memory. Count the code lines of each file the plan grows against its 200 (a test file 400), which
  `FileSizeTests` holds. For a new project ask what the docs' rules want: its design doc in `docs/projects/`,
  which `DesignDocTests` holds once the project has code.
- **Nagwag's own questions**, each answered in the plan:
  - Which model and effort does each kind of work take? Every plan names them
    ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 3).
  - Does it touch a device tool? Then its pretend twin's test comes first in the steps, and the real device's after
    ([decision record 0001][n0001]).
  - Is it a hardware part? Then its done-when includes the bench proof, with each difference from its pretend twin
    written down ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 8).
  - Does it add, remove or rename one of the five programs? Then the same step changes `hosts.md`'s paths,
    which `ProgramsTests` holds ([repo-map.md](../../rules/repo-map.md)).
  - Can a step reach the siren, a relay or the armed state? Then that step names its boundary review
    ([docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops), and decision records [0004][n0004], [0006][n0006],
    [0010][n0010] and [0014][n0014]).
  - Does it need a part? Every part is printed at home or bought in South Africa, read on a South African shop's
    own page that day ([decision record 0001][n0001]). A part only an overseas shop has is a finding.
- **The patterns that fit**, read on the web that day: Refactoring.Guru, the Gang of Four, Fowler, Microsoft's
  .NET guidance. Where there is a choice among them, it goes to its owner with
  [`/put-a-finding`](../put-a-finding/SKILL.md), whose pick is taken before the plan is written.
- **How a tool or a part really behaves**, when the plan rests on one: a package, a platform, an API, a board, a
  sensor, a price, a limit. Read its own documentation or its maker's data sheet on the web that day, and link the
  page. Then plan a first step that proves it, and say the plan stops there if it doesn't hold.
- **How others solved it**, for anything new to this repo. Look for two or three who built the same thing, and
  say what each did and what it cost them.
- **What a mockup or a brief leaves open.** Each gap is a finding for its owner, not a detail for the build.
- **An older draft, for its ideas only.** A draft written before the code moved names files, types and counts that
  may be gone. Take its ideas, and every path, type and count from today's code, opened that day. The plan's
  *Context* says the draft was stale where it was.

## Where the plan goes

Find the work ID in [Nagwag issues](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag) and the private nagwag/work history.
Reuse the issue. Check parent plans for reserved numbers before taking the next N, NFX or NCL number. A one-step fix needs only its issue. Label new issues nagwag and the work kind. Add them to Project 1.
The main session saves other plans as Markdown under nagwag/docs in bosbevk/louis-planning. Link issue and plan both ways.
A plan that spans two parents goes in nagwag/docs under a plain name, linked from both parents.

Its branch is off `main` and carries the plan's id, as `feature/N0.3-the-build-loop`. The names are in
[`/ship-it`](../ship-it/SKILL.md).

After Louis approves, set the plan to Approved before step 1. Set the board item and plan In Progress when work starts.

## What it holds

The sections [docs.md](../../rules/docs.md) names, in this order.

1. **Context.** Why now, and what Louis asked for, in his own words. Under it, *What was looked up*, with each
   source, and *Not confirmed*, with the step that will confirm each.
2. **Design.** What changes and why. It always has these:
   - **An overview, and the pictures that fit** (Louis's pick, 2026-11-30), with JSON in the branch diagram folder, drawn by Nagwag's own tool, as `docs.md` says. Use [`/draw-a-diagram`](../draw-a-diagram/SKILL.md)
     for how. No doc holds Mermaid. A picture too big to read is split in two. The
     overview is always drawn. Each of the other four is drawn when the plan changes what it shows, and one left
     out is named in a line that says why, so he can ask for it.
     - *Overview*, a `cards` picture under the plan's opening line, as every doc opens: what the plan builds and
       its main parts.
     - *Interface design*, a `classes` picture: the interfaces and records the change uses or adds, every
       implementation behind them, old and new, each new one marked with the step that builds it, and who creates,
       reads and calls whom. Drawn when the plan adds, moves or changes a type.
     - *Architecture*, a `flow` picture: the boards, programs and services, and which step builds or changes each.
       Drawn when the plan adds or changes one of those, or what one references.
     - *Communication*, a `sequence` picture: who calls whom, in order, for the main case, with what each call
       carries. Drawn when who calls whom, or what a call carries, changes.
     - *Objects*, a `flow` picture: the instances the main case holds in memory, and which holds which. Drawn
       when what is held in memory, or who holds it, changes.
   - **A namespace map**: a table of every type the plan adds, moves or changes, with its folder, its namespace
     and the step that does it. Tests are in it too.
   - **Folder trees**, when the plan adds or splits projects or folders: the tree today and the tree after.
   - **What is reused.** For each piece, the existing component or the package it uses. A new package is put to
     Louis first, with `/put-a-finding`.
3. **Steps.** One commit each, with its test, written first and seen failing; a device tool's pretend twin's test
   before the real device's. A new power and its lock land in the same step ([parents.md](parents.md)). A review stop
   after each. Under them, *Which model does which work*: each kind of work, its model and effort, and why.
4. **Verification.** The tests, the free checks by hand, any paid run, which needs his approval first, and the
   **Done when**: what must be true before the work is closed. A hardware part's done-when holds its bench proof.
5. **Concepts.** What each step teaches, and its skill in [GOAL.md](../../../docs/GOAL.md).
6. **Waiting for you.** What must be settled before step 1, or "Nothing waits". An
   architect's open point is not his, and goes in its own *Open points for an architect* ([parents.md](parents.md)).
7. **Your answers.** Each pick made while the plan was drafted, with its date: Louis's in his words, and each owner's
   pick taken under his standing rule.
8. **Approved during the build.** Empty at first.
9. **Sources.** Every page and file read, with the day it was read, and a line for evidence kept on Louis's machine.

## The records that go with it

Give each child its own task and link it to its parent. A plan's pictures sit beside it in the planning
repository's `nagwag/docs/diagrams/`, drawn from Nagwag's checkout with
`dotnet run --project src/Nagwag.DocDiagrams -- --docs ../louis-planning/nagwag/docs` and checked with `--check`
after it, and are linked from the plan. Give reviewers the page URL, revision time, complete text and pictures.

## When the work is done

Mark the plan Done and keep its history. First move what lasts: a decision later work must follow into a decision
record, which needs Louis's approval before it is written, the rest into the project's design doc or the write-up.

## Removing or postponing a part, a setting step, and a list of text changes

What to ask when a plan removes or postpones a part, that a step letting a caller change a setting is Opus high, and how a
list of text changes is checked are in [parents.md](parents.md).

## An example

The framework's own, CL64, its prompts in the skill shape. Its plan opened with Louis's words, drew its pictures from
JSON, had a namespace map and numbered steps, and kept his change of 2026-11-18, narrowing it to the guide alone,
under *Approved during the build*. When done, what lasted went into the guide's design doc and a write-up, and the
plan and its pictures were deleted.

## References

- [docs.md](../../rules/docs.md), a plan's sections and lifecycle, and [docs/CLAUDE.md](../../../docs/CLAUDE.md),
  rules 3 and 8 and the hard stops
- [Decision record 0001][n0001], and [0004][n0004], [0006][n0006], [0010][n0010] and [0014][n0014] for a step that
  reaches a siren, a relay or the armed state
- [repo-map.md](../../rules/repo-map.md), `hosts.md` and the five programs
- [`/put-a-finding`](../put-a-finding/SKILL.md) for each open choice, [`/draw-a-diagram`](../draw-a-diagram/SKILL.md)
  for the pictures, [`/ship-it`](../ship-it/SKILL.md) for the branch's name
- Patterns: [Refactoring.Guru](https://refactoring.guru/design-patterns), Fowler's
  [catalog](https://martinfowler.com/eaaCatalog/), Microsoft's
  [.NET design guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/)
- The framework's [plan-a-feature](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/plan-a-feature/SKILL.md),
  rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0004]: ../../../docs/adr/0004-a-devices-limits-live-in-the-device.md
[n0006]: ../../../docs/adr/0006-what-nagwag-may-do-alone.md
[n0010]: ../../../docs/adr/0010-the-sirens-board-owns-the-armed-state.md
[n0014]: ../../../docs/adr/0014-only-the-sirens-board-switches-the-house-siren.md
