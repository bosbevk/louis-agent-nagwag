---
name: design-a-printed-part
description: Designs a printed part for Nagwag. Use when asked to design or correct a printed part and verify fit. Holds the checks, evidence and handover.
---

# Design a printed part

Design or correct a printed part and verify fit. Record the result in the existing part write-up.

1. Use measured or dimensioned sizes. Mark a missing size for measurement.
2. Louis prints. A render cannot prove fit.
3. A new or changed outside is shown to Louis before step 2 works out any fit (Louis, 2026-12-21: "it just does not look
   pretty"). After step 1, draw a look study: a few outsides round the real parts at their real sizes, all from one
   viewpoint and at one scale. No family look is picked yet, so `hardware/pictures` is a record to draw from, not a
   rule. Colours are his pick in each study. A bracket or a bench holder needs no study.
4. A fit complaint is pinned down before anything changes: which two features are off, whether it is the distance
   between them or their size, which way, and a caliper reading if there is one. Say it back in one line (Louis,
   2026-12-22: "the lenth between them").
5. Louis tries printed parts one at a time. A part they call right is recorded as validated in `housing.md`'s table, with
   a bench record that `BenchEvidenceTests` passes (`twin-differences.md` too, and an evidence file for `Passed`). It is
   committed and merged, on their word, before the next part (Louis, 2026-12-22: "we must mark each one down as done
   validated and merge").
6. A file for Louis to print is saved in the project, never only in a scratchpad.

## Use earlier prints

Before drawing or changing a part, read its write-up and search `hardware/<device>/bench/` for the part,
mating hardware and similar features. Check individual cases even in runs marked Passed. Compare the printer,
material, orientation and settings. Cite the relevant case paths and say what changes in this design. If no case
applies, say what you searched and propose the smallest fit test. Treat missing settings as unknown.

When Louis reports a failed print or a correction, the builder records it in the device's bench records and links
it from the part write-up, even if a fix is still pending. Keep earlier failures visible after a successful retry.
Record the part revision, printer, nozzle, filament, slicer profile, orientation, supports and settings that matter
when known. Separate what Louis observed from suspected causes. Record the change and its observed result,
or mark the retest pending. Keep photos or measurements with the case when available. Follow the existing bench
format and evidence checks. Only claim a fit for the combination tried. A change in hole spacing on one holder
does not establish a printer-wide correction.

## Steps

1. Read current maker drawings and filament guidance online. Record links, dates, installation conditions and material limits. Exclude PLA outdoors.
   Before using a bought part's drawing, compare it with the page and photos of the shop that sells the one fitted.
   What stands at its corners and edges matters as much as its outline.
   Say where the person stands and where the table's edge is.
2. Name dimensions in the OpenSCAD model. Combine mating tolerances, measured printer error and assembly clearance. Check wall thickness, tool access, load and orientation.
   A printed hole comes out smaller than drawn, an upright one (its axis upright) more than a sideways one. Take each
   pilot from a source for that filament and direction, quote what the source means by "vertical", and measure on a
   sample. Ask which filament the test print uses. A fit in another filament can show the layout, assembly order and
   tool access, not that the final filament's holes and tight fits are right. Size for the final filament unless Louis
   says otherwise (Louis, 2026-12-22: "it is just for test leave it ASA sizes").
   Check every allowed size at its worst end together with the others, a page's ranges too, and check that each pass
   mark still fails a part that is wrong.
   Read the printer's build volume from `hardware/` where it is recorded; where it isn't, ask, never assume one.
3. Check the model, not its picture. Measure each overlap's true depth. Sweep each moving part through its whole range,
   and a moving pair together, as two gears turning. Slide each part out along its path, and prove the path a captive
   part goes in by. Render it as one solid, every post cut to the wall's inside. Measure each screw's
   hole in the exported solid, never the source: that it is cut, its width and depth, and the plastic round it.
   Before comparing exports, check each export's exit code, since a failed one leaves the old file, which then
   matches itself. Never name a variable after an OpenSCAD constant such as `PI`. Name each contact the design means, such as a thrust face, so a check doesn't read
   it as a collision. Freeze the source before the final check run, and name the revision the run read.
   A check that gains a rule is first run on a known-bad part and a known-good one, so it is seen to fail and to pass.
   Read a changed checker's diff, and do one short run before a long one.
   A check fails on any OpenSCAD `ERROR` or `WARNING` line, not only on its exit code.
   Trace each tie's whole path against every bought part as fitted.
   Run a script that takes a measured number at both ends of what the page allows for it.
4. Isolate the tightest fit in a small sample. Ask for mating sizes, printer settings and measured gaps before committing to a full print.
   For every measurement asked of Louis, name the tool, and check in the model that the tool reaches it.
   Where a bought board's holes leave no slack round the screw, print a small hole-spacing piece before the whole
   part, since a model that matches the shop's size can't show that the size is wrong.
5. A claim that a part is printed or proved needs a bench record in `hardware/<device>/bench/`; without one the page
   says it is a plan. A part that is replaced is marked retired on its page, with what replaced it, never deleted.
   Check a moving part at its ends and its corners, the reach of a screwdriver and the order of assembly.
   Draw every part at its real size with the size's source, or list it to measure (Louis, 2026-12-21: "this must be
   according to size"). Every part has its own holder and every holder its own named spot, and no electronic part hangs
   on a wire (Louis, 2026-12-21: "everything must have a fitting and it's fitting kust have a dedicated spot. everything must be on
   boards"). A table of part, size, board, holder, spot and bench holder shows any gap.
6. Add a heat sum for what sits in the part, naming each watt it counts.
7. For screws and inserts use only sizes a South African shop has in stock. List them in a fastener table, each screw
   checked in its tightened state too, where a clamp closes, with a margin to any cavity where something moves and
   the wall left behind a blind hole's end.
   Count the inserts and screws to buy from the holes in the exports, not from that table, which can miss some. Count a
   kit by what is in it against what the model draws, and check each row against the shop's smallest order.
8. Put no metal and no metallic or conductive paint in front of a radar. The Hi-Link HLK-LD2450 manual V1.00 says so of its cover on page 15 (7.1) and of its coating on page 18 (9.2). Read the fitted radar's own manual.

## Check service access

Check the assembly order against the installed connectors and fasteners. Trace the removal path with the tool and cable in place. A part that seats correctly can still obstruct maintenance. Record the blocked operation and smallest affected fit sample.

No hand goes near a moving part, or a live one, with the power on. Where something is set by hand, mark it with the power on, adjust it
with the power off, and check it with the power on again.
Every part of a page that puts hands on a motor says for itself that the power is off, and a test that must come before
a step is named in that step.

## Checks

Compare predicted and observed fit. Check removal and reassembly. Repeat affected checks after changing material, orientation or geometry.
A test load is higher than the worst load in use, its guesses counted, never equal to it. When the working load a part
carries goes up, its test load goes up with it.

## Handing it over

Return the model revision, sample and measurement request. Send outdoor exposure questions to /test-the-environment.
A re-review brief passes the builder's hand-back tables, so the reviewer checks the same rows.

## Releasing a draft into hardware/

When a draft is accepted into `hardware/<device>/`, its files go where the Eye's pipe put them. The OpenSCAD source
sits beside the device's doc. Each piece's export, an STL, goes in `cut/`, with a `.src` stamp beside it holding the
SHA-256 of the source it came from, so a stale export can be seen. Beside each print file, say which holes
take a brass insert, so a hole larger than its screw isn't read as a mistake. The checker's runs go in `runs/`, each with a copy
of the source it read, named by its hash, and the checker's own code goes in `tools/`. The doc says which hash its
exports carry. A hash only matches on every machine when the line endings are the same, so a source that is stamped
by hash needs `*.scad text eol=lf` in `.gitattributes`, as the shell scripts and C# files have there; without it a
Windows checkout can change the hash and every stamp reads stale. `.gitattributes` is the software engineer's file, so
ask the session for it. When a print file's hash changes but its shape shouldn't, compare corners, facets and volume
before you replace it.

A few more rules keep that folder repeatable. The `.stl`, `.echo` and `.src` files are `-text` in `.gitattributes`, byte
for byte, since the checker lists their hashes; `*.scad` is `eol=lf`; and `history/` is kept byte for byte. The
checker's `builds/` sits outside its project folder, and its DLL's hash depends on the folder it was built in, so say
where it was built. Each draft that goes to review is copied into `history/draft-<n>/` before its review, with
private paths stripped and build output left out. A maker's or shop's file (a PDF, a photo, a saved page) is never
committed: the doc lists it by title, address and date.

## An example

For the Eye lid, isolate a short section of the mating edge. Compare its measured gap with the intended clearance before changing the whole casing.

## References

- [NASA product integration](https://www.nasa.gov/reference/5-2-product-integration/)

- [Bambu Lab's screw-hole guide](https://forum.bambulab.com/t/how-to-design-screw-holes-for-3d-printing/217352), read
  2026-12-22. Its "vertical" hole is one printed sideways and its "horizontal" hole one printed upright, which closes
  up more. Its sizes are suggested designs for PLA and PETG, none for ASA
- [Eye build, mechanical parts](../../../hardware/eye/parts.md)
- [The write-up of the Eye's drafts 0.11 and 0.12](../../../docs/learning/eye-housing-a-holder-that-fits-and-no-inserts.md),
  where the hole, export and count checks came from
- [Maker drawings](https://pip.raspberrypi.com/) and [Prusa material guidance](https://help.prusa3d.com/article/petg_2059)
- [Framework procedure](https://github.com/bosbevk/louis-agent/blob/ae3e061856582de9211034d491d4c7bbdcd4f626/.claude/skills/design-a-printed-part/SKILL.md)
