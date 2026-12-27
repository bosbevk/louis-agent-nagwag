# Bench run: the working camera in the front half, on its stand, 2026-12-27

The Eye's own working camera was built into the printed front half, with its ribbon, and the half stands on [the camera's stand](../../camera-stand/README.md). Ten photos were taken, and turned by 180 degrees the picture is upright with no edge of the housing's face in it. The heat with a closed back, the ribbon's pull and the screws are open, so the run is Inconclusive.

**The writer of this record saw nothing.** Everything came by word, passed on through others. No photo or log is kept here.

## Run

| Field | Value |
| --- | --- |
| Plan step | none, by hand. The first set of [the camera's housing guide](../../guides/put-the-camera-in-its-housing.md) |
| Repository commit under test | none reported: the photos were taken by the Pi's own programs |
| Date | 27 December 2026; the hours are left out |
| Clock reference | not recorded |
| Start (UTC) | left out |
| End (UTC) | left out |
| Operator | the user built it in. Who ran the programs is not recorded |
| Earlier runs of these pieces | [the front half and a broken camera's fit](../2026-12-27-front-half-and-camera-fit/README.md) and [the stand](../2026-12-27-camera-stand-and-holders/README.md), both of the same day |
| What the earlier runs asked for first | the first of them put the working camera after its cases K3, C3, C5 and R1 and a close look round the screw test piece's holes B and D. Whether those were looked at before this was not told |

## Unit

| Field | Value |
| --- | --- |
| Camera | the Eye's own working Camera Module 3, standard lens (imx708), by the records of [24 December](../2026-12-24-camera-pir-radar/README.md) and [the lens run](../2026-12-27-lens-places-and-camera-openings/README.md). Not read again in this run |
| Front half and stand | the printed front half, and the stand in PETG. Their files and settings are in the two earlier records |
| Cover and screws | not known: whether the camera's cover is on with its two screws, and how the four screws went in |
| Ribbon | in, in a loose loop, not taped yet. Its length and kind are not recorded |
| Back of the ball | open |
| OS, firmware and programs | not recorded |
| How it was started | the Pi's own programs; the exact commands are not recorded |
| What proves what ran | only what was told |
| Wiring revision | not recorded |
| Real radar our driver ran over | none |

How the PIR and the radar were asked was not told. The row above says `none` because no run of a driver of ours was reported.

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| The camera chip's and the Pi's own temperature readings; how they were read is not recorded | not calibrated, no outside thermometer | heat |
| The camera's own focus reading | not calibrated | the lens place, in dioptres |

## Cases

| Case | Tried | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| W1 | the camera and its ribbon in the front half, on the stand | it stands upright with the ribbon in | it stands upright, the ribbon in a loose loop | `what-was-told.md` | Passed |
| W2 | the picture, turned by 180 degrees | upright, and no edge of the housing's face in it | upright, and no edge shows | `what-was-told.md` | Passed |
| W3 | ten single photos in a row, 2304 by 1296 out of the full-size mode | the autofocus finds the subject each time | it did each time, 3.1 to 3.5 dioptres, on a box about 30 cm away | `what-was-told.md` | Passed |
| W4 | the heat over those ten, the back open | no mark was set beforehand | the camera's chip from 34 to 43 °C, the Pi from 40.8 to 41.9 °C | `what-was-told.md` | Inconclusive |
| W5 | the PIR and the radar after the move | both answer | both answer. No more was told | `what-was-told.md` | Inconclusive |
| S7 | the half with a ribbon pulling or pushing at it | it stays where it is | not tried. The ribbon's loose loop was looked at, which measures no pull | none | Not run |

W4 is not a heat test. It says nothing of a closed back, a warm room or a long run. [The housing's heat sums](../../housing.md#how-heat-builds-up) and [the open-bench run](../2026-12-26-camera-heat-open-bench/README.md) stand as they were. That run kept the camera open, so its figures aren't compared with these.

## Not measured

- No size, no gap and no screw.
- The ribbon's pull or push on the half.
- The room's temperature, the heat with the back closed, and how long the ten photos took.
- Whether the cover and its two screws are on, and how the four screws went in.
- The distance to the box, which is an estimate.
- What the PIR and the radar answered.
- The camera in the dark, and at other distances.

[Bench index](../README.md) · Related: [what was told](what-was-told.md), [twin differences](twin-differences.md), [the camera's stand](../../camera-stand/README.md), [the housing](../../housing.md)
