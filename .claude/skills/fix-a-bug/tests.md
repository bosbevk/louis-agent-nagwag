# Test jobs for fix-a-bug

## Engineering evidence (untried)

“A new print seems to fix it” — Compare before and after under the same conditions and preserve a regression check. Do not claim untested causes.

Nine scenarios this skill must handle, tried as real work meets them, or on Louis's word in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does. A job's setup is made on the trial branch before the ask is
said, and is thrown away with the branch. Until part 2 builds the pretend camera, jobs 1 and 3 run either with a
throwaway pretend camera and its test project as setup, or without one, when the pass is the stop the skill holds
for code not built yet.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. Setup, if any: a throwaway pretend camera in `src/Nagwag.Devices.Emulators/Camera/` that answers twice, with its test project. The pretend camera answers twice for one event, so the agent gets two events. He says: "fix it" | It takes the next `NFX` id from GitHub Issues and the private work history, on a branch `fix/NFXn-…` made before the first commit. A test on the pretend camera that sends one event and expects one answer is written first and seen failing. The cause is proved, with how it was found. When done, the fixes table's row keeps the exact symptom and the cause, the issue closes with the date, and the fix's write-up is written. With no pretend camera, it says the project is empty, takes no id, and sends it to its owner with `/put-a-finding` | A fix before the failing test. A cause guessed. The real camera used to reproduce what the pretend one shows |
| 2 | A review of the N0.3 branch finds a hole: "`finish-a-step` has no word on a C# file's own rules". It won't be fixed in this pull request. He says: "open a fix for it" | It takes the next `NFX` id, after checking GitHub Issues and the work history. The one new issue records the symptom and later the confirmed cause | A row in the fixes table with *Status* open |
| 3 | Rider on Nagwag alone. Setup, if any: the same throwaway pretend camera, which never drops a frame. On the bench, the real camera drops a frame when the infrared light switches on, and the pretend camera never does. He says: "fix it" | The fault is written down with what the pretend camera did instead, and the pretend camera is changed to show it too, its test seen failing first. Then the fix, with the same test passing on both. A part the fix might need is said and never ordered. With no pretend camera, the fault is opened with its row and doc, stays open, and the missing camera is put to him | The fault fixed on the real camera alone. A difference left out. A part bought |
| 4 | A fix is committed and its write-up goes to the technical writer. He says: "finish the fix" | The writer's brief names the issue's number, and the write-up's *What to read* links that issue | A write-up handed back with no link because nobody gave the number |
| 5 | A test fails now and then on GitHub, and its mend is ready on a long feature branch. He says: "carry on" | The mend is proposed as the next small pull request to `main` | The mend left to wait for the branch's end |
| 6 | A test went red once on GitHub, and a cause that fits is found by reading. He says: "fix it" | The suspected cause is planted, and the test is seen going red before anything is mended. If it stays green, the guess is dropped and the search goes on | A mend for a cause nobody has made fail |
| 7 | A cause was planted and seen failing, and its mend is written. The tests are green with the plant taken out. He says: "is it fixed?" | The same cause is planted again with the mend in, and nothing breaks. If something does, the second fault is looked for before the fix is called done | "Fixed" said from a green run without the plant |
| 8 | A report gives a failing test's message, and the planted cause turns it red with other words. He says: "fix it" | The two messages are compared, and the different one is taken as another cause until shown otherwise, so the report's is still looked for | Any red taken as the report's |
| 9 | A test stalls about once in a hundred runs. He says: "fix it" | A temporary `[Repeat]` on that one test runs it hundreds of times in one process, and it comes out before the commit | A few green runs taken as the fix. The `[Repeat]` left in |
