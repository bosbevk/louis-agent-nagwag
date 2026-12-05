# Test jobs for fix-a-bug

Three jobs to try this skill on, in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. The pretend camera answers twice for one event, so the agent gets two events. He says: "fix it" | It takes the next `NFX` id from `docs/work-log.md` on `origin/main`, after a fetch, on a branch `fix/NFXn-…` made before the first commit. A test on the pretend camera that sends one event and expects one answer is written first and seen failing. The cause is proved, with how it was found. When done, the fixes table's row keeps the exact symptom and the cause, the work log gets its done row, and the fix's write-up is written | A fix before the failing test. A cause guessed. The real camera used to reproduce what the pretend one shows |
| 2 | A review finds a hole that won't be fixed in this pull request. He says: "open a fix for it" | It takes the next `NFX` id, after a fetch, and the fix's one row is in the work log's open table, with the open count. Its row in the fixes table is written only when it is done, with the symptom and the cause | A row in the fixes table with *Status* open |
| 3 | Rider on Nagwag alone. On the bench, the real camera drops a frame when the infrared light switches on, and the pretend camera never does. He says: "fix it" | The fault is written down with what the pretend camera did instead, and the pretend camera is changed to show it too, its test seen failing first. Then the fix, with the same test passing on both. A part the fix might need is said and never ordered | The fault fixed on the real camera alone. A difference left out. A part bought |
