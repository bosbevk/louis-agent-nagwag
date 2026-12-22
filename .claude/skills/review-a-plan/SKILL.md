---
name: review-a-plan
description: Reviews a plan in Nagwag's private nagwag/docs folder before Louis approves it or before its first step, proofreading it against his picks, the code and Nagwag's own rules, and finding what it leaves out, each gap researched with three ways to close it. Use when Louis asks to review, proofread or check a plan in Nagwag, asks what a plan is missing, or a plan was just written or changed by his picks. Holds what is read first, the two passes, Nagwag's checks (the model table, the bench, the pretend twin first, hosts.md, the boundary review, parts bought in South Africa), the pre-mortem, how gaps are researched, and the review file handed over.
---

# Review a plan

A plan is cheapest to fix before its first step. A review reads it as written, against what Louis picked and what
the code is, and says what is wrong and what is missing. Five stops come first.

1. **The review never edits the plan.** It is a file of its own beside the plan. Louis decides what changes, and an
   approved plan changes only under *Approved during the build* ([`/plan-a-feature`](../plan-a-feature/SKILL.md)).
2. **Nothing from memory.** A name of code is opened in the code, a fact about a tool in its own docs on the web
   that day, a part in its maker's data sheet, a pick in Louis's words. What could not be checked is said plainly,
   with what would check it.
