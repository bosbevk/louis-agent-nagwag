---
name: review-the-electronics
description: Reviews Nagwag schematics and component limits. Use when asked to review a circuit or a board revision. Holds the checks, evidence and handover.
---

# Review the electronics

Review a circuit or a board revision. Record the result in the existing part write-up.

1. A parts list cannot establish circuit behaviour. Mark missing drawings or limits unknown.
2. Escalate consequential electrical questions to a qualified independent engineer before energising affected hardware.

## Steps

1. Read the exact revision’s maker data sheets, errata and reference drawings online. Record document revisions.
2. Trace each supply and interface on the schematic. Compare predicted peak demand, tolerance, temperature and protection with documented operating limits. Show assumptions and units.
3. Run the applicable electrical rules check when source files exist. Explain each exception and name the physical measurement still needed.

## Keep the review independent

Use a fresh electronics engineer for a circuit drafted with /design-a-circuit. If assigned your own design, return it to the orchestrator for reassignment. For each finding cite the drawing location, maker limit, observed discrepancy and evidence needed to close it.

## Checks

List each interface, source, expected range, margin and unresolved risk. Separate design review from measured results.

## Handing it over

Give the builder the reviewed revision and outstanding checks for /test-on-the-bench. Reopen affected rows on substitution.

## An example

The Eye list names a Pi Zero 2 WH and a camera cable. Check both connector drawings and the actual cable ends. A matching product name alone leaves fit open.

## References

- [NASA product integration](https://www.nasa.gov/reference/5-2-product-integration/)

- [Eye build](../../../hardware/eye/parts.md)
- [KiCad schematic checks](https://docs.kicad.org/9.0/en/eeschema/eeschema.html) and [maker drawings](https://pip.raspberrypi.com/)
