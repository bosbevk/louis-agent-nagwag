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
   When a step is added, say again which one splits and which one leaves if the count passes ten. Before a step goes
   into an approved plan, look for the number Louis approved, and say whether the change stays inside it.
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
| How it looks: brand sheets, screens' looks, labels, boxes and leaflets; checked by another agent | graphic-designer |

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
Each draft's header carries a one-line review ledger. A step's tests are listed in the plan or a committed picks file,
never only in a scratchpad. When a child's plan is saved, search its unapproved sister plans for the numbers and states
it changed, and fix them in the same go. Before a fold starts, name the owners' files and commits it takes. What to ask
when a plan removes or postpones a part, that a step letting a caller change a setting is Opus high, how a list of text
changes is checked, and what a plan's steps must hold when it moves code or has a check a later part takes out, are in
[parents.md](parents.md) too.

## When a pick lands, and before you hand a plan back

Fold a pick into the step it changes, not only under *Approved during the build* or *Your answers*, then follow it
everywhere. Search the plan, its checks page, its family's drafts and every picture's JSON for the old rule's words, and
mend or report each place. A changed rule's paste list names every sentence and picture that states the old one; a
record's sentence beside it is read again word for word, and you say whether the new rule still does it. A pick that
changes how a call ends reaches every sum that uses the call's time.

Count again too. An added row (its cases counted), test or commit changes the step's size, which step is called the
biggest and the number Louis approved: tell him in the same reply, and say how a step past about ten is shown. Count
both halves of a cut step, recount to the next milestone when the order changes, and leave the other numbers as they are
when a step goes. Before you hand back, list picks and reviews again, compare the page with planning's newest commit and
name it. A later pick goes into the next fold, unless it changes safety. A page that counts days is redone in the same
change as the answer that alters its order.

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
  never from memory. Count the test folders too, the rule tests' among them, and files not committed yet. Check the folder
  dependencies in `src/`, which `SiblingFoldersTests` holds, and the file counts at the end of each step, not only the
  last, most of all where a type lives only between two steps, since a cycle or a seventh file fails that step's
  commit. Count the code lines of each file the plan grows against its 200 (a test file 400), which `FileSizeTests`
  holds. For a new project ask what the docs' rules want: its design doc in `docs/projects/`, which
  `DesignDocTests` holds once the project has code. For each rule the plan leans on, name the part that built it, or
  the one that will.
- **Nagwag's own questions**, each answered in the plan. Read [questions.md](questions.md) before you write the
  steps, and answer every one that reaches the work.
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

Its branch is off `main` and carries the plan's id, as `feature/N0.3-the-build-loop`. The names are in
[`/ship-it`](../ship-it/SKILL.md).

After Louis approves, set the plan to Approved before step 1, and in that commit turn each question he answered, on the
first page and in *Waiting for you*, into his answer. Set the board item and plan In Progress when work starts.

## What it holds

The sections [docs.md](../../rules/docs.md) names, in this order.

1. **Context.** Why now, and what Louis asked for, in his own words, and one line on the branch it starts from and what
   must be merged first. Under it, *What was looked up*, with each source, and *Not confirmed*, with the step that will
   confirm each.
2. **Design.** What changes and why, with its pictures, its namespace map and what is reused. Read
   [design-section.md](design-section.md) before you write or review it.
3. **Steps.** One commit each, with its test, written first and seen failing; a device tool's pretend twin's test
   before the real device's. A new power and its lock land in the same step ([parents.md](parents.md)). A step with
   more than about ten test rows is split, or says why not. When a pick adds test rows to a step, count them again;
   past about ten, the step's owner says again why it isn't split. A review stop after each. Each step has a *Docs*
   line, even one that says none, and names members and sentences, never line numbers or "seven become eight". A count
   is said once, beside its list. Under them, *Which model does which work*: each kind of work, its model and effort, and
   why. Say how many pull requests the plan ships in and what each reviewer reads. When it reaches Louis, his
   unattended yes names that number.
4. **Verification.** The tests, the free checks by hand, any paid run, which needs his approval first, and the
   **Done when**: what must be true before the work is closed. A hardware part's done-when holds its bench proof.
5. **Concepts.** What each step teaches, and its skill in [GOAL.md](../../../docs/GOAL.md).
6. **Waiting for you.** What must be settled before step 1, or "Nothing waits". Each question says, in the same place,
   what a no means. A bench plan's first page and this section stand alone, every case on the verification page. An
   architect's open point is not his, and goes in its own *Open points for an architect* ([parents.md](parents.md)).
7. **Your answers.** Each pick made while the plan was drafted, with date and time: Louis's in his words, each owner's
   pick taken under his standing rule.
8. **Approved during the build.** Empty at first.
9. **Sources.** Every page and file read, with the day it was read, and a line for evidence kept on Louis's machine.

## The records that go with it

Give each child its own task and link it to its parent. A plan's pictures sit beside it in the planning
repository's `nagwag/docs/diagrams/`, drawn from Nagwag's checkout with
`dotnet run --project src/Nagwag.DocDiagrams -- --docs ../louis-planning/nagwag/docs` and checked with `--check`
after it, and are linked from the plan. Give reviewers the page URL, revision time, complete text and pictures.

Every plan this one delays or makes out of date has a dated line saying so. If the plan saves anything about a
person, Louis's page says every case where it stays.

## When the work is done

Mark the plan Done and keep its history. First move what lasts: a decision later work must follow into a decision
record, which needs Louis's approval before it is written, the rest into the project's design doc or the write-up.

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
