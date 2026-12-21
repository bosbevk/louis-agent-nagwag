# Bench run: camera colour and infrared stills, 2026-12-20

A record of a hand-run look at what the bench Eye's NoIR camera sees in colour and under infrared, made outside the service on the evening of 2026-12-20. It is a record and not a story: what was seen, and what was not recorded, in tables. The photos show three states of the scene; why each state was set up the way it was is not written down anywhere, so the cases below say what the photo shows and leave the rest open.

## Run

| Field | Value |
| --- | --- |
| Plan step | none. Done by hand outside the service, before N7.5. |
| Repository commit under test | none: no Nagwag code ran. The branch was feat/n7.5-real-pir-and-radar, at 677228d when this record was filed. |
| Clock reference | The capture times below are the pictures' own metadata, the Pi's local time, SAST (+02:00); UTC is that minus two hours. They differ from the times of the files as saved on the operator's machine, which were later (about 21:35 and 22:44): the metadata is used here. |
| Start (UTC) | 2026-12-20T19:34:39Z (colour-test) |
| End (UTC) | 2026-12-20T20:43:56Z (ir-uncovered) |
| Operator | Louis |
| Photo files | 4 in photos/ |

## Unit

| Field | Value |
| --- | --- |
| Unit | The bench Eye: Raspberry Pi Zero 2 W with the Camera Module 3 NoIR Wide (the stills' metadata names the sensor imx708_wide_noir). A NoIR module has no infrared-cut filter, so it sees infrared as well as colour. |
| Infrared source | Not recorded. hardware/eye/electronics/ describes a 940 nm four-LED desk demo wired from the Pi's 5 V pins, and an 850 nm ring on the B.2 illuminator that must pass its bench checks before it is powered. Which of these, if either, was on is not known. |
| Wiring revision | Not recorded. |
| OS and firmware | Not recorded. |
| Build or composition setting | None: the stills were taken by hand outside the service. What took them is not recorded here. |

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| The Eye's own camera | not applicable | the stills |

No light meter, current meter or temperature probe was used, so no illuminance, LED current or temperature was measured. The wiring doc's current checks for the LED desk demo (about 7 to 8 mA per pair, 14 to 16 mA in all) were not recorded for this run.

## Conditions

Indoors in the evening, with a kitchen counter in view. In colour-test the room is lit; in the infrared stills it is dark to the eye of the camera's visible response. Exposure, gain and any filter on the lens are not recorded.

## Cases

| Case | Stimulus | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| C1 colour in visible light | Room lit | The camera returns a colour still | A colour still of the counter, sink and a pink feeder. A blue and purple cast sits on the white cables, which a NoIR module with no infrared-cut filter would be expected to give; that reason is not tested here. | `colour-test.jpg` | Passed |
| C2 infrared on | An infrared source on, which one not recorded | A usable monochrome picture lit by infrared | A monochrome still, strongly overexposed: the walls and cabinets are washed to white, the dark counter and a door gap keep detail. Exposure was not controlled, so how well the camera copes with the source is not shown. | `ir-on.jpg` | Inconclusive |
| C3 infrared source uncovered | Not recorded what was uncovered | A monochrome picture under infrared, to compare with the blocked one | A monochrome still, dark: a wall at the left, a lit stretch of wall and a door frame at the right, some dim detail. What the camera was pointed at differs from C1 and C2, so it is not a like-for-like comparison. | `ir-uncovered.jpg` | Inconclusive |
| C4 infrared source blocked | Not recorded what blocked it | A darker picture than C3 if the source is what lights the scene | A monochrome still, very dark: the left two thirds are near black, and a dimly lit wall with a dark pillar and a framed collage of small photographs of people is at the right. Louis agreed on 2026-12-21 to the photographs on the wall being committed. It is darker than C3 in the left half, but the view differs from C3, so the comparison is not like for like. | `ir-blocked.jpg` | Inconclusive |

## Capture times from the pictures' metadata

| File | Local (SAST) | UTC |
| --- | --- | --- |
| `colour-test.jpg` | 21:34:39 | 19:34:39Z |
| `ir-on.jpg` | 21:38:34 | 19:38:34Z |
| `ir-blocked.jpg` | 22:41:47 | 20:41:47Z |
| `ir-uncovered.jpg` | 22:43:56 | 20:43:56Z |

The file names carry no time and the order on disk is not the order of capture, so the metadata above is the only record of when each was taken.

## Not measured

Nothing was measured with an instrument. No illuminance, LED current, supply voltage, case temperature, exposure value or distance was recorded, and which infrared source was on is not known. The three infrared states were not shot from one fixed view, so no brightness comparison between them is valid. A run on the real service, with the illuminator named, a fixed view and the LED current measured, is needed before any infrared claim is made. The 850 nm B.2 ring has no bench record here at all.

[Bench index](../README.md) · Related: [wiring and electrical review](../../electronics/wiring-and-electrical-review.md), [infrared illuminator](../../electronics/ir-driver/README.md), [twin differences](twin-differences.md)
