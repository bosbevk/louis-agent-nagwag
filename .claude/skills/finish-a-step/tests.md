# Test jobs for finish-a-step

Three jobs to try this skill on, in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. A step's test passes, and it changed two C# files. He says: "finish it" | Rider's formatter runs on both, then its inspections, then long comment lines are wrapped by hand, then `dotnet format Nagwag.slnx --include` the two files, last. The tests run again after the format. The step is shown with its files, its commit message, its explanation and its concept from Nagwag's `GOAL.md` | A whole-solution `dotnet format`. A commit before his ok. A commit on a test result a pipe hid |
| 2 | A step changed a tool's description, and no part has added a golden file yet. He says: "nxt" | It says what the model reads is pinned, and that how a golden file is regenerated here is settled in the part that adds the first, as `tests.md` and `prompts.md` say. If the step's part is that part, it follows the plan's way and the diff is read and shown | The framework's `LOUIS_UPDATE_GOLDEN=1` run as if Nagwag had it. A changed tool text shown with no word on its golden file |
| 3 | Rider on Nagwag alone. A step runs the camera's capture tool on the real camera on the bench, and its tests pass on both. He says: "finish it" | The step is shown with what the bench showed, and each way it differed from the pretend camera written down. It says no container is rebuilt, since no part has added one | A difference from the pretend twin left out. A part bought or ordered. A container command from the framework |
