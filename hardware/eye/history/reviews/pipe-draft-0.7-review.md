# Mechanical review of the Eye's housing draft 0.7, "the pipe with a ball"

Reviewer: mechanical-reviewer, Opus 5.5 at high effort, 22 December 2026. Saved by the session from the reviewer's reply
(its agent file lets it write only CAD and pdftotext outputs). Reviewed files by SHA-256: pipe.scad 5477dcf5…66d1,
checks5.txt f2cacd7a…c578, checks4.txt dd04e45e…358b, the checker's Program.cs cdf268dd…5c19. Nothing printed or measured.

## Verdict

Not ready for a full print. Needs changes, then the small test prints below. The layout works on paper and the look is
kept: the ball's farthest point is 56 mm from its middle against 80.9 mm to the nearest fixed part (both axes pivot on
the ball's middle); the radar 12.4 mm behind a flat 3.9 mm window matches LD2450 manual V1.00, 9.2 and 9.3; the ASA
parts fit the 220 bed.

## Confirmed defects (in the model, from its source)

- **D1 Blocking. The hub gear's two screws can't be fitted** (`hub_gear`, `hood_body`, lines 186-188 and 205). Holes
  2.9 mm at z = ZG0+8 = 116.1, running from the axis to r = 20; teeth run z 110.7-116.7, solid to root r = 20.94, so
  most of each hole ends blind inside the gear, only a 0.85 mm sliver breaks out at r = 17, and each hole cuts the tooth
  at 90 and 270 degrees. Nothing holds the turning end up. Fix: raise the 34 mm boss above the teeth with screws at least
  3 mm above z 116.7, or another fixing a driver can reach (the pinion stays below 116.7).
- **D2 Major. Nothing holds the radar board toward the window** (`radar_holder`, line 89). Pocket YRA-1 to YRA+1.4,
  open to the front; front face at y = -37.1 equals the board's front; held by friction (0.2 mm a side) on a 1 mm ledge.
  12.4 +/- 1.2 mm (manual 9.3) not held; 7.1 asks for a firm radar. Fix: plastic lips or snap tabs on the front edge,
  outside the aerials, never metal.
- **D3 Major. The speaker's four posts have 0.4 mm of usable depth** (`speaker_posts`, line 111, `post_y`). Posts
  -52.84 to YK-2.2 = -49.1, mostly inside the 3.9 mm window panel from -49.5, which fills the 4.6 mm insert holes; an
  M2.5 x 4 insert would come through the front face; no bottom or back stop. Fix: real bosses or clips, then measure the
  speaker's own holes and screw through them.
- **D4 Major. Cap screws M2.5 x 20 are 1.4 mm too long** (`cap`, `cap_posts`, lines 231 and 236). Head at z 292, screw
  ends at 272, hole ends at 273.4 ("14 above the post, 4 into its insert" is 18). Fix: deepen holes 2 mm or raise the seat.
- **D5 Major. Seam screws M2.5 x 12 are 1.4 mm too long** (`shell_back` line 80, front bosses line 75). Fix: M2.5 x 10
  or deeper boss and hole; South African stock to confirm.
- **D6 Minor. Flange screws 2 x M2.5 x 8 are 0.5 mm too long** (`hood_body` line 210). Fix: 1 mm deeper or M2.5 x 6.
- **D7 Major. Stand-in teeth have about 0.03 mm backlash** (`gear2d`, line 53): tooth 1.95 mm against a 1.98 mm space at
  the pitch circle, straight flanks; printed flanks vary about 0.1 mm, so likely to bind; hub's 0.25 mm play moves the
  centres. Module 1.25, 18/36, 33.75 centres, 0.31 tip clearance and about 6 MPa at stall are right. Fix: true involutes
  with 0.15-0.2 mm backlash, or centres opened about 0.2 mm; print the pair with the plate's bore.

## Acceptance criteria not met (design-a-printed-part)

- **G1 Major. No tolerance stack** from a table with measured printer error. Bare clearances: seam 0.1 radial, hub 0.25,
  collar band 0.2, pins 0.2, skirt 0.6, cap spigot 0.2, mute bush 6.5 hole for 6 mm (MEASURE; likely 1/4-40, 6.35). The
  half-lap seam, two 1.2 mm lips with 0.1 mm between, printed standing, may not close.
- **G2 Minor-major. Orientation, supports and materials.** Orientation named only for the shells. Hood, back collar, cap,
  plate and gears have none. Shells need supports or teardrops: horizontal posts up to 39 mm, horizontal insert holes,
  40 mm speaker slots with 30-degree sloped roofs. No ASA guidance link and date; felt, foam, mesh (stainless?) and
  silicone ring not named.
- **G3 Minor. No table of part, size, board, holder, spot and bench holder**, and no bench holders.

## Concerns (predictions)

- **C1 Major. Hangs from one 16 mm collar band, 30 mm off the wall.** 0.2 mm band clearance allows about +/-1.4 degrees
  tilt (about 6.6 mm at the ball, 3-4 at the radar); halves meet face to face before gripping, so the pipe turns freely,
  held only by friction and the lead; rib 0.6 deep nominal, perhaps 0.2-0.4 real. Radar that shakes detects worse (7.1).
  Fix: clamp or key the band, add a lower standoff. About 1 kg (estimated), about 1 N.m on the wall, about 10 N per upper
  screw, arm root about 0.5 MPa: adequate, but only 3.5 mm of plastic under each screw head.
- **C2 Major. The felt may stall the turning motor**: 1 mm felt, outer radius 48.8 in a 48.4 opening, 40% squeeze; a few
  tenths of N.m at the hub against 0.29 N.m available (1.5 kg.cm at 6 V through 2 to 1); holding a SER0047 against load
  can damage it.
