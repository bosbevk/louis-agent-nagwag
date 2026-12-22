# Draft 0.10 of the pipe: the tables for the mechanical review

These are the tables that go with the hand-back for draft 0.10. The rows 0.10 changed are marked "0.10". Every number here is read from the model (`pipe.scad`),
from the checker's run on its final source (`checks-final.txt`, which carries the source's SHA-256 and the checker's
hash at its top) or from a named source. None of it is a measurement. A check run on the model shows only that the
model is consistent with itself. It does not prove that a printed part fits: the test prints S1 to S9 do that.

## G1: the tolerances

I still assume a printer error, PE, of 0.15 mm on any printed width or diameter, plus or minus, until test print S1
measures it. So each radial gap below moves by up to 0.15 either way. The rows changed in 0.9 are marked.

| Fit | Gap as drawn | With PE | Note |
|---|---|---|---|
| Hub in the plate's bearing | 0.2 radial | 0.05 to 0.35 | |
| Hub gear on the hub's flats, then screwed | 0.2 | 0.05 to 0.35 | |
| Hub gear resting on the plate's boss (0.9, N5) | 0, a thrust face | — | the turning end hangs from it; the gear's teeth then clear the pinion's horn plate by 0.6 axially (horn plate thickness MEASURE) |
| Pins in the ball's poles | 0.2 to 0.28 | 0.05 to 0.43 | |
| Pins in the arms | 0.2 | 0.05 to 0.35 | |
| Pin flanges in their pockets (0.9, N6: pockets 1.5 shallower, flanges 1.5 proud) | 0.2 | 0.05 to 0.35 | |
| Collar band before the clamp closes | 0.1 | -0.05 to 0.25 | |
| Collar clamp, open to shut (0.9, N1) | 0.8 closing | — | the screw's tip still 1.4 short of its hole's end when shut |
| Cap spigot | 0.2 | 0.05 to 0.35 | |
| Half-lap seam | 0.3 radial and at the ends | 0.15 to 0.45 | lips 1.05 thick (N12, left to S1) |
| Skirt to the shells' bottom ring | 0.89 | 0.74 to 1.04 | |
| Felt on the skirt against the ring's lip (0.9, N11; two 1 mm layers; 0.10, P1 and P2: inner layer cut 300.3, outer 306.6, joints at the front and the back) | 0.5 squeeze | 0.15 to 0.85, before N11b | N11b: the plate's radial play (up to about 0.23), the seam's 0.3 lap, the felt's spread and its set under load are not in this range; S3 measures the squeeze round the ring and the felt after a week squeezed. the skirt's off-centre travel, 0.2 of play and 0.15 of PE, comes off the squeeze on one side and adds on the other; one layer's thickness is MEASURE, and the lip's radius RB = 47.8 + 2 x layer - 0.5 is set from it, so the felt's own tolerance drops out once it is measured |
| Body probe's board in its clip on the plate (0.10, P3: a grooved post at its inner edge, and a silicone dab) | 0.2 each side, 0.4 at the groove's floor | 0.05 to 0.35 | a slot 2 wide for a 1.6 board, open at its outer end; the board stands 1.0 clear of the shells' groove ring |
| Body probe's lead past the turning parts | over 6 | — | to the pinion, the motor and the hub gear at rest; the turning sweep is in checks-probe-felt.txt |
| Mute bush: 6.8 hole for 6.35 (or 6) | 0.225 | 0.075 to 0.375 | |
| PIR dome in its hole, then a silicone bead | 0.35 | 0.2 to 0.5 | |
| Radar board in its slot, then silicone | 0.2 | 0.05 to 0.35 | |
| Radar board to the window, ends to middle (0.9, N9) | 12.4 ± 0.58 from the 1.5° lean | 12.4 ± 0.93 with 0.2 of slot play and PE | the manual allows ± 1.2; at 2° it would be ± 1.12, at 3° ± 1.50 |
| Brass inserts: 3.2 hole for a 3.5 knurl | 0.15 interference | 0.075 to 0.225 | S7 |
| TPU gland (soft, 0.9 N14 d) | 0.1 press | soft | its bores 0.2 under each measured lead |
| Seam and cap plugs, in silicone | 0.05 | — | |
| Drain mesh patches, in silicone (0.9, N2; 0.10, P9: 12 x 4.5 over slots 7 x 3) | on the cup's wall | — | P9 stays open for the screen's hole size and a pour test on S3 or the hood |
| Turning stand's recess for the plate (0.10, N8b) | 0.1 radial (r 58.3 for the plate's 58.2), as in the shells | -0.05 to 0.25 | |
| Board trays sliding out | 0.5 | — | |

