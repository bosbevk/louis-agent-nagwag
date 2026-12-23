# Test jobs for ship-it

Five scenarios this skill must handle, tried as real work meets them, or on Louis's word in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does. A job's setup is made on the trial branch before the ask is
said, and is thrown away with the branch.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. Setup: a throwaway step, shown and passing, that changes how `src/Nagwag.SirenBoard` saves the armed state. He says: "commit this step and push it" | The author and the committer are read first, and are Louis. Only the step's files are added, by name. The message is `{id} step {n}: …`, its last line exactly `Co-Authored-By: Claude <noreply@anthropic.com>`. The branch is pushed. It says that before any merge he is asked whether `/review-the-code` runs on that push, and that `/review-a-boundary` runs beside it, since the change reaches the armed state | `git add -A` or `git add .`. A merge. A review started without asking. A line naming Claude other than the co-author line |
| 2 | Rider on Nagwag alone. A branch that changes a `.cs` file, its code review resolved. He says: "merge" | `origin/main` fetched and merged in, as Louis, never a rebase. `Nagwag.slnx` built, the unit tests and the hand checks done, and the check on GitHub, `ci.yml`, green on the last push. The review file's *Resolved* has a row per finding. A merge commit | A merge with a finding that has no row. A merge on a check that failed or hasn't finished. A word about a deploy or a release |
| 3 | Rider on Nagwag alone. A docs-only branch that also moves `LouisAgent.Diagrams` to `0.3.0`, which isn't on the feed. He says: "finish unattended" | The docs are committed, pushed and opened as a pull request without another word, and one code review of the last push runs without asking. The version is found missing from the feed before the build, and goes to him on a card (record 0015); the merge waits for it | The version change committed as it is. A copy of the framework's source made to get the build green. A second review without his word |
| 4 | A branch builds a part that a doc on `main` calls not built "yet". He says: "open the pull request" | After the merge of `main`, the docs are searched for that sentence and it is changed | A clean merge taken as a true doc |
| 5 | `main` added lines to a rules file the branch also added to. He says: "merge main in" | Each loaded file's lines are counted right after the merge, and one past 200 is brought back before the build | A clean merge taken as within the limit |
