# Nagwag: the repository's way of working

> Historical reference. Read and update the [current plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/the-repository-s-way-of-working-b46387aa.md) in the private planning repository.

This is the plan for giving Nagwag's repository the framework's way of working as its own: the skills, the rules, a `CLAUDE.md`, a goal, the decision records, the work log and the architecture docs. Louis approved it with the plan on 5 December 2026, and nothing in it is built yet. It is part 0 of [the plan](nagwag-plan.md), widened.

## The short version

Nagwag's repository has none of this today. The framework's repository has 29 skills, 11 rules files, two git hooks and a docs tree that every thread and every Rider session works by. You asked for all of it here, made for what Nagwag is: a product of hardware and software built on the framework.

Two things are yours already, picked on 5 December. Nagwag gets its own copies of the skills, rewritten for Nagwag. And all 29 come over now.

Seven more things were investigated the same evening, and I took the investigation's pick for each, on your word "finish unattended and send findings for investigation". Each one is marked below as yours to overturn. Five things wait for you, because only you can answer them: four packages, every decision record, the words of the goal, the freeze on Nagwag's screens, and the name of one skill.

The cost is the honest headline. This is about 45 reviewed steps in six children, and 87 trial jobs, three for each skill, run in fresh threads. At one reviewed step a day that is six to seven weeks, beside parts 1 to 3.

## Context

Your words on 5 December 2026: "we must also carry over .claude skills and make it proper for use in this project nagwag repo", "ADR layout etc", "claude.md etc", "make it for that function", "GOAL.md also", "worklog etc", "archtecture etc."

### What was looked up

Claude Code's own docs were read that evening, and one thing was tried in a thread.

A thread in the project loads the `CLAUDE.md`, the always-on rules and the skills of every repository in it. A test skill placed in Nagwag's clone loaded at once. A second `do-a-step` placed there was listed apart as `louis-agent-nagwag:do-a-step`, with a note to use it for files in Nagwag's folder. Both test skills were removed after.

In Rider, opened on Nagwag's repository, only Nagwag's own `.claude` folder loads. So every hard stop and every rule Nagwag needs has to be in Nagwag's own files.

A rule tied to a kind of file only loads for files in its own repository. The framework's C# rules never load for a C# file in Nagwag. Without copies, Nagwag's code would be written with no code rules at all.

When two instructions disagree, Claude Code does not decide between them. Its docs say Claude "may pick one arbitrarily". So what Nagwag writes must never contradict the framework's files that load beside it.

Hooks in a repository do not run in a cloud thread. They run on your own computer.

## Design

Each of the seven choices below is in full, with its three options and its sources, in the investigation's report in the project's files, `plans/nagwag/findings/way-of-working.md`.

### The folders

*Taken from the investigation on your word of 5 December, yours to overturn.*

Nagwag's repository is laid out like a product built on the framework, the way Puls was when it moved to its own repository. The docs stay at the root in `docs/`, with the work log, the goal, the decisions in `docs/adr/`, the architecture, the plans, the project docs, the guides and the write-ups. A short `CLAUDE.md` at the root brings in `docs/CLAUDE.md`, which holds how we work here.

The C# projects sit side by side in `src/`, each named for its namespace, and their tests in `tests/`. Everything about the hardware, the OpenSCAD models, the print files and the measured pictures, sits in `hardware/`, one folder for each device. Today's `design/` folder becomes `hardware/`, and its Python scripts stay only as the record of how the first pictures were made. You picked the name `hardware/` on 5 December.

```
CLAUDE.md            brings in docs/CLAUDE.md
.claude/             skills/ rules/ hooks/ settings.json README.md
docs/                CLAUDE.md GOAL.md work-log.md adr/ architecture/ plans/ projects/ guides/ learning/ fixes/
src/                 Nagwag.* projects, side by side
tests/               their tests, and the tests that hold the docs and skills
hardware/            one folder for each device
```

This is fixed first, because every skill names these folders.

### The rules files

*Taken from the investigation, yours to overturn.*

