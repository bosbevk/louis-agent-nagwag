# Bench run: lens places and camera openings, 2026-12-27

The real camera, run by the Pi's own programs from hand scripts. Our service wasn't running and no driver of ours was tried, so nothing here proves our software.

## Run

| Field | Value |
| --- | --- |
| Plan step | none, by hand |
| Repository commit under test | none: no code of ours ran |
| Clock reference | the Pi's clock in UTC |
| Start (UTC) | left out |
| End (UTC) | left out |
| Operator | a Claude session by script, with a person beside the Eye |

The times of day were taken out of the logs on purpose; the rest is as it was written.

## Unit

| Field | Value |
| --- | --- |
| Unit | the bench Eye on its stand, not in the housing |
| Camera | the Eye's Camera Module 3 (imx708) |
| Real radar our driver ran over | none |
| OS and firmware | kernel and rpicam-apps version not read in this run |
| Kernel log | `openings.py` saved the kernel's last 400 lines. No line there tells of a failed allocation. It isn't kept here |
| Build and settings | none of ours. `page.py`, `places.py` and six single calls at 100 cm took stills with `rpicam-still`, 2304 by 1296, quality 93. `openings.py` ran `rpicam-vid`, 10 frames a second, with our tuning file |
| How it was started | by hand scripts, not kept in this folder |
| What proves what ran | the lines in `logs/`. Each script refused to start beside a camera program or a process named for Nagwag |
| Wiring revision | not recorded |
| Target | a flat printed box, its distance measured with a tape |

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| Tape measure | not recorded | the box's distance |
| The camera's own metadata | not calibrated | sharpness (`FocusFoM`), lens place, exposure, gain, lux, camera heat |
| The Pi's own thermal reading | not calibrated | the Pi's heat |
| The script's clock | not compared with another | how long each thing took |

## Cases

| Case | Stimulus | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| page-25 | box at 25 cm; a usual photo, a search, then five rounds of lens sent away, moved back with 0.5 s, and at rest with 3 s | middle of moved within 10 % of middle at rest, the least sharp moved no more than 10 % below it; away at 90 % of rest or less, or the run shows nothing | rest 7994, moved 8006 (0 %), least sharp moved 0 %, away 5671 (-29 %). Search 3.89, tape 4.00. Usual place 1.0: 3284. 17 photos in 43 s, about 424 to 434 lux, camera 33 to 45 °C, Pi 45.1 to 46.2 °C, asleep 5.4 s | `logs/page-25.txt` | Passed |
| page-100 | the same at 100 cm, then one photo turned 180 degrees | the same marks | rest 11549, moved 11524 (0 %), least sharp moved -1 %, away 7013 (-39 %). Search 1.01, tape 1.00. Usual 11502. Turned 11737, no mark. 18 photos in 46 s, about 568 to 602 lux, camera 34 to 45 °C, Pi 44.5 to 47.2 °C, asleep 6.0 s | `logs/page-100.txt` | Passed |
| page-300 | the same at 300 cm, about 150 lux | the same marks | rest 5623, moved 5631 (0 %), least sharp moved 0 %, away 3321 (-41 %). Search 0.56, tape 0.33. Usual 5210. 17 photos in 45 s, 30 ms at gain about 2, camera 33 to 44 °C, Pi 45.1 to 46.7 °C, asleep 6.2 s | `logs/page-300.txt` | Passed |
| page-300-raised | the same at 300 cm with the box higher, about 129 lux | the same marks | rest 6084, moved 6102 (0 %), least sharp moved 0 %, away 3138 (-48 %). Search 0.80, tape 0.33. Usual 5728. 17 photos in 45 s, camera 33 to 44 °C, Pi 45.1 to 46.2 °C, asleep 5.8 s | `logs/page-300-raised.txt` | Passed |
| places-300 | box at 300 cm; seven fixed lens places, one photo each, then the same seven backwards | the run measures. Its only mark: the same place twice within 5 % | the same place twice 2 % apart at most. Best 0.33; 0.20, 0.50 and 0.65 within 2 % of it; 0.00 -6 %, 0.80 -7 %, 1.00 -15 %. 14 photos in 44 s, 130 to 131 lux, camera 35 to 45 °C, Pi 45.1 to 47.2 °C, asleep 5.6 s. Passed is for the repeat mark alone; no place passes or fails | `logs/places-300.txt` | Passed |
| places-100 | box at 100 cm; the lens at 1.0, 0.5 and 0.33, one photo each, then the same three backwards | no mark was written before it; it only measures | at most 2.7 % apart. Best of the three 1.00; 0.50 -6 %, 0.33 -11 %. 6 photos, 79 to 81 lux, camera 34 to 40 °C. | `logs/places-100.txt` | Inconclusive |
| openings-bright | five openings of the open camera in the light, asked to end at the first picture's text (1, 3, 5) or after 4 s (2, 4) | each ends with 0 within 3 s of being asked; no failed camera memory; camera under 50 °C; after 4 s, settled by picture 13, its light 0.75 to 1.34 times the last picture's | ended with 0 in 0.21 to 0.26 s. First picture after 0.72 to 0.76 s. Openings 2 and 4: 41 pictures, settled at the ninth. 123 to 131 lux, camera 33 to 37 °C, Pi 44.5 to 45.1 °C, asleep 5.4 to 6.0 s | `logs/openings-bright.txt` | Passed |
| openings-dark | the same in the dark, waiting for the evening | the script's marks, with under 10 lux at each opening's last picture | not run | none | Not run |
| dark | ten photos by our own Eye in the dark, waiting for the evening | no mark read for this record | not run | none | Not run |

## What was found

| Finding | From |
| --- | --- |
| Half a second after a lens move was enough at all three distances | the four page cases |
| The camera's own search missed by 7 % once at 3 m: it chose 0.80 | `page-300-raised`, judged by the places of `places-300`, another run |
| The usual place 1.0 loses 15 % at 3 m against the best place, and is the best of three at 1 m | `places-300`, `places-100` |
| The first picture of an opening has about 70 times less light than a settled one: 881 us at gain 1.12 against 9993 us at gain 6.8 (exposure times analogue gain) | `openings-bright`; settled at the ninth picture both times it was waited for |
| The camera warmed 11 to 12 degrees in each page row and 10 in the places row | the logs |
| It was back at 34 °C within about four minutes | noted by hand; the logs hold no times |
| The camera was asleep 5.4 to 6.2 s after the last photo | the logs |

## Not measured

- Beyond 3 m, dim light, a warm camera, the housing's window, a person, or an opening longer than about 5 s.
- One more try, with a sloping target at about 25 to 30 cm, was a first sign only. It is no case, and its file isn't here.
- Sharpness at one distance can't be compared with another's, since the box fills less of the picture further away.
- Our drivers and service. These cases say nothing of them.

[Bench index](../README.md) · Related: [twin differences](twin-differences.md)
