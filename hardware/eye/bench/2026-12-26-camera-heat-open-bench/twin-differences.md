# Twin differences: camera heat on the open bench, 2026-12-26

No pretend twin was run. Each row sets what was read on the real device beside what the pretend one's code says. No investigation is open for any row.

| Case | Twin | Device | Difference | Explanation |
| --- | --- | --- | --- | --- |
| chip-heat, chip-heat-try-3 | `PretendCameraHardware` and `PretendCameraFeed`, as `main` has them at `d82fec75`: a picture says nothing of the chip's temperature until a test sets one | 45 to 49 °C, rising from 45 to 49 in the third try | the twin gives no temperature by itself and doesn't warm | a test sets the heat |
| pi-heat | `PretendPiThermometer`: 50 °C until a test shows it another temperature, or none | 53.2 to 60.1 °C | the twin doesn't change by itself | a test sets the temperature |

[Bench index](../README.md) · Related: [the run](README.md)
