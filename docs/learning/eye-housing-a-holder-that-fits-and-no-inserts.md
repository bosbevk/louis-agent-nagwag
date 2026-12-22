# The Eye's housing, drafts 0.11 and 0.12 (22 December 2026)

![The two drafts at a glance: a PIR holder redrawn to fit the real sensor, a second version with no brass inserts from one set of sources, every hole measured in the exports, steel nuts where the Eye hangs, and only three pieces yet shown to fit, in PLA](diagrams/eye-housing-a-holder-that-fits-and-no-inserts.svg)

The Eye's housing is the thing you print: a pipe on the wall with a ball under it. It is drawn in OpenSCAD, where the
shapes are code, so you can review it and check it much as you would a program. Draft 0.11 redrew the holder for the
PIR, the little warmth sensor. Draft 0.12 added a second version of the housing that needs no brass inserts, the small
metal threads you melt into plastic with a soldering iron.

The one idea under both is this: **a check is only as good as what it checks against**. In testing, whatever says what
the right answer is gets called the [test oracle](https://en.wikipedia.org/wiki/Test_oracle). If your oracle comes from
the same place as the thing under test, both can be wrong together and the check still passes. That is skill 18 of the
[goal](../GOAL.md), testing and shipping. You'll meet it again in skill 12, evaluation, when you decide what a model's
answer is compared with.

## A holder drawn round a sensor nobody had

Draft 0.10's holder was drawn from the sizes sellers copy from the sensor's sheet. Its frame sat behind the board and
ran into the capacitors at the board's corners. Louis saw in the slicer that it didn't suit the sensor. The shop's own
page, with its sizes and photos, had been there all along.

It had a second fault too. The two holes for the board's screws were never cut: each one stopped 0.1 mm before the
holder began. In the source there is a line that draws a hole, so reading the source tells you there is one.

And the checker passed it. It compared the holder with our drawing of the sensor, which was the same wrong drawing the
holder was made from. It also never asks whether a screw hole was cut at all. So the new holder was checked again,
against the module drawn at its real size, and it now sits in front of the board.

## Say what a source means, in its words

A printed hole comes out smaller than you draw it, and by how much depends on which way it prints. So the pilot sizes
come from [Bambu Lab's screw-hole guide](https://forum.bambulab.com/t/how-to-design-screw-holes-for-3d-printing/217352),
a pilot being the small hole a screw cuts its thread into.

The catch is its two words. The guide's "vertical" hole is one printed sideways, and its "horizontal" hole is one
printed upright. It was read the wrong way round once, and a second reader caught it. When a number rests on a source,
read how the source defines its own terms, and quote it by its words.

## Two versions from one set of sources

Louis had no brass inserts, so the housing needed a version without them, and the version with them had to stay. There
were three ways to do it. Two copies of the source would drift apart, since a fix made in one is easily missed in the
other. One set of small holes, to drill out if you wanted inserts, would have changed the first version. So the pick was
a switch: the same sources draw both, `pipe.scad` for the pipe and the ball's own files for the ball.

A switch makes a promise, which is that turning it off changes nothing. The proof was to compare the exported shapes
with the ones on `main`, triangle by triangle. In the version with inserts, only four bench stands differ, the ones
whose screw holes were corrected on purpose. That is a good oracle, because `main` knows nothing about the new switch.

One "same as before" result along the way was worthless. The export had failed, so the old files were still there, and
the comparison read them against themselves. A match only means something once you know a new file was made.

## Measuring the holes, not the drawing of them

Every hole of the version without inserts was then measured in the exported solids, by casting rays through them. That
is still a model and not a print, but it reads the thing the printer will get. The results are in
[`holes.txt`](../../hardware/eye/history/draft-0.12/holes.txt).

It turned up three faults in the ball that no check had caught. The screws that close the ball end 0.5 mm short of
their inserts. The nodding motor's two inserts have no plastic round them. The two screws of the joint board's carrier
hit the bottom of their holes before they clamp. The version without inserts corrected all three. The version with
inserts kept them until draft 0.13, as [what followed](#what-followed-the-check-failed-first) tells.

The count of inserts was wrong as well: the parts list said 46, and the real number is 58. For the pipe, only the 31 in the screw
table were counted. It left out 8 for the boards on their trays and 4 in the Pi's bracket. A table of screws is a
summary someone wrote, so count from the holes.

## Where plastic is not good enough

A screw that cuts its own thread in plastic is fine for a light part. It is not fine for the collar's clamp, which
keeps the Eye on the wall. Plastic under a steady pull slowly gives, which is called creep. So in the version without
inserts, that clamp holds two steel nuts.

Steel nuts don't settle it on their own. The slot for each nut takes a third of the ear it sits in, and nobody has
worked out how much pull the ear then holds. Test print S2 has to show it. **Until it does, the Eye must not hang from
this collar.**

## What followed: the check failed first

Louis picked "fix all three", and for the checker "all of it". So before the ball was touched, the checker was taught
to measure every screw's hole in the exports. Then it was run on the old files, draft 0.12's.

It failed on the three faults, and on 18 more lines in pieces both versions share. That run is the valuable one. You've
seen the check fail for the reason you expect, so a later pass means something. It is test first, applied to a printed
part.

Draft 0.13 then fixed the three faults in the ball, and ten of those 18 lines. The other eight are the screws through
the two motors' ears. They stay failing until the motors' own screws are measured, since a guessed size would only
quieten the check.

## What only a print could show

The PIR holder was printed in PLA, the cheaper plastic for a fit test. Its two inner holes didn't line up with the real
board. The drawing put them 28.0 mm apart, as the shop's page says, so the model checks had nothing to disagree with.
It is the oracle problem again, and this time only the real parts could answer it.

Louis first judged the holes about 0.25 mm off, by eye. They asked for 28.2 mm between them, then 28.4, and the 28.4
holder fits. The Pi's bracket without inserts and the Pi's bench stand were printed in PLA too, and both fit as drawn.
All three are in the housing page's [table of validated prints](../../hardware/eye/housing.md#printed-and-validated).

The talking went wrong once as well. "Increase each hole by 0.1" was heard as a wider hole, when Louis meant the
distance between the two. That cost a wrong file. So before a print changes, say back what you'll change: which two
things, their size or the distance between them, and which way.

## What is not proved

The 28.4 is settled for PLA. ASA, the plastic the housing is meant for, is still unproved, and it shrinks differently.
So is everything else in drafts 0.12 to 0.14 that hasn't been printed. The pilot sizes are worked out from a guide that
has no sizes for ASA. The checks in this story ran on a model, and only a print shows that something fits.

## What to take with you

**Give a check its own source of truth.** A holder checked against the drawing it came from will always fit.

**See a new check fail first.** Run it on the part you know is wrong, before you fix the part.

**A model can't check the world.** A shop's size is a claim until a print meets the real board.

**Say a fix back before making it.** "A bigger hole" and "holes further apart" are two different files.

**Look at what comes out, not what went in.** A line that draws a hole is not a hole in the export.

**Make sure the run happened.** Check that each export succeeded before you trust a comparison.

**Count the real things.** Inserts and screws come from the holes, not from a table about them.

## What to read

The [housing page](../../hardware/eye/housing.md#with-brass-inserts-or-without) lists which pieces differ between the
two versions, what each hole takes and what is still to measure. The
[history of the drafts](../../hardware/eye/history/README.md) keeps each draft's files. When you print, start with the
[test prints](../../hardware/eye/housing.md#the-test-prints).

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
