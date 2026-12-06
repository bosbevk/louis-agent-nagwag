---
name: finish-a-feature
description: Closes a part, a cleanup or a child of a parent in Nagwag's repository on its last step. Use when a Nagwag plan's last step is reached or its done-when is met, before the pull request that finishes the work. Holds when a part counts as done, the bench proof for a hardware part, the list it finishes by with its work-log rows, the docs of every project it touched, the hosts.md check, the write-up and its skills, and the plan folded and deleted.
---

# Finish a feature

The part's *Done when* is met. This closes it, so the work log, the docs and the code agree again. Five stops come
first.

1. **All of the list goes in the same commit**, so the work log, the docs and the code never drift apart. Nothing
   is left for a later tidy-up.
2. **A part is done only when all four hold** ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 8): its done-when is
   met, its tests pass, its docs match the code, and Louis has read its write-up. A hardware part is also proved on
   the bench, with each difference from its pretend twin written down (his answer of 5 December 2026).
3. **A live eval run waits for Louis's go.** It spends money ([the framework's ADR 0134][f0134]).
4. **A new decision record waits for his yes.** Propose it in a few lines, the rule and its reason, before the file
   is written ([docs.md](../../rules/docs.md)).
5. **`main` is merged in, and the full suite of unit tests passes, before the pull request.** Until part 2 brings
   the tests, the checks by hand stand in for the suite.

## Finishing a part

A cleanup (`NCL`) finishes by the same list, and so does each child of a parent (`N4.1`). A fix finishes by
[`/fix-a-bug`](../fix-a-bug/SKILL.md)'s own list.

1. **The work log:** in [docs/work-log.md](../../../docs/work-log.md), delete the part's open row, add its done row
   (id, date, what in a few words) to the done table, newest first, and change the counts above, both columns. The
   framework's `WorkLogTests` holds the counts; here they are checked by hand until part 2 brings the tests.
2. **The bench**, for a hardware part: the done-when is checked on the bench as well as in the tests. Each way the
   real device differed from its pretend twin is written down, in the write-up and in the project's design doc
   ([decision record 0001][n0001]). A part the bench needs and doesn't have is said, never bought. The differences
   come from what the bench steps wrote down or from Louis, never from a data sheet or a guess. With none on
   record, stop and ask him before the work log changes; "no differences" is written only on his word.
3. **Measure:** for a part that changes cost or quality, run its eval on Louis's go, and the write-up names the run
   and its numbers. Until a part brings Nagwag's evals, the write-up says plainly that no eval measured it.
4. **The docs of every project it touched** (Louis, 2026-11-13): list the projects the part's commits changed
   (`git diff --name-only main...HEAD`, by folder). For each one, read its design doc in
   [docs/projects/](../../../docs/projects/README.md) and its how-to in `docs/guides/` against the code as it is
   now: the parts, the structure table, the settings, how to extend it. Its pictures too: one that no longer shows
   the code is changed in its JSON and redrawn with [`/draw-a-diagram`](../draw-a-diagram/SKILL.md), never by
   hand. Then the lists no single part owns, when it adds a project, a pack or a program: the indexes
   ([docs](../../../docs/README.md), [projects](../../../docs/projects/README.md),
   [guides](../../../docs/guides/README.md)) and the map in [repo-map.md](../../rules/repo-map.md). Then search
   `docs/` and `.claude/` for the part's id, and fix every sentence that still speaks of it as coming.
5. **The `hosts.md` check** ([repo-map.md](../../rules/repo-map.md)): every program folder in `src/` is in the
   `paths` of [hosts.md](../../rules/hosts.md), and every folder named there exists. A part that added, removed or
   renamed a program changed it in the same commit; one that missed it is fixed here.
6. **Decisions:** if the part made a lasting decision, its record is proposed to Louis and, on his yes, is in the
   same pull request, with its row in [docs/adr/README.md](../../../docs/adr/README.md); a decision it changed is
   superseded, not edited.
7. **Goal map:** if the part changed which skills Nagwag exercises, or where, its row in
   [GOAL.md](../../../docs/GOAL.md)'s table says so.
8. **Write-up** (Louis, 2026-11-13): every part, fix and cleanup ends with one, its own file in
   [docs/learning/](../../../docs/learning/README.md), named for the part, with its row in that list: what was
   built, what was measured, the trade-offs, what didn't work. It names the skills it exercised from Nagwag's
   [GOAL.md](../../../docs/GOAL.md): the framework's map by number, and Nagwag's own three by name. Claude writes
   it, for Louis to read afterwards. It opens with its overview picture, drawn from its JSON, and its files go into
   `Nagwag.slnx`; if the framework's checkout can't be reached to draw it, say so and wait. The framework's
   `WriteUpsTests` holds that a done row has its write-up; here it is checked by hand until part 2 brings the tests.
9. **Fold and delete** (Louis, 2026-10-28), as [docs.md](../../rules/docs.md) holds it: move what lasts in the
   plan into a decision record (on Louis's yes only), its project's design doc or the write-up, and any open item
   into the work log's open table; then delete the plan file and its pictures in the pull request that finishes the
   work, with `git rm`. If the session refuses it, stop and give Louis the command; the commit waits until they
   are gone. Plans are listed only in the work log, so there is no index row to remove. The work log's done row
   (item 1) is what stays.
10. **Out to the framework** (Louis's pick, 6 December 2026, "List at each part, move at the end"): look at what
    the part wrote, its code and its test helpers, for anything any product on the framework could use, such as
    N2.1's in-memory MCP test helper. The write-up names each under *For the framework*, with its path and why it
    is general, or says "nothing to move". Nothing moves now: NCL2, last of all, reads every write-up's list and
    moves the lot as released packages ([decision record 0015][n0015]).

## Checks before the pull request

Show Louis each, with what it found:

- the four of stop 2, one by one, and for a hardware part the bench and its differences;
- the counts in the work log add up to its rows, and every done part has its write-up;
- the `hosts.md` check of item 5;
- `main` merged in, then the full suite of unit tests passing, once part 2 brings them; until then, each item of
  the way of working's
  [list](../../../docs/plans/nagwag-way-of-working.md#tests-that-hold-the-skills-and-docs), checked by hand.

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
- [The work log](../../../docs/work-log.md), [the write-ups](../../../docs/learning/README.md) and
  [Nagwag's goal](../../../docs/GOAL.md)
- The framework's [finish-a-feature](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/finish-a-feature/SKILL.md),
  rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0015]: ../../../docs/adr/0015-the-framework-only-as-released-packages.md
[f0013]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0013-documentation-structure.md
[f0134]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md
