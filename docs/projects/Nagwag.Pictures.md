# Nagwag.Pictures

> **Explanation.** How to get a closer look at one place in a photo and lift its dark tones.

Nagwag.Pictures is a library that cuts a rectangle from a full-size JPEG. Only its tests call it so far.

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

## Structure

| File | What to look for |
|---|---|
| `Opening/PictureSize.cs` | Width and height in pixels |
| `Opening/OpeningLimits.cs` | Size limits and JPEG quality |
| `Opening/OpenedPicture.cs` | Reading the JPEG and removing the strip |
| `Opening/PictureFault.cs` | Reasons for refusing a cut |
| `Opening/PictureRefusedException.cs` | The fault without words from the JPEG |
| `Cutting/PictureBox.cs` | The four edges, the box of a place and whether a box fits |
| `Cutting/CutOrder.cs` | The cut, its longest side and the optional box for the light |
| `Cutting/PictureCutter.cs` | Cutting, sizing and writing the JPEG |
| `Cutting/Brightener.cs` | Measuring the light and lifting the tones |
| `Cutting/PictureCut.cs` | The result |

## Configuration

There are no settings. The caller gives the strip height and the order with each photo.

## Extending it

Keep calls to SkiaSharp inside this library. Callers exchange JPEG bytes and pixel coordinates. Of Nagwag's
projects it takes the devices' contract alone, for `ViewArea`.

## Tests

`Nagwag.Pictures.Tests` draws its own photos and opens the cuts to check their contents.
`DrawingLibraryTests` in `Nagwag.Rules.Tests` checks which project takes SkiaSharp.

## Limits and plans

A JPEG may take up to 8 MiB. The photo may be up to 4608 by 2592 pixels with up to 128 extra rows for the strip.
The longest side of a cut may be up to 2576 pixels. The JPEG quality is 90.

## Related docs

[The Eye's service](Nagwag.Devices.Service.md) describes where the photos come from.

---
[Docs index](../README.md) · [Projects](README.md)