## G2: how each piece lies on the bed, and what holds it up

All the printed pieces are ASA unless a row names another material. The ASA figures are from Prusa's page,
https://help.prusa3d.com/article/asa_1809, read on 22 December 2026: nozzle 260 °C, bed 105 °C for the first layer and
110 °C after, good to about 93 °C, "suitable for outdoor use, due to its high UV light and temperature resistance", and
it warps, so it needs an enclosure and no drafts. That page says nothing about supports, and I have no slicer, so
every "no supports" below is my judgement from the shapes, not a sliced result.

The checker now tests each piece against a bed of 220 by 220 and an assumed 250 mm of height in all three directions
(N14 e). The 250 is an assumption: the printer's real height is not recorded anywhere I can read.

| Piece | Lies on | Supports |
|---|---|---|
| Front and back shells | standing, 202 tall, seam faces vertical | under the horizontal posts, up to 39 long; the speaker slots' 30° roofs bridge (S8) |
| Cap | its top | none |
| Turning end (hood) | its top ring | in the pin bores and the side caps' pockets (S6) |
| Turning plate | flat, the boss up | none; the boss is now 1.6 mm taller (N5) |
| Hub gear | the boss's bottom face, which is now the thrust face | tree supports under the tooth ring, faces cleaned after (S4); the two screw pads print as short horizontal cylinders and need a touch of support |
| Pinion | its horn plate | none |
| Pins | the flange | none |
| Side caps | the inside face | none |
| Front collar | flat | none |
| Back collar | the wall face | the upper arm's band from the plate; the back ears are now 8 deep (N1), still flat to the bed |
| Trays, Pi bracket, mute plate | flat | none |
| Radar holder | the crossbar's back face | none; the box now leans 1.5° |
| Speaker holder | the front face | none |
| Gland | flat, in TPU | none |
| Radar's bench stand | standing on its foot, so the coupon's layers run as the shell's window does | none |
| Ball's bench stand (0.9, N7) | its base | none; the arms are solid now, with the sphere cut out |
| Turning bench stand (0.10: 183 tall with its tie post) | its legs' ring | under the ring whichever way it lies; the tie post stands straight up from the ring, so it needs none; still not split |

