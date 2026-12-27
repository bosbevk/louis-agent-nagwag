# Bench evidence for the Eye

An index of every bench and live-driver run of the Eye, one row per run, each in its own folder `<yyyy-MM-dd>-<slug>/`. A run folder holds its README (the record), its twin-differences.md and its photos and logs. The date is the run's start in UTC. A verdict is `Passed`, `Failed`, `Inconclusive` or `Not run`, and `Passed` is written only with an observation and its evidence file.

| Folder | Parts | Plan step | Revision | Verdict |
| --- | --- | --- | --- | --- |
| [2026-12-20-pir-radar-baseline](2026-12-20-pir-radar-baseline/README.md) | PIR, radar | before N7.5, by hand | not recorded | Inconclusive |
| [2026-12-20-camera-ir-and-colour](2026-12-20-camera-ir-and-colour/README.md) | NoIR camera, infrared | before N7.5, by hand | not recorded | Inconclusive |
| [2026-12-22-pi-bracket-and-stand-pla](2026-12-22-pi-bracket-and-stand-pla/README.md) | Pi bracket without inserts and the Pi's bench stand, printed in PLA | none, a fit test print | draft 0.14 files | Passed |
| [2026-12-22-pir-holder-pla](2026-12-22-pir-holder-pla/README.md) | PIR holder, printed in PLA | none, a fit test print | draft 0.13 failed, draft 0.14 passed | Passed |
| [2026-12-24-camera-pir-radar](2026-12-24-camera-pir-radar/README.md) | camera, PIR and LD2410C radar, our own drivers on real parts for the first time; live video by hand. The radar had somebody at 0 m with nobody in its room, likely the 3D printer at work beside it | none, by hand on the way to N7.1's and N7.5.2's bench steps | `5d731c66` | Inconclusive |
| [2026-12-24-pir-highs-and-lows](2026-12-24-pir-highs-and-lows/README.md) | PIR, its highs and lows timed twice by a script while one person walked in and out or kept moving, and the LD2410C radar's line beside it. Nagwag's build from before NFX8, asked beside the script, reported 9 of 11 highs | none, by hand for NFX8 | `5d731c66` | Failed |
| [2026-12-26-camera-heat-open-bench](2026-12-26-camera-heat-open-bench/README.md) | the Pi and the camera's chip, their temperatures with the camera kept open, by a script; no code of ours ran | none, by hand | not recorded | Inconclusive |
| [2026-12-27-screw-test-piece-fil-x](2026-12-27-screw-test-piece-fil-x/README.md) | the screw test piece, printed in Fil-X ASA. Rows B and D each held a steel M2.5 screw that cut its own thread; the rest is still to be tried | none, test print S10 | draft 0.1 | Inconclusive |
| [2026-12-27-lens-places-and-camera-openings](2026-12-27-lens-places-and-camera-openings/README.md) | camera alone, the Pi's own programs by hand script: the lens after a move at 25, 100 and 300 cm, fixed places at 100 and 300 cm, five openings in the light; the dark rows not run | none, by hand | no code of ours | Inconclusive |
| [2026-12-27-front-half-and-camera-fit](2026-12-27-front-half-and-camera-fit/README.md) | the ball's front half, the camera's carrier and its cover, printed in Fil-X ASA, and a broken camera screwed into them. All whole; the ribbon, the drain hole and a close look are still to come | none, by hand | the three print files | Inconclusive |
| [2026-12-27-camera-stand-and-holders](2026-12-27-camera-stand-and-holders/README.md) | the camera's stand and its stop, printed in PETG, with the front half standing in them; the Pi's bracket and the PIR's holder, printed in Fil-X ASA, with a second PIR screwed on the wrong way round. All whole; no size is measured, and the ribbon and the right screws are still to come | none, by hand | the four print files | Inconclusive |

[Docs index](../../../docs/README.md) · Related: [the Eye's electronics](../electronics/wiring-and-electrical-review.md)