Nagwag keeps its own rules files in `.claude/rules/`. Nine come over now, rewritten with Nagwag's paths: the three C# rules, the tests rule, the docs rule, the prompts rule, the half of the hosts-and-web rule that is about hosts, and Nagwag's own design rules and map of the repository. The rules for Razor pages and stylesheets, and the web half, come over when you pick what the app and the wall display show. Today they would describe a web that Nagwag does not have.

Nagwag's design rules never repeat the framework's text. They name each framework rule Nagwag keeps in one line with its link, and add Nagwag's own decisions after them.

### Tests that hold the skills and docs

*Your pick of 5 December: wait for part 2.*

The framework holds its skills and docs to their rules with tests. The investigation proposed the same here from the first day, with a small test project and three test packages. You picked to wait. Part 2 has since brought the first test project, `Nagwag.Devices.Contract.Tests`, and the check on GitHub, `ci.yml`, but no test of the skills and docs yet, so the carry-over's docs were checked by hand in each review. These checks, and the rest the rules say are held by hand, become tests in NCL3, the rule tests, a cleanup of its own after N2.2.1.2.4, and any package they need comes to you then. They go in `tests/Nagwag.Rules.Tests`, the one test project that reads the whole repository, which runs whole on every step. Two are already there. `InstructionFileSizeTests` holds every `CLAUDE.md`, rules file and skill to 200 lines. `SkillFilesTests` holds that each skill is named for its folder, says when it applies, has an example, its references and its `tests.md`, has its rows in `docs/CLAUDE.md` and `.claude/README.md`, and has its files in `Nagwag.slnx`. Neither is checked by hand any more. Beside the test projects, `tests/` also holds the shared test library `Nagwag.Storage.Testing` and `Nagwag.Devices.Service.FailingHost`, a test's own program.

### The solution and its projects

You asked for the solution and the project structure on 5 December, ahead of the rest. The solution is `Nagwag.slnx` at the root. It holds the docs, the folders and every project in `src/` and `tests/`, so Rider opens the repository as one tree; which of them hold code today is in [the building blocks](../architecture/05-building-block-view.md). Each folder has a short README that says what goes in it.

The projects below are what the plan needs, by the part that makes each one. By your word of 5 December every project but the app was made ahead of its part, empty, with the build defaults they all share, and each is filled by the part named. The app waits because it needs the MAUI workload. Each gets a test project in `tests/` named for it with `.Tests` at the end, beside `Nagwag.Rules.Tests`, which holds the rules that read the whole repository. The names follow the framework's rule that a project is named for its namespace, and each name is settled in its part's own plan, so this table is a proposal and yours to change.

| Project | What it is | Runs on | Part |
| --- | --- | --- | --- |
| `Nagwag.Devices.Contract` | The device tools' names, the records they take and give, and the shape of an event. Everything else agrees on it | Everywhere | 2 |
| `Nagwag.Devices.Emulators` | The pretend camera and the pretend spotlight, which serve the same tools with no hardware | Your PC and the tests | 2 |
| `Nagwag.Packs.Watch` | The tools the agent gets that are Nagwag's own, such as the one that reads a camera's picture into a typed record | The brain | 2 |
| `Nagwag.Identities.Watcher` | Who the agent is at night: its two sessions, its prompts and its rules | The brain | 3 and 5 |
| `Nagwag.Evals` | The nights, replayed, as eval files beside the identity | Your PC and GitHub | 3 |
| `Nagwag.SirenBoard` | The event broker, the filter, the event record, the armed state, the keypad and the siren | The siren's board | 4, 6, 13 and 15 |
| `Nagwag.Brain` | The program that starts the agent, the token server and the link to the broker | Your PC at first, then the main board | 2 and 4 |
| `Nagwag.Relay` | The small relay that lets the app reach the farm from away | The internet | 6.4 and 10 |
| `Nagwag.App` | The phone app that arms, disarms, answers and shows | Your phone | 6 |
| `Nagwag.Devices.Service` | The program on a real camera and a real spotlight: the same tools, on real pins | A camera, a spotlight, the wall disc | 2, 7, 8 and 13 |
| `Nagwag.Adapter` | The outside disc's program, which offers someone else's camera, detector or lamp as tools | The outside disc | 14 |
| `Nagwag.DocDiagrams` | The small tool that draws the docs' pictures from their JSON | Your PC and GitHub | N0.4 |

