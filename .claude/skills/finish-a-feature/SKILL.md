---
name: finish-a-feature
description: Closes a part, a cleanup or a child of a parent in Nagwag's repository on its last step. Use when a Nagwag plan's last step is reached or its done-when is met, before the pull request that finishes the work. Holds when a part counts as done, the bench proof for a hardware part, the list it finishes by with its GitHub issues, the docs of every project it touched, the hosts.md check, the write-up and its skills, and the plan marked Done.
---

# Finish a feature

The part's *Done when* is met. This closes it, so the GitHub issue, the docs and the code agree again. Five stops come
first.

1. **Keep the repository changes together.** Verify the GitHub updates separately before reporting completion.

2. **A part is done only when all four hold** ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 8): its done-when is
   met, its tests pass, its docs match the code, and Louis has read its write-up. A hardware part is also proved on
   the bench, with each difference from its pretend twin written down (his answer of 5 December 2026).
3. **A live eval run waits for Louis's go.** It spends money ([the framework's ADR 0134][f0134]).
4. **A new decision record waits for his yes.** Propose it in a few lines, the rule and its reason, before the file
   is written ([docs.md](../../rules/docs.md)).
5. **`main` is merged in, and the full suite of unit tests passes, before the pull request.** The rules that need
   judgement, which no test holds, are checked by hand beside it.

## Finishing a part

When closing the part, use the existing private planning update to link new evidence in the master plan's
engineering scorecard. Include the revision, limitations and next check. Change a rating only with a supported
assessment. A score never gates closure. Use /run-a-field-trial for site evidence, /test-the-environment for
exposure claims and /prepare-for-manufacturing for repeat builds. Keep private records out of the public write-up.
For AI-assisted work, use existing independent review records to count items checked, accepted and corrected,
and defects found later over the observed period. Leave missing counts unknown. This adds no review.

A cleanup (`NCL`) finishes by the same list, and so does each child of a parent (`N4.1`). A fix finishes by
[`/fix-a-bug`](../fix-a-bug/SKILL.md)'s own list.

1. **The issue.** After all completion checks pass, record the date and evidence in the linked work file,
   close the issue and verify Done on the board.

2. **The bench**, for a hardware part: the done-when is checked on the bench as well as in the tests. Each way the
   real device differed from its pretend twin is written down, in the write-up and in the project's design doc
   ([decision record 0001][n0001]). A part the bench needs and doesn't have is said, never bought. The differences
   come from what the bench steps wrote down or from Louis, never from a data sheet or a guess. With none on
   record, stop and ask him before the GitHub issue changes; "no differences" is written only on his word. A hardware
   part whose bench proof moved into a child names that child in its write-up, and closes under rule 8 when that
   child's bench passes.
3. **Measure:** for a part that changes cost or quality, run its eval on Louis's go, and the write-up names the run
   and its numbers. Until a part brings Nagwag's evals, the write-up says plainly that no eval measured it.
4. **The docs of every project it touched** (Louis, 2026-11-13): list the projects the part's commits changed
   (`git diff --name-only main...HEAD`, by folder). For each one, read its design doc in
   [docs/projects/](../../../docs/projects/README.md) and its how-to in `docs/guides/` against the code as it is
   now: the parts, the structure table, the settings, how to extend it. Its pictures too: one that no longer shows
   the code is changed in its JSON and redrawn with [`/draw-a-diagram`](../draw-a-diagram/SKILL.md), never by
   hand. A page in `docs/projects/` is the software engineer's to change, its pictures too, so whoever closes the part
   hands over the exact words. Then the lists no single part owns, when it adds a project, a pack or a program: the indexes
   ([docs](../../../docs/README.md), [projects](../../../docs/projects/README.md),
   [guides](../../../docs/guides/README.md)) and the map in [repo-map.md](../../rules/repo-map.md). Then search
   `docs/` and `.claude/` for the part's id, and fix every sentence that still speaks of it as coming.
5. **The `hosts.md` check** ([repo-map.md](../../rules/repo-map.md)): `ProgramsTests` holds that the `paths` of
   [hosts.md](../../rules/hosts.md) name exactly the five programs repo-map.md names, that each is a project in
   `src/`, and that no other project there starts as a program but two console tools, `Nagwag.DocDiagrams` and
   `Nagwag.Bench.Cli`. A part that added, removed or
   renamed a program changed it in the same commit; one that missed it fails that test and is fixed here.
