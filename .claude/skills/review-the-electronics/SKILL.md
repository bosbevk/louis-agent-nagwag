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
2. Trace each supply and interface on the schematic. Compare predicted peak demand, tolerance, temperature and protection with documented operating limits. Show assumptions and units. For a shared bus, add up every user's time on it against each user's deadline, and count the pull-ups from each board's schematic.
3. Run the electrical rules check with `kicad-cli sch erc` when source files exist, its `--output` a file in the reviewer's own scratchpad folder, `<scratchpad>/agents/electronics-reviewer/`. `kicad-cli` writes beside its input, so first check that `git rev-parse HEAD` is the reviewed commit and `git status --porcelain -- <project folder>` is empty, copy each file of the project, from `git ls-files -- <project folder>`, with its own `cat <path> > <own folder>/<path>`, keeping the layout (the root and child sheets, the `.kicad_pro` with the same base name, any project `sym-lib-table` and `.kicad_sym`), run it on the copy, check the same again with `cmp` for each file after, and name that commit in the review. The guard refuses an input outside that folder. Explain each exception and name the physical measurement still needed.

## A light source

An LED or a lamp has four checks beyond the supply, and the review names each, read from the sheet's curves as
pictures, never from extracted text.

1. **Beam angle.** Is the viewing angle given as full or half? Text hides which, and a misread halves or doubles the beam.
2. **Intensity tolerance.** The sheet's minimum and typical differ, sometimes by two or more. Size the light from the minimum, and say which figure a number is.
3. **Intensity in the cold.** Read the curve of intensity against temperature at the coldest the device sits in, and say what the sheet gives there.
4. **Eye exposure, as a worst case.** Work it out from the highest intensity the part can give, at the shortest distance a person can stand. Where the sheet gives no maximum, the exposure is unknown, never a margin. Say so.

Then compare the data sheet the shop links with the maker's newest revision, and name each revision. A shop's link is often an older sheet whose figures differ.

## A draft that is not committed

A draft that is not committed is reviewed by reading, and the review reports no ERC: the check needs a commit to name (step 3). The ERC runs on the commit that holds the draft, before anything is soldered, and its result goes to the builder as an addendum to the review.

## Keep the review independent

The electronics reviewer reviews a circuit drafted with /design-a-circuit. If assigned your own design, return it to the orchestrator for reassignment. For each finding cite the drawing location, maker limit, observed discrepancy and evidence needed to close it.

## Checks

List each interface, source, expected range, margin and unresolved risk. Separate design review from measured results.

- For every time limit, name what is timed, when it starts again from zero, and who counts it.
- When a review passes a draft, name every place that states the draft's status.
- Give each worst case with the faults it includes: none, or which one.
- For a command that sets a pin, read the tool's source, and name every other line in the same register.
- Read a pasted check against the step before it, so its heading and its rows agree on what is already joined.
- When a test is done near water or mains, check what the person touches first if it goes wrong.
- Try each new mark on the fault it is for and on a healthy part, and give the room on both sides. Test each stop mark
  against the most a healthy part may draw, plus the meter's own step. Every possible reading of a check has a row, with
  no gap between two marks.
- For each wire to a part, ask what its current does when the ground wire alone is loose, and which other wire could
  carry it home.
- When you take parts out one at a time, take out each leg of each transistor too. A gate leg without contact keeps its
  charge, and a pull-down beside it can't reach it.
- For every capacitor, name what empties it when each resistor or wire is loose.
- When a level or a limit moves, search every page for the figures that rested on the old one.
- When you correct a sentence that Louis's yes rested on, say so to him, even if the pick stands.
- When a guide takes something off, see that it says how it goes back.
- When a pin moved, search the older files in `hardware/<device>/electronics/records/decisions/` for that pin, and say
  which still give it to another part.
- For each expected result and pass mark, ask whether it would still appear if the step had failed: the part dead, the
  fuse blown or the lead off.

End the review with a table of which check depends on which part: one row for each check, naming the part it rests on, such as a resistor, a regulator or a connector. When a part is swapped, the rows that name it are reopened and no others are assumed still true.

## Handing it over

Give the builder the reviewed revision and outstanding checks for /test-on-the-bench, and the whole text of the review, never a summary of it. Reopen affected rows on substitution.

## An example

The Eye list names a Pi Zero 2 WH and a camera cable. Check both connector drawings and the actual cable ends. A matching product name alone leaves fit open.

## References

- [NASA product integration](https://www.nasa.gov/reference/5-2-product-integration/)

- [Eye build, electronics parts](../../../hardware/eye/electronics/parts.md)
- [KiCad schematic checks](https://docs.kicad.org/9.0/en/eeschema/eeschema.html) and [maker drawings](https://pip.raspberrypi.com/)