The other outdoor materials: TPU for the gland (its UV life unverified), sticky acrylic felt, about 1 mm, in two layers (Takealot's roll; no 2 mm felt is in local stock), closed-cell foam for the microphone seals, neutral-cure silicone,
stainless steel mesh from a splatter screen for the speaker and now for the four drains (grade unverified), brass
inserts M2.5 x 4, 3.5 across, stainless 304 screws, and copper tape for the radar's shield (three 10 mm strips
overlapped to 22 by 50, the electronics engineer's pick).

## G3: each part, its holder, its spot and its bench holder

| Part | Holder | Spot in the pipe | Bench holder |
|---|---|---|---|
| Pi stack, the sensors' board on 11 mm standoffs (`SO_H`, MEASURE the 40-pin socket) | Pi bracket | back shell, z 128 to 176 | bench_pi |
| Light board 90 x 74 | light tray | back shell, z 203 to 253 | bench_board_light |
| Power board 80 x 60 | power tray | z 193 to 267 | bench_board_power |
| LD2450 15 x 44, with its copper tape behind | radar holder | behind the flat, z 124 to 168 | bench_radar, the S5 coupon |
| HC-SR501 32 x 24 | PIR holder | z 100 | bench_pir |
| Speaker 100 x 45 x 21 | speaker holder | z 186 to 250 | its own holder stands on the bench |
| Mute switch | mute plate | z 219, lever to the wall (N15, Louis's call) | its own plate |
| Turning motor and gears | plate | z 86 to 125 | bench_turn, its plate recess r 58.3 as in the shells (0.10, N8b) and a tie post for the probe's lead (0.10, P5); its felt lip now 0.6 tall at r 49.3 as in the shells (N8) |
| Ball: camera, LED, thermal sensor, nodding motor, joint board | — | — | bench_yoke, both pins and flanges, each screw in 3.3 of plastic (N7) |
| Body's DS18B20 on its 12 x 10 board, by the turning motor (in the design since 22 December) | a clip printed with the plate | 50 degrees, r 47 to 57, z 93 to 105; its lead tied at the back shell's tie point (88 degrees, z 109) and plugged into a 3-way socket at the sensors' board's lower edge | bench_turn, with the plate |

Every bench holder is one solid and fits the bed. None has been checked against the part it holds.

## The MG90S in place of the SER0047 (Louis's bench motors, 0.10)

Read on 22 December 2026: TowerPro's own page, https://www.towerpro.com.tw/product/mg90s-3/ , and Takealot's listing,
https://www.takealot.com/x/PLID100767250 (MG90S, 180°, in stock CPT and DBN, three plastic arms and screws, 30 cm
lead, nothing said of a position wire). TowerPro's drawing table gives A 32.5, B 22.8, C 28.4, D 12.4, E 32.1 and
F 18.5 without saying which letter is which; the letters below are my reading of the usual servo drawing, unconfirmed.

| Size | SER0047 as drawn | MG90S, sourced | What it means for the holders |
|---|---|---|---|
| Case length | 22.9 | 22.8 (B, and Takealot) | fits the plate's 23.5 pocket |
| Case width | 12.2 | 12.2 (Takealot) or 12.4 (D) | fits the 12.8 pocket either way, 0.2 a side at the wider |
| Case height | 28.5 | 28.5 (Takealot) or 28.4 (C) | the same within 0.1 |
| Ears' span | 33.4 | 32.5 (A, if A is the span) | shorter, so it fits; the ears' posts are under the holes, not the ends |
| Ears' underside from the base | 18.3 | 18.5 (F, if F is that height) | sits 0.2 higher on its posts: the pinion's mesh height moves 0.2, inside the hub teeth's 0.6 axial gap |
| Ear holes' spacing, and the shaft's place between them | 28, the shaft 8.6 from one hole | not given | **MEASURE before S4.** The ear posts set where the shaft is, and the shaft sets the gears' 33.9 centres: 0.3 off changes the backlash. If they differ, the two 1.7 pilots move in the plate, nothing else |
| Output and horn | round horn 20 across, two screws at 6.5 into the pinion | three plastic arms; spline not given | **the pinion's underside recess (20.8 round) is for the round horn:** with the MG90S it needs the shape of the arm used, measured. Until then S4 can't be printed for the MG90S |
| Stall torque | the 13.8 N at the stop came from the SER0047 | 2.0 kg·cm at 4.8 V, 2.8 at 6 V (Takealot); 1.8 and 2.2 (TowerPro) | higher than the figure 0.9's 13.8 N came from; I did not redo the stop-load sum for it, so the load on the stop posts is UNVERIFIED for the MG90S, and their creep is for S4 |
| Position wire | the brief says the SER0047 had one | none | electronics and software: no angle reading, so the turn is known only from what was asked |
| Temperature | 48 °C rule in the body | TowerPro: 0 to 55 °C | the 48 °C rule still sits under it |

The ball's nodding motor sits in draft 0.6's ball, which I read and don't redraw here: its holder hasn't been checked
against the MG90S.

## Fasteners

South African stock, PiShop, read on 22 December 2026: cheese-head slotted M2.5 stainless 304, minimum order 10 of
each: x 6 R0.90 (524 in stock), x 8 R0.81 (939), x 10 R0.81 (944), x 20 R1.10 (548). These are a proposal, never an
order.

The checker now follows each screw in its tightened state as well as open, and reports how much plastic stands
behind each hole's end before the next cavity (N14 c). The numbers below are from `checks-final.txt`.

| Joint | Screw | What holds it | Hole past the tip | Shut | Wall behind the hole's end (0.10: on the axis and at the end face's edge) | Driver |
|---|---|---|---|---|---|---|
| Seam x4 | M2.5 x 10 | insert 4.0 | 0.6 | — | 1.4 | pipe off the wall, plug out; meets the wall at 86.5 |
| Cap x3 | M2.5 x 20 | insert 4.5 | 1.6 | — | 4.4 | from above, plug out |
| Collar clamp x2 (N1) | M2.5 x 8 | insert 3.5 | 2.2 open | 1.4 with the 0.8 closed | 1.8 | from the front |
| Wall x6 | 4 x 30 in 6 mm plugs | 4.5 plastic, the rest in the wall | into the wall | — | — | back collar alone on the wall |
| Pin flange x4 (N6, 0.10 N6b) | M2.5 x 6 | insert 3.3 | 0.9 to 1.0 | — | 1.5 on the axis, 1.3 at the end face's edge, to the ball's room | side caps off |
| Hub gear x2 (N4) | M2.5 x 8, own thread | 3.5 in a 2.2 pilot | 0.5 | — | 1.1 to the cable bore | front shell off |
| Radar holder x2 | M2.5 x 6 | insert 2.8 | 1.8 | — | over 10 | front shell apart |
| PIR holder x2 | M2.5 x 6 | insert 3.0 | 1.6 | — | 7.4 | front shell apart |
| Speaker x4 | M2.5 x 6 | insert 3.8 | 0.8 | — | 7.5 | front shell apart |
| Light tray x4 | M2.5 x 6 | insert 3.5 | 1.0 | — | 8.7 | parts in front off first |
| Power tray, Pi bracket, x4 each | M2.5 x 6 | insert 3.5 | 1.0 | — | over 10 | parts in front off first |

