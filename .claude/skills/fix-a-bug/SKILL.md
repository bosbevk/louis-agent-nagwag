---
name: fix-a-bug
description: Fixes something that broke in Nagwag's repository, from its first commit to its record. Use when a bug or a device fault is found or reported, when Louis asks for a fix, or when an NFX id is given or needed. Holds the fix's branch, the test that reproduces the bug on the pretend twin first, proving the cause, bundling small fixes, and the list a fix finishes by, with its rows and its write-up.
---

# Fix a bug

A fix repairs something that didn't work, and leaves a record that the next person finds by the error they see.
Six stops come first.

1. **A fix is on its own branch from its first commit**: `fix/NFXn-short-name`. Louis, 2026-10-29: "this fix
   should have been on branch fx26". Make the branch before the plan or the first step is committed. A cloud
   thread works on the one branch it was given.
2. **The test that reproduces the bug comes first, and you see it fail** ([the framework's ADR 0014][f0014]). Then
   the fix.
3. **The cause is proved, not guessed.** Search the web first: the exact error, the issue tracker of the library
   or the tool it comes from, its docs, and for a device the maker's data sheet, since someone may have met it
   before. What you find is a lead, and the test still proves it. The record says how it was found, with the link.
4. **Never rewrite pushed history to move a fix.** If its first commits went onto the wrong branch, ask Louis where
   it goes from here.
5. **A fix that can reach the siren, a relay or the armed state waits for its boundary review**, on the same push
   as the code review, as [the hard stops](../../../docs/CLAUDE.md#hard-stops) say.
6. **A fix never needs a part bought without Louis's yes.** A part it would need is said, with its South African
   shop's page, and never ordered ([the hard stops](../../../docs/CLAUDE.md#hard-stops)).

## Where the branch starts

- **From `main`**, after a fetch, when the broken code is on `main`.
- **From the feature branch's tip**, when the code it fixes exists only on a feature branch that is not merged.
  The fix then merges back into that feature, or into `main` after it.
- **Not clear which: ask Louis**, with [`/put-a-finding`](../put-a-finding/SKILL.md). Where an earlier fix was
  built is not a rule to copy.

## Small fixes share a branch

Louis, 2026-11-08: "can we start bundling small fixes". A batch of small fixes shares one branch, as the
framework's `fix/FX94-96-site-touches` did, and one pull request. Inside it every fix keeps its own commit, its own
`NFX` id, its own rows in the work log and, once done, in the fixes table, and its own test.

A fix goes alone when it changes behaviour people depend on, or when it needs its own run on the bench to check.

## Starting it

1. **Its id** is `NFXn`, the next number, in the order the problem was found. Fetch first, and take it from
   `docs/work-log.md` on `origin/main`, since `main` may have taken a number. The fixes table in
   [docs/fixes/README.md](../../../docs/fixes/README.md) and the work log show the ones taken.
2. **An open fix has one row, in the work log's open table**, with the open count, and nowhere else: the fixes
   table holds only done fixes. Keep the symptom as it was seen, the exact error, for the fixes table's row when it
   is done.
3. **Its doc**, `docs/fixes/NFXn-short-name.md`, written when the fix is opened, with the sections
   [docs.md](../../rules/docs.md) names: *Symptom* (what was seen, with the exact error), *Cause* (proved, and how
   it was found), *Fix* (what changed and why this way), *Tests*, *Confirmed* (the real run that shows it works). A
   fix that is found and finished in one pull request is folded at once, by step 5 of the list below, so its row
   is what is left.
4. **A plan**, only when the fix takes more than one step. Use [`/plan-a-feature`](../plan-a-feature/SKILL.md).

## Building it

Each step is built with [`/do-a-step`](../do-a-step/SKILL.md) and finished with
[`/finish-a-step`](../finish-a-step/SKILL.md). Its commits are `NFXn: what changed`.

**A fault in a device tool is reproduced on its pretend twin first**, where it can be
([decision record 0001][n0001]). A fault only the real device shows is written down, with what the pretend twin did
instead, and the twin is changed to show it too, its test seen failing first. Then the fix, with the same test
passing on both. So the next fault of that kind is caught with no hardware.

**When the pretend twin, or the code the fault names, is not built yet**, no test can be seen failing. Read the
project first and say that it is empty. A fault seen on a real device is opened, with its row and its doc, and stays
open. A fault in something nothing has run gets no id yet. Either way, put it to Louis with
[`/put-a-finding`](../put-a-finding/SKILL.md) before building any of the missing part.

**A failure seen only where it broke**, in the checks on GitHub or on the bench, is reproduced there, or in
something shaped like it, before it is fixed. A fix is never pushed only to see whether the checks turn green.

## Finishing a fix

In the commit that fixes it, or the one right after:

1. **The fixes folder** (`docs/fixes/`): its row in the README's table, which the first fix starts, *Status*
   **done**, with the symptom as it was seen, the cause, its tests (the test that reproduced the bug, written and
   seen failing before the fix) and the commit; in its doc, if it has one, fill in *Fix*, *Tests* and *Confirmed*.
2. **The work log:** remove its open row, and add its done row (id, date, what in a few words) to the
   [work log](../../../docs/work-log.md)'s done table, newest first, with the counts above. The framework's
   `WorkLogTests` holds the counts and that every fix in the fixes table has a row; here it is checked by hand until
   part 2 brings the tests.
3. **Docs:** the design doc in `docs/projects/` and the how-to in `docs/guides/` of every project the fix touched,
   read against the code as it is now, and a picture that no longer shows it redrawn from its JSON with
   [`/draw-a-diagram`](../draw-a-diagram/SKILL.md); and a decision record if the fix made a lasting decision,
   proposed to Louis first, as the framework's FX1 led to [its ADR 0008][f0008].
4. **The write-up:** every fix ends with one, as [docs/CLAUDE.md](../../../docs/CLAUDE.md) rule 8 says, written as
   [`/finish-a-feature`](../finish-a-feature/SKILL.md)'s write-up item says.
5. **Fold and delete** (Louis, 2026-10-29): the fix's row in the fixes table keeps its exact symptom (the error as
   it was seen) and its cause in a sentence, so a search for the error still finds it; anything lasting about the
   code goes into its project's design doc; then the fix's doc and its plan are deleted.

## Then

[`/ship-it`](../ship-it/SKILL.md) ships the fix: `main` is merged in, and the full suite of unit tests passes, or
the checks by hand until part 2 brings the tests, before the pull request.

## An example

The framework's own, FX204. The symptom, as Louis saw it, was an unhandled `NullReferenceException` in the
browser's console during the free-website entry. The cause was proved by reproducing it: a fake model that streamed
at a person's pace showed the crash at `AgentBar.razor` line 20, and a test written for that order of events
failed. After the fix, its row in the fixes table keeps the exact error and the cause in a sentence, and the work
log has its row.

## References

- [The framework's ADR 0014][f0014], test first, and [ADR 0008][f0008], an ADR a fix led to
- [docs.md](../../rules/docs.md), a fix doc's sections and its end, and [docs/CLAUDE.md](../../../docs/CLAUDE.md),
  rule 8 and the hard stops
- [Decision record 0001][n0001], the pretend twin
- [The fixes table](../../../docs/fixes/README.md) and [the work log](../../../docs/work-log.md)
- The framework's [fix-a-bug](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/fix-a-bug/SKILL.md),
  rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[f0008]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0008-history-is-append-only.md
[f0014]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0014-test-first.md
