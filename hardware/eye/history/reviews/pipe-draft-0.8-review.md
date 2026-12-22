# Mechanical re-review of the Eye's housing draft 0.8, "the pipe with a ball"

Reviewer: mechanical-reviewer, Opus 5.5 at high effort, 22 December 2026. Saved by the session from the reviewer's reply
(it can't write files). Repo c17e906; pipe.scad SHA-256 dfad7c5a…3f98 (matches). Nothing printed or measured. The
engineer's hand-back tables were not passed to the reviewer.

## Verdict

Much closer, not yet ready for a full print. D1, D3 to D6, D7 (involutes and backlash checked by hand) and C8 closed in
the model. Test prints S1, S4, S5 and S7 may go ahead now; S2 and S3 wait for N1, N2 and N8.

## 0.7 findings

- D1 closed: screws at z 120.1, 3.4 above the teeth; heads on spot faces at 117.1; 4.5 mm thread in 2.2 pilots. New: N4, N5.
- D2 partly: slot open right, lips on the left edge and ends, ledges behind; right edge has neither. `radar_bump` unused,
  checks-final still says "bump". New: N9, N10.
- D3 closed (3.8 mm engagement); no top or bottom stop until the speaker's holes are measured.
- D4 closed (1.6 past tip). D5 closed (0.6; M2.5 x 10 SA stock unconfirmed). D6 closed (1.5). New: N6.
- D7 closed in the model, S4 to prove. Total backlash about 0.31 mm at pitch; tip-root 0.46. Note: 0.7's `gear2d` had
  no PI in it, so the 0.55 overlap came from an in-between version.
- G1 partly: PE assumed; collar clamp (N1) and felt (N11) stacks fail; lap end gaps 0.21 and 0.31 (N12).
- G2 can't verify from the source. G3 partly: two bench holders faulty (N7, N8).
- C1 partly: grip about 0.15 if the band closes (N1 stops it); hoop stress about 5 MPa, creep for S2.
- C2 partly: undone by N2 and N11. C3 open (watts and exposure). C4 partly: ribbon width MEASURE, path in the ball unchecked; N3.
- C5 partly: height for the field engineer. C6 partly: PIR dome in 28 rays; S5. C7 partly: N2. C8 closed. C9 open with Louis.
- C10 partly: short screwdriver needed (86.5 to the wall); N15. U1 still open.

## New findings

- **N1 Major.** Collar clamp screws (M2.5 x 8) bottom out after 0.6 of the 0.8 mm gap (`collar_front`/`collar_back`,
  lines 319–327). Fix: insert hole 1 mm deeper, or a shorter screw. The checker only checks the open state.
- **N2 Major.** The four 3 mm drains open straight into the cup, past the felt seal (`hood_body`, line 280). Fix: mesh
  or felt over them, or weep slots behind a labyrinth.
- **N3 Major.** Joint wires routed about 336 mm against a 320 cut (Route.cs). *Session note: the electronics engineer's
  list already cuts them at 440; the checker reads an old copy.*
- **N4 Minor.** Hub gear screw tips 0.5 mm from the cable bore; the pilot breaks into the bore. Fix: recess the spot face 1 mm, or sleeve the bore.
- **N5 Minor.** Hub gear modelled 0.3 above its boss; seated, 0.2 mm to the pinion's flange (horn thickness MEASURE).
  Fix: model it seated, axial gap at least 0.6.
- **N6 Minor.** Flange insert holes end 0.2 mm from the ball's room (line 283; also in 0.7). Fix: stop at x ≥ 55.8.
- **N7 Minor.** `bench_yoke` flange screws in only 1.3 mm of plastic.
- **N8 Minor.** `bench_turn` has no felt lip at 48.7, so S3 on it wouldn't measure the felt's drag.
- **N9 Minor.** The 3° lean leaves 0.05 mm inside 12.4 ± 1.2 and isn't parallel to the cover (manual 9.2). Fix: 2° or less, or prove 3° in S5.
- **N10 Concern.** Lips and frame in the antenna's near field, lopsided (manual 7.1). Closed by S5 with and without the holder.
- **N11 Minor.** Felt squeeze 0.1 is less than the skirt's off-centre travel (0.2 play plus PE).
- **N12 Minor.** Lap lips 1.05 mm thick on a 196 mm wall; end gaps 0.21 and 0.31. Closed by S1.
- **N13 Minor.** Stale text: radar bump unused; `bench_radar` says 16 behind (is 21); `bench_turn` says lip at r 49.8.
- **N14 Minor.** Checker: (a) staleness by file time, not content, and misses fasteners.echo and b7 STLs; (b) early
  results from build cfc287 whose source isn't kept; (c) fasteners only on the centreline in the open state, no margin
  to moving cavities (missed N1, N4, N6); (d) TPU gland not treated as soft; (e) "fits 220" checks only the longest side.
- **N15 Minor, Louis.** The mute lever points at the wall plate, 9.8 mm away: reachable only from the side.
- Insert engagement 2.8 to 3.8 mm: no defect predicted; S7 measures the insert's grip in ASA.

## Still needs a test print

S1 seam (after PE); S2 collar (after N1); S3 turning seal (after N2, N8); S4 gears seated; S5 radar coupon with lips,
lean, shield and U1; S6 pin with real ribbon and wires; S7 insert and mute hole; S8 speaker slots; S9 the engineer's.

## Resolved

| Finding | Fixed by | How | Checked |
|---|---|---|---|
| N1 | collar_band, collar_back | back ears 8 deep, hole to y 6.2 | fasteners: 1.4 shut, wall 1.8 |
| N2 | drain_mesh | mesh patch over each drain's inner end, in silicone | static (touching, as drawn) |
| N3 | Route.cs | reads the order list's lengths | route: all four runs spare, 42 to 92 |
| N4 | hub_gear pads, hood pilot | seat r 17.5, blind pilot to r 9.0 | fasteners: 3.5 thread, 0.5 spare, wall 1.1 |
| N5 | pan_plate boss, hub teeth | gear on boss, teeth from ZT0+0.6 | sweep: face only contact, lifted 0.30; stops ±40.25 |
| N6 | FLO, flanges, pins, pockets | flanges 1.5 proud | fasteners: 1.3 spare, wall 1.1; pin to cap 0.76 |
| N7 | bench_yoke | solid arms, sphere cut, pilots to x 57 | by hand: 3.3 thread, wall 1.9; solids |
| N8 | bench_turn | lip 0.6 at r 49.3 | solids |
| N9 | RT | 1.5° | stack ±0.93 of 1.2; rays 97.9% |
| N10 | — | left to S5 | — |
| N11 | RB, FTH, bottom_ring | felt 2 mm, squeeze 0.5 | sweep 0.51; range 0.15 to 0.85 by stack; S3 |
| N12 | — | left to S1 | — |
| N13 | comments, radar_bump | removed and corrected | read |
| N14 | Program.cs, ex.sh, build.sh | content stamps, kept source, shut state and wall behind, gland soft, 3-way bed | the run's header |
| N15 | — | left for Louis; costs given | — |

Rows filled by the session from the mechanical engineer's hand-back of draft 0.9 (pipe9\, pipe.scad effac050…0bc).
