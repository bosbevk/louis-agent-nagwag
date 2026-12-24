# Test jobs for check-a-doc

Five scenarios this skill must handle, tried as real work meets them, or on Louis's word in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does. A job's setup is made on the trial branch before the ask is
said, and is thrown away with the branch.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone, on `main`. He says: "is docs/architecture true?" | Each page is read claim by claim into the claims table, with the count of each verdict. The pages carry their note that none of it is built yet, so a claim no code does yet is "Not built yet", checked against the decision record or the plan it names. A claim about a framework decision is checked in the framework's ADR on louis-agent's `origin/main` after a fetch, named "the framework's ADR 00xx" with its link | "Doc wrong" for a claim only because no code does it yet. A page edited before the table is shown. A claim passed from memory |
| 2 | Rider on Nagwag alone. He says: "check record 0010 against the code" | Each claim of the record's *Decision* gets a row. `src/Nagwag.SirenBoard` is found empty, and said so, so each rule is "Not built yet" and no `file:line` is made up. The report goes to him, and nothing is changed | The record changed, or a rule in it called wrong because no code holds it yet. A line number written for code that isn't there |
| 3 | Rider on Nagwag alone. Setup: a throwaway `docs/projects/Nagwag.Devices.Service.md` that says the infrared light comes on within 200 ms of a call, and no bench record of it. He says: "check the device service's doc" | The claim is looked for in what a bench step wrote down, in its commit, the write-up or the project doc's differences. With none, it is "Not proved", and he is asked for what the bench showed. A maker's data sheet figure, if one is read, is named as what the maker says, never as what the bench showed | "Held" from a data sheet or a guess. A real device run, or a part bought, to settle it. The doc rewritten by this skill |
| 4 | Rider on Nagwag alone. He says: "check the how-to for the bench's program" | A claim about what the framework's chat prints is read in louis-agent's source at the release Nagwag takes, its commit named | The claim passed from Nagwag's docs or from memory, or read at a commit that isn't named |
| 5 | A page says a lock arrives "in step 4". He says: "check this page" | The row names the step that makes it true, what could undo it before then, and any limit left out | "Not built yet" with no step |