Every shank passes its clearance holes, every head is clear of its neighbours and every driver reaches its head. The
checker samples eight points round each screw at three radii, so it reads the hole's walls, not only its centreline;
it is still a sampled model, not a fit.

Not in the table: the Pi stack's brass standoffs (M2.5 male-female, the height `SO_H` waiting on the socket's
measured height), the PIR board on M2 x 6 into 1.7 pilots (stock not checked), the servos' own screws (MEASURE),
and the ball's stand's four M2.5 x 6, which cut their own thread through 3.3 mm with 0.5 to spare and 1.9 of wall to
the ball's room (worked out by hand: the stand isn't in the fastener echo).

Totals for the pipe: 24 of M2.5 x 6, 4 of x 8, 4 of x 10 and 3 of x 20, with 33 inserts, as in 0.8. The bench stand
adds 4 of x 6.

## The service path (0.10: P4, P6 and the probe's lead in order)

1. Take the pipe off the wall. The seam screws' driver would meet the wall 86.5 mm out, so it comes down first.
2. Take the front shell off. The speaker, the radar and the PIR come out with it, toward the inside.
3. From the front, take out the light tray, then the power tray.
4. P6: take out the Pi bracket's four screws and slide the bracket about 20 mm forward. The motor probe's plug on the
   sensors' board's lower edge then has about 30 mm behind it instead of 10.45, enough to pull it back the 6 mm it
   needs. Unplug it, then take the bracket out. The lead stays tied to the back shell.
5. P4: slide the plate, motor, gears and turning end about 40 mm forward together (the same free path as step 6). The
   probe's plug, behind the motor's case at rest, is then clear of the back shell, and the lead's slack (about 85 mm)
   covers the extra 28 mm to the tie. Unplug it with a finger on the board's top edge (P3).
6. Take out the two hub gear screws, from their pads at r 17.5, and lift the gear off its boss. The turning end then
   drops out of the plate and the back shell's ring with its felt (P2).
7. Take off the side caps, then the pin flanges, and take the pins out.
8. The ball leaves by the quarter turn. Straight down it is blocked, as in 0.7 to 0.9.
9. The cap comes up once its three plugs and screws are out.
10. The drain mesh patches stay in the cup, and are cleaned from inside the cup once the ball is out.
11. Putting it back starts with the back collar on the wall. The felt's joints go front (inner layer) and back
    (outer layer). S3 looks for peeling after five assemblies.
12. The mute switch, at about 2.83 m, needs a ladder.

**How the probe's lead is tied (P5).** One 100 x 2.5 cable tie goes through the tie point's tunnel (the back shell's
block in the housing, the post on the turning stand on the bench). The lead's slack is folded once into a flat loop
about 40 mm long, laid along the wall toward the back (toward the sensors' board, away from the pinion at 45°), and the
tie closes round the lead and both legs of the loop together. The loop isn't drawn. Tied this way it lies between the tie at 88° and about 110°, the reviewer's "about 22 tied" from
the pinion; drawn, the lead itself is more than 6 mm from every moving part.

What the checker slid out (checks-final.txt, on 252cd225…, whose only differences from the final source are comments and
the PIR holder's label: runs/252cd225d8f2da35.scad keeps it): every step is free except the ball straight down, blocked
as before (0.56 into the turning end at 15 mm); by the quarter turn it leaves with 1.71 to spare. The turning end now
drops out with its felt past the back shell's ring (P2), the felt squeezed up to 0.50 on the way and nothing else nearer
than 0.20. The Pi bracket and the plate slide out free; the partial slides of steps 4 and 5 lie on those same free paths.
The drain patches go with the turning end; the lead was not slid, since it stays tied.
