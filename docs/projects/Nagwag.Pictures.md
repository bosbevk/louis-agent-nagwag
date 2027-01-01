# Nagwag.Pictures

> **Explanation.** How to get a closer look at one place in a photo, how to mark places on a copy of it, how to make
> one picture of several photos, and how to press places into the squares of numbers a model takes.

Nagwag.Pictures is a library that cuts a rectangle from a full-size JPEG, draws boxes with labels on a copy of one,
lays a few photos side by side in one picture, and presses places of one into small squares of numbers.
[The watch pack](Nagwag.Packs.Watch.md#marks-on-a-photo) draws its marks with it and reads a photo's size with it, and
[the spotter](Nagwag.Spotter.RfDetr.md) presses photos with it. The watch pack cuts its close-ups with it.

## Purpose

The Eye takes a photo of 2304 by 1296 pixels. A whole view at 1152 by 648 loses small details. A closer look at
a patch of 300 by 200 can keep every pixel in that patch by going back to the original.

## How it works

### 1. Pick the place

Give `PictureCutter.Cut` the JPEG, the height of the strip at the bottom and a cut order. The cutter checks the
size before decoding, refuses a photo marked as turned and removes the strip. A JPEG that ends early is refused
even if the decoder can show part of it.

Both boxes use the original photo's pixels. The left and top edges are included. The right and bottom edges
are just past the last pixel. A box must hold at least one pixel and fit entirely in the photo above the strip.

A place may also be given as shares of the photo without its strip, the contract's `ViewArea`. `PictureBox.Of`
turns it into pixels for a picture of a given size and strip height, so the box always lies above the strip.

### 2. Measure the light

For a brighter look, give the order a second box inside the cut. Put it around the place itself. A bright window
in the rest of the cut then has no say in how much to lift the shadows.

Imagine the pixels in that box lined up from darkest to lightest. The cutter takes the brightness a quarter of
the way along that line. If it is already at least 0.35 on a scale from 0 to 1, the cut needs no lift. Otherwise
one curve lifts all three colours throughout the cut. It aims to bring that quarter point to 0.35. The strength
is capped at 2.5 to keep nearly black pixels from showing too much grain.

### 3. Return the cut

The cutter shrinks the cut only if its longer side exceeds the requested length. It writes a new JPEG even for
the whole photo, leaving the original and its comments behind. The result gives the new size, the box it came
from and whether it became brighter.

### 4. Draw the marks

`PictureMarker.Mark` takes the JPEG, the height of the strip, the boxes with their labels and a note for the whole
picture. It gives back a new JPEG of the same size and leaves the one it was given as it was. It refuses a photo as
the cutter does, and a box that reaches outside the photo or onto the strip. All the words come from the caller.

Every box is a thin broken line in purple, `#6b4dff`, with a light edge on both sides, so it shows on a dark photo and
on a bright one. It lies wholly inside its box. A label stands in white on a purple plate, above its box when there
is room. Otherwise it goes below or inside, or to the nearest free place, and never past the photo's edge. It doesn't lie
over another plate while there is a free place anywhere. The note stands at the lower left, just above the strip. Nothing
is drawn over the strip.

No plate lies over a head. The caller says which boxes hold a person, and `PlateLayout` keeps every plate, the note's
too, off the upper third of those. Of a box that is wider than high it keeps off the whole, since somebody who lies down
may have their head at either end. Only when that leaves no place at all may a plate lie on the lower part of such a box,
and at the very last anywhere, since a name is never left out.

A box may have more words, which stand on a second line under its label. All the labels get their places first. Then the
larger plate is tried right beside its own box: above it, at a side or below it. It has to be off every other plate and off
everybody, from head to feet. A box may also have fewer words, for where the whole line is too wide. Every box gets its
fewer words first, and only then the whole line where there is still room, so one person's long line never takes another's
short one. Where there is no place for either the label stands alone.

Line and letters grow with the photo: at 2304 pixels wide the line is 3 and the letters are 32. A photo shown small
among others can have both larger, by `times`. On a computer with no typeface the plate is still drawn, sized by the
number of letters, and nothing can be read on it.

### 5. Put photos side by side

One photo shows how somebody stands. A few in a row show what they do. `CollageMaker.Make` takes up to six photos of one
visit, each with its number, its time in the words the reader sees, the height of its strip and the places where people
and animals are on it. It gives back one picture and says which photos it shows whole and which it had to leave out.

The photos stand oldest first, row by row, two across for up to four of them and three across for five or six. Each has
a white bar above it with its number and time, and nothing is ever drawn on a photo. A cell with no photo is plain grey.

Every cell shows the same square of its photo, so the room stands still and the person moves. That square goes round
everybody on all the photos, with a quarter of their size to spare on every side, so a door handle or a cup just beside
them is in it. It is 220 pixels at least, so a cell is never enlarged more than twice. It slides back inside the photo
at an edge and is never squashed.

Somebody standing near the camera can leave no space for that spare room. Then the room is what goes: the square is as
high as the photo, set round their middle, and it still holds everybody.

When even that square can't hold them, you see the whole photo. A photo with no box goes in whole by itself, and its bar
says so. All of them go whole when more than half have no box, when two people are far apart or somebody crossed the
room, or when the photos differ in size. A photo that can't be read is left out, its number is given back, and with
fewer than two left there is no collage.

The words in the bars come from the caller, as the marks' do. On a computer with no typeface the bars stay blank, so
whoever sends a collage to a model says the numbers and times in words too.

### 6. Or lay them on a film strip

A collage cuts round the person. `FilmStripMaker.Make` shows the photos whole instead, as a strip of film in
louis-agent's own colours: night blue, with purple holes above and below each row and the round mark before the first
photo. It takes the same photos as the collage, without using where anybody is on them, and gives back the same kind of
result. Over each photo stands its number in green and then its time in white, in the words the caller gave.

Six photos are two rows of three, the oldest first, and each is at most 640 pixels wide. A photo keeps its own shape,
so the rows grow higher for photos that are less wide than the Eye's, up to 640. Nothing is cropped or stretched.

With fewer photos the strip is shorter. Four stand two by two, and with five the second row's film ends after its last
photo. A photo that can't be read is left out and named, the others move up with their own numbers and times, and one
readable photo is enough for a strip.

Opening the photos is most of the work, so they are opened side by side. Six photos of 1536 by 864 took about a tenth of
a second on the desktop on 1 January 2027, while it was busy with other work.

### 7. Press it into squares

A model that looks at a photo takes a small square of numbers, not a JPEG. `PicturePresser.Press` takes the JPEG, the
height of the strip, how many pixels the square has each way and the places you want, in the contract's `ViewArea`. It
opens the photo once and gives one square for each place, in the order you asked: red, green and blue of each pixel, row
by row, from 0 to 255 and not rounded. It refuses a photo as the cutter does.

A place is pressed to a square whatever its shape, so people in it look narrower or wider than they are. Each new pixel
takes the two old ones nearest its middle each way, and weighs them by how near they are. It never smooths the pixels it
passes over, and it reads none outside the place, so one place is pressed as if nothing lay beside it. The arithmetic is
our own and not the drawing library's, so it comes out the same to the number.

`BlankPicture.Make` gives an even grey JPEG, for whoever wants to try that whole way before there is a photo.

## Structure

| File | What to look for |
|---|---|
| `Pressing/PicturePresser.cs` | `Press(jpeg, stripHeight, side, places)`, a square of numbers for each place |
| `Pressing/Bilinear.cs` | The pressing of one box of pixels |
| `Pressing/BlankPicture.cs` | `Make(width, height)`, a grey JPEG with nothing on it |
| `Opening/PictureSize.cs` | Width and height in pixels, and `TryRead(jpeg)`, which finds them without decoding a pixel, or none |
| `Opening/OpeningLimits.cs` | Size limits and JPEG quality |
| `Opening/OpenedPicture.cs` | Reading the JPEG, with its strip or without |
| `Opening/PictureFault.cs` | Reasons for refusing a photo or a box |
| `Opening/PictureRefusedException.cs` | The fault without words from the JPEG |
| `Cutting/PictureBox.cs` | The four edges, the box of a place and whether a box fits |
| `Cutting/CutOrder.cs` | The cut, its longest side, the optional box for the light and whether a small place is drawn larger, `Enlarges` |
| `Cutting/PictureCutter.cs` | Cutting, sizing and writing the JPEG |
| `Cutting/Brightener.cs` | Measuring the light and lifting the tones |
| `Cutting/PictureCut.cs` | The result |
| `Marking/LabelledBox.cs` | A box, its label, more words for it, fewer ones for little room, and whether somebody is in it |
| `Marking/PictureMarker.cs` | The marked copy |
| `Marking/MarkPen.cs` | The line, the plate, their colours and sizes |
| `Marking/PlateLayout.cs`, `Plate.cs` | Every plate of one photo together, off the heads, and one plate with its lines |
| `Marking/PlateSpot.cs` | Where one plate goes |
| `Collages/CollageMaker.cs` | One picture of several photos |
| `Collages/CollagePhoto.cs`, `CollageWords.cs` | A photo as it goes in, and the words for the bars |
| `Collages/Collage.cs` | The result |
| `Collages/FilmStripMaker.cs` | The photos whole, on one film strip |
| `Collages/Drawing/OpenedPhotos.cs` | The photos of one picture, opened side by side and let go together |
| `Collages/Film/FilmGrid.cs`, `FilmSizes.cs` | Where the rows and photos of a strip stand, and every size |
| `Collages/Film/FilmPen.cs`, `RoundMark.cs` | Drawing the film, its holes, a photo and its stamp, and the mark's letter |
| `Collages/Drawing/CollageWindow.cs` | The one square that every cell shows |
| `Collages/Drawing/CollageGrid.cs` | Where the cells stand |
| `Collages/Drawing/CellPen.cs`, `CollageSizes.cs` | Drawing a photo and its bar, and every size |

## Configuration

There are no settings. The caller gives the strip height with each photo, and the order or the boxes and words. How
many photos a collage holds is how many the caller hands in.

## Extending it

Keep calls to SkiaSharp inside this library. Callers exchange JPEG bytes and pixel coordinates. Of Nagwag's
projects it takes the devices' contract alone, for `ViewArea`.

## Tests

`Nagwag.Pictures.Tests` draws its own photos and opens the cuts and marked copies to check their pixels. Of the marks it
looks at lines and plates, never at the shapes of letters. The pressing is held to numbers worked out by hand, on raw
pixels, since a JPEG changes them. It also draws the baked letters of the Eye's strip, since
only it may draw: `BakedLettersTests` compares the sheets in the device service with what the two fonts beside it draw,
on Windows. `DrawingLibraryTests` in `Nagwag.Rules.Tests` checks which project takes SkiaSharp.

The tests in `Collages/` use photos of plain colours. `CollageWindowTests` holds the square, `CollageLayoutTests` the
order, the size and that no photo is drawn on, `CollageCellTests` what a cell shows, and `CollageLeftOutTests` a broken
photo, too few, too many, and that twenty collages keep no picture in memory. `FilmStripTests` holds the strip's sizes,
that a photo on it is whole and in its own shape, its holes, its mark and its stamps, and that it is drawn quickly.

## Limits and plans

A JPEG may take up to 8 MiB. The photo may be up to 4608 by 2592 pixels with up to 128 extra rows for the strip.
The longest side of a cut may be up to 2576 pixels. The JPEG quality is 90.

## Related docs

[The Eye's service](Nagwag.Devices.Service.md) describes where the photos come from.

---
[Docs index](../README.md) · [Projects](README.md)
