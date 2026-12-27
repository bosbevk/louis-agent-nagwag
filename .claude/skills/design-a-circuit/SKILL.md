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

1. First ask who builds the board, with which tools and skill, and shape the design to that (Louis solders badly, see step 8). Read the exact maker drawings, errata and application notes online. Record revision, source and date for
   each part. Ask the orchestrator for missing measurements and continue the unaffected work.
   A data sheet's curves (intensity against current, angle or temperature) are read as pictures: open the page as an
   image, never from extracted text, which drops the plot and its axes. Check whether a viewing angle is given as
   full or half (2θ½ or θ½): extracted text shows a bare number and hides which, and a half angle read as a full one
   gives a beam half as wide, and a full angle read as a half one, twice as wide. Say which the sheet gives, and read values off the plot, since two
   revisions of one part's sheet can differ. Read the sheet version the shop links as well as the maker's newest,
   and name both.
2. List interfaces by endpoint, connector, pin name, voltage domain, direction and permitted operating range.
   Show startup and disconnected states. Flag any unsupported pairing before selecting it.
   Before one circuit is drawn, make a whole-device table of every part: its supply, its peak draw, its pins and its
   bus address. Check it for clashes (a pin used twice, two parts on one address, a supply over budget).
   Keep one pins file per device in `hardware/<device>/electronics/`, and change it in the same work as any pin.
   When a pin moves, search `records/decisions/` for it, and put a dated line at the top and at the place in every
   file that still gives it to another part.
   It lists every settings line that turns a bus on, and a page that uses a bus says which line is its own.
   When the bench borrows a pin the finished design gives to something else, name there, that day, the step that ends
   the loan.
3. Draw the proposed connections in the handover. Label supply, reference, connector orientation and test
   points. Give each component a reference, value, tolerance, source and purpose.
   On a breadboard, count the holes in each row with every jumper a later test adds.
4. For each supply tabulate simultaneous worst-case demand and available capacity under the intended conditions.
   Show units, assumptions and remaining margin. Keep uncertain peaks open for measurement.
   Count every series drop from the supply to the load (a diode, a switch, a shunt), not only the load's own.
   For a part plugged in live, estimate the inrush with its ringing, and weigh a series resistor before reaching for a switch.
   An eye-exposure sum uses the brightest sheet figure, the coldest night and the top of the current range, never a
   typical figure set against a limit. A reach sum uses the sheet's minimum.
   A stand-in load is worked out for the driver's current: its ohms, its volts and its watts.
   Try a light first by holding a weaker one closer, since lux falls with the distance squared.
   Give each housing part its heat budget, at rest and at worst, with the sun counted separately.
5. Compare alternatives against fit, heat, serviceability and available evidence. Identify mechanical constraints
   and firmware assumptions for the other specialists. Send unresolved decisions to the orchestrator.
   For a hardware watchdog or interlock, name the exact code point that feeds it, read in the driver's code, such as
   the end of a pass of the lights' safety loop ([decision record 0004][n0004]). When that code doesn't exist yet,
   say so and hand it on as a duty for the software engineer, never as a feed that is there.
   For every protection that can clear by itself (a thermal switch, a watchdog, a self-resetting fuse), say what keeps
   the load off until a new command, and where it is read. If nothing does, the load comes back on its own, which
   breaks [decision record 0004][n0004], so the design is changed.
   For a switch that must open in time, give a table of its switch-off time with each part loose in turn. Follow the
   gate and the rail together, since the switch goes on feeding the rail while both fall.
   Before a review, make the reviewer's own two lists: each leg of each transistor without contact, and what empties
   each capacitor when each resistor or wire is loose.
   Say what a single fault takes down, such as one shared 1-Wire line that three protections read.
   A protection's temperature sensor reads the part it protects. A bench offset from a sensor elsewhere is used only
   across a heat source with one load, where the offset was measured.
   A safety or privacy switch, such as a mute, is read back supervised, so a cut wire never reads as the safe state.
   Give every pull-up, pull-down and divider its value and its worst case, never only "a pull-down".
   For each digital input, name its bias and what an open wire, a short to ground and a lost sensor supply each
   read, and how the bench proves the bias. On BCM2835-family chips the pull is write-only (`pinctrl` prints `--`),
   so never propose `pinctrl get` as the proof.
   For a divider into a pin, give the pin's current with the bottom resistor loose.
6. Before a part goes into a schematic, confirm a shop that [decision record 0001][n0001] allows has it in stock, read on that shop's own page that day,
   and record the line: shop, price and stock. Which shops those are, and how each is read, is in [`/buy-the-hardware`](../buy-the-hardware/SKILL.md). A part with no such line stays out of
   the schematic and goes to the orchestrator as missing. Every part carries two links, as that skill says. A price or stock that cannot be read is left marked for Louis to read, and until he has read it the part has no stock line, so it stays out unless the other shop's line was read.
7. Check how full each board is before its size goes to the mechanical engineer. Every electronic part has its board.
   An adjustable converter gets a guard on its output. Before a layout, hand the board sizes, mounting holes and
   connectors to the mechanical engineer, and wait for the
   fit. Check every part on a supply, not only a driver, against what the spike guard lets through, since each must
   survive that and not only the voltage where the guard starts (a 27 V converter behind a 30 V guard fails).
   Say where the device hangs, its height and tilt, and how near each sensor's eyes sit to a light. Each sensor has
   its own mounting height, so give it one.