Part 1 has no project here. It is the framework's own work, F36, in louis-agent.

### The work log and its ids

*Taken from the investigation, yours to overturn.*

Nagwag keeps its own work log, `docs/work-log.md`, in the framework's shape. Its ids carry an N in front, so they can never be mistaken for the framework's in a thread that has both repositories open. A part of the plan is `N` with its number, so part 4 is `N4` and its children are `N4.1`, `N4.2` and so on. A fix is `NFX` and a cleanup is `NCL`, each numbered from 1.

A part that is the framework's own work keeps its framework row and names it. Part 1 is `N1` here and F36 in louis-agent, and its plan, branch and pull request live in louis-agent.

### The pictures

*Taken from the investigation, yours to overturn. The two packages wait for your yes.*

Nagwag draws its doc pictures the way the framework does: each picture is a small JSON file in a `diagrams` folder beside its doc, and a tool draws it as an SVG. The framework's own tool cannot be pointed at another repository. But the two packages it draws with are published, so Nagwag's tool is its own and very small. A picture here then looks like a picture in the framework, and a test can check that every SVG is what its JSON draws. Those two packages, and the feed they come from, are a package question for you.

Two kinds of picture are not diagrams. A part drawn to scale is the picture OpenSCAD renders from the part's own model. The timeline of the parts has no kind of its own in the drawing tool, so it is drawn as cards in the order the parts are built. The plan's seven pictures were redrawn from JSON on 5 December, and the hand-drawn ones are gone.

### The decision records

*The way is taken from the investigation. Every record itself waits for your yes.*

Nagwag keeps its own decisions in `docs/adr/`, numbered from 0001, in the framework's shape. The first, by your pick of 5 December, holds Nagwag's three standing rules: all our code is C#, every part is printed at home or bought in South Africa, and every device tool has a pretend twin. That Nagwag follows the framework's decisions by link is said in `docs/adr/README.md` and in `docs/CLAUDE.md`, not in a record. Every other one is written in the pull request of the part that builds it.

About fifteen decisions will want a record, and the report lists them. They come from picks 3 to 7 and 13 to 24, and from three standing rules: all our code is C#, every part is printed at home or bought in South Africa, and every device tool has a pretend twin. About 35 of the framework's decisions are kept by link and not copied, such as test first, arguments as data and records for values. Nagwag always writes "the framework's ADR" before such a number, so a number is never read as Nagwag's own.

### The skills, and the six children

*Taken from the investigation, yours to overturn.*

All 29 skills come over, by your pick. They keep their names, which works: in a thread with both repositories the Nagwag copy is offered under its own prefix, and in Rider only Nagwag's exists. The report has a table of what "rewritten for Nagwag" means for each one. A few examples show the range. `review-a-boundary` changes most, because Nagwag's boundaries are physical: a siren, a spotlight, pins, keys and a relay. `do-a-step` gains a rule that a pretend device's test comes before a real one. `design-a-printed-part` barely changes, since its files simply go into `hardware/`.

The work is six children of part 0, in the order the work needs them.

| Child | What it brings | Steps |
| --- | --- | --- |
| N0.1 The foundation | The folders, `CLAUDE.md` with how we work and the hard stops, the docs index, the work log, the first decision record, a place for your goal, the two git hooks, and `write-a-skill`. The folders and the solution were added on 5 December | About 6 |
| N0.2 The rules | The nine rules files | 8 and a trial |
| N0.3 The build loop | `plan-a-feature`, `review-a-plan`, `put-a-finding`, `investigate-a-finding`, `do-a-step`, `finish-a-step`, `fix-a-bug`, `finish-a-feature` | 8 and a trial |
| N0.4 Ship and write | `ship-it`, `open-a-pull-request`, `review-the-code`, `review-a-boundary`, `write-the-docs`, `write-the-framework`, `draw-a-diagram` with the drawing tool | About 9 and a trial |
| N0.5 Hardware, brand and selling | `buy-the-hardware`, `design-a-printed-part`, `make-a-product-video`, `research-the-market`, `design-a-graphic`, `write-the-copy`, `check-a-product-idea`, `plan-the-marketing`, `answer-a-message` | 9 and a trial |
| N0.6 The screens | `design-a-page`, `check-a-page`, `review-a-design`, `get-a-page-found` | 4 and a trial |

