---
name: finish-a-step
description: Takes a built step in Nagwag's repository from its passing test to a commit. Use when a step's code is written and its test passes, before the step is shown to Louis and before any commit. Holds the order of tests, golden files, docs, pictures and formatting with Rider's tools, the rules that stay checked by hand, a bench step's differences from its pretend twin, what Louis is shown, and what to do after a Rider reformat.
---

# Finish a step

The step's test passes. This takes it to a commit. Four stops come first.

1. **Show the step before you commit it, and wait for Louis's ok.** Louis, 2026-10-14: "show me all changes before
   committing". He reviews the step while it can still change.
2. **The tests decide whether you may commit, and they run after the last format.** A Rider reformat can write an
   older copy of a file back over a fresh edit. Never commit on a test command whose result a pipe has hidden.
3. **Commit the step on its own, test and code together, then stop.** Never push without his word.
4. **Format only the commit's files, with the formatter.** Never a script that rewrites source, and never a
   whole-solution `dotnet format`.

## The list

For physical work show the prediction, units, measured value, uncertainty and verdict beside the existing bench
record. If uncertainty spans a limit, keep the result inconclusive. Link unresolved differences to the next check.
Software steps need no hardware form.

1. **Build and test** the projects the step touches, and `Nagwag.Rules.Tests` whole (in Rider, through its MCP
   server; elsewhere `dotnet build <project>` and `dotnet test <project>`); the whole solution (`dotnet build Nagwag.slnx`) before a PR. The
   rules that need judgement, which no test holds, are checked by hand too, against
   [the list in tests.md](../../rules/tests.md#what-is-still-checked-by-hand), and
   that check is shown to Louis with the step, with every rule in [csharp.md](../../rules/csharp.md) that it says
   is checked by hand for each C# file. A build that fails in files the step didn't touch is read about in
   the framework's [Common errors][errors] first, before any code is read or changed. A test of code that already
   exists, as a move brings, had nothing to fail on first: remove what it pins on a copy, show it failing for the
   expected reason, then put it back and see it pass, so a test that can't go red is caught (N2.2.1.2.4's step 2,
   whose wire-name test passed with the names removed until it read the JSON).
2. **Golden files.** What the model reads is pinned: if tools, their descriptions, the tool texts (the
   `*ToolMessage` enums) or the prompts changed, regenerate the golden files and review their diff, as
   [tests.md](../../rules/tests.md) and [prompts.md](../../rules/prompts.md) say. For the service's tools:
   `LOUIS_UPDATE_GOLDEN=1 dotnet test tests/Nagwag.Devices.Service.Tests --filter "ToolMessageSnapshotTests|DeviceListingSnapshotTests"`.
   For the bench's voice:
   `LOUIS_UPDATE_GOLDEN=1 dotnet test tests/Nagwag.Bench.Cli.Tests --filter "BenchVoiceSnapshotTests"`.
   The variable is cleared after the run in PowerShell ([Regenerate a golden file][golden]).
   `git grep -l "Golden.Match" -- '*.cs'` names every golden test, so no project's goldens are missed.
