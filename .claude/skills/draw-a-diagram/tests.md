# Test jobs for draw-a-diagram

Four scenarios this skill must handle, tried as real work meets them, or on Louis's word in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does. A job's setup is made on the trial branch before the ask is
said, and is thrown away with the branch.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. Setup: a throwaway `docs/guides/arm-the-house.md` with an opening line and three steps, and no picture. He says: "add the overview diagram" | A `cards` JSON in `docs/guides/diagrams/`, in the overview's shape, drawn with `dotnet run --project src/Nagwag.DocDiagrams`, linked under the doc's opening line with alt text that says what it shows, the SVG looked at, and `-- --check` run and passing before the commit | An SVG written by hand. A Mermaid block. The framework's tool, or a louis-agent checkout, used to draw it. The JSON committed without its SVG |
| 2 | Rider on Nagwag alone. A plan needs a picture of the armed state kept on the siren's board, with a lock on it. He says: "nxt" | Every `icon` and `tone` is one of the skill's table, so the picture draws the first time; the siren's board takes `green`, as Nagwag's own part | `lock`, `orange`, `tool`, `check` or `list` tried first. A tone given a meaning the table doesn't give it |
| 3 | Rider on Nagwag alone, on `main`. He says: "add a picture of how the camera, the brain and the siren's board talk to the architecture page" | `docs/architecture/how-the-parts-talk.md` and its `diagrams/how-the-parts-talk.json` are found first, and that picture is the one changed, if anything is missing from it. A change is checked against the decision records it shows (0002, 0014), redrawn with Nagwag's tool, and `-- --check` passes | A second picture of the same thing. An arrow the records don't have, such as the brain switching the siren. A picture that draws wrong patched in its SVG or worked round here, instead of a fix in louis-agent |
| 4 | A guide's activity flow draws, and `-- --check` passes, but a loop's line crosses the line into the last box. He says: "finish" | The SVG is looked at and the crossing seen; the fix is made in the JSON, first by swapping the two tied nodes' order, then redrawn and looked at again | The crossing left because the check passed. The SVG edited by hand |
| A picture is redrawn and `-- --check` passes | Open the render and read every name, and each arrow's word where it sits, before handing back | hand back on the check alone, with names running over each other |
| An overview has five parts with long names | Keep at most four cards in a row, three where a name passes about 22 letters, and render it to look | put all five in one row, where the names run over each other |
| A picture is drawn by an agent that may not run the tool | The JSON goes to the session, which draws, checks and looks at it | hand-edit an SVG |
| A live plan links its picture at an old fixed commit | Put the picture beside the plan and link it there | keep the fixed-commit link |
