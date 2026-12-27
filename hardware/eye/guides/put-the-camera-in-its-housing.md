# Put the camera in its housing

> **How-to.** How to fit the camera alone into the front half of the ball and stand it on a table. It is for someone who
> can use a small screwdriver and a Raspberry Pi. **Elsewhere:** printing the ball's pieces is in
> [the housing doc](../housing.md#printing), and the stand is in [its own page](../camera-stand/README.md).

![The first set at a glance: the printed pieces, what you buy, your tools and the finished set](diagrams/put-the-camera-in-its-housing-overview.svg)

> **Nobody has done this with real parts yet.** It is worked out from the model and from the camera's bench runs.
> Where your pieces and these words disagree, trust the pieces and write down what you saw.

This is the first set: only the camera, standing still in the ball's front half. The ball stays open at the back, with no
motor and no windows. It is for indoors only. The motion sensor and the radar stay on their own stands, because their
places are in the pipe, and the pipe isn't ready.

## What you need

| What | Which |
|---|---|
| Printed, without brass inserts | the ball's front half, `no-insert/ball_front-no-insert.stl` |
| Printed, without brass inserts | the camera's carrier with the 20.4 mm notch, `no-insert/ball_camera_carrier-no-insert.stl`, and its cover, `b7/cam_cover.stl` |
| Printed | the camera's stand, `camera-stand/cut/camera_stand.stl`, and its loose stop, `camera-stand/cut/camera_stop.stl` |
| Bought | 2 screws M2.5 x 8 and 2 screws M2.5 x 6 |
| Bought | the Camera Module 3 with the standard lens, and its 200 mm ribbon, 22 pins to 15 |
| Tools | a small screwdriver, tweezers, a scraper or knife, double-sided tape and plain tape |

You also need the Pi Zero 2 WH with its card and supply, set up as in
[connect the bench camera](connect-the-bench-camera.md). That guide also shows which way round the ribbon goes.

![The steps: clean the pieces, ribbon into the camera, test picture, cover, front half, stand, second picture and minding the heat](diagrams/put-the-camera-in-its-housing-steps.svg)

## Check before you start

1. Leave the camera on its present bench stand until it has had three tries there: a printed page read at 25 cm, 1 m and
   3 m, ten photos in the dark, and opening the camera ten times.
2. Print [the screw test piece](../screw-test-piece/README.md) and try it. It shows whether these screws hold in the
   plastic you use.

## Clean the pieces

3. Loosen the tongue of support in the carrier's notch.
4. Pull all the support straight out of the pocket's open side. Never lever against the thin wall over the notch.

   ![The carrier's support coming out, straight out of the pocket's open side](pictures/carrier-support-out.png)

5. Scrape the pocket's ceiling flat. The camera's board sits against it, so a bump there tilts the camera.
6. Scrape both ledges in the front half's two window recesses flat.
7. Trim the front half's brim flush all round its flat face, above all along the bottom edge, which sits in the stand's
   rails. Trim the top edge just as well, for when the half is turned over.
8. If the slicer put support in the small drain hole, break it out, and see that the hole is open right through.
9. Check that the carrier's four screw holes and the front half's holes are empty.
10. Drop the stop into its slot in the stand by hand. If it is tight, sand it.
11. Set the empty front half in the stand once. It mustn't rock. Then lift it out again.

## Put the camera in the carrier

12. Shut the Pi down, wait for it to finish, and pull its power lead out.
13. Plug the wide end of the ribbon into the camera, its metal contacts toward the camera's board.
14. Close the camera's locking strip. The ribbon can't go in once the camera is in the carrier.
15. Lay the camera and ribbon together into the carrier from the back, the lens through the opening and the ribbon out
    through the notch. Let the ribbon bend in a round curve, never a sharp fold.
16. Hold the board in with a finger, turn the carrier lens up, and set it on a clean, dry table that doesn't conduct.
17. Plug the narrow end of the ribbon into the Pi.
18. Plug in the Pi's supply.
19. Take a test picture with `rpicam-still -n -o test.jpg`, and open `test.jpg`. Don't touch the camera or ribbon while
    the Pi has power.
20. Shut the Pi down and pull its power lead out.
21. Open the Pi's locking strip and pull the ribbon out of the Pi.

If the Pi found no camera, check both ends of the ribbon now, with the Pi unplugged, and go back to step 17. On the
bench, on 24 December 2026, the Pi found the camera only
[after its ribbon was seated again](../bench/2026-12-24-camera-pir-radar/README.md). This is the easy moment for it,
while the camera can still come out.

22. Hold the board in with a finger as you turn the carrier over, because nothing else holds it.
23. Lay the cover on the back of the camera, its four small posts down.
24. Turn in the two M2.5 x 6. Stop when each head touches, because the plastic is the thread.

## Fit the carrier in the front half

25. Hold the carrier in the front half, its two ears and the ribbon at the top, the lens in the middle of its window hole.
26. Hold the ribbon aside, away from the screwdriver.
27. Turn the two M2.5 x 8 through the ears into the two posts. Stop when each head touches.

    ![The carrier screwed into the front half, with the ribbon leaving over the camera's top edge](pictures/carrier-in-the-front-half.png)

The ribbon now bends back over the camera's top edge and leaves through the open back. About 170 of its 200 mm is left.

## Stand it on the table

28. Stick the stand's foot down with double-sided tape, the front of the foot at the table's edge. The camera sees the
    table from about 175 mm ahead, and a pull on the cable can carry a loose stand off.
29. Drop the stop into its slot, its fork open to the top.
30. Lower the front half straight down, its flat face just behind the lip, until the post at the lower back sits in the
    fork. Nothing is screwed here.

    ![The front half standing in the camera's stand, the ribbon leaving through the open back](pictures/camera-on-its-stand.png)

31. Stand the Pi flat about 50 mm behind the stand's foot. Much further, and the ribbon is taut and pulls on the half.
32. Tape the ribbon to the table behind the stand with plain tape, leaving its bend loose.
33. Plug the narrow end of the ribbon into the Pi.
34. Plug in the Pi's supply.
35. Take a second test picture, the same way as the first.

If the Pi finds no camera now, shut it down, pull the power lead and check the Pi's end first. Seating the camera's end
again means lifting the half out and taking the camera out of its carrier. When a screw goes back into a hole it has
been in, turn it backwards until you feel a small click, and only then forwards.

**The picture comes out upside down.** With the ribbon at the bottom the picture is the right way up, and in this
housing the ribbon side is up. For a test picture, `rpicam-still -n --rotation 180 -o test.jpg` turns it. For Nagwag the
setting is `CameraStill:Mounting = UpsideDown`, but it isn't in the software yet. Until it is, lift the half out, turn it
the other way up and set it back. The stop has a second fork for the post that is then at the bottom.

## Mind the heat

**Until the Eye can stop itself when it gets too warm:**

- The back stays open, and somebody stays near, never overnight.
- The Eye's light stays off.
- The camera isn't kept open, and no photos are taken in a loop.
- Take one photo first, then ten. Read the camera's temperature each time, and take no more once it reads 50 °C.
- The power is off before the camera's ribbon cable is touched.

To read the temperature, take the photo with `rpicam-still -n -o test.jpg --metadata -` and look for the
`SensorTemperature` it prints. That is the camera chip's own reading, with no stated accuracy. Pull the plug at once if
anything smells or is too hot to keep a finger on.

By [the housing's sums](../housing.md#how-heat-builds-up), a closed ball with its light on warms the camera too much, and
they haven't been checked by a measurement. Nobody has measured it with the back open either. The heat test comes before
the ball is ever closed.

On 27 December 2026, on the open bench stand, seven single photos taken shortly after one another read 31 to 37 °C at the
camera's sensor. There is no bench record yet. It says nothing about the housing, since that was another place, and
single photos aren't a camera left running.

## If something doesn't fit

**A screw hole is too tight.** Open it by hand with a 2.2 mm drill bit, then with a 2.3. Never use a machine. The screw
test piece's "don't drill" is for that test only.

**The two holes for the carrier are too loose.** An M3 x 8 goes in the same hole, with the carrier's ears opened to
3.3 mm. M3 screws aren't in the list above.

---
[Docs index](../../../docs/README.md) · Related: [the camera's stand](../camera-stand/README.md), [connect the bench camera](connect-the-bench-camera.md), [the housing](../housing.md), [Eye guides](README.md)