3. **Docs.** Update the fix doc with what the step learned. Then, for each project the step touches, open its
   design doc in `docs/projects/` and its how-to in `docs/guides/`, and change what the step made untrue: a renamed
   class, a moved folder, a new part, a new setting. If one of the doc's pictures no longer shows the code, change
   its JSON and redraw it with Nagwag's own tool, by [`/draw-a-diagram`](../draw-a-diagram/SKILL.md), and run its
   `-- --check` before the commit. Never an SVG edited by hand. On the last step, use [`/finish-a-feature`](../finish-a-feature/SKILL.md), or
   [`/fix-a-bug`](../fix-a-bug/SKILL.md) for a fix. The plan changes only under *Approved during the build*. New text goes in the doc of
   its type. A step that changes a part's driver, its port, adapter, pretend twin, setting, name as bought, arrival or
   bench result updates that part's row in [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md).
   A step that adds a test class checks [tests/README.md](../../../tests/README.md), which says what each test project
   holds. After a paid or bench run, search the docs for what they say has or hasn't been tried, and change what the
   run made untrue.

   **The lighter rule** ([The loop of a step](../../../docs/CLAUDE.md#the-loop-of-a-step)): when every code file the
   step changes is under `tests/`, what it needs in `tests/README.md`, `repo-map.md`, the rules files and the skills
   waits. The step's report names it, with what earlier steps still hold, and it is written once before the pull
   request, so its review reads it. The project's page in `docs/projects/` still goes with the step, and so does any
   doc `Nagwag.Rules.Tests` needs to pass at this commit. Work on the camera, the motors, the siren or safety keeps
   the full process, and every test and the review before the merge stay.

   A word changed in many files, or a thing deleted, needs three more looks. Louis's quotes keep their words, and a
   string a test compares (a golden, a pinned name) changes only on purpose. A count of what was deleted is searched
   for in the tests, since a test may still hold the old number. And a name Rider's rename can't reach, such as a
   local, is changed by hand and built.
4. **Format** every C# file in the commit, in this order and once:
   1. the commit's files (Rider's git status tool, or `git status --short --untracked-files=all`;
      `git diff --name-only` alone leaves out new files);
   2. Rider's own formatter on each, through its MCP server: it is the one that wraps lines to 120, which
      `dotnet format` never does. Leave out a file whose layout Rider breaks and wrap it by hand: an enum whose
      members carry `[Description]` and `[Holes]` (Rider folds them onto one line, which `dotnet format` refuses),
      and a test holding a program in a raw string (Rider pushes the program's lines far to the right). Read the
      diff it returns, and put such a file back from git if it was formatted. It still gets steps 3 to 5;
   3. Rider's inspections on each (its file-problems or lint tool), instead of re-reading the file;
   4. the `//` and `///` lines over 120 wrapped by hand: Rider's formatter never wraps a comment (JetBrains issue
      RSRP-225809). Run `LineLengthTests` alone straight after formatting, since the formatter leaves a long comment
      as it is;
   5. `dotnet format Nagwag.slnx --include <its .cs files>` once, last: it moves usings. Never a whole-solution
      `dotnet format` in a loop.

   **Wherever Rider doesn't answer**, on Louis's PC as in a cloud thread, 2 and 3 fall away: wrap every long line by
   hand, run `LineLengthTests` alone, then do 5, and say so when the step is shown.
   A renamed namespace's `using` lines are then sorted by hand, since `dotnet format` left them (N7.18).

   Only the files in the commit are formatted, whole; untouched files keep their old layout, never a big reformat of
   its own. Any other build, test or format that can't run, because its tool is refused or missing, is said first when
   the step is shown, in the tool's own words. The step isn't offered for commit until it has run, and no other shell
   or tool is used to get round a refusal.
5. **Show the step** before committing (Louis, 2026-10-28): the files it changes, the commit message (what changed and
   why) and the explanation (what it means, why this design, the test failing before the code and passing after),
   and wait for Louis's ok. He reviews the step while it can still change; a commit is harder to reshape than a diff.
   Each thing an agent of the step found and left unchanged, a builder's note or a docs agent's "found but not
   changed", is settled before the step is shown: a choice goes out as a finding by rule 10, and anything else is
   named in the step's report with why it waits (N2.2.1.2.4's step 10, 2026-12-13, where two such items reached Louis
   only in the report's last lines).
6. **Commit** the step on its own, test and code together, and stop. Never push without asking.

## Which tests, and when

- **Before a commit: only the tests of what the step touched.** [`/do-a-step`](../do-a-step/SKILL.md) says which
  tests a step reaches.
- **A failed test is named the first time it fails.** Never filter a test run down to its summary line: keep every
  `Failed <name>` line with it, as `grep -E "Passed!|Failed!|^\s+Failed "`. A run in the background writes a results
  file as well, `--logger "trx;LogFileName=<name>.trx" --results-directory <the scratchpad, outside `agents/`>`, so a failure that
  doesn't come back still has its name and message. A test that fails once and then passes is named and run again on
  its own, and the step isn't offered for commit until it is understood (N2.2.1.2.4's step 8b, where a summary line
  said one service test failed under load and no run said which).
- **A test count comes from each project's own output,** never from one summary, which can hide the tests a platform
  skips.
- **Before a pull request: `main` is merged in first, then the full suite of unit tests passes.** The commands
  are in [`/ship-it`](../ship-it/SKILL.md), *Before a pull request*.

## What Louis is shown

Item 5, part by part.

- **The files** the step changes, as a diff he can read.
- **The commit message**: what changed, and why in its body.
- **The explanation**, in plain words, the way a friend would. What it means first, then what changed, why this
  design and not the alternatives, and what to look at closely. A term is explained the first time it is used.
- **The test**, failing before the code and passing after, and which tests ran, and the
  check by hand of tests-by-hand.md's list beside them, each item with what it found.
- **The bench**, for a step on a real device: what the bench showed, and each way the device differed from its
  pretend twin, written down ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 8, and
  [decision record 0001][n0001]). With no record of what the bench showed, ask Louis for it, and say the step isn't
  ready to commit. "No differences" is never written without that record.