6. **Decisions:** if the part made a lasting decision, its record is proposed to Louis and, on his yes, is in the
   same pull request, with its row in [docs/adr/README.md](../../../docs/adr/README.md); a decision it changed is
   superseded, not edited.
7. **Goal map:** if the part changed which skills Nagwag exercises, or where, its row in
   [GOAL.md](../../../docs/GOAL.md)'s table says so.
8. **Write-up** (Louis, 2026-11-13): every part, fix and cleanup ends with one, its own file in
   [docs/learning/](../../../docs/learning/README.md), named for the part, with its row in that list: what was
   built, what was measured, the trade-offs, what didn't work. It names the skills it exercised from Nagwag's
   [GOAL.md](../../../docs/GOAL.md): the framework's map by number, and Nagwag's own three by name. Claude writes
   it, for Louis to read afterwards. It opens with its overview picture, drawn from its JSON with
   [`/draw-a-diagram`](../draw-a-diagram/SKILL.md) loaded, so its icons come from that skill's table, and its
   `.md` goes into `Nagwag.slnx`, never its picture; if the framework's checkout can't be reached to draw it, say so
   and wait. No test holds that a finished part has its write-up, since the finished work is in GitHub Issues, which an offline test can't read;
   it is checked by hand when the part is closed. A parent with no code of its own is closed by its children's
   write-ups: its row in the list names them, and a lesson across them goes in the last child's (Louis, 2026-12-19).
9. **Keep the plan.** Move lasting details to the project doc, write-up or a decision record Louis approves.
   Give outstanding work separate Nagwag tasks. Mark only the finished plan Done in the private nagwag/docs folder.

10. **Out to the framework** (Louis's pick, 6 December 2026, "List at each part, move at the end"): look at what
    the part wrote, its code and its test helpers, for anything any product on the framework could use, such as
    N2.1's in-memory MCP test helper. The write-up names each under *For the framework*, with its path and why it
    is general, or says "nothing to move". Where it has been written more than once, name the fullest copy and which part
    wrote it. Nothing moves now: NCL2, last of all, reads every write-up's list and moves the lot as released packages
    ([decision record 0015][n0015]). Within Nagwag, a test helper that is there twice stays until a third project needs
    it, and that step moves it to `Nagwag.Testing`.

## Checks before the pull request

Show Louis each, with what it found:

- the four of stop 2, one by one, and for a hardware part the bench and its differences;
- each completed Nagwag task has its write-up and the right completion date,
- the `hosts.md` check of item 5;
- `main` merged in, then the full suite of unit tests passing, and each item of
  [the list in tests.md](../../rules/tests.md#what-is-still-checked-by-hand), checked by hand.

## Then

[`/open-a-pull-request`](../open-a-pull-request/SKILL.md) for the pull request that finishes the work, and
[`/ship-it`](../ship-it/SKILL.md) for its push and its merge. A push, the pull request and the merge each wait for Louis's word
([the hard stops](../../../docs/CLAUDE.md#hard-stops)).

## An example

The framework's own, F35, the cook's recipe sources, closed by this list. Its open row went and its done row came
in. Its lessons became the write-up `src/docs/learning/05-structured-outputs.md`, named in the write-ups' list.
What lasts of its plans went into the projects' design docs, and the plans were deleted in the pull request that
closed it.

## References

- [docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 8 and the hard stops, and [docs.md](../../rules/docs.md), the
  plan's end and the write-ups
- [The framework's ADR 0013][f0013], why a done plan is deleted, and [ADR 0134][f0134], an eval run
- [Decision record 0001][n0001], the pretend twin, [record 0015][n0015], the framework only as packages, and [repo-map.md](../../rules/repo-map.md), the `hosts.md` check
- [The work log](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag), [the write-ups](../../../docs/learning/README.md) and
  [Nagwag's goal](../../../docs/GOAL.md)
- The framework's [finish-a-feature](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/finish-a-feature/SKILL.md),
  rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0015]: ../../../docs/adr/0015-the-framework-only-as-released-packages.md
[f0013]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0013-documentation-structure.md
[f0134]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md
