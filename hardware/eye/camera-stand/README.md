# The camera's stand

This is a how-to: put the camera in the front half of the ball, and stand that half on a table. The camera is then in its
real housing and looks out through its real window, long before the motors, the light and the pipe are ready.

![The camera's stand at a glance: the parts, how it holds, how it prints and what isn't known yet](diagrams/camera-stand-overview.svg)

**It is draft 0.1, and nothing here has been printed or tried.** It is for indoors. The back stays open, so that the
camera can keep cool until the heat has been measured.

![The camera in the ball's front half, on its stand, with the ribbon leaving through the open back](pictures/camera-on-its-stand.png)

## How it holds

The front half simply lies in four rails, cut to its round outside. It is heavier in front than behind, so left alone it
would nod forward onto its face. To nod, its lower back edge has to move backward, and the loose orange **stop** stands
right behind that edge. Its two arms reach up beside the half's back edge, so a push on the face doesn't nod it back either. The stop also has a fork that grips one of the half's three closing posts, so the half can't roll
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
| Nozzle and bed temperature | 245 °C; the bed at 80 °C for the first layer, then 75 |
| Flow limit, "max volumetric speed" | 8 mm³/s |
| Fans | 40 to 90 per cent, and off for the first 3 layers |
| Sliced | both on one plate: 53.79 g, 1 h 53 min 34 s |

## Try it empty first

Trim the brim off the front half with a knife until its edge is flush. The bottom edge matters most: it sits in the rails,
which leave 0.4 mm of room, and behind the lip, which leaves 0.5. If you turn the half over later, its top edge sits
there, so trim that too.

Then drop the stop into its slot. It must go in by hand; sand its faces if it is tight. Set the empty half in and push at
its sides. It mustn't rock. If it does, look for a bit of brim or support on the round outside first.

The Eye's earlier prints say nothing about this fit. The [PIR's holder](../bench/2026-12-22-pir-holder-pla/README.md) and the
[Pi's bracket and stand](../bench/2026-12-22-pi-bracket-and-stand-pla/README.md), both of 22 December, are flat pieces in PLA, and
this is a round one in ASA lying in PETG.

## Put it together

Switch the Pi off and pull its power lead out first.

1. Take the support out of the carrier: first the tongue in the notch, then all of it through the pocket's open side. Never
   lever against the wall over the notch. A ribbon must lie loose in there.
2. Plug the wide end of the ribbon into the camera, its metal contacts toward the camera's board, and close the strip. The
   ribbon can't go in later, when the camera is in the carrier.
3. Lay the camera in the carrier's pocket from the back, the lens through the opening and the ribbon in the notch. Don't
   fold the ribbon sharply where it leaves the camera: let it bend in a round curve, about as wide as a finger.
4. Plug the ribbon into the Pi, switch it on and take one test picture. On the bench the Pi once found the camera only
   after its ribbon was plugged in again, and later that means taking the camera out. Then switch the Pi off, pull its
   power lead out, and pull the ribbon out of the Pi.
5. Lay the cover on the camera's back, posts down, and turn in the two M2.5 x 6. Stop when they touch.
6. Hold the carrier in the front half, its two ears and the ribbon at the top and the lens in the middle of its window.
   Hold the ribbon aside, away from the screwdriver, and turn in the two M2.5 x 8.
7. Stick the stand's foot down with double-sided tape, its front at the table's edge. The lens stands about 66 mm above the
   table, and farther back on it the camera sees the table from about 175 mm in front of the lens.
8. Drop the stop into its slot in the stand, the fork open to the top.
9. Lower the front half straight down, the flat face just behind the lip, until the post at the lower back sits in the fork.
10. Put the Pi about 50 mm behind the foot. At 100 mm the ribbon would be taut: the straight way there is 169 mm, and about
   170 of its 200 are left outside the half. Plug the narrow end of the ribbon in, and tape the ribbon to the table.
   [The bench guide](../guides/connect-the-bench-camera.md) shows which way round.
   Switch the Pi on and take the second test picture.

**The picture comes out upside down.** The camera gives an upright picture with its ribbon at the bottom, and the ball holds it
with the ribbon at the top. For a test picture, ask Pi's camera program to turn it, with `--rotation 180`.

When Nagwag takes the pictures, do one of these two things, never both, or the picture is upside down again:

- Use Nagwag's setting for it, `CameraStill:Mounting` with the value `UpsideDown`.
  [Set the camera on the bench](../../../docs/guides/set-the-camera-on-the-bench.md) shows how. It works once a version of
  Nagwag that has the setting is on the Eye.
- With an older version, turn the half the other way up in the stand: lift it out, turn it and set it back. The stop has a
  second fork for the post that is then at the bottom.

**With the whole ball.** Lift the half out, pull the stop out, and the closed ball fits in the same rails, resting against
the lip. It only rests there well with the light's metal in its back. Without the metal the closed ball is still heavier in
front, and it rolls forward. Without the stop nothing but friction keeps the ball from rolling sideways either.

## How hard you can knock it

These are sums, not tests. They take the half with its camera at 49 g, from its sliced weight, and guess 60 g for the
printed stand and its stop.

| What happens | When |
|---|---|
| The stand slides over the table | first of all, at a push of about 30 g on smooth wood |
| The half lifts out of its rails sideways | at a lean of about 41 degrees, or a push of about 40 g at the ball's middle, 34 g where the ribbon leaves it and 20 g near its top |
| The whole stand tips sideways | at a lean of about 53 degrees, or a push of about 75 g at the camera's height |
| The whole stand tips forward | at a push of about 80 g at the camera's height |

So a finger moves it, a knock of the table doesn't throw it over, and a pull on a cable can carry it off. That is why
the foot and the ribbon are taped down. Then the half lifting out is the limit that is left. When it slides or is lifted out, the direction the camera looks in has changed: take a new test picture.

The half lies with 0.4 to 0.5 mm of room all round, and the stop has a little play in its slot, so the
fork lets it settle up to about 0.8 degrees off level. That doesn't make the
picture shake, but mark its place if you want to compare pictures.

## What isn't known yet

- Whether the half sits still in the rails when the ribbon pulls at it. A stiff ribbon is the likeliest thing to move it. If
  it does, tape the ribbon to the table behind the stand.
- Whether the first print of the half is round enough to touch all the rails. There is 0.4 mm of room.
- The ribbon's own height in its socket, and how tightly it may be bent. The model bends it on a radius of 5 mm.
- How warm the camera gets in here. [The guide's rules on heat](../guides/put-the-camera-in-its-housing.md#mind-the-heat) hold until
  that is measured.

## The files

| Path | What it is |
|---|---|
| `camera-stand.scad` | the source of both pieces, their checks and their pictures |
| `cut/camera_stand.stl`, `cut/camera_stop.stl` | the print files, each with its `.src`, the SHA-256 of the source it came from |
| `pictures/` | renders of the model |
| `export.sh` | exports both, runs the checks and draws the pictures |
| `checks.txt` | what the checks said, with the hash of each file they read |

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
[Docs index](../../../docs/README.md) · Related: [put the camera in its housing](../guides/put-the-camera-in-its-housing.md), [the housing](../housing.md), [the screw test piece](../screw-test-piece/README.md), [connect the bench camera](../guides/connect-the-bench-camera.md)
