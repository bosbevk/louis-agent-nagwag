# Bench run: PIR holder printed in PLA, 2026-12-22

A fit test of the printed PIR holder against the real HC-SR501 board, in PLA. The holder of the merged draft, 0.13, drew its two inner holes 28.0 mm apart and 1.95 mm wide, and they didn't line up with the board. Louis asked for them further apart, 28.2 mm first and then 28.4. The holder of draft 0.14, at 28.4, was right.

## Unit

| Field | Value |
| --- | --- |
| Pieces | `pir_holder.stl` in PLA: draft 0.13, then draft 0.14 (SHA-256 starts `53ff916a`) |
| Against | the real HC-SR501 board |
| Screws used, their grip and how tight | not recorded |

## Instruments

None. No caliper reading was taken; each observation is Louis's own.

## Cases

| Case | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- |
| F1 the two inner holes, 28.0 apart and 1.95 wide, against the board's | they line up | they didn't line up; 28.2 and then 28.4 apart was asked for | none, Louis's observation | Failed |
| F2 the holder of draft 0.14, inner holes 28.4 apart, against the board | it fits | "100%" | `louis-word.md` | Passed |

## Not measured

No size was measured, on the print or on the board. The screws' grip and tightness were not recorded. Nothing here says anything about ASA.

[Bench index](../README.md) · Related: [the housing](../../housing.md), [twin differences](twin-differences.md)
