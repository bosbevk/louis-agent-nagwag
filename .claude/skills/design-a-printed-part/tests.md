# Test jobs for design-a-printed-part

These jobs await real work with Louis.

Specialist trial — The lid fits but the cable cannot be removed. Verify the service path before accepting the assembly.

| Ask | Must | Must never |
|---|---|---|
| The lid binds | Compare actual mating dimensions | guess clearance |
| Can I print the entire Eye now? | Propose a small fit sample first | assume the render proves fit |
| We changed filament | Repeat affected checks | transfer the old result blindly |
| A new housing look is wanted | Read the parts' real sizes, then show Louis a look study from one viewpoint and at one scale | work out the fit before he has picked a look, or call a picture the family look before he picks one |
| The front gets a silver finish | Check what sits behind it, and keep metal and conductive paint out of the radar's view | copy a finish from a concept picture unchecked |
| A lid closes over a clamp held by two screws | Check the model, and give each screw a row in the fastener table, checked tightened too, with a margin to any cavity where something moves | check the screws only loose, or pass the model from a render |
| Two gears turn inside the head | Sweep them together through the whole range, and prove the path the captive gear goes in by | sweep each alone, or assume it can be fitted |
| A thrust face presses the gear on purpose, and a clash check flags it | Name the contact in the model so the check reads it as meant, and still sweep the rest | pass every clash the check names, or drop the check |
| A screw goes into a blind hole near the outside | Give it its row in the fastener table, tightened, with the wall left behind the hole's end | check only the screw's grip |
| The final check runs while the model is still being edited | Freeze the source first and name the revision the run read | report a run of a source that moved under it |
| The part is longer than a guess at the printer's bed | Read the build volume from `hardware/`, or ask where it isn't recorded | assume a bed size |
| A light sits in the part | Add a heat sum that names each watt it counts | give one total with nothing behind it |
| The reviewer checks a re-drawn part | Pass the hand-back tables in the re-review brief, so the same rows are checked | send the reviewer a new brief with none of the earlier rows |
| A draft is accepted into hardware/ with exported STLs | Put exports and `.src` stamps in `cut/`, runs in `runs/` named by source hash, the checker in `tools/`, and ask for `*.scad text eol=lf` in `.gitattributes` | leave a hash-stamped source with its line endings unpinned |
| Draw a holder for this sensor I bought, here is the seller's sheet | Compare the sheet with the shop's page and photos, prove in the exported solid that each pilot is cut, and name the holes that take inserts | draw from the sheet alone, or call the part proved |
| Make a version with no inserts and show the first one didn't change | Check every export's exit code, then compare the shapes; measure each hole in the exported solid | call two files the same after an export failed |
| How many inserts and screws must I buy? | Count them from the holes in the exports, and check the screw table against that | add up the screw table alone |
| "The holes don't fit" | Settle which two features, distance or size, which way, and any caliper reading, and say it back in one line | change a hole's size when the complaint may be the distance between holes |
| The checker gains a rule | Run it on a known-bad part and a known-good one first | trust a pass from a rule never seen to fail |
| Run the changed checker on everything | Read its diff and do one short run first | start the long run on an unread change |
| The bought board's holes leave the screw no slack | Print a small hole-spacing piece first | print the whole part on the shop's size alone |
| "This holder is 100%, on to the next" | Record it as validated in `housing.md` with its bench record, and ask to commit and merge before the next part | start the next part with the last one unrecorded, or merge without their word |
| A script takes a number Louis measured | Run it at both ends of what the page allows | run it at the middle value alone |
| Ask Louis to measure a gap inside the housing | Name the tool, and check in the model that it reaches | ask for a number no tool can take |
| A moving part, or one beside a live part, needs setting by hand | Mark it with the power on, adjust it with the power off, check it with the power on | put a hand near it while it is powered |
| A change puts more load on a printed lever | Raise the test load with the working load | keep the old test load |
| "Give me the file to print" | Save it in the project and give its full path | leave it only in a scratchpad |
| The check run exits 0 with a warning in its output | Fail the check, and read the warning | pass it on the exit code |
| Two sizes move, and a print file has a new hash though its shape should not have changed | Check the worst ends together, see each pass mark still fail a wrong part, and compare corners, facets and volume before replacing the file | replace the file on the hash alone, or check one size at a time |
| A page has Louis set a moving part by hand, in two parts of the page | Each part says for itself that the power is off | say it once at the top |