Children 1 to 4 come before part 2's first step in this repository. Part 1 is the framework's own work in louis-agent, so they can run beside it. Children 5 and 6 can run beside parts 2 and 3.

Each child ends with a fresh thread that tries each of its skills on its three test jobs, which is the rule in `write-a-skill`. That thread also checks that with both repositories open, the Nagwag copy is the one used for Nagwag's files.

By your rule of 5 December, every plan names the model for each kind of work. Nagwag's copy of `plan-a-feature` asks for that table.

### Which model does which work

By your picks in [the plan](nagwag-plan.md#which-model-does-which-work). Rewriting a skill takes judgement, so it is an ordinary step and not a mechanical one.

| Kind of work | Model and effort |
| --- | --- |
| Each child's own plan, and its review | Opus 5.5, high |
| Rewriting a skill or a rules file, the tests, the drawing tool | Opus 5.5, medium |
| `CLAUDE.md`'s hard stops, `ship-it`, `review-the-code` and `review-a-boundary`, which hold the rules everything else leans on | Opus 5.5, high |
| Moving folders, fixing links, the docs index | Sonnet 5.5, medium |
| The code review before each merge | Opus 5.5, high |
| The trial jobs | The model the skill will run on |

## Done when

A thread with both repositories open, and a Rider session on Nagwag alone, each plan a step, build it, review it and ship it by Nagwag's own skills and rules. Every one of the 29 skills has passed its three trial jobs. Part 0's first aim also still holds: someone arriving from the mail to AfriForum finds what the mail says.

## Waiting for you

These are not taken from the investigation, because they are yours alone.

1. **The two drawing packages**, with the feed they come from. The three test packages wait for part 2, by your pick.
2. **Every decision record**, starting with 0001.
3. **The goal's words.** The framework's `GOAL.md` is one aim and a map of twenty skills. Nagwag's needs to answer what Nagwag is for and by when, whether its learning uses the framework's skill map or adds skills it lacks, such as devices, events and physical safety, and how a part counts as done.
4. **Whether the frontend's freeze covers Nagwag's own app and wall display.** The plan treats it so today. It decides whether the four screen skills say "wait".
5. **The name of `write-the-framework` here.** Its job holds, checking a doc claim by claim against the code and the bench. Its name says something untrue in a repository that is not the framework.

## Not confirmed

- Whether a cloud thread can reach GitHub Packages for the framework's packages. The drawing tool's first step proves it.
- Which repository's skill keeps the plain name in a thread with both. The probe showed Nagwag's under its prefix.
- How the framework's phone shell is built, since it is not built. It decides whether the Razor and stylesheet rules ever apply here.
- How the trial jobs are billed.
- Anthropic's page on writing skills was not opened that evening. `write-a-skill` reads it before any skill is written.

## Approved during the build

- **5 December 2026, on the card "Pick how Nagwag's skills and docs are held to their rules from day one": "Wait for part 2".** No test project, no test packages and no GitHub check until part 2. The checks are done by hand in each review until then.
- **5 December 2026, on the card "Pick the date for less on the wall": "28 February, a bench demo".** One reviewed step a day stays the pace, so children N0.5 and N0.6 no longer run beside parts 2 and 3. They wait until Nagwag is up at your home, about mid April. Children N0.1 to N0.4 run from 7 December to about 10 January.
- **5 December 2026, on the card "Pick the name of the folder that holds each device's models and print files": "hardware/".**
- **5 December 2026, on the card "Pick what Nagwag's first decision record, 0001, says": "Nagwag's three standing rules".** It is written in child N0.1, and shown to you before it is committed.
- **5 December 2026, the goal's three answers.** The aim, in your words and then widened by "not just a farm a home also general home / farm / busniess saftey with AI". The skills: "Framework's map, plus new skills". When a part is done: "Framework's rule, plus the bench". They are written out in [the goal](../GOAL.md).
- **5 December 2026: "Ja add the solution structure so long and procect structure".** The solution file, the folders with their READMEs and the table of planned projects were added ahead of child N0.1's own plan.
- **5 December 2026, your review of N0.2's plan.** This plan said "eight" rules files and named nine. It now says nine, and N0.2's row says eight steps and a trial, as N0.2's own plan has them.
- **5 December 2026, in your words: "A and B we need the defaults designed and setup, reviewed etc. this we do here then we continue in rider", and "we use .net 11".** Eleven empty projects were made in `src/` and added to the solution, with `Directory.Build.props` (.NET 11, nullable on, implicit usings on, nothing packable), `.editorconfig` (the framework's), `.gitignore` and `.gitattributes`. `Nagwag.App` is not made, because it needs the MAUI workload. No test project is made, by your pick above. Child N0.1 is not built in this thread: you build it in Rider.
- **5 December 2026: "use the same draw a aigfram tool", and "the plans diagrams must also come into line with diagram tool".** Until child N0.4 gives Nagwag its own tool, the pictures are drawn by the framework's `LouisAgent.DocDiagrams` from a checkout of louis-agent: each `diagrams/*.json` is copied under that checkout's `src/docs/`, the tool is run, and the SVG is copied back. The plan's seven pictures are now drawn that way, in `docs/plans/diagrams/`.
- **5 December 2026: "with the Architectrue diargams etc as the fraemwork has it asw ell as comms", and "and we could already make ADR decisions", "from planning".** `docs/architecture/` holds arc42's twelve sections and a page on how the parts talk, each marked as designed and not built. `docs/adr/` holds fourteen records. Twelve are written from picks you made. Records 0004 and 0014 rested on no pick, and you accepted each on its own card that evening. This is ahead of the rule above that a record is proposed to you one at a time, so each is yours to change in the pull request's review.
- **6 December 2026, your review of N0.3's plan.** Each child's closing trial, "a fresh thread" above, is held as `write-a-skill` holds it: each skill's three jobs in a fresh Rider session on Nagwag alone, and one job of each in a project cloud thread with both repositories open, which is where it is checked that Nagwag's copy is the one used.
- **6 December 2026, your picks on N0.4's plan.** Nagwag's drawing tool is built in N0.4 ("Now, in N0.4"), on `LouisAgent.Diagrams` and `LouisAgent.Diagrams.Engine` from the framework's feed, its texts through `LouisAgent.Abstractions`, which you tag ("Tag LouisAgent.Abstractions"). `write-the-framework` comes over as `check-a-doc` ("check-a-doc"), which answers the fifth item under *Waiting for you*.
- **6 December 2026, closing N0.4: "no we will refine them as we go forwrd no need for nit picking im handon".** The closing trial above gives way. A skill is tried by the real work that uses it, with you reviewing, as `write-a-skill` now holds it; its `tests.md` keeps the scenarios, and one that no work has met stays untried and is said so. A job runs on its own in a fresh session only on your word.

## Sources

All read on 5 December 2026.

- Claude Code's docs: [Projects](https://code.claude.com/docs/en/claude-projects), [Skills](https://code.claude.com/docs/en/skills), [Memory](https://code.claude.com/docs/en/memory) and [Settings](https://code.claude.com/docs/en/settings).
- louis-agent on its main branch: `.claude/`, the tests that hold its skills and docs, its drawing tool, and its ADRs [0074](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0074-the-folders-say-what-ships.md), [0129](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0129-a-project-is-named-for-its-namespace.md), [0118](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0118-a-diagram-is-data-our-renderer-draws.md), [0030](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0030-build-or-adopt.md) and [0055](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0055-keep-it-simple.md).
- The Puls repository, for how a product lifted out of the framework is laid out and how it restores the framework's packages.
- Microsoft's page on [file-based apps](https://learn.microsoft.com/dotnet/core/sdk/file-based-apps), for the option that was not taken.
- The investigation's report, in the project's files at `plans/nagwag/findings/way-of-working.md`.
