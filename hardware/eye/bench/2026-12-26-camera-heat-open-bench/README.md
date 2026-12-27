# Bench run: camera heat on the open bench, 2026-12-26

Five short tries with the camera kept open and taking photos, run by a script of Claude's own on the Pi. The Eye's service wasn't running and no driver of ours ran, so nothing here proves our software.

The kept file holds only the temperatures.

## Run

| Field | Value |
| --- | --- |
| Plan step | none, by hand |
| Repository commit under test | none: no code of ours ran |
| Clock reference | minutes since the start of each try |
| Start (UTC) | left out |
| End (UTC) | left out |
| Operator | a Claude session by script |

## Unit

| Field | Value |
| --- | --- |
| Unit | the Eye's Pi and camera on the open bench, not in the housing |
| Real radar our driver ran over | none |
| OS and firmware | not recorded for this record |
| Build and settings | none of ours |
| How it was started | by a script on the Pi, not kept in this folder |
| What proves what ran | only the account of the session that ran it; the kept file shows the temperatures, not the program |
| Wiring revision | not recorded |

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| `vcgencmd measure_temp` | not calibrated, no outside thermometer | the Pi's temperature |
| `SensorTemperature` from the camera program's own data | not calibrated, no outside thermometer | the camera chip's temperature |

## Cases

No acceptance range was set beforehand, so each case only reports what was read. An empty cell in the file means no chip temperature was logged, not 0.

| Case | Stimulus | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| pi-heat | five tries with the camera open, about one reading a minute | none set beforehand | 25 readings, 53.2 to 60.1 °C; after the first, 56.9 to 60.1 °C | `logs/temperatures.csv` | Inconclusive |
| chip-heat | the camera chip's readings in the third, fourth and fifth tries | none set beforehand | 19 readings, 45 to 49 °C | `logs/temperatures.csv` | Inconclusive |
| chip-heat-try-3 | the third try, eleven readings over ten minutes | none set beforehand | from 45 °C to 49 °C by the fourth reading, then 49 °C through the eleventh | `logs/temperatures.csv` | Inconclusive |

## Not measured

- The room's temperature wasn't written down, and the air wasn't measured.
- The closed housing wasn't tried.
- How fast the camera's chip warms in its first seconds isn't in this log, at one reading a minute.
- N2.10's checks 1 and 1b, and N2.10.3's run in the closed pipe, still need these.

[Bench index](../README.md) · Related: [twin differences](twin-differences.md)
