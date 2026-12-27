# Bench run: the screw test piece printed in Fil-X ASA, 2026-12-27

A first try of steel screws that cut their own thread in ASA, on [the screw test piece](../../screw-test-piece/README.md). Two of its five rows were tried, B and D, each in the hole as the housing draws it. Both held. Neither has met all of the page's own marks yet, so the run is Inconclusive.

**The writer of this record saw none of the tries.** The results came by word and by photo, passed on through others. The writer looked at one photo of the print; what the photos of the screws show is as told.

## Run

| Field | Value |
| --- | --- |
| Plan step | none, test print S10 of [the housing](../../housing.md) |
| Date | 27 December 2026; the hours are not recorded |
| Printed and tried by | the user |

## Unit

| Field | Value |
| --- | --- |
| Pieces | `screw_test_piece.stl` (SHA-256 starts `5c42dbc8`) and `screw_test_strip.stl` (starts `7258a9f2`), draft 0.1, both on one plate, as saved |
| Printer | Flashforge Adventurer 5M Pro, 0.4 mm nozzle, textured plate |
| Filament | Fil-X ASA, black, 1.75 mm. Whether it was dried before the print is not known |
| Settings in the print file made for it | nozzle 260 °C, bed 105 °C, flow limit 9 mm³/s, fans 10 to 20 per cent and off for the first 2 layers, 0.2 mm layers, 3 walls, 20 per cent infill, 5 mm outer brim, no supports |
| Sliced | 23 min 9 s, 5.33 g |
| Settings the printer really used | **not recorded.** The slicer was seen that day to put its own profile back after signing in: bed 60 °C, flow limit 18, two fans at 80. No note says that the sliced file of this print was read before it was printed |
| Screws | M2.5 x 8 and M2.5 x 6, black, a cross in a low round head, from an assortment box. The lengths are by name, not measured. The head is about 5 mm wide, a rough estimate from a photo, at about three quarters of the post's width. Its height is not measured |
| Real radar our driver ran over | none |

## Instruments

None. Nothing was measured. The screws were turned by hand, and the strip was pulled and twisted by hand.

## Cases

| Case | Tried | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| P1 | the print's look, on one photo | straight edges, no split layer, no lifted corner, no strings | as expected. The tops with letters are rough, which is normal for such small faces | `what-was-told.md` | Passed |
| P2 | row E's three holes against the light | light through all three | no result known. On the photo the narrowest hole, in column -, couldn't be made out | none | Inconclusive |
| P3 | a thumb's push sideways on row C's post in column - | it stays firm | no result known | none | Inconclusive |
| B1 | row B, hole 0, the x 8 through the strip's step B | it goes in by hand, and the strip stays put when pulled and twisted | it went in well, and the strip stayed put | `what-was-told.md` | Passed |
| B2 | the same screw, three times in all | it gets firm again each time | in and out twice more and still tight, as understood from a short yes | `what-was-told.md` | Inconclusive |
| B3 | the plastic round the hole | no crack, no white line | nothing odd on a photo, which can't show a hairline crack. No close look yet | `what-was-told.md` | Inconclusive |
| D1 | row D, hole 0, the x 6 through the strip's step AD | it goes in by hand, and the strip stays put when pulled and twisted | the head sat flat on the strip and the strip stayed put, "a good fit". Before that the screw had been partly in once without the strip | `what-was-told.md` | Passed |
| D2 | the same screw, three times in all | it gets firm again each time | in and out only once | none | Not run |
| D3 | the plastic round the hole | no crack, no white line | nothing odd on a photo, which can't show a hairline crack. No close look yet | `what-was-told.md` | Inconclusive |
| C1 | row C | all the page's marks | not tried | none | Not run |
| A1 | row A | all the page's marks, ten times | not tried | none | Not run |
| E1 | row E | all the page's marks | not tried; there are no M2 screws yet | none | Not run |
| N1 | the - and + holes | wanted only where 0 isn't right | not tried | none | Not run |

## What it decides

| What | May it go on? |
| --- | --- |
| Printing the camera's carrier and its cover | yes, after B1 and D1 |
| A screw in the real parts | not before row D's screw has been in and out twice more, and the plastic round B and D has been looked at closely |
| Closing the ball | not before row C is good |

## Not measured

- No size: not the holes as printed, nor the screws' length, nor their heads.
- How hard the screws were turned.
- Heat, and months of holding. One day says nothing about either.
- Any other screw, filament or print setting. The result counts for this kind of screw and this print, and what the printer was really set to isn't proven.

Draft 0.1 is the revision to try again for every case above that isn't Passed.

[Bench index](../README.md) · Related: [the screw test piece](../../screw-test-piece/README.md), [what was told](what-was-told.md), [twin differences](twin-differences.md)
