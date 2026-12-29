# Nagwag.Pictures

> **Explanation.** How to get a closer look at one place in a photo, how to mark places on a copy of it, and how to
> press places into the squares of numbers a model takes.

Nagwag.Pictures is a library that cuts a rectangle from a full-size JPEG, draws boxes with labels on a copy of one,
and presses places of one into small squares of numbers. [The watch pack](Nagwag.Packs.Watch.md#marks-on-a-photo) draws
its marks with it and reads a photo's size with it. Only its tests call the cutter and the presser so far.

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
is room. Otherwise it goes below or inside, and never past the photo's edge. It doesn't lie over another plate while
there is a free place anywhere. The note stands at the lower left, just above the strip. Nothing is drawn over the
strip.

Line and letters grow with the photo: at 2304 pixels wide the line is 3 and the letters are 32. On a computer with no
typeface the plate is still drawn, sized by the number of letters, and nothing can be read on it.

### 5. Press it into squares

A model that looks at a photo takes a small square of numbers, not a JPEG. `PicturePresser.Press` takes the JPEG, the
height of the strip, how many pixels the square has each way and the places you want, in the contract's `ViewArea`. It
opens the photo once and gives one square for each place, in the order you asked: red, green and blue of each pixel, row
by row, from 0 to 255 and not rounded. It refuses a photo as the cutter does. Nothing calls it yet but its tests.

A place is pressed to a square whatever its shape, so people in it look narrower or wider than they are. Each new pixel
takes the two old ones nearest its middle each way, and weighs them by how near they are. It never smooths the pixels it
passes over, and it reads none outside the place, so one place is pressed as if nothing lay beside it. The arithmetic is
our own and not the drawing library's, so it comes out the same to the number.

## Structure

| File | What to look for |
|---|---|
| `Pressing/PicturePresser.cs` | `Press(jpeg, stripHeight, side, places)`, a square of numbers for each place |
| `Pressing/Bilinear.cs` | The pressing of one box of pixels |
| `Opening/PictureSize.cs` | Width and height in pixels, and `TryRead(jpeg)`, which finds them without decoding a pixel, or none |
| `Opening/OpeningLimits.cs` | Size limits and JPEG quality |
| `Opening/OpenedPicture.cs` | Reading the JPEG, with its strip or without |
| `Opening/PictureFault.cs` | Reasons for refusing a photo or a box |
| `Opening/PictureRefusedException.cs` | The fault without words from the JPEG |
| `Cutting/PictureBox.cs` | The four edges, the box of a place and whether a box fits |
| `Cutting/CutOrder.cs` | The cut, its longest side and the optional box for the light |
| `Cutting/PictureCutter.cs` | Cutting, sizing and writing the JPEG |
| `Cutting/Brightener.cs` | Measuring the light and lifting the tones |
| `Cutting/PictureCut.cs` | The result |
| `Marking/LabelledBox.cs` | A box and the words beside it |
| `Marking/PictureMarker.cs` | The marked copy |
| `Marking/MarkPen.cs` | The line, the plate, their colours and sizes |
| `Marking/PlateSpot.cs` | Where a label's plate goes |

## Configuration

There are no settings. The caller gives the strip height with each photo, and the order or the boxes and words.

## Extending it

Keep calls to SkiaSharp inside this library. Callers exchange JPEG bytes and pixel coordinates. Of Nagwag's
projects it takes the devices' contract alone, for `ViewArea`.

## Tests

`Nagwag.Pictures.Tests` draws its own photos and opens the cuts and marked copies to check their pixels. Of the marks it
looks at lines and plates, never at the shapes of letters. The pressing is held to numbers worked out by hand, on raw
pixels, since a JPEG changes them. It also draws the baked letters of the Eye's strip, since
only it may draw: `BakedLettersTests` compares the sheets in the device service with what the two fonts beside it draw,
on Windows. `DrawingLibraryTests` in `Nagwag.Rules.Tests` checks which project takes SkiaSharp.

## Limits and plans

A JPEG may take up to 8 MiB. The photo may be up to 4608 by 2592 pixels with up to 128 extra rows for the strip.
The longest side of a cut may be up to 2576 pixels. The JPEG quality is 90.

## Related docs

[The Eye's service](Nagwag.Devices.Service.md) describes where the photos come from.

---
[Docs index](../README.md) · [Projects](README.md)
