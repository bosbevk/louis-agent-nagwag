# The camera's stand

This is a how-to: put the camera in the front half of the ball, and stand that half on a table. The camera is then in its
real housing and looks out through its real window, long before the motors, the light and the pipe are ready.

![The camera's stand at a glance: the parts, how it holds, how it prints and what isn't known yet](diagrams/camera-stand-overview.svg)

**It is draft 0.1, and nothing here has been printed or tried.** It is for indoors. The back stays open, so that the
camera can keep cool until the heat has been measured.

![The camera in the ball's front half, on its stand, with the ribbon leaving through the open back](pictures/camera-on-its-stand.png)

## How it holds

The front half simply lies in two rails, cut to its round outside. It is heavier in front than behind, so left alone it
would nod forward onto its face. To nod, its lower back edge has to move backward, and the loose orange **stop** stands
right behind that edge. The stop also has a fork that grips one of the half's three closing posts, so the half can't roll
sideways and the picture stays level. A low lip in front keeps the ribbon from pushing the half out. Nothing is screwed.

![The same from the front: both windows and the drain hole stay free](pictures/camera-on-its-stand-front.png)

## What you need

| What | Which |
|---|---|
| Printed, ASA | the ball's front half, `no-insert/ball_front-no-insert.stl` |
| Printed, ASA | the camera's carrier **with its notch**, `no-insert/ball_camera_carrier-no-insert.stl`, and its cover, `b7/cam_cover.stl` |
| Printed, PETG | `cut/camera_stand.stl` and `cut/camera_stop.stl`, one of each |
| Screws | 2 of M2.5 x 8 for the carrier and 2 of M2.5 x 6 for the cover |
| In hand | the standard Camera Module 3, its 200 mm ribbon and the Pi |

Print [the screw test piece](../screw-test-piece/README.md) first. It shows whether these four screws hold in ASA.
[The housing's page](../housing.md#the-balls-front-half-and-the-cameras-carrier) says how the ASA pieces print.

## Print the stand

![The two pieces as they print](pictures/the-two-pieces.png)

| Setting | Value |
|---|---|
| Lies | as saved: the stand on its foot, the stop flat |
| Supports | none |
| Layer, walls, infill | 0.2 mm, 3 walls, 20 per cent |
| Brim | none |
| Filament | PETG. PLA does as well for a cool room |

## Put it together

Switch the Pi off and pull its power lead out first.

1. Scrape the support out of the carrier's pocket and its notch. A ribbon must lie loose in the notch.
2. Plug the wide end of the ribbon into the camera, its metal contacts toward the camera's board, and close the strip. The
   ribbon can't go in later, when the camera is in the carrier.
3. Lay the camera in the carrier's pocket, the lens through the opening and the ribbon in the notch. Don't fold the
   ribbon sharply where it leaves the camera: let it bend in a round curve, about as wide as a finger.
4. Lay the cover on the camera's back, posts down, and turn in the two M2.5 x 6. Stop when they touch.
5. Hold the carrier in the front half, its two ears and the ribbon at the top and the lens in the middle of its window. Turn in the two M2.5 x 8.
6. Drop the stop into its slot in the stand, the fork open to the top.
7. Lower the front half straight down, the flat face just behind the lip, until the post at the lower back sits in the fork.
8. Put the Pi behind the stand, within about 100 mm, and plug the narrow end of the ribbon in.
   [The bench guide](../guides/connect-the-bench-camera.md) shows which way round.

**If the picture is upside down.** The ball holds the camera with its ribbon at the top. People with older camera boards
write that the picture is then upside down, and Raspberry Pi's pages don't say, so the first picture decides. Pi's camera
program can turn it, with `--rotation 180`, and our own code doesn't do that yet. Until it does, lift the half out,
turn it the other way up and set it back. The stop has a second fork for the post that is then at the bottom.

**With the whole ball.** Lift the half out, pull the stop out, and the closed ball fits in the same rails, resting against
the lip. It only rests there well with the light's metal in its back. Without the metal the closed ball is still heavier in
front, and it rolls forward.

## How hard you can knock it

TIPSUM

## What isn't known yet

- Whether the half sits still in the rails when the ribbon pulls at it. A stiff ribbon is the likeliest thing to move it. If
  it does, tape the ribbon to the table behind the stand.
- Whether the first print of the half is round enough to touch both rails. There is 0.4 mm of room.
- The ribbon's own height in its socket, and how tightly it may be bent. The model bends it on a radius of 5 mm.
- How warm the camera gets with the window closed. Leave the back open until that is measured.

## The files

| Path | What it is |
|---|---|
| `camera-stand.scad` | the source of both pieces, their checks and their pictures |
| `cut/camera_stand.stl`, `cut/camera_stop.stl` | the print files, each with its `.src`, the SHA-256 of the source it came from |
| `pictures/` | renders of the model |
| `export.sh` | exports both, runs the checks and draws the pictures |

The checks set the real exported front half in the stand, either way up, and ask that nothing overlaps. They ask that the
camera's view, both windows, the drain hole and the ribbon are free, that the half goes straight in and out, and
that the whole ball fits without the stop. Then they push the half 1 mm each way and turn it 2 degrees, and each of those
must meet the stand. Two known-bad cases have to be caught. They prove the model, not a fit.

## Sources

Read on 27 December 2026: Raspberry Pi's drawing of the standard Camera Module 3, RP-008153-DS-1, for the board, its
socket at the top edge and its view of 66 by 41 degrees; its drawing of the 200 mm 15 to 22 pin cable, RP-008145-DS-1, for the ribbon's 16 mm
and its stiff end of 6.3 mm; its change notice PCN 36, which makes newer cables 11.5 mm wide for most of their length; and its
[camera software page](https://www.raspberrypi.com/documentation/computers/camera_software.html), for the contacts' side
and the turn by 180 degrees. The first two are linked from its
[design files](https://pip.raspberrypi.com/categories/1207-design-files). For the bend: Axon tests flat cable on a radius of 5 mm, read through a
search, and a common rule is ten times the cable's thickness, about 1.4 mm here. No bend figure was found for this very cable.

---
[Docs index](../../../docs/README.md) · Related: [the housing](../housing.md), [the screw test piece](../screw-test-piece/README.md), [connect the bench camera](../guides/connect-the-bench-camera.md)