8. For wires through a moving joint, count them, bundle them, give their length, and say what a broken one takes down.
   Check that a stacked board leaves the pins under it reachable. Two equal plugs can be swapped by mistake, so key
   them, or mark both ends where they can't be keyed. List the wires in a wire table: from, to, plug at each end,
   length and thickness. Keep hand soldering as little as possible: crimped plugs and modules first (Louis, 2026-12-21: "Im bad at
   doldering also so crymping might be better").
   For every bought lead with bare ends, say how it is joined, and check its thickness against the terminal's range.
9. For every motor, say what cuts it when it stalls and when the program hangs, and what feeds that, read in the code or
   marked as a duty. A protection built on the bench names its board, its place and its wires in the finished device, or
   is listed as open there. A limit in code says what is compared with it, the reading or the part itself, and has a
   bound on both sides.
10. A protection is proved by staging its input, never by changing its bound for the test. Feed the sensor a hot
    reading, or hold the line low, and watch the trip; a test that lowers the limit so the trip happens proves the
    limit's number and never the path to the load.
11. Every cutoff is read back, and its driver proves at each start that it opens, and does not run if it does not.
12. A by-hand tool only reads an input line, never one the service drives. A bench script that sets a line the
    service owns fights it, so the tool reads and the service writes.
13. A maker's data sheet is never copied into this public repository. List it by title, address and date, as
    `hardware/<device>/electronics/records/datasheets.md` does, and record the sheet's address and the day it was
    first read.
14. Save each pick and investigation in `hardware/<device>/electronics/records/decisions/`, never only in the
    scratchpad.

## Taking over another session's draft

A draft another session began is read whole before a line of it changes: its schematic, its notes and its open items.
Keep its reference designators, its net names and its decisions, and mark each change with its date and who made it,
as [`/plan-a-feature`](../plan-a-feature/SKILL.md) does for a plan. Re-check every stock line and every
maker revision it names, since they are the part of a draft that goes stale first. Say in the handover which parts
are yours and which you kept as found.

## Checks

Trace each requirement to a drawing reference and a proposed bench observation with a pass criterion.
Where editable schematic sources exist, request an electrical rules check with the project settings.
Record exceptions. A clean drawing does not establish physical performance.

- Say of every figure whether it is a least, a most or a typical.
- Say which check finds a fault that was there from the first day.
- When a figure is corrected, rework every row that used it, and every row that used the same level.
- When a check lifts a link, name everything else that link feeds.
- For a small revision, compare the two netlists, and show that taking the new part out gives the old one.
- Never name a check like a part.
- Before a wire joins the Pi, have the volts on it measured with that one wire left off. When checks like this decide
  the order of joining, the wiring table says which ends stay off until then.
- Prove a ground jumper against a second ground pin on the board, never against the jumper itself.
- A check that waits for a part names the step that brings the part, and that step points back to the check.
- When a part goes in earlier than planned, read the later step that was going to add it.
- A build page says at its top which of its parts aren't in hand, and what can't start without them.
- When a page points to a step in a plan, the handover says whether the plan holds that step yet, and which of the two
  is committed first.
- Every row of a meter table says where both tips touch, because they don't fit a breadboard's holes.
- A reading with the power on has its leads clipped on with the power off. No step asks a hand to hold a tip on a
  powered circuit.
- For each wire that meets a Pi pin, name the reading that proves that wire's own row with its Pi end free: zero ohms to
  a bare leg of a part in the row. A reading of the row alone proves the circuit, not the wire, and a chip's own diodes
  can copy a resistance.
- Before a mark is chosen, work out what every other row would read, and pick the two points where none comes close.
- A check for crossed wires touches the part's own plug, never a point after the place where the wires could cross.
- A jumper put in for a measurement has a line that takes it out before power.
- Put its sum beside any sentence that plays a risk down, most of all where Louis decides.
- While a design doesn't fit a decision record's present words, say so on every page that lets someone build or power it.

Name no signal so that it reads as the farm's armed state, the siren or the house relay. A net called `SIREN_EN` reads
as the siren's own switch (decision records [0010][n0010] and [0014][n0014]), so call it for what it does on the board.
A net may say relay where the board's own part is a relay. Grep the schematic for armed, siren, relay and disarm
before the handover, and read each hit.

KiCad leaves `.kicad_prl` files in the project folder, and `kicad-cli` can leave one after an export too.
Remove them with `rm -f "${C:?}"/*.kicad_prl`, `C` set to the project folder, so an unset `C` stops the
command instead of widening it.

## Handing it over

Return the proposed drawing, component list, budgets, unresolved items and measurement plan to the orchestrator.
Ask for the electronics reviewer to use /review-the-electronics and qualified human review where required.

## An example

The Eye parts list includes a Pi Zero 2 WH and standard Camera Module 3, 76 degree. Label both cable endpoints
from the maker drawings. If only the advertised length is known, leave the mating check open and ask
for the cable revision. Do not approve the drawing from the parts list.

## References

- [Eye build, electronics parts](../../../hardware/eye/electronics/parts.md)
- [Raspberry Pi camera hardware](https://www.raspberrypi.com/documentation/accessories/camera.html)
- [KiCad schematic editor](https://docs.kicad.org/9.0/en/eeschema/eeschema.html)
- [NASA product integration](https://www.nasa.gov/reference/5-2-product-integration/)

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0004]: ../../../docs/adr/0004-a-devices-limits-live-in-the-device.md
[n0010]: ../../../docs/adr/0010-the-sirens-board-owns-the-armed-state.md
[n0014]: ../../../docs/adr/0014-only-the-sirens-board-switches-the-house-siren.md
