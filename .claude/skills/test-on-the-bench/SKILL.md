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
