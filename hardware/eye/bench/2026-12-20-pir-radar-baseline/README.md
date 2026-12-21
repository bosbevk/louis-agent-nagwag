# Bench run: PIR and radar baseline, 2026-12-20

A record of a hand-run motion-capture session on the bench Eye, made before N7.5 existed in the service, kept as the starting point N7.5's runs are compared with. It is a record and not a story: facts in tables, and what is not known said plainly. Nothing here is a pass; no case has an instrument reading behind it, only stills and one reading by eye.

## Run

| Field | Value |
| --- | --- |
| Plan step | none. Done by hand outside the service, before N7.5 (real PIR and radar). It is the baseline N7.5's bench step is compared against. |
| Repository commit under test | none: no Nagwag code ran. The branch was feat/n7.5-real-pir-and-radar, at 677228d when this record was filed. |
| Clock reference | The photo names carry the Pi's local time, SAST (+02:00), as the files were saved. The UTC column below is that time minus two hours. |
| Start (UTC) | 2026-12-20T19:00:05Z (first still, 21:00:05 local) |
| End (UTC) | 2026-12-20T19:29:37Z (last still, 21:29:37 local) |
| Operator | Louis |
| Photo files | 39, in photos/, names kept as saved |

## Unit

| Field | Value |
| --- | --- |
| Unit | The bench Eye: Raspberry Pi Zero 2 W with the Camera Module 3 NoIR Wide (the stills' own metadata names the sensor imx708_wide_noir and the maker Raspberry Pi). The Pi and camera are named in hardware/eye/electronics/parts.md and guides/connect-the-bench-camera.md. |
| Sensors | HC-SR501 PIR and LD2410C radar, as hardware/eye/electronics/parts.md lists them. |
| Wiring revision | Not recorded for this run. The wiring doc's pin plan (PIR OUT to physical pin 16, GPIO23, radar OUT to pin 18, GPIO24, each through 1 kOhm) is described there as a proposal, so this run cannot be said to have used it. |
| OS and firmware | Not recorded. |
| Build or composition setting | None: the stills were taken by hand outside the service. What took them, and what the trigger labels in the names come from, is not recorded here. |
| Casing | Not recorded whether the sensors were in the printed casing or loose on the bench. Several stills show a bench or kitchen counter view and some a ceiling or sideways view, so the unit was handled and moved during the run. |

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| The Eye's own camera | not applicable | the stills |
| The operator's eyes | not applicable | the clear time below |

No meter, oscilloscope or logic analyser was used, so no output voltage, pulse width or logic level was measured. The wiring doc requires an oscilloscope check of each sensor OUT before it is connected to the Pi; whether that check was made is not recorded.

## Conditions

Indoors at night, as the dark stills show. Whether infrared lighting was on is not recorded. Ambient temperature, supply voltage and the lighting state are not recorded.

## Cases

The trigger word in each name is what the file was saved with. BOTH is read as the PIR and the radar both being high; RADAR as the radar alone. What PIR-RADAR means is not known: it may be a PIR-then-radar sequence or a different combination, and no source here says. No stimulus was logged against any still, so a stimulus is given only where it is seen in the photograph or was said.

| Case | Stimulus | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| B1 PIR clear time | A person moves in view, then stops (stimulus not logged) | The PIR clears sooner than the 108 s seen before | The PIR cleared in about 3 to 5 s, read by eye by the operator. Not timed with an instrument. | no timed evidence; the burst spacing of about 3 to 4 s between stills in the inventory is the only supporting file set | Inconclusive |
| B2 radar alone triggers | Not logged | A RADAR-only event can occur | One still is labelled RADAR. It shows a blurred view of a lit surface and an edge. No person is visible. | `2026-12-20_21-00-05_RADAR.jpg` | Inconclusive |
| B3 PIR-RADAR label | Not logged | Unknown: the meaning of the label is not known | One still is labelled PIR-RADAR. It is almost fully black. | `2026-12-20_21-00-32_PIR-RADAR.jpg` | Inconclusive |
| B4 both sensors trigger | Movement near the Eye (not logged); a hand holding a marked object is visible in one still | PIR and radar high together on real movement | 37 stills are labelled BOTH, in five bursts and one single (see the table of bursts). Some show a dark room, some a blurred hand, a bright lamp at the frame's edge, or a kitchen counter. Whether each BOTH was caused by real movement in the room, and not by the wiring, is not known. | the 37 BOTH files in the inventory, for example `2026-12-20_21-01-44_BOTH.jpg` (a hand) | Inconclusive |
| B5 false triggers | Nothing moving (not logged) | No trigger with no movement | Not tested. Several BOTH stills show an empty scene, which may be a false trigger or a movement out of frame; this run cannot tell. | none | Not run |

## Counts by trigger

| Trigger | Stills |
| --- | --- |
| RADAR | 1 |
| PIR-RADAR | 1 |
| BOTH | 37 |
| Total | 39 |

## Bursts

Stills within a burst are about 3 to 4 s apart, which is the cadence of the capture, not a measured sensor value.

| Burst (local, SAST) | UTC | Stills |
| --- | --- | --- |
| 21:00:05 (single, RADAR) | 19:00:05Z | 1 |
| 21:00:32 (single, PIR-RADAR) | 19:00:32Z | 1 |
| 21:01:44 (single, BOTH) | 19:01:44Z | 1 |
| 21:04:33 to 21:05:19 | 19:04:33Z to 19:05:19Z | 14 |
| 21:06:55 to 21:07:17 | 19:06:55Z to 19:07:17Z | 7 |
| 21:12:30 to 21:12:45 | 19:12:30Z to 19:12:45Z | 5 |
| 21:21:48 to 21:22:02 | 19:21:48Z to 19:22:02Z | 5 |
| 21:29:23 to 21:29:37 | 19:29:23Z to 19:29:37Z | 5 |

## Not measured

No sensor output was measured with an instrument: no voltage, pulse width, hold time, retrigger or startup behaviour. The PIR's clear time was read by eye only and has no log. The radar's detection through the 3 mm acrylic disc, its range and its sensitivity were not tested here, and neither was a false-trigger rate. No drivers or service log exist for this run. The wiring revision, the OS and the capture method is unknown. The N7.5 run on the real service must be repeated against the wiring revision it records, with a timed PIR clear, before any case here is read as a pass.

## Inventory of photos

All 39 files, with the capture time from the name (local SAST), its UTC time and its trigger label. Capture times in the pictures' own metadata run about 2 s after the name's time.

| File | Local | UTC | Trigger |
| --- | --- | --- | --- |
| `2026-12-20_21-00-05_RADAR.jpg` | 21-00-05 | 2026-12-20T19:00:05Z | RADAR |
| `2026-12-20_21-00-32_PIR-RADAR.jpg` | 21-00-32 | 2026-12-20T19:00:32Z | PIR-RADAR |
| `2026-12-20_21-01-44_BOTH.jpg` | 21-01-44 | 2026-12-20T19:01:44Z | BOTH |
| `2026-12-20_21-04-33_BOTH.jpg` | 21-04-33 | 2026-12-20T19:04:33Z | BOTH |
| `2026-12-20_21-04-36_BOTH.jpg` | 21-04-36 | 2026-12-20T19:04:36Z | BOTH |
| `2026-12-20_21-04-40_BOTH.jpg` | 21-04-40 | 2026-12-20T19:04:40Z | BOTH |
| `2026-12-20_21-04-46_BOTH.jpg` | 21-04-46 | 2026-12-20T19:04:46Z | BOTH |
| `2026-12-20_21-04-49_BOTH.jpg` | 21-04-49 | 2026-12-20T19:04:49Z | BOTH |
| `2026-12-20_21-04-52_BOTH.jpg` | 21-04-52 | 2026-12-20T19:04:52Z | BOTH |
| `2026-12-20_21-04-56_BOTH.jpg` | 21-04-56 | 2026-12-20T19:04:56Z | BOTH |
| `2026-12-20_21-04-59_BOTH.jpg` | 21-04-59 | 2026-12-20T19:04:59Z | BOTH |
| `2026-12-20_21-05-02_BOTH.jpg` | 21-05-02 | 2026-12-20T19:05:02Z | BOTH |
| `2026-12-20_21-05-06_BOTH.jpg` | 21-05-06 | 2026-12-20T19:05:06Z | BOTH |
| `2026-12-20_21-05-09_BOTH.jpg` | 21-05-09 | 2026-12-20T19:05:09Z | BOTH |
| `2026-12-20_21-05-12_BOTH.jpg` | 21-05-12 | 2026-12-20T19:05:12Z | BOTH |
| `2026-12-20_21-05-16_BOTH.jpg` | 21-05-16 | 2026-12-20T19:05:16Z | BOTH |
| `2026-12-20_21-05-19_BOTH.jpg` | 21-05-19 | 2026-12-20T19:05:19Z | BOTH |
| `2026-12-20_21-06-55_BOTH.jpg` | 21-06-55 | 2026-12-20T19:06:55Z | BOTH |
| `2026-12-20_21-06-59_BOTH.jpg` | 21-06-59 | 2026-12-20T19:06:59Z | BOTH |
| `2026-12-20_21-07-02_BOTH.jpg` | 21-07-02 | 2026-12-20T19:07:02Z | BOTH |
| `2026-12-20_21-07-06_BOTH.jpg` | 21-07-06 | 2026-12-20T19:07:06Z | BOTH |
| `2026-12-20_21-07-10_BOTH.jpg` | 21-07-10 | 2026-12-20T19:07:10Z | BOTH |
| `2026-12-20_21-07-13_BOTH.jpg` | 21-07-13 | 2026-12-20T19:07:13Z | BOTH |
| `2026-12-20_21-07-17_BOTH.jpg` | 21-07-17 | 2026-12-20T19:07:17Z | BOTH |
| `2026-12-20_21-12-30_BOTH.jpg` | 21-12-30 | 2026-12-20T19:12:30Z | BOTH |
| `2026-12-20_21-12-34_BOTH.jpg` | 21-12-34 | 2026-12-20T19:12:34Z | BOTH |
| `2026-12-20_21-12-38_BOTH.jpg` | 21-12-38 | 2026-12-20T19:12:38Z | BOTH |
| `2026-12-20_21-12-42_BOTH.jpg` | 21-12-42 | 2026-12-20T19:12:42Z | BOTH |
| `2026-12-20_21-12-45_BOTH.jpg` | 21-12-45 | 2026-12-20T19:12:45Z | BOTH |
| `2026-12-20_21-21-48_BOTH.jpg` | 21-21-48 | 2026-12-20T19:21:48Z | BOTH |
| `2026-12-20_21-21-51_BOTH.jpg` | 21-21-51 | 2026-12-20T19:21:51Z | BOTH |
| `2026-12-20_21-21-55_BOTH.jpg` | 21-21-55 | 2026-12-20T19:21:55Z | BOTH |
| `2026-12-20_21-21-58_BOTH.jpg` | 21-21-58 | 2026-12-20T19:21:58Z | BOTH |
| `2026-12-20_21-22-02_BOTH.jpg` | 21-22-02 | 2026-12-20T19:22:02Z | BOTH |
| `2026-12-20_21-29-23_BOTH.jpg` | 21-29-23 | 2026-12-20T19:29:23Z | BOTH |
| `2026-12-20_21-29-27_BOTH.jpg` | 21-29-27 | 2026-12-20T19:29:27Z | BOTH |
| `2026-12-20_21-29-30_BOTH.jpg` | 21-29-30 | 2026-12-20T19:29:30Z | BOTH |
| `2026-12-20_21-29-34_BOTH.jpg` | 21-29-34 | 2026-12-20T19:29:34Z | BOTH |
| `2026-12-20_21-29-37_BOTH.jpg` | 21-29-37 | 2026-12-20T19:29:37Z | BOTH |

[Bench index](../README.md) · Related: [wiring and electrical review](../../electronics/wiring-and-electrical-review.md), [electrical parts](../../electronics/parts.md), [twin differences](twin-differences.md)
