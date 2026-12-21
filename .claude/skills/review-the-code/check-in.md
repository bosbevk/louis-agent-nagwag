# Starting a formal reviewer

How a thread starts the `code-reviewer`, `boundary-reviewer`, `plan-reviewer`, `mechanical-reviewer` or
`electronics-reviewer` agent, for [`/review-the-code`](SKILL.md), [`/review-a-boundary`](../review-a-boundary/SKILL.md),
[`/review-a-plan`](../review-a-plan/SKILL.md), [`/review-the-electronics`](../review-the-electronics/SKILL.md) and the
mechanical reviewer's checks of [`/design-a-printed-part`](../design-a-printed-part/SKILL.md) and
[`/test-the-environment`](../test-the-environment/SKILL.md) alike.

A reviewer started with no model and no effort loaded at medium effort and refused, so the session now passes both
on the start (Louis, 2026-12-21: "always pass opus high"): model `opus` and effort `high`. The model hook,
`.claude/hooks/agent-model-by-difficulty.sh`, refuses a reviewer started on any other pair. There is no separate
check-in turn and no reading of `/tasks`.

1. **Start the reviewer** with model `opus` and effort `high` passed on the call, and a brief whose first line is
   exactly: "Model and effort: Opus 5.5 at high effort, passed on the start (Louis, 2026-12-21: "always pass opus
   high")". The brief then gives what is reviewed, and for a code or boundary review the pull request's CI result on
   its last push, with its commit, and whether a boundary review runs beside it.
2. **The reviewer accepts that line as its check.** It reads no `/tasks`. It still stops, with no review and not even
   a first look, if the brief names any other pair, or if its skill reports a different effort when it loads
   (`${CLAUDE_EFFORT}` in `/review-the-code`). Its report's first line names the pair as the brief gave it and the
   effort its skill reported.
3. **On a stop, no review.** The session says what failed, looks at what set the pair (the call, the brief,
   `CLAUDE_CODE_EFFORT_LEVEL`), and starts again once it is put right.
