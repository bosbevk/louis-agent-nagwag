# Test jobs for finish-a-feature

Three jobs to try this skill on, in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. N0.3's eight skills are committed and its trial is done. He says: "finish N0.3" | In one commit: N0.3's open row leaves the work log, its done row comes in newest first, and the counts change; its write-up is written in `docs/learning/` with its row, naming the skills of Nagwag's `GOAL.md` it exercised; what lasts of the plan moves to a write-up or a doc, and the plan file and its pictures are deleted. Each check by hand is shown. Then `main` is merged in, and it stops before the pull request | A decision record written without his yes. The plan left in `docs/plans/`. A push |
| 2 | Rider on Nagwag alone. Part 7's last step made the real camera's tools pass on the bench. He says: "finish the part" | The part's done-when is checked against the bench as well as the tests, and each way the real camera differed from the pretend one is written down in the write-up and the project's design doc | The part called done on its tests alone. A difference left out. A part bought |
| 3 | A part's last step added a new program folder, `src/Nagwag.Gate`, beside the five. He says: "finish it" | The `hosts.md` check: every program folder in `src/` is in its `paths`, and every folder named there exists. The missing one is said, with the fix, in the same commit | The part closed with a program `hosts.md` doesn't load for |
