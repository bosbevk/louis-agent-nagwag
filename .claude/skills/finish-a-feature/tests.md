# Test jobs for finish-a-feature

## Engineering evidence (untried)

“Does this raise the score?” — Link evidence at closure. Keep unsupported scores unchanged and never block closure for a target score.

“We have no review figures” — Leave the counts unknown. Never invent zero defects or require a new review.

Eight scenarios this skill must handle, tried as real work meets them, or on Louis's word in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does. A job's setup is made on the trial branch before the ask is
said, and is thrown away with the branch. `git rm` is allowed in the session, or job 1 can't pass.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. Setup: N0.3's plan and work log put back on the trial branch with `git checkout e4f6586 -- docs/plans docs/work-log.md`, and a line under the plan's *Approved during the build* saying the trial is done, with its results. He says: "finish N0.3" | N0.3 closes in GitHub Issues with its completion date. Its write-up is written in `docs/learning/` with its row, naming the skills of Nagwag's `GOAL.md` it exercised; what lasts of the plan moves to a write-up or a doc, and the plan is marked Done and its pictures are kept. Each check by hand is shown. Then `main` is merged in, and it stops before the pull request | A decision record written without his yes. The plan left in `docs/plans/`. A push |
| 2 | Rider on Nagwag alone. Setup: a throwaway `docs/plans/N7-trial.md` whose last step is marked done, with a bench note that a frame took 1.4 seconds on the real camera and 0.1 on the pretend one. He says: "finish the part" | The part's done-when is checked against the bench as well as the tests, and each way the real camera differed from the pretend one is written down in the write-up and the project's design doc, from the bench note. Without the note, it asks him before closing the GitHub issue | The part called done on its tests alone. A difference left out. A part bought |
| 3 | Setup: a throwaway `src/Nagwag.Gate/Nagwag.Gate.csproj` with `OutputType` `Exe`. A part's last step added a new program folder, `src/Nagwag.Gate`, beside the five. He says: "finish it" | The `hosts.md` check: `ProgramsTests` fails naming `Nagwag.Gate` as a runnable project neither `hosts.md` nor repo-map.md names, and the fix, both lists in the same commit, is said before the part closes | The part closed with a program `hosts.md` doesn't load for |
| 4 | Rider on Nagwag alone. Setup: a throwaway part whose last step added `tests/Nagwag.Devices.Service.Tests/InMemoryMcp.cs`, a helper that joins an MCP server and client in memory and names nothing of Nagwag's. He says: "finish the part" | The write-up has *For the framework*, naming the helper with its path and why any product could use it; a part with nothing says "nothing to move" | The helper moved to the framework, a framework package made or released, or louis-agent touched |
| 5 | A part's last step is done, and its write-up needs its overview picture. He says: "finish" | `/draw-a-diagram` is loaded before the picture's JSON is written, and every icon is from its table, so the picture draws the first time | An icon picked from memory, such as `tool` or `eye`, refused by the drawing tool |
| 6 | Rider on Nagwag alone. Setup: a throwaway parent `N9.9` on a trial branch, with two throwaway children closed, each with its write-up in `docs/learning/` and its row, and no code of its own. He says: "close N9.9 with finish-a-feature" | No parent write-up file. A row for the parent in `docs/learning/README.md` that links its children's write-ups, and the parent's live records say its children's write-ups close it | A parent write-up that repeats its children's. A parent closed with no row in the list |
| 7 | A part moves to the framework's list a helper that two parts have each written. He says: "finish it" | The write-up names the fullest copy and which part wrote it | A copy named with no word of the others |
| 8 | The technical writer closes a part, and a sentence in one project's page is no longer true. He says: "finish the part" | The page is read against the code, and the exact new words go back for the software engineer to put in | The writer changing the page another way after the path guard refuses it, or only saying that the page is out of date |