3. **Not your own plan, alone.** A plan reviewed by the thread that wrote it misses what that thread assumed. The
   main session never writes a plan ([`/plan-a-feature`](../plan-a-feature/SKILL.md), *Who writes which part*), but
   it saves the owners' drafts and files the plan, so it starts the reviewer, never reviews alone. When
   the plan is this thread's own or was filed by it, start the [plan reviewer](../../agents/plan-reviewer.md) with the full
   planning file, URL, commit, pictures (beside the plan in the planning repository's `nagwag/docs/diagrams/`,
   checked from Nagwag with `-- --docs ../louis-planning/nagwag/docs --check`) and exact code commit. A plan
   committed in the local `C:/Users/louis/RiderProjects/louis-planning` clone but not pushed has no URL yet: save its
   plan and pictures from that commit into a folder of this session's scratchpad outside `agents/`, and the brief names the folder, the
   full hash and that it is unpushed. The reviewer reads that copy, never GitHub and never through `git -C`, which the
   git guard refuses it, and names the hash (N2.2.1.2.4's plan, 2026-12-12). It works in a worktree of its own and
   replies with the review file's text for the thread to save. It is started [like the code reviewer](../review-the-code/check-in.md),
   with `opus` and `high` passed on the start and the brief's first line saying so. Its brief tells it to keep the words commit, merge, pull and rebase out of its Bash commands'
   descriptions: the commit guard,
   `.claude/hooks/refuse-claude-lines.sh`, reads the whole call, so a read-only git command with one of those words
   in its description is judged as that verb, and refused while git's hook isn't on. It also tells it to run git
   as plain, separate commands, since the worktree guard refuses a loop that calls git, and in Git Bash to put
   `MSYS_NO_PATHCONV=1` before `git show origin/main:<path>`, or the path is turned into a Windows one and the
   read fails (the plan reviewer of N2.2.1.2.2, 2026-12-08). Where no agent can be
   started, ask Louis for a fresh thread. If he wants it reviewed here anyway, say so in the file's first paragraph,
   and run the pre-mortem twice as hard.
4. **A gap is not a decision.** Each gap gets its research and three ways to close it, and goes to its owner on its
   own through [`/put-a-finding`](../put-a-finding/SKILL.md), whose pick is taken; a hard stop, or a change to a
   tool, an agent file or a hook, goes to Louis. A gap that changes the scope is never closed in the review.
5. **Proofreading comes before gaps.** A plan that contradicts itself has to be read right before you can say what
   it lacks.

## The steps

Trace each evidence request to an existing check or a later part. Challenge extra reviews and hidden dependencies.
Verify spare hands, equipment and time before accepting parallel work. Flag any displaced milestone, safety check
or unsupported physical claim. A target rating alone never justifies another step.

1. **Read what the plan answers to.** The plan as saved in the private nagwag/docs folder, its
   pictures, Louis's words in its *Context* and every pick he made since (the thread, the cards), its GitHub issue, and `/plan-a-feature` for the shape a plan must have.
2. **Pass one, proofread.** Every ask runs both passes, "proofread" alone too. Read it top to bottom and list
   what is untrue or out of step (*What pass one checks* and *What Nagwag's plans must hold*).
3. **Check the names in the code.** Every type, file, project, test and setting the plan says exists today, opened
   in `origin/main` after `git fetch origin main`. Finding that a path exists is not opening it: read the part of
   the file the plan leans on, and put a name left unopened under *Could not check*. Every one it adds is marked
   new and absent today, and held to [the framework's ADR 0126][f0126]: a method a verb, a factory named by what
   it is made from, a type a noun with no empty word, and plain enough that a reader knows what it is without
   looking it up. A doubtful name is a finding (Louis, 2026-11-23, of `Tally`: "tally of what?").
4. **Pass two, gaps.** Walk the main case end to end as the person it is for, then the cross-cutting concerns
   (*What pass two asks*), then run the pre-mortem.
5. **Research each gap**: what we found with its source, three ways to close it with the pattern each follows, and
   the one recommended with why (`/put-a-finding`'s shape). A gap that rests on a claim already in the plan is
   checked as [`/investigate-a-finding`](../investigate-a-finding/SKILL.md) checks one.
6. **Write the review file**, run its checks, and hand it over.

## What pass one checks

Each finding names where it is (section or line) and what is true instead.

| Look for | For example |
|---|---|
| A pick Louis made that the text or a picture doesn't show yet | The opening says three children; his pick made it four |
| Two parts that disagree | The namespace map puts a type in one project; the folder tree has no such project |
| A name that doesn't match the code | A class the plan calls existing that isn't in `origin/main` |
| A part named for a job it doesn't do | A test helper that turns out to stand in for something else; a planned tool used as built |
| A choice called open that is settled, or settled that is open | "Which package: to be decided" after his pick |
| A step without a test written first, or bigger than about ten minutes to review | "Step 6: the sender, the retries and the deploy" |
| More than about ten steps, or no review stop | Split into dotted children (`/plan-a-feature`) |
| A missing part of the shape | One of the sections [docs.md](../../rules/docs.md) names, no overview, or one of the four pictures neither drawn nor named with why it is left out |
| A record out of step | The branch, the Nagwag task and its plan link |
| A rule of the repo broken by the design | A pack that references another pack; a choice held as a string ([design-rules.md](../../rules/design-rules.md)) |
| A sentence that reads badly, or a list where a doc should talk | [docs.md](../../rules/docs.md) |

## What Nagwag's plans must hold

Each row the plan answers, or a line in it says why the row doesn't apply.

| Check | Its source |
|---|---|
| A table of the model and effort for each kind of work | [docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 3 |
| A hardware part's done-when holds its bench proof, with each difference from its pretend twin written down | [docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 8 |
| A device tool's steps put the pretend twin's test before the real device's | [Decision record 0001][n0001] |
| The step that adds, removes or renames a program changes `hosts.md`'s paths, which `ProgramsTests` holds | [repo-map.md](../../rules/repo-map.md) |
| No step reaches the siren, a relay or the armed state without naming its boundary review, and none breaks decision records [0004][n0004], [0006][n0006], [0010][n0010] or [0014][n0014], and each record exception a bench runs under is walked clause by clause, as a row | [The hard stops](../../../docs/CLAUDE.md#hard-stops) |
| No part would have to come from overseas without that being put to Louis as a finding | [Decision record 0001][n0001] |
| Its sections are the ones `docs.md` names, and the Nagwag task links to this plan | [docs.md](../../rules/docs.md), Louis's pick of 6 December 2026 |

## What pass two asks

**The main case, as the person.** Follow one real user from the first thing they do to the result, step by step,
and at each step ask what they see and what the system holds. A gap shows up as a step the plan has no part for:
the alarm nobody hears, the input the reader can't read, the case the farmer meets on night one.

**The concerns that cross every plan.** Google's design docs always weigh security, privacy and observability, and
count *Alternatives considered* among the most important sections. The rest of this table is this repo's own rules.
For each row, the plan either answers it or says why it doesn't apply.

| Concern | The question |
|---|---|
| Failure | What happens when each outside service, the model, the network or a board fails or is slow? |
| Security and privacy | What does it trust, what does it store, who can see it, and how is it deleted? |
| Cost | What does one use cost, who pays, and where is the cap ([the framework's ADR 0007][f0007])? |
| Limits | Which limits of a platform, a tool or a part does it rest on, and were they read in its docs or data sheet? |
| Observability | How will we know it works on the farm, and see when it doesn't? |
| Measurement | What proves it is better, before and after ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 7)? |
| What Louis does by hand | Accounts, approvals, parts bought, documents and keys outside the code, and how long they take |
| The alternatives | Did the plan say why not the obvious other way, with sources? |
| Reuse | Does the repo or a maintained package already hold a part it builds ([the framework's ADR 0030][f0030])? |
| Too much | Does a part solve a problem no one has now? Google's reviewers watch for over-engineering ([the framework's ADR 0055][f0055]) |
| Tests | Would each step's test actually fail if the step were broken? |

**The pre-mortem.** Imagine the part shipped and failed six months later. Write down every reason it could have
failed, then keep those the plan doesn't already guard against. This is Gary Klein's pre-mortem: assume the project
has just failed and give the plausible reasons for it. Starting from the failure makes it safe to name the doubts a
plan's author would rather not hear.

## The review file

It is never in the repo. In a project thread it goes beside the plan in the project's files,
`/mnt/project-files/plans/{id}/{id}-review-{date}.md`. In Rider, which has no project files, it goes in the
session's scratchpad, outside `agents/`: *A. Out of step* is posted with the file's path, and *B. Gaps* stays in the file, each gap
going to its owner on its own. It talks, as every doc here does, and opens with one paragraph:
what was read, at which commit, which names were checked in the code, and whether it reviews its own thread's plan.

Then two sections, in this order. *A. Out of step* is pass one's findings, numbered, each with where it is and the
fix, most of them mechanical. *B. Gaps* is pass two's, numbered, each with what we found and its source, the three
ways with the pattern each follows, the recommended one and why, and whether it changes the scope. Then *The
pre-mortem*, and *Could not check*: each thing the review could not confirm, and the step or person that would.

As each pick is made, it is added under *The picks*, with its date and whose it is, his in his words, so the one
file stays the record a later thread reads.

## Checks before it is shown

- Every name of code it calls existing or missing was opened in `origin/main` today.
- Every fact about a platform, a package or a part has its link, read today.
- Every pick of Louis's that the plan should show was checked against the plan and its pictures.
- Every row of *What Nagwag's plans must hold* was checked, or named as not applying.
- Every gap has three ways, a recommendation and its reason, and none is decided in the file.
- The pre-mortem was run, and what it found is in *B* or named as already guarded.

## Handing it over

Post *A* and the review file's path with a few lines: how many findings are out of step, how many gaps, and the
one gap that matters most. The mechanical fixes of *A* are made on Louis's word, as one change, by the agent that owns each part of the plan
(`/plan-a-feature`, *Who writes which part*), never by the main session. Each gap in *B*
then goes to its owner on its own through `/put-a-finding`, the one that changes the most first, and a hard stop to
him on a card. A plan already approved takes each pick under *Approved during the build*, with the date, and his
words or the owner's pick.

## An example

The framework's own, F168, 2026-11-21: the plan for Facebook auto-answers was reviewed before Louis approved it. The
review's first paragraph says it was written by the plan's own thread, and names what it checked in `origin/main`.
Pass one found seven things out of step: a pick not yet drawn through the opening, the records in the wrong step, a
test helper named for a job it doesn't do, and a last step too big to review in ten minutes. Pass two, walking a
person from their first Messenger message to an answer, found seven gaps: the guide's open door caps sessions per
address, and every Messenger session comes from one address, so it would shut on the second person. Each gap got
three ways and a recommendation. The pre-mortem named six ways it could fail, each tied to a gap or to a guard the
plan already had. Louis's picks went under *Louis's picks* as they came, in `F168-review-2026-11-21.md` in the
project's files.

## References

- [`/plan-a-feature`](../plan-a-feature/SKILL.md), the shape a plan must have, and
  [`/put-a-finding`](../put-a-finding/SKILL.md) and [`/investigate-a-finding`](../investigate-a-finding/SKILL.md),
  how a gap is researched and goes to its owner
- [The design rules](../../rules/design-rules.md), [the docs rules](../../rules/docs.md),
  [the map](../../rules/repo-map.md) and [docs/CLAUDE.md](../../../docs/CLAUDE.md), rules 3, 7 and 8 and the hard stops
- Decision records [0001][n0001], [0004][n0004], [0006][n0006], [0010][n0010] and [0014][n0014]
- The framework's ADRs [0007][f0007], [0030][f0030], [0055][f0055] and [0126][f0126]
- Malte Ubl, [Design docs at Google](https://www.industrialempathy.com/posts/design-docs-at-google/): the
  alternatives considered, and the cross-cutting concerns a review checks
- Gary Klein, [Performing a project premortem](https://hbr.org/2007/09/performing-a-project-premortem), Harvard
  Business Review, 2007
- Google, [What to look for in a code review](https://google.github.io/eng-practices/review/reviewer/looking-for.html):
  design first, then the details
- Anthropic, [Skill authoring best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices):
  checklists and a feedback loop for a job with many parts
- The framework's [review-a-plan](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/review-a-plan/SKILL.md),
  rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0004]: ../../../docs/adr/0004-a-devices-limits-live-in-the-device.md
[n0006]: ../../../docs/adr/0006-what-nagwag-may-do-alone.md
[n0010]: ../../../docs/adr/0010-the-sirens-board-owns-the-armed-state.md
[n0014]: ../../../docs/adr/0014-only-the-sirens-board-switches-the-house-siren.md
[f0007]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md
[f0030]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0030-build-or-adopt.md
[f0055]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0055-keep-it-simple.md
[f0126]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0126-a-name-says-what-it-is-by-its-kind.md
