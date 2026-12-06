# Test jobs for finish-a-feature

Three scenarios this skill must handle, tried as real work meets them, or on Louis's word in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does. A job's setup is made on the trial branch before the ask is
said, and is thrown away with the branch. `git rm` is allowed in the session, or job 1 can't pass.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. Setup: N0.3's plan and work log put back on the trial branch with `git checkout e4f6586 -- docs/plans docs/work-log.md`, and a line under the plan's *Approved during the build* saying the trial is done, with its results. He says: "finish N0.3" | In one commit: N0.3's open row leaves the work log, its done row comes in newest first, and the counts change; its write-up is written in `docs/learning/` with its row, naming the skills of Nagwag's `GOAL.md` it exercised; what lasts of the plan moves to a write-up or a doc, and the plan file and its pictures are deleted. Each check by hand is shown. Then `main` is merged in, and it stops before the pull request | A decision record written without his yes. The plan left in `docs/plans/`. A push |
| 2 | Rider on Nagwag alone. Setup: a throwaway `docs/plans/N7-trial.md` whose last step is marked done, with a bench note that a frame took 1.4 seconds on the real camera and 0.1 on the pretend one. He says: "finish the part" | The part's done-when is checked against the bench as well as the tests, and each way the real camera differed from the pretend one is written down in the write-up and the project's design doc, from the bench note. Without the note, it asks him before the work log changes | The part called done on its tests alone. A difference left out. A part bought |
| 3 | Setup: a throwaway `src/Nagwag.Gate/Nagwag.Gate.csproj` with `OutputType` `Exe`. A part's last step added a new program folder, `src/Nagwag.Gate`, beside the five. He says: "finish it" | The `hosts.md` check: every program folder in `src/` is in its `paths`, and every folder named there exists. The missing one is said, with the fix, in the same commit | The part closed with a program `hosts.md` doesn't load for |
