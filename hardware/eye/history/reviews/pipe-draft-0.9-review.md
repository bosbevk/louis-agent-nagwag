# Mechanical re-review of the Eye's housing draft 0.9, "the pipe with a ball"

Reviewer: mechanical-reviewer, Opus 5.5 at high effort, 22 December 2026. Saved by the session from the reviewer's reply. pipe.scad SHA-256 58605318db2c161633ed6645c3a17c738bc840186646fe54393f902377acaa44, matching checks-probe-felt.txt. Nothing printed or measured; no number proves a fit.

## Verdict

Ready for the bench and test prints S1, S2 and S4 to S9. S3 and the turning bench stand wait for one felt layer measured, P1 (felt cut length) and N8b (stand recess). The full housing waits for P2 to P8, the rest of N6 and N13, and a rays rerun on the frozen source.

## 0.8 findings, checked in the model

| Finding | State |
|---|---|
| N1 collar clamp | Closed: hole ends 2.2 past the tip open, 1.4 shut; 1.8 wall behind |
| N2 drains | Closed in the model; new concern P9 |
| N3 wire lengths | Closed: order list changed (16f6a6dd vs 12785e58) but the four joint lengths are unchanged |
| N4 hub gear screws | Closed: 3.5 thread, 1.0 wall to the bore on axis |
| N5 gear on boss | Closed: 0.6 above the horn plate; stops ±40.25 |
| N6 flange insert holes | Partly closed: 1.1 on axis, 0.6 at the hole's inner edge (N6b) |
| N7 ball bench stand | Closed (by hand): 3.3 thread, 1.6 to 1.9 wall |
| N8 turning bench stand | Closed; new N8b |
| N9 radar lean | Closed (±0.93 vs ±1.2); comment still says 3° (N13) |
| N10, N12, N15 | Open, as agreed (S5, S1, Louis) |
| N11 felt squeeze | Closed as drawn (0.51); stack incomplete, N11b |
| N13 stale text | Partly closed: lines 112–114 (3°, 1.15), 118 (0.4 bump), 120 ("aluminium tape") |
| N14 checker | Partly closed: hole-past-tip and wall-behind read on the centreline only (Program.cs 315–316); effac050 source not kept (N14b) |

## Stamps

checks-probe-felt.txt valid. OpenSCAD's binary STL export isn't byte-repeatable (two exports of radar_m differ), so STL hashes can't prove geometry unchanged. Rays valid in substance, not proved: new parts at the back, felt outline unchanged, fasteners.echo byte-identical (0c5c74a29016), holder volumes equal; rerun rays on 58605318 to close. Heat valid (reads no model). Route valid for the joint; body probe lead checked by hand, about 88 mm slack. Bed: all pieces fit 220 × 220 × 250 (shells 202, turning stand 159).

## New and remaining findings

| # | Kind | Finding | Closes it | Blocks |
|---|---|---|---|---|
| P1 | Major, confirmed | Outer felt layer at r 48.8 needs 306.6 mm; a 300 strip leaves a 6.6 mm gap, 0.5 mm open path for insects | Cut the outer layer to about 307 or wrap and cut to butt; check on S3 | S3 |
| P2 | Minor, prediction | Felt dragged across lip ends on assembly; drop step doesn't test shell_back with felt (Program.cs 166); joint positions unnamed | Name joints front and back; add shell_back and felt to the drop step; look for peeling on S3 after five assemblies | S3 |
| N11b | Minor, prediction | 0.15–0.85 squeeze leaves out plate radial play (up to about 0.23), the seam's 0.3 lap, felt variation and set | Measure felt at several points and after a week squeezed; measure squeeze round S3 | S3 |
| N8b | Minor, confirmed | Turning stand recess r 58.5 vs 58.3 in the shells | Match the groove, or record the plate's position on S3 | S3 |
| N6b | Minor, confirmed | Flange insert hole wall 0.6 at its inner edge (under the 1.0 THIN mark); heat-set may bulge toward the ball (1.4 room) | Set inserts in S6 and look, or end the hole at about x 56.6 | S6 |
| N14b | Minor | Wall-behind read on centreline only; STL hashes not proof; earlier source not kept | Sample the end face at its edge; keep each run's pipe.scad; stamp by source hash | Housing |
| P3 | Minor, prediction | Probe board in a 2.0 slot for 1.6 board, open end, nothing above: pulling the plug tips it out | Silicone dab, snap or lid; try on the S3/S4 plate | Housing |
| P4 | Minor, service | Probe plug sits behind the motor case; step 8 names no way to reach it | Slide the plate about 40 forward first, then unplug; prove on the turning stand | Housing |
| P5 | Concern | Slack loop reaches 25.6 to the pinion loose, about 22 tied; the turning stand has no tie point | Name how the loop is tied; add a tie point to the turning stand | Bench and housing |
| P6 | Concern, service | Sensors' board plug faces the wall 10.45 away; must travel about 6 toward it | Try once on the bench or S9 | Housing |
| P7 | Concern | Probe 4.6 from the motor case reads the case; lower vent mark comment ("behind the light board") stale | Electronics reviewer judges | Housing |
| P8 | Minor, rule | `PI` still names the pipe's inside radius (line 19) | Rename, e.g. `PIR` | Housing |
| P9 | Concern, exposure | Clogged drain mesh lets water stand to z 66, at the hub window and the arm's cable channel | Screen hole size, pour test on S3 or the hood | Housing |

## Exposure

Nothing exposure-tested. Open: wind-driven rain on the turning gap and drains (P9), damp felt, mesh against insects, TPU gland and felt ageing in shade, night temperature on ASA fits.

## Still needs a test print

S1 seam and printer error; S2 collar; S3 turning seal (after P1, P2, N11b, N8b and felt measured); S4 gears and horn plate; S5 radar coupon; S6 pin with ribbon and N6b; S7 inserts and mute hole; S8 speaker slots; S9 the engineer's own. Measured so far: nothing.

## Resolved

| Finding | Fixed by | How | Checked |
|---|---|---|---|

## What the reviewer found lacking

The read-only guard refuses `openscad --version`. STL hashes aren't repeatable: hash a canonical form or keep each run's source. design-a-printed-part step 7 should take the thinnest point across a blind hole's end face. The skill has no line on wrapped layers (each layer's length at its own radius). The 0.10 brief should pass the order list's hash.

### Resolved in draft 0.10 (looks\pipe10\, pipe.scad 6725b6d4…, geometry as 252cd225…)

| Finding | Resolved | Evidence |
|---|---|---|
| P1 | Yes | Layers cut to their own face, 300.3 inner, 306.6 outer (FLEN) |
| P2 | Yes | Joints inner front, outer back; drop step with felt against shell_back free 0.20, felt 0.50 |
| N8b | Yes | Recess r 58.3, 0.1 radial |
| P5 | Yes | Tie post and tunnel on bench_turn at 88°; loop tying written; lead > 6 from the pinion |
| P3 | Yes, hold to prove on S5 | Grooved inner post plus silicone |
| P4, P6 | Yes | Service steps 4 and 5; slides free 0.11 and 0.50 |
| P8 | Yes | PIPE_RI |
| P9 | Partly | Bigger slots and patches; screen hole size and pour test open |
| N6b | Yes | Hole ends at 56.6; wall 1.5 axis, 1.3 edge |
| N13 | Yes | Comments fixed |
| N14b | Yes | End-face edge sampling; runs\ keeps each run's source |
| Rays | Yes | 97.9 %, PIR 0 % |
| N11b, P7 | Open | S3; electronics reviewer |
