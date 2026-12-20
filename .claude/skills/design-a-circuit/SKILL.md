---
name: design-a-circuit
description: Drafts a low-voltage circuit for Nagwag. Use when designing a board, schematic or interface before independent review. Holds revision checks, budgets and the review handover.
---

# Design a circuit

The electronics engineer drafts a circuit proposal for the approved part.

1. Stay within documented low-voltage equipment. Refer mains work and consequential safety decisions to a qualified professional.
2. The designer never approves their own work. Keep assumptions visible and leave unsupported requirements open.
3. Do not order parts, energise hardware or claim certification.

## Steps

1. Read the exact maker drawings, errata and application notes online. Record revision, source and date for
   each part. Ask the orchestrator for missing measurements and continue the unaffected work.
2. List interfaces by endpoint, connector, pin name, voltage domain, direction and permitted operating range.
   Show startup and disconnected states. Flag any unsupported pairing before selecting it.
3. Draw the proposed connections in the handover. Label supply, reference, connector orientation and test
   points. Give each component a reference, value, tolerance, source and purpose.
4. For each supply tabulate simultaneous worst-case demand and available capacity under the intended conditions.
   Show units, assumptions and remaining margin. Keep uncertain peaks open for measurement.
5. Compare alternatives against fit, heat, serviceability and available evidence. Identify mechanical constraints
   and firmware assumptions for the other specialists. Send unresolved decisions to the orchestrator.

## Checks

Trace each requirement to a drawing reference and a proposed bench observation with a pass criterion.
Where editable schematic sources exist, request an electrical rules check with the project settings.
Record exceptions. A clean drawing does not establish physical performance.

## Handing it over

Return the proposed drawing, component list, budgets, unresolved items and measurement plan to the orchestrator.
Ask for the electronics reviewer to use /review-the-electronics and qualified human review where required.

## An example

The Eye parts list includes a Pi Zero 2 WH and Camera Module 3 NoIR Wide. Label both cable endpoints
from the maker drawings. If only the advertised length is known, leave the mating check open and ask
for the cable revision. Do not approve the drawing from the parts list.

## References

- [Eye build, electronics parts](../../../hardware/eye/electronics/parts.md)
- [Raspberry Pi camera hardware](https://www.raspberrypi.com/documentation/accessories/camera.html)
- [KiCad schematic editor](https://docs.kicad.org/9.0/en/eeschema/eeschema.html)
- [NASA product integration](https://www.nasa.gov/reference/5-2-product-integration/)
