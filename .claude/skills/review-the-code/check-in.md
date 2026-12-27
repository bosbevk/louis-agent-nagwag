# Starting a formal reviewer

How a thread starts the `code-reviewer`, `boundary-reviewer`, `plan-reviewer`, `mechanical-reviewer` or
`electronics-reviewer` agent, for [`/review-the-code`](SKILL.md), [`/review-a-boundary`](../review-a-boundary/SKILL.md),
[`/review-a-plan`](../review-a-plan/SKILL.md), [`/review-the-electronics`](../review-the-electronics/SKILL.md) and the
mechanical reviewer's checks of [`/design-a-printed-part`](../design-a-printed-part/SKILL.md) and
[`/test-the-environment`](../test-the-environment/SKILL.md) alike.

A reviewer started with no model and no effort loaded at medium effort and refused, so the session now passes both
on the start (Louis, 2026-12-21: "always pass opus high"): model `opus` and effort `high`, as every review does
([docs/CLAUDE.md](../../../docs/CLAUDE.md), *The main session orchestrates*). No hook holds that: the session that starts
the reviewer keeps it. There is no separate check-in turn and no reading of `/tasks`.

1. **Start the reviewer** with model `opus` and effort `high` passed on the call, and a brief whose first line is
   exactly: "Model and effort: Opus 5.6 at high effort, passed on the start (Louis, 2026-12-21: "always pass opus
   high")". The brief then gives what is reviewed. For a code or boundary review it carries the plan's path or text,
   the pull request's body and its CI result on the last push, with its commit, since the reviewer's guard refuses
   `gh`. A change that reaches a boundary has one review, so `boundary-reviewer`'s brief asks the code questions too,
   naming [review-the-code](SKILL.md) for it to read. For a reviewer that writes a review
   file, the code and the boundary reviewer, it names the file's whole path, in that reviewer's own scratchpad folder,
   since the path guard refuses it anywhere else. For a plan review it holds the list in
   [starting-the-plan-reviewer.md](../review-a-plan/starting-the-plan-reviewer.md), the code's full commit hash among it.
2. **The reviewer accepts that line as its check.** It reads no `/tasks`, and no hook checks the pair for it. So it
   stops, with no review and not even a first look, if the brief lacks that line or names any other pair. Its report's
   first line names the pair as the brief gave it.
3. **On a stop, no review.** The session says what failed, looks at what set the pair (the call, the brief,
   `CLAUDE_CODE_EFFORT_LEVEL`), and starts again once it is put right.

## The model and the effort, for a code review

A skill's header can't hold a check or ask a person, so this is a guard the review keeps, and its first line says
what it ran on so Louis can see it was kept.

| Where | The pair is read from | How it is set |
|---|---|---|
| The `code-reviewer` agent a building thread starts | The brief's first line, "Model and effort: Opus 5.6 at high effort, passed on the start" | Passed as `opus` and `high` on the start (the steps above); the first line records the pair the brief gave |
| A project thread | The session's own record: the model it is set to, and the one that served the last turn | The thread's own tools switch it, on his pick; check the record again before the first file is read |
| Rider, or a terminal | What Louis reads from `/status` (the model) and `/effort status` (the effort), since Claude's own word is not a check (his pick, 2026-11-30) | Claude can't switch itself. Give him `/model opus` and `/effort high` and stop, then ask him to run the two and say what they show |

`opus` moves to the newest Opus, so after a switch check the model is Opus 5.6 by its name. If the pair can't be
reached, say so and stop.