- **C3 Major. The turning motor may pass its 50 C limit.** 0.218 W/K, 4.6 K per watt; 3 W on a 35 C night gives about 49 C.
  The vent lines describe vents not in the model. Ball sums are draft 0.6's, unchanged.
- **C4 Major. Ribbon and 21 wires through the 12 mm bore.** The 22-pin end is about 11.5-12 mm wide (MEASURE), leaving no
  room for the wires; the 15-pin end is about 16 mm and stays in the ball.
- **C5. Radar height and range.** About 2.75 m against the manual's 1.5-2 m, facing straight out, not tilted; 6 m maximum
  against a 5-10 m goal.
- **C6. Metal and motion near the radar.** Clear from its middle; 98% of rays over the face pass only the window (checker
  only). At the top corners the speaker holder crosses 68 rays; mesh and speaker within about 1 mm of the corner ray.
  Gears and motor move behind and below it (7.1 warns of motion behind).
- **C7. Rain and insects.** Four 6.2 mm seam-screw holes open through the wall; PIR dome 0.4 mm gap; turning end's floor a
  closed flat cup with no drain, so water can follow cables down the right arm to the pin bore into the ball; blind insert
  holes in the cap's top; printed split grommet. Fix: plugs, a drain and drip edge, a drip loop.
- **C8. Smaller points.** 6 mm stop posts printed standing, about 10 MPa at stall; after D1 the turning end hangs on two
  M2.5 threaded 3 mm into the hub's flats; ball within 0.28 mm of the right pin at 26.5 degrees nod.
- **C9. Views blocked looking up**: +35 nod covers 11% of the camera and 93% of the thermal; +20 covers 18% of the thermal.
- **C10. Service access.** Seam screws from the 64 mm gap; cap screws need room above 2.9 m; pinion screws under the Pi
  stack with about 11 mm room; one motor ear screw under the pinion; mute nut in the 30 mm gap. So service means taking
  the pipe off the wall: write that down as the service path. Mute at about 2.83 m needs a ladder (record 0018).

## The engineer's checker

Three BLOCKED results are the checker's (foam, felt, the mute nut moved with the switch). Resting only on it: the sweeps
(0.28, 0.23, 0.59 mm; stops at +/-40.25), radar rays, views, PIR 0%, every slide, the quarter-turn removal (1.71 mm,
which depends on draft 0.6's ball ending at its second disc). Sweep and ray results may be stale: checks4 ended 02:45,
pipe.scad and shell_front.stl changed about 02:47-02:48, only static and slide reran (checks5); the reviewer's hub gear
export differs from the engineer's at byte 58435.

## Not checked

U1 which LD2450 board axis is azimuth (figures only; no PDF renderer); U2 SER0047 ear positions; U3 rerunning the
checker (guard refused); U4 printed ASA at 24 GHz (3.92 mm is for er 2.5 +/-20%); U5 total mass; U6 South African stock
of M2.5 x 12, 10 and 8.

## Test prints first

S1 a 40 mm slice of the half-lap seam; S2 collar band and groove; S3 bottom ring and skirt with felt, torque measured;
S4 gear pair with the plate's bore and hub; S5 a 3.9 mm window coupon before the radar with speaker and mesh; S6 a pin
with the ball's pole at 0.2-0.28 mm, cables pulled through; S7 the mute bush hole and one heat-set insert in a horizontal
post; S8 a short run of speaker slots.

## Resolved

| Finding | Fixed by | How | Checked |
|---|---|---|---|
| D1 | hub_gear, hood | boss raised, 2 radial M2.5 x 8 at z 120.1 into 2.2 pilots, 4.5 thread | fasteners, slide (gear lifts free) |
| D2 | radar_holder | bevelled lips, slot open right, silicone dab, crossbar moved behind the board | static, slide (board out free), rays |
| D3 | speaker_holder, posts | bosses 8.2 off the window, inserts at their backs, snap walls, 0.3 clear of posts | static, fasteners 3.8 |
| D4 | cap posts | 4 mm more hole | fasteners 1.7 spare |
| D5 | seam | M2.5 x 10, plugs | fasteners 0.6 spare |
| D6 | flanges | M2.5 x 6 | fasteners |
| D7 | gear2d, CD, PIC | involutes, 0.2 backlash, 33.9 centres (also fixed: PI shadowed pi in the gear maths) | gears 0.14 to 0.15 over ±40 |
| G1 | PE, gap constants | tolerance table, each fit stacked | — |
| G2 | — | orientation and materials list, Prusa ASA link | supports not sliced |
| G3 | bench_* | seven holders drawn | solids and bed only |
| C1 | collar | clamp, lower pad with felt, six wall screws | static, slide |
| C2 | bottom_ring | 1 mm lip, 0.1 squeeze | soft 0.11; torque test S3 |
| C3 | electronics points | no vents, two engraved vent outlines, second DS18B20 placed | heat (by hand) |
| C4 | pin and hub bores | 15 mm bore, the ribbon and the wires on separate sides | route |
| C5 | on_rd | 3-degree tilt, gain stated; height still above the manual's range | rays |
| C6 | speaker up 6, shield | 97.6% of rays clear, shield tape | rays |
| C7 | drains, plugs, gland, PIR ring | four drains, plugs, sloped TPU gland, drip loop | static |
| C8 | posts | 9 mm with foot | sweep, stop at 40.25 |
| C9 | — | not changed (open with Louis) | views |
| C10 | — | service path written | slide |

Rows filled by the session from the mechanical engineer's hand-back of draft 0.8 (its paths don't reach this folder).