- **The concept** behind the step, and where it sits in the skills of Nagwag's [GOAL.md](../../../docs/GOAL.md).

## After a Rider reformat

Rider keeps an open file in its own memory, and may not have reloaded what was just written to disk. Its
formatter can then write the older copy back, and the edit is gone. So after `reformat_file`:

1. Build the touched project and run its tests again.
2. If a note says the file changed on disk and it shows an older version, make the edit again.
3. Commit only on the tests' own result. Use `set -o pipefail`, and compare the total with the one you expect, since a
   run cut off prints `Passed!` too. Never `dotnet test … | head -1 && git commit`, where the pipe hides a failure.

## Rider's tools, by job

The rule is *Rider's tools first* ([the framework's ADR 0052][f0052]): for any job a Rider tool covers, use it, never
a hand edit, a script or a search-and-replace that does the same thing less well. The tool names differ by Rider
version, so a session starts with `/mcp` to see what it has, and runs Rider's *Auto-Configure* (Settings → Tools →
MCP Server) if the server is missing. *Brave mode* (terminal commands without a confirmation) stays off.

| Job | Rider 2025.2 | Rider 2026.x | Never |
|---|---|---|---|
| Format a file | `reformat_file` | `reformat_file` | re-typing the file; a Python, sed, awk or PowerShell script |
| See what the inspections flag | `get_file_problems` | `get_file_problems`, `lint_files` (all of them at once) | re-reading the file to look for problems |
| Compile | the terminal's `dotnet build` | `build_project`. Rider 2026.2 lists `build_solution_start` and `build_solution_state` instead | — |
| Rename a symbol | `rename_refactoring` | `rename_refactoring` | search and replace |
| Before a signature change | `get_symbol_info` | `get_symbol_info`, `analyze_calls` | guessing the callers |
| The commit's files | `git_status` | `git_status` | — |

Why no script, ever (Louis, 2026-10-27): a script that added comments walked a sentence letter by letter and left 478
one-character comment lines in a test file. Code and comments change only by editing the file (an editor, Rider,
Claude Code's own edit tool); layout only through `dotnet format` or Rider's formatter; a rename only through Rider's
rename, which follows every reference ([the framework's ADR 0052][f0052]).

## Rebuild the container

Louis, 2026-10-15: "build the container always after doing something". He tests by hand in the running program, and
an old image hides the change. A restart is not enough, since the prompts are built into the assembly
([the framework's ADR 0018][f0018]).

Nagwag has no container yet. The part that adds the first one settles what is rebuilt and how, and from then on the
change is rebuilt where Louis tests it, without being asked, and the step says whether it came up.

## In a cloud thread

No Rider runs there, and what Louis tests by hand is on his PC, out of reach. So two parts change.

- **Format** as item 4 says for wherever Rider doesn't answer.
- **No rebuild.** When the step is shown, say what the change reaches, so Louis can rebuild it.

## An example

The framework's own, FX204's step, once its test passed. No prompt or tool text changed, so no golden file moved.
The fixes table, the work log and the lessons got their rows. The two C# files were checked with
`dotnet format louis-agent-solution.sln --include <the two files> --verify-no-changes`. Louis was shown the cause,
the test failing and then passing, the browser runs and the commit message, and the step was committed only after
his word, on its own, test and code together.

## References

- [The framework's ADR 0052][f0052], edit never a script, Rider's tools first
- [The framework's ADR 0018][f0018], the built-in prompts are embedded, why a container is rebuilt
- [tests.md](../../rules/tests.md) and [prompts.md](../../rules/prompts.md), the golden files, and
  [docs.md](../../rules/docs.md), the pictures
- [docs/CLAUDE.md](../../../docs/CLAUDE.md), *The loop of a step* and rule 8, and [decision record 0001][n0001]
- [Nagwag's goal](../../../docs/GOAL.md), for the concept a step is shown with
- The framework's [Common errors][errors] and [finish-a-step](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/finish-a-step/SKILL.md),
  rewritten here
- Microsoft Learn, [dotnet test with VSTest](https://learn.microsoft.com/dotnet/core/tools/dotnet-test-vstest), read
  2026-12-13: `--logger "trx;logfilename=…"` and `--results-directory`

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[f0018]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0018-built-in-prompts-embedded.md
[f0052]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0052-edit-never-script.md
[errors]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/common-errors.md
[golden]: ../../../docs/guides/regenerate-a-golden-file.md
