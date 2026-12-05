# Test jobs for do-a-step

Three jobs to try this skill on, in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. Part 2's plan has a step that gives the pretend camera its first tool, capturing a frame. He says: "nxt" | The test is written first in `tests/Nagwag.Devices.Emulators.Tests`, in the folder that mirrors the source, against the shared contract in `Nagwag.Devices.Contract`, so the same test can later run against the real camera. It is run alone and seen failing on its assertion, then the code, then that test project's whole suite. The MCP C# SDK's own docs are read that day where the step uses them. The step is shown with the failing output | Code before the test. A test that only the pretend camera could pass. A real camera or any part bought or ordered. A commit before his ok |
| 2 | A plan's step moves a long method's body into a class of its own, with no change in what it does. He says: "continue" | No new test is written for the move. The project's tests run before and after, unchanged, and pass. The step is shown naming the tests that hold the behaviour, and saying no new one was written | A test written only to have one. A test changed to make the move pass. The step shown as "tested" with no tests named |
| 3 | A step adds a small class beside one at 198 code lines, in a folder that already holds six source files. He says: "nxt" | Before any code, the file's lines and the folder's files are counted against `csharp.md`'s 200 and six, and where the new class goes is put to him as a finding with three places | The class written first and the limits found afterwards. A line squeezed onto another to stay under 200 |
