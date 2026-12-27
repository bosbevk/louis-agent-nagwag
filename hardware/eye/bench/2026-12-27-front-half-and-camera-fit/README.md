# Bench run: the ball's front half, the camera's carrier and its cover, printed and fitted, 2026-12-27

The first pieces of the ball printed in ASA, and a first fit of a camera in them. All three pieces came out whole, and a broken camera went into the carrier, under the cover and into the front half with its four screws. Several checks are still open, so the run is Inconclusive.

**The writer of this record held none of the pieces.** What was done came by word, passed on through others. The writer looked at the photos, which aren't kept here. Nothing was measured with a tool.

## Run

| Field | Value |
| --- | --- |
| Plan step | none, the first set of [the camera's housing guide](../../guides/put-the-camera-in-its-housing.md) |
| Date | 27 December 2026; the hours are left out |
| Printed and fitted by | the user |
| The try before it | [the screw test piece](../2026-12-27-screw-test-piece-fil-x/README.md) of the same day, rows B and D. Row D's screw has been in and out twice more and still gets firm each time; whether that was before this fit isn't known. Nothing was reported on cracks or white lines round either hole |

## Unit

| Field | Value |
| --- | --- |
| Front half | `no-insert/ball_front-no-insert.stl`, SHA-256 starts `c7f430d6` |
| Carrier | `no-insert/ball_camera_carrier-no-insert.stl`, starts `59a3f180`, with the 20.4 mm notch |
| Cover | `b7/cam_cover.stl`, starts `2ceb3a9b`, on one plate with the carrier |
| Printer | Flashforge Adventurer 5M Pro, 0.4 mm nozzle, textured plate |
| Filament | Fil-X ASA, black. Whether it was dried is not known |
| Settings, all three | nozzle 260 °C and bed 105 °C in all layers, flow limit 9 mm³/s, flow ratio 0.98, fans 10 to 20 per cent and off for the first 2 layers, 0.2 mm layers, 3 walls, 20 per cent infill, 5 mm outer brim |
| Supports | front half: in the two window recesses, blocked at the drain hole. Carrier: in its pocket and notch |
| Where the settings come from | the sliced files. The printer's screen was read only while the front half printed: nozzle 260 °C, bed 105 °C |
| Sliced, front half | 1 h 28 min, 41.18 g. Added later: that time is from an older slice. The Fil-X file slices to 1 h 45 min 52 s, with the same weight |
| Sliced, carrier and cover | 12 min 49 s, 3.52 g |
| Camera | the broken one, by our records the Camera Module 3 NoIR Wide. On the maker's drawings its board is the standard one's size and its lens stands 1.32 mm further out. It had no power and no ribbon |
| Screws | two M2.5 x 6 in the cover and two M2.5 x 8 in the carrier's ears, black, a cross in a low round head. The lengths are as the user was told to take them; nobody else read them |
| Real radar our driver ran over | none |

## Instruments

None. The screws were turned by hand. The one number below was counted in dots on a photo.

## Cases

| Case | Tried | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| F1 | the front half's look | whole, no split layer, posts and tube complete | as expected on the photos, from behind and from the front. The brim is off and the edge looks clean | `what-was-told.md` | Passed |
| F2 | the ledges in the two window recesses | clean and flat | small light spots on both, which look like stubs and threads of support. No window was laid in | `what-was-told.md` | Inconclusive |
| F3 | the drain hole | open right through | lines can be seen in it on a photo. Whether it is open isn't known | `what-was-told.md` | Inconclusive |
| K1 | the carrier's and the cover's look, on the plate | whole, holes open | as expected on one photo | `what-was-told.md` | Passed |
| K2 | the support out of the carrier | out, with the carrier whole | it came out by hand, and the carrier is whole as far as the photos show | `what-was-told.md` | Passed |
| K3 | the pocket's floor and the bridge over the notch | floor flat, bridge straight and whole | not checked | none | Not run |
| C1 | the camera in the carrier | it goes in, lens through the opening, the right way round | it went in, the right way round | `what-was-told.md` | Passed |
| C2 | the cover on it, with two M2.5 x 6 | the cover flat, both heads down | flat on the photos, both heads down | `what-was-told.md` | Passed |
| C3 | the carrier in the front half, with two M2.5 x 8 | the camera's side, ribbon edge up, both heads down | right side and right way up. Both heads look down, but the upper right one may sit a little higher, and nobody has felt under it | `what-was-told.md` | Inconclusive |
| C4 | the lens in its window hole, from the front | in the middle | in the middle sideways, and about 15 of the hole's 333 dots off towards the middle of the photo. The lens lies about 6 mm behind the face by the drawings, so the view alone explains most of that | `what-was-told.md` | Passed |
| C5 | the plastic round the four screws | no crack, no white line | nothing odd on the photos, which can't show a hairline crack. No close look yet | `what-was-told.md` | Inconclusive |
| R1 | a ribbon in the camera's socket and out through the notch | it goes in, the strip closes, it bends freely | not tried. The closed strip lies free in the notch on a photo, without a ribbon | none | Not run |

## What it decides

| What | May it go on? |
| --- | --- |
| The working camera in these pieces | not before K3, C3, C5 and R1 are known, and the plastic round the test piece's holes B and D has been looked at closely |
| A window in either recess | not before the ledge is scraped flat and the window lies in it without rocking |
| The ball outdoors | no. Among other things the drain hole must be open |

Added later: the working camera has been in the front half with its ribbon since, in [a run of its own](../2026-12-27-camera-in-the-front-half/README.md). Of case C5, the user has seen no crack round the four screws since, by eye.

## Not measured

- No size: no hole, no wall, no gap, no screw.
- How hard the screws were turned.
- Anything about a picture. The camera is broken, and its lens is the longer, wider one, so the fit says nothing of what the working camera sees.
- Heat, and months of holding.
- The printer's own values while it printed the carrier and the cover, and flow and fans for all three.
- The stand, which isn't printed yet. Added later: it has been printed since, in [a run of its own](../2026-12-27-camera-stand-and-holders/README.md).

[Bench index](../README.md) · Related: [what was told](what-was-told.md), [twin differences](twin-differences.md), [the housing](../../housing.md)
