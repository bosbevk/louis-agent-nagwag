---
name: test-on-the-bench
description: Checks Nagwag hardware measurements on the bench. Use when asked to compare a real device with its pretend twin. Holds the checks, evidence and handover.
---

# Test on the bench

Compare a real device with its pretend twin. Record the result in the existing part write-up.

1. Use an approved setup within documented limits. Stop on an unsafe or unexplained condition.
2. A simulation or a missing reading leaves the physical claim open.

## Steps

1. Read the current maker instructions for this revision and the instrument specifications online. Identify the requirement and its acceptance range before the run.
2. Record unit, firmware, fixture, instrument, calibration status, units and conditions. Replay the same input on the twin and the device where possible.
3. Keep the raw observation, timestamp, expected value and deviation. Use repeat results from planned runs
   and identify changed conditions. Otherwise mark repeatability unverified and name the next relevant check.

## Compare equivalent runs

Match hardware, firmware, calibration, inputs and clock reference to the planned comparison. Label differences before attributing a mismatch to the driver. Hand the builder (the software engineer for a driver, the electronics or mechanical engineer for the hardware) a reproducible input and expected observation through the orchestrator.

## Each input line

For every line a board reads, such as a button, a sensor output or a switch, write this down before the run and fill it
in from the bench:

- What an open wire reads under each pull: the pull-up, the pull-down and none.
- Which way that reading fails against [decision record 0006][n0006]: a line that reads quiet when its wire is cut
  can keep the house asleep, which the sensors may never do.
- The longest the line can sit high and the longest it can sit low in normal use, and what the code does at each.
- How it behaves at power-up, before the code has set the pin.

## Checks

If uncertainty crosses the limit, mark inconclusive. Explain every twin mismatch or leave a linked investigation. Keep adverse results.

## Handing it over

Give /finish-a-step the record and next check. Preserve repeatable cases for automated regression where useful.

## An example

For the Eye camera, pair the planned capture with its replay. Record whether a frame arrived and the measured duration. A replay alone leaves both physical observations open.

## References

- [NASA product integration](https://www.nasa.gov/reference/5-2-product-integration/)

- [Eye build, electronics parts](../../../hardware/eye/electronics/parts.md)
- [NIST measurement traceability](https://www.nist.gov/metrology/metrological-traceability) and [NASA verification](https://www.nasa.gov/reference/5-3-product-verification/)

[n0006]: ../../../docs/adr/0006-what-nagwag-may-do-alone.md
