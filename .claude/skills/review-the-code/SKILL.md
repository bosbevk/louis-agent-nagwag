---
name: review-the-code
description: Reviews code in Nagwag's repository, a step, a commit, a branch or a pull request, against Nagwag's design rules and decision records and then the framework's ADRs, and reports findings that each name their file, line, rule and fix, for the thread that built it to fix. Use when Louis asks to review code, a step, a commit, a branch or a pull request in Nagwag, or before a merge in Nagwag. Runs only on Opus 5.6 at high effort. Holds the check of the model, what is read first, the two passes with Nagwag's own questions, what is run, how a finding is ranked, and the review file with its Resolved table. A plan is review-a-plan's, and a change that reaches a boundary is review-a-boundary's.
---

# Review the code

A code review reads a change as it is written, against the plan it answers to and Nagwag's rules, and says what is
wrong, what is missing and what is good. Seven stops come first.

1. **Asked first, and once. Louis's own review is the approval.** He is asked before the merge whether the one review
   runs on the last push; a small fix gets none ([the hard stops][stops]). His "review …", or "finish unattended", is
   the yes; his "no review" means none runs, and the merge waits for his own.
2. **Check the pair, and say it.** Opus 5.6 at high, and nothing else (Louis, 2026-12-05: "let's take fable out,
   oppus high"). Before a file is read, say the model and the effort this session is on, and bring them to the
   pair. On any other pair there is no review, not even a first look. The review's first line names the model and
   the effort it ran on. As the `code-reviewer` agent, your pair is the brief's first line. Anywhere else, read
   [*The model and the effort*](check-in.md#the-model-and-the-effort-for-a-code-review) before you say the pair.
3. **The reviewer never fixes.** Louis, 2026-11-29: "the code reviewer must not make the fixes he must just
   report the fixes". The review reads, runs and reports, with the fix for each finding written out, and the
   thread that built the work, its craft's builder, makes the fixes.
4. **Every standard, and say which.** Louis, 2026-10-24: "we must always review from our ADR and Standards".
   Nagwag's design rules and every decision record in `docs/adr/` first, then the framework's ADRs they name. Each that
   applies is named in the review with pass, finding or does not apply. "Looks good" is not a review.
5. **Nothing from memory.** A rule is read in its record or its rules file that day, a name of code is opened in
   the code, and a fact about a package, a board or a platform is read in its own docs. What could not be checked
   is said plainly, with what would check it.
6. **A choice is a finding, one at a time.** A finding with more than one good answer goes to its owner on its
   own through [`/put-a-finding`](../put-a-finding/SKILL.md), whose pick is taken, and is never settled in a fix.
7. **Code is reviewed by a thread that did not write it** (Louis's pick, 2026-11-29, and for Nagwag 2026-12-06).
   A change that reaches a boundary is `boundary-reviewer`'s: say so and stop. Every other, a docs-only one too
   (Louis, 2026-12-19: "the review must also go to the correct agent"), goes to
   `code-reviewer`, started on `opus` and `high` as [check-in.md](check-in.md) says and told the change, its plan, and to change nothing; as
   that agent, review directly, never start another.

## The steps

1. **Check and say the pair** (stops 1 and 2).
2. **Say what is reviewed**: the commit, the branch or the pull request, its base, and what is left out. Run
   `git fetch origin main`, and read the change as `git diff origin/main...HEAD`, never from a summary of it. When the brief says to read in place with no fetch, the
   base is the commit's own parent, and the review says so ([review-file.md](review-file.md#when-the-brief-says-to-read-in-place-with-no-fetch)).
   Read each file at the reviewed commit, `git show <sha>:<path>`, never the live checkout, and name any edit that
   appears in the checkout during the review as outside it.
3. **Read what the change answers to** in the Nagwag GitHub issue, its linked plan or fix evidence,
   the picks in the thread, Louis's and each owner's, and the commit messages.
4. **Read the rules that apply, that day**: `.claude/rules/design-rules.md`, the rules file of each kind of file
   the change touches (`.claude/README.md` has the table), each of Nagwag's records in `docs/adr/` that the change
   comes near, and each of the framework's ADRs those name, on louis-agent's `origin/main`.
5. **Pass one, the design.** Read the whole change once for what it does (*What pass one asks*).
6. **Pass two, every line.** Read each changed file whole, not only its changed lines, and hold it to the rules
   (*What pass two checks*). Open every name the change calls, in the code or the package. When it changes a rule
   in `docs/CLAUDE.md`, grep `.claude/agents/` and `.codex/agents/` for the rule's old words: a sentence it made false
   is a finding.
7. **Run what proves it** (*What is run*).
8. **Rank the findings**, write the review file, run its checks, and hand it over. Read `git log` again before the
   report, and name any commit after the one you were given.

## What pass one asks

Google's guide puts the design first: "The most important thing to cover in a review is the overall design".

| Ask | A finding looks like |
|---|---|
| Does it do what the step or the fix said, all of it and no more? | A done-when not met. A part no plan names ([the framework's ADR 0055][f0055]) |
| Does a device tool have its pretend twin, and was the twin's test first? | A tool on a real device first, or its test written after the code ([decision record 0001][n0001]) |
| Can the model pass a device's limit? | A limit read from the call's arguments instead of the device's own code ([record 0004][n0004]) |
| Can it reach the siren, a relay or the armed state, or change a hook in `.claude/hooks/`? | It is `boundary-reviewer`'s: a finding that blocks the merge until it is reviewed there (a hook: [record 0020](../../../docs/adr/0020-each-craft-builds-its-own-files.md), "only the software engineer changes a guard, with a boundary review each time"); or the siren switched by anything but its board's own checked code ([records 0010][n0010], [0014][n0014], the hard stops) |
| Is a key, a token or a password in it? | A device's key or the feed's token in a file in the repository ([record 0008][n0008]) |
| Does it add, remove or rename a program? | `hosts.md`'s paths not changed in the same commit, which `ProgramsTests` fails on ([repo-map.md](../../rules/repo-map.md)) |
| Does it take packages only from the one list, and the framework as released packages only? | A new line in `Directory.Packages.props` with no yes from Louis in the plan, which `PackagesTests` can't see ([record 0019](../../../docs/adr/0019-one-package-list-its-sources-mapped.md)); a framework file copied in, or a `ProjectReference` to louis-agent ([record 0015][n0015]) |
| Does it sit in the right place? | A product named in a pack, a pack that leans on a pack ([the framework's ADR 0027][f0027]) |
| Does the repo or a maintained package already hold a part it builds? | A second parser, a hand-made retry ([the framework's ADR 0030][f0030]) |
| Is a design choice in it one that was picked, by its owner or, on a hard stop, by Louis, and is every side point of that pick carried out or openly dropped? | A pattern chosen with no pick named in the plan or the commit (rules 10 and 11). A side point missing with nothing saying so |
| Would each test fail if the code were broken? | A test that passes with the method's body removed. No test seen failing first ([the framework's ADR 0014][f0014]) |
| What happens when the model, the network or a device fails or is slow? | A failure with no reason carried, a call that can hang ([the framework's ADR 0005][f0005]) |
| For each state flag a driver keeps, what does a cancelled start leave behind? | A flag set before the start finished and never cleared, so the part reads as started or healthy when it isn't |
| For each guard that asks a state, what does it answer once the thing is stopped? | A guard that still says yes after the stop |
| Can text from the model reach a shell, a path or a query? | An argument built into a command line ([the framework's ADR 0004][f0004]) |

## What pass two checks

The rules are in the files step 4 reads, and the review quotes them from there. An amended record or a page marked not used is also checked as [review-file.md](review-file.md#what-a-review-of-an-amended-record-or-a-dropped-page-checks) says.

| Kind of file | Look for | Where the rule is |
|---|---|---|
| C# | Message text inline, an anonymous type, holes not a named record, a choice held as a string | `csharp.md`, the framework's ADR 0009, 0119, 0024 |
| C# | More than 200 lines of code in a file (a test 400), a folder past six files or two concerns, a namespace not its folder | `csharp.md`, the framework's ADR 0010, 0044 |
| C# | A name that doesn't say what the thing is or does by its kind | the framework's ADR 0126 |
| C# | A summary missing, robotic, over two sentences, telling the inside, or carrying build history | `csharp-summaries.md`, the framework's ADR 0050 |
| C# | A nested conditional, a sum worked out where it stands, a local date, a lock held across an await | `csharp.md`, `csharp-locks.md`, the framework's ADR 0051, 0123, 0046 |
| A program | A setting with no default in `appsettings.json`, a secret in a file | `hosts.md`, the framework's ADR 0139 |
| A prompt | A name or a date in a text the model reads | `prompts.md` |
| A test | A test that only runs on Windows, a fake that doesn't fail the way the real thing does | `tests.md`, `/do-a-step` |
| A doc | A statement the code doesn't hold, build history, a list where a doc should talk. For hardware, sums not redone, a shop figure not read at its source, a linked picture or PDF not opened | `docs.md`, `/write-the-docs` |
| A picture | An SVG edited by hand, or not what its JSON draws | `/draw-a-diagram` |
| Git | A commit not authored as Louis, a line that names Claude other than the co-author line | `docs/CLAUDE.md` |
| The records | The work log's rows, the plan, the project's design doc, the write-up | `/finish-a-step`, `/finish-a-feature` |

## What is run

A review that only reads misses what a test would say. Run 1 to 3 on the branch; 4 comes in the brief. Put each
result in the review with its numbers. As the agent, you can't check a branch out, since your git only reads. So build
and test from a copy of the reviewed commit's files, `Nagwag.slnx` at its root, in your own scratchpad folder, where a
builder's edits in the checkout can't reach your result, and say in the review that you did. When the git guard
refuses a checkout, make the copy with `cp -r` of each folder you name. Every `cp` and `sed` on the copy takes full
paths typed out, with no `cd` first, since the path guard refuses a target it can't place, such as one in a shell
variable. Then hold the copy against `git ls-tree -r <sha>` for a file missing or extra. Start a second test command
only when the first has ended, or it fails on locked files. To judge a fix not built yet, try its sketch in your copy,
run the touched folder, and plant a mistake for each line the sketch says no test holds. When the brief forbids a build,
run with `--no-build`, say that the numbers rest on the builder's build, and list what to build later.

1. `dotnet build` of each project the change touched.
2. The tests of every project the change touched, picked as `tests.md` says, and `Nagwag.Rules.Tests` whole, which
   holds the sizes, the messages, the layout, names, locks and limits. What it can't hold, `tests-by-hand.md`'s list, is
   checked by hand: a summary on every type and method, no message text inline, and the rest of that list. Take a test
   count from each project's own output, never one summary, which can hide the tests a platform skips.
   A new test with a clock and a real thread is run many times, not once.
3. When a picture was touched, `dotnet run --project src/Nagwag.DocDiagrams -- --check`, which must end
   "0 stale, 0 that can't be drawn"; for a hardware page, `-- --docs hardware --check`.
4. A pull request's `ci.yml` check on its last push comes in your brief, from the session's `gh pr checks`: say if it
   passed, at which commit and why not if it failed, marked "from the session"; none goes under *Could not check*.
   The pull request's body comes in the brief too, as text, since your guard refuses `gh`.

A paid run against a model waits for Louis's word ([the hard stops](../../../docs/CLAUDE.md#hard-stops)).

## How a finding is ranked

Each finding names its file and line, the rule it breaks with where that rule is, what is true instead, and the
fix or the choice. It is about the code, never about who wrote it, and it says why, as Google's guide asks.

| Rank | It is | What happens to it |
|---|---|---|
| Blocks the merge | A bug, a broken rule or record, a missing test, a safety hole | Fixed by the thread that built it before the merge |
| A choice | More than one good answer, or a rule that clashes with the plan | To its owner through `/put-a-finding`, the one that changes the most first, and a card to Louis only on a hard stop |
| Wording | A small wording fault, confirmed, in a comment, a message or a doc, even where a rule names it | Fixed in the same round, and never a blocker |
| Small | Polish no rule asks for | Listed as "Nit", his to take or leave |
| Good | Something done well, said plainly | Kept in the review |

A broken rule is never "Small": the rules are this repo's style guide, and "the style guide is the absolute
authority" (Google).

## The review file

It holds the model and the effort first, the base and the commit, the name of the agent that wrote it, *Checked*,
*What was run*, the *Findings* by rank, *Could not check*, *The picks* and last *Resolved*. Where it is saved,
what each part says and how a review with no fetch is based are in [review-file.md](review-file.md).

## Checks before it is shown

- The first line names Opus 5.6 at high, and where that was read: for the agent, the brief's first line.
- Every finding has its file and line, and its rule was read today where it is written.
- Every record and ADR the design rules name for this kind of change is in *Checked*.
- The build ran, and the checks by hand or the tests, or the review says why not.
- The review made no fix, and settled no choice.

## Handing it over

Post the review with a few lines: how many findings block the merge, how many are choices, and the one that matters
most, explained the way a friend would. The choices go to their owners one at a time, and a hard stop to Louis. The
fixes go to the thread that built the work, with the review file. The reviewer commits none of them.

## Before a merge

The review is of the last push, once, and a second review runs only on Louis's yes. The review file ends with
*Resolved*, a row per finding, and a finding with no row means no merge. A second review fills the first one's table,
rows for another review's findings too ([review-file.md](review-file.md#before-a-merge)).

## An example

The framework's own, until Nagwag has one. On 2026-11-07 Louis said "review fix merge" for its CL58 (pull request
#217, eleven commits). *Checked* named the plan's nine steps and its done-when, then each ADR with each new file's
line count, and the ones not touched. It found five slips with one right answer each, such as the branch behind
`main` and an ADR pointing at a deleted plan. The thread that built the work fixed them in one commit, two nits were
left on his word, and *Resolved* had a row for each.

## References

- [The design rules](../../rules/design-rules.md), [.claude/README.md](../../README.md) for each kind of file's
  rules, and [Nagwag's decision records](../../../docs/adr/README.md)
- [docs/CLAUDE.md](../../../docs/CLAUDE.md), the hard stops: the review asked for, and the reviewer only reports
- Google, [What to look for in a code review](https://google.github.io/eng-practices/review/reviewer/looking-for.html),
  [The standard of code review](https://google.github.io/eng-practices/review/reviewer/standard.html) and
  [How to write code review comments](https://google.github.io/eng-practices/review/reviewer/comments.html)
- Claude Code, [Skills](https://code.claude.com/docs/en/skills) and [Model configuration](https://code.claude.com/docs/en/model-config):
  a skill reads the effort but not the model, and `opus` names the newest Opus
- The framework's [review-the-code](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/review-the-code/SKILL.md), at `d4f13bda`, rewritten here

[stops]: ../../../docs/CLAUDE.md#hard-stops
[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0004]: ../../../docs/adr/0004-a-devices-limits-live-in-the-device.md
[n0008]: ../../../docs/adr/0008-a-device-proves-itself-with-its-own-name-and-key.md
[n0010]: ../../../docs/adr/0010-the-sirens-board-owns-the-armed-state.md
[n0014]: ../../../docs/adr/0014-only-the-sirens-board-switches-the-house-siren.md
[n0015]: ../../../docs/adr/0015-the-framework-only-as-released-packages.md
[f0004]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md
[f0005]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0005-guard-the-context.md
[f0014]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0014-test-first.md
[f0027]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md
[f0030]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0030-build-or-adopt.md
[f0055]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0055-keep-it-simple.md
