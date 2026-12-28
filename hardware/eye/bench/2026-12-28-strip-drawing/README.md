# Bench run: the Eye's strip drawn on its own Pi, 2026-12-28

The bench runner's `BenchStripTests` put the Eye's strip under saved photos, on the Eye's own Raspberry Pi, over ssh and without root. No camera was opened, no part was driven and no radar ran. So this proves the drawing on the Pi, not the strip on a photo the camera has just taken.

## Run

| Field | Value |
| --- | --- |
| Plan step | N7.16.2, before the real Eye's strip is tried in its service |
| Repository commit under test | `5a3a4319`, published for linux-arm64 |
| Clock reference | the Pi's clock in UTC, not compared with another |
| Start and end (UTC), ten photos | 2026-12-28T14:08:01Z to 2026-12-28T14:08:19Z |
| Start and end (UTC), 43 photos | 2026-12-28T14:08:26Z to 2026-12-28T14:09:17Z |
| Operator | a Claude session over ssh |

## Unit

| Field | Value |
| --- | --- |
| Unit | the Eye's own Raspberry Pi; board revision not recorded |
| Real radar our driver ran over | none |
| OS and firmware | operating system version not recorded |
| Kernel | not recorded |
| Memory | 415 MiB as `free -m` gives it, 414 MiB of swap with 8 in use. Memory pressure and where swap lives not recorded |
| Build and settings | the bench runner, .NET 11, with an empty environment but for the folders of photos and results, so the gate to every real part stayed shut |
| How it was started | by a hand script, not kept in this folder, once for each set of photos. It refuses to start beside a camera program or a program named for Nagwag, so the Eye's service wasn't running |
| What proves what ran | each start ran one test, which passed, and the rows in `measurements.csv`. No hash of the published files was recorded |
| Wiring revision | not recorded |
| Input, `strip-usual` | ten photos of 2304 by 1296, made from public bench photos by halving them and writing them anew with a JPEG library. They are not the camera program's own files |
| Input, `strip-43` | the 43 public photos of earlier bench runs as they are, 2592 rows high, a larger size than the Eye gives a strip |

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| The test's own stopwatch | not compared with another | how long each drawing took |
| The test's own memory reading | not calibrated | the most memory added while drawing, and what was allocated |
| The Pi's own thermal and throttling reading, `vcgencmd` | not calibrated | before and after each start |

## Cases

The marks: the first drawing under 1500 ms, at most 12288 KiB (12 MiB) more memory for each, every photo joined to its strip, and every photo's own data unchanged.

| Case | Stimulus | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| strip-usual | the ten made photos, one after another in one program | all four marks | first drawing 1147.7 ms, the later ones 206.4 to 718.6 ms; memory at most 3668 KiB more; 10 of 10 joined; 10 of 10 photo data kept; strip 61 rows under 1296 | `measurements.csv` | Passed |
| strip-43 | the 43 public photos, one after another in one program | all four marks | first drawing 1177.1 ms, the later ones 417.9 to 728.8 ms; memory at most 7100 KiB more; 43 of 43 joined; 43 of 43 photo data kept; strip 61 rows under 2592 | `measurements.csv` | Passed |

## Beside the cases

These come from the script's notes, which aren't kept here.

| Reading | Ten photos | 43 photos |
| --- | --- | --- |
| The Pi's heat, before and after | 40.8 to 42.4 °C | 40.8 to 44.0 °C |
| Throttled, before and after | 0x0 and 0x0 | 0x0 and 0x0 |
| Memory available, before and after | 281 and 268 MiB | 276 and 269 MiB |
| Exit code, and what was left running | 0, none | 0, none |

In `measurements.csv` the test wrote its case as `strip` both times. Here each row carries the id of its case above, and nothing else was changed. A memory reading of -20 KiB in `strip-43` is kept as it was read.

## Not measured

- The camera taking the photo with the Eye's service running, and the strip put under it in that service.
- A real 2304 by 1296 file of the camera's program.
- A Pi whose memory is full, or one that is hot or throttled.
- A photo with a camera program at work beside the drawing.
- How the pictures look. They are not in this folder and were not judged here.
- Repeatability: each set was run once.

[Bench index](../README.md) · Related: [twin differences](twin-differences.md)
