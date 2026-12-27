# Bench run: the camera's stand, the Pi's bracket and the PIR's holder, printed, 2026-12-27

Three prints. [The camera's stand](../../camera-stand/README.md) and its loose stop came out whole in PETG, and the ball's front half stands in them. The Pi's bracket and the PIR's holder, which had fitted in PLA, came out whole in ASA. A PIR was screwed to its holder the wrong way round, and stays so as a trial piece. No size was measured and several cases are open, so the run is Inconclusive.

**The writer of this record held none of the pieces and saw none of the photos.** Everything came by word, passed on through others, who looked at the photos. The photos aren't kept here. A photo shows that a piece is whole; it proves no size and no fit.

## Run

| Field | Value |
| --- | --- |
| Plan step | none, by hand. The stand belongs to the first set of [the camera's housing guide](../../guides/put-the-camera-in-its-housing.md) |
| Date | 27 December 2026; the hours are left out |
| Printed and fitted by | the user |
| Earlier prints of the same files | the [bracket](../2026-12-22-pi-bracket-and-stand-pla/README.md) and the [holder](../2026-12-22-pir-holder-pla/README.md), both in PLA. The stand had none |

## Unit

| Field | Value |
| --- | --- |
| Stand | `camera-stand/cut/camera_stand.stl`, SHA-256 starts `0c71df3e`, draft 0.1 |
| Stop | `camera-stand/cut/camera_stop.stl`, starts `af6dcadb`, draft 0.1, on one plate with the stand |
| Pi's bracket | `no-insert/pi_bracket-no-insert.stl`, starts `74add900` |
| PIR's holder | `cut/pir_holder.stl`, starts `53ff916a`, on one plate with the bracket |
| The shapes in the print files | the same as these four exports, compared triangle by triangle for the stand and the stop, and by the triangles' edge lengths and the volume for the other two, which are turned on their plate |
| Printer | Flashforge Adventurer 5M Pro, 0.4 mm nozzle, textured plate |
| Filament, stand and stop | PETG without a name on its roll, whose label gives 220 to 255 °C for the nozzle and 50 to 80 °C for the bed. Whether it was dried is not known |
| Settings, stand and stop | nozzle 245 °C, bed 80 °C for the first layer and then 75, flow limit 8 mm³/s, flow ratio 1, fans 40 to 90 per cent and off for the first 3 layers, 0.2 mm layers, 3 walls, 20 per cent infill, no brim, no supports |
| Filament, bracket and holder | Fil-X ASA. Whether it was dried is not known |
| Settings, bracket and holder | nozzle 260 °C and bed 105 °C in all layers, flow limit 9 mm³/s, flow ratio 0.98, fans 10 to 20 per cent and off for the first 2 layers, at least 5 s a layer, 0.2 mm layers, 3 walls, 20 per cent infill, 5 mm outer brim, no supports |
| Where the settings come from | the print files. The printer's own values were not read |
| Sliced, stand and stop | 1 h 53 min 34 s, 53.79 g |
| Sliced, bracket and holder | 21 min 24 s, 6.13 g |
| What stood in the stand | [the front half of the same day](../2026-12-27-front-half-and-camera-fit/README.md), with the broken camera in it and no ribbon |
| PIR | a second, new HC-SR501, not the one of the earlier runs. It had no power |
| The PIR's screws | two small black ones with a cross, kind and length unknown, heads about 3.2 mm by photo. They slid through the board's holes, told by the person who fitted them. The seller's page gives those holes as 2 mm, so by that the screws aren't M2.5. Not measured |
| Real radar our driver ran over | none |

## Instruments

None. Flatness was judged by hand and eye, the screws were turned by hand, and the half was pushed by hand.

## Cases

| Case | Tried | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| S1 | the stand's and the stop's look | whole and straight | whole and straight on the photos, with a few thin hairs on the rails' tips | `what-was-told.md` | Passed |
| S2 | the stop into its slot | it goes in by hand | it went in by hand | `what-was-told.md` | Passed |
| S3 | the stop's way round | whoever puts it in can see which way it goes | it went in the wrong way round first. It fits both ways, and nothing on it shows which is right. It was turned after a comparison with a render | `what-was-told.md` | Failed |
| S4 | the front half, with the broken camera, into the stand | down behind the lip, upright | down behind the lip and upright. It looks level | `what-was-told.md` | Passed |
| S5 | the closing post in the stop's side fork | down in the fork, on the right seen from the back | down in it, on the right, on a photo from the back | `what-was-told.md` | Passed |
| S6 | a push at the half's side, by hand | it doesn't rock | quite firm | `what-was-told.md` | Passed |
| S7 | the half with a ribbon pulling at it | it stays where it is | not tried, no ribbon was in | none | Not run |
| B1 | the bracket's look, from above and below | four posts whole and upright, holes open, no split | as expected on the photos. Each post has a ring round it about a third of the way up | `what-was-told.md` | Passed |
| B2 | the bracket's flatness | flat | flat, by hand and eye | `what-was-told.md` | Passed |
| B3 | the bracket's sizes, its screws and the Pi's standoffs | they fit | not tried | none | Not run |
| P1 | the holder's look, from above and below | frame and both blocks whole, four holes open | as expected on the photos. A thin pale rim runs along its bed edge, likely what is left of the brim | `what-was-told.md` | Passed |
| P2 | the holder's flatness | flat | flat, by hand and eye | `what-was-told.md` | Passed |
| P3 | the two inner holes, 28.4 mm apart, against the board | both screws go through the board and into the holder | both went in, so the spacing is right in ASA, for these screws | `what-was-told.md` | Passed |
| P4 | the plastic round the two screws | no crack | none seen on a photo, which can't show a hairline crack | `what-was-told.md` | Inconclusive |
| P5 | the holder the right way round on the board | its flat side on the board, its blocks up beside the dome | the other way round: the board lies on the blocks' rough ends | `what-was-told.md` | Failed |
| P6 | the screws the design asks for | they grip and don't crack the blocks | not tried. The design's M2 x 6 has a head too wide for this board, and the right screw isn't chosen | none | Not run |

## What the PIR's way round means

By the drawing the board now sits 2.4 mm too far back. In the pipe its plug would be in the turning gear's way, and the dome would come 2.2 mm out of the front instead of 4.6. So this holder doesn't go into the pipe as it is.

**It is never powered like this.** By photo, good to about 0.4 mm, one screw's head is about 0.6 mm from the regulator's metal tab, and the other may lie on a track. Neither is measured. It stays as it is, both screws in, as a trial piece.

## What it decides

| What | May it go on? |
| --- | --- |
| Using this stand for the front half | yes, indoors, with the stop's side fork on the right as seen from the back. The ribbon's pull (S7) is the next thing to see |
| The next draft of the stop | it gets [a shape that is right either way round](../../camera-stand/README.md#for-the-next-draft). Nothing is printed again for it now |
| The Eye's PIR | the first HC-SR501 does the work |
| A new PIR holder | when the pipe's front is built, and after the right screws are chosen: a head of 3.3 mm at most in bare metal |
| The bracket in the pipe | not before B3. No standoff goes into its posts before row C of [the screw test piece](../2026-12-27-screw-test-piece-fil-x/README.md) is tried |

## Not measured

- No size: no hole, no wall, no gap, no screw, and no flatness with an instrument.
- How level the half stands. It looks level on a photo.
- A push at the half from the front or the back. Only the side was told.
- How hard the PIR's screws were turned, and how well they grip.
- A working camera in the stand, its picture and its heat. Added later: one has stood in it since, in [a run of its own](../2026-12-27-camera-in-the-front-half/README.md); its heat with a closed back stays open.
- The printer's own values during both prints.

Draft 0.1 of the stand is the revision to try again for S7. The next draft of the stop needs S2 to S6 again, each way round.

[Bench index](../README.md) · Related: [what was told](what-was-told.md), [twin differences](twin-differences.md), [the camera's stand](../../camera-stand/README.md), [the housing](../../housing.md)
