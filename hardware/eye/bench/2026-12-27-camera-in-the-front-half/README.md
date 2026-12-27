# Bench run: the working camera in the front half, on its stand, 2026-12-27

The Eye's own working camera was built into the printed front half, with its ribbon, and the half stands on [the camera's stand](../../camera-stand/README.md). Ten photos were taken, and turned by 180 degrees the picture is upright with no edge of the housing's face in it. The PIR and the radar both answered while a person moved about. The heat with a closed back, the ribbon's pull and the screws' length and tightness are open, so the run is Inconclusive.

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
| Operator | the user built it in. Who ran the programs and the script is not recorded |
| Earlier runs of these pieces | [the front half and a broken camera's fit](../2026-12-27-front-half-and-camera-fit/README.md) and [the stand](../2026-12-27-camera-stand-and-holders/README.md), both of the same day |
| What the earlier runs asked for first | the first of them put the working camera after its cases K3, C3, C5 and R1 and a close look round the screw test piece's holes B and D. Of C5, the plastic round the carrier's screws: the user has since seen no crack, by eye. Whether that was looked at before this build, and anything about K3, C3, R1 and holes B and D, was not told |

## Unit

| Field | Value |
| --- | --- |
| Camera | the Eye's own working Camera Module 3, standard lens (imx708), by the records of [24 December](../2026-12-24-camera-pir-radar/README.md) and [the lens run](../2026-12-27-lens-places-and-camera-openings/README.md). Not read again in this run |
| Front half and stand | the printed front half, and the stand in PETG. Their files and settings are in the two earlier records |
| Cover and screws | the cover is on: the flat plate with the square window sits behind the camera's board, below the connector, as in the guide's picture (read from two enlarged phone photos by the one who passed the facts on; the user didn't say it). The same photos show what look like screw heads at the cover's two lower corners and at the carrier's upper ears. No crack round the four screws, by the user's own look by eye; the photos are too coarse to confirm it |
| Ribbon | in, in a loose loop, not taped yet. Its length and kind are not recorded |
| Back of the ball | open |
| PIR and radar | the first HC-SR501 and the LD2410C, wired as before the move: the PIR on GPIO23, the radar's pin on GPIO24 and its reports on the serial port at 256000 baud. Which way each faced is not recorded |
| OS, firmware and programs | the photos by `rpicam-still`, by hand; no versions recorded |
| How it was started | the photos by hand, the exact commands not recorded. The sensors by a small throwaway script on the Pi, not our service or driver, which isn't kept |
| What proves what ran | only what was told |
| Wiring revision | not recorded |
| Real radar our driver ran over | none |

No driver of ours ran over the radar. The script only read and sent nothing: the two pins with `pinctrl` five times a second, and the radar's ordinary reports on the serial port.

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| The camera chip's and the Pi's own temperature readings; how they were read is not recorded | not calibrated, no outside thermometer | heat |
| The camera's own focus reading | not calibrated | the lens place, in dioptres |
| `pinctrl`, five looks a second | not applicable | the level of the PIR's and the radar's pins |
| The LD2410C's own reports | not calibrated, the distances not checked against anything | what the radar said it saw |

## Cases

| Case | Tried | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| W1 | the camera and its ribbon in the front half, on the stand | it stands upright with the ribbon in | it stands upright, the ribbon in a loose loop | `what-was-told.md` | Passed |
| W2 | the picture, turned by 180 degrees | upright, and no edge of the housing's face in it | upright, and no edge shows | `what-was-told.md` | Passed |
| W3 | ten single photos in a row, 2304 by 1296 out of the full-size mode | the autofocus finds the subject each time | it did each time, 3.1 to 3.5 dioptres, on a box about 30 cm away | `what-was-told.md` | Passed |
| W4 | the heat over those ten, the back open | no mark was set beforehand | the camera's chip from 34 to 43 °C, the Pi from 40.8 to 41.9 °C | `what-was-told.md` | Inconclusive |
| W5 | the PIR and the radar after the move, 55 s with a person moving about | both answer | both did. The PIR's pin went high 3 times, in 23 of 270 looks. The radar's pin went high once, in 81 of 270 looks. 550 good reports, 0 bad: 385 none, 9 moving, 118 still, 38 both; distances 32 to 302 cm | `what-was-told.md` | Passed |
| W6 | the same two over the first 40 s, nobody asked to move | no mark was set beforehand | neither pin ever high. 400 good reports, 0 bad, all `none` | `what-was-told.md` | Inconclusive |
| S7 | the half with a ribbon pulling or pushing at it | it stays where it is | not tried. The ribbon's loose loop was looked at, which measures no pull | none | Not run |

W5 shows that the wires survived the move. It proves no reach, no rate of misses and no waking. Which way each sensor faced and the person's real distance weren't recorded. W6 doesn't say whether anyone was in the sensors' view, so it shows nothing about false alarms.

W4 is not a heat test. It says nothing of a closed back, a warm room or a long run. [The housing's heat sums](../../housing.md#how-heat-builds-up) and [the open-bench run](../2026-12-26-camera-heat-open-bench/README.md) stand as they were. That run kept the camera open, so its figures aren't compared with these.

## Not measured

- No size, no gap and no screw.
- The ribbon's pull or push on the half.
- The room's temperature, the heat with the back closed, and how long the ten photos took.
- The four screws' length, how they went in and how tight they are.
- The distance to the box, which is an estimate.
- How far the PIR and the radar reach, how often they miss, whether they would wake anything, which way each faced and how far the person really was.
- A hairline crack round the four screws: only the user's look by eye, which found none.
- The camera in the dark, and at other distances.

[Bench index](../README.md) · Related: [what was told](what-was-told.md), [twin differences](twin-differences.md), [the camera's stand](../../camera-stand/README.md), [the housing](../../housing.md)
