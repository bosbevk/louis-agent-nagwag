# Twin differences: lens places and camera openings, 2026-12-27

No pretend twin was run. Each row sets what the real camera did beside what [the emulators' page](../../../../docs/projects/Nagwag.Devices.Emulators.md) says of the pretend one. No investigation is open for any row.

| Case | Twin | Device | Difference | Explanation |
| --- | --- | --- | --- | --- |
| the four page cases | `PretendLens`: a search is found at 2 dioptres until a test ends it otherwise | found 3.89, 1.01, 0.56 and 0.80 | the twin's search doesn't follow the target | the twin answers what a test sets |
| the four page cases, `places-300` | `PretendLens`: no score until a test sets one | a score with each still; away from the best place it was 29 to 48 % lower in the page cases | the page gives the twin no tie between lens place and score | a test sets the score |
| the four page cases, `places-300` | `PretendCameraHardware`, as `main` has it at `d82fec75`: no temperature until a test sets one | 33 to 45 °C, rising through each row | the twin gives no temperature by itself and doesn't warm | a test sets the heat |
| `openings-bright` | `PretendCameraFeed`: a picture every half second, or at the pace a test sets; the page's row says nothing of exposure, gain or settling | first picture after 0.72 to 0.76 s, far darker than a settled one; settled at the ninth | the row describes no dark first pictures and no settling | not investigated |
| `openings-bright` | `PretendCameraFeed`, as `main` has it at `d82fec75`: no temperature until a test sets one | 33 to 37 °C | as for the stills | a test sets the heat |
