# Put the camera in its housing

> **How-to.** How to fit the camera alone into the front half of the ball and stand it on a table. It is for someone who
> can turn a small screw and use a Raspberry Pi. **Elsewhere:** printing the ball's pieces is in
> [the housing doc](../housing.md#printing), and the stand is in [its own page](../camera-stand/README.md).

![The first set at a glance: the printed pieces, what you buy, your tools and the finished set](diagrams/put-the-camera-in-its-housing-overview.svg)

> **Don't close the ball with M2.5 x 20 screws yet.** The aluminium that will carry the ball's light belongs under their
> heads, and it isn't there. By the drawing, each screw would go about 2 mm deeper than it should and meet the end of its
> hole before it clamps. To try the ball's front and back halves together, hold them by hand. This is from the drawing,
> not tried.

> **Part of this has been done once with real parts.** On 27 December 2026 the Eye's working camera, with its ribbon, was
> [built into the printed front half](../bench/2026-12-27-camera-in-the-front-half/README.md), which stands upright in the
> printed [stand](../bench/2026-12-27-camera-stand-and-holders/README.md). Turned by 180 degrees, its pictures are upright
> and show no edge of the housing's face. The ribbon isn't taped yet, and its pull isn't measured. By photos the cover is
> on, and no cracks were seen by eye round the four screws. Their length and tightness aren't known. The steps were worked
> out from the model and the camera's bench runs. Where your pieces and these words disagree, trust the pieces and
> write down what you saw.

This is the first set: only the camera, standing still in the ball's front half. The ball stays open at the back, with no
motor and no windows. It is for indoors only. The motion sensor and the radar stay on their own stands, because their
places are in the pipe, and the pipe isn't ready.

## What you need

| What | Which |
|---|---|
| Printed, without brass inserts | the print "ball front": the ball's front half, `no-insert/ball_front-no-insert.stl` |
| Printed, without brass inserts | the plate "camera carrier and small pieces", or "camera carrier and cover": the camera's carrier with the 20.4 mm notch, `no-insert/ball_camera_carrier-no-insert.stl`, and its cover, `b7/cam_cover.stl` |
| Printed, PETG | the plate "camera stand": the camera's stand, `camera-stand/cut/camera_stand.stl`, and its loose stop, `camera-stand/cut/camera_stop.stl` |
| Bought | 2 screws M2.5 x 8 and 2 screws M2.5 x 6 |
| Bought | the Camera Module 3 with the standard lens, and its 200 mm ribbon, 22 pins to 15 |
| Tools | the key or screwdriver that fits your screws, tweezers, a scraper or knife, double-sided tape and plain tape |

The names in quotes are those of the prepared print files. The plate "camera carrier and small pieces" also holds the
right pin, the joint board's carrier, the cable comb, a blank cap and the air sensor's holder. None of them is needed
here, so put them away.

**The screws.** Cross, Allen or slotted heads all do. The head must be flat underneath, at most 6 mm wide and 3 mm high,
because that leaves room beside the ribbon and behind the cover. The length is measured from under the head. Don't use a
cone-shaped (countersunk) head, which can split the plastic. Don't use washers or any other length. Wipe any oil off the
screws. Black steel screws will do for this indoor set, but not for the outdoor Eye, because they resist rust only a
little.

**The tool for the head.** A cross head takes a bit that fills the cross without play, mostly PH1. A cylinder Allen head
takes a 2 mm key and a dome a 1.5 mm key. A slotted head takes a small slotted screwdriver. For the screws through the
carrier's ears, use a tool with a shaft of 40 mm or longer.

You also need the Pi Zero 2 WH with its card and supply, set up as in
[connect the bench camera](connect-the-bench-camera.md). That guide also shows which way round the ribbon goes.

![The steps: clean the pieces, ribbon into the camera, test picture, cover, front half, stand, second picture and minding the heat](diagrams/put-the-camera-in-its-housing-steps.svg)

## Check before you start

1. Leave the camera on its present bench stand until it has had three tries there: a printed page read at 25 cm, 1 m and
   3 m, ten photos in the dark, and opening the camera ten times.
2. Print [the screw test piece](../screw-test-piece/README.md) and try rows B and D with these same screws. Both must
   come out good. If one doesn't, stop: the hole's width has to change first.

## Clean the pieces

3. Loosen the tongue of support in the carrier's notch.
4. Pull all the support straight out of the pocket's open side. Never lever against the thin wall over the notch.

   ![The carrier's support coming out, straight out of the pocket's open side](pictures/carrier-support-out.png)

5. Scrape the pocket's ceiling flat. The camera's board sits against it, so a bump there tilts the camera.
6. Scrape both ledges in the front half's two window recesses flat. The support leaves small stubs and threads there. This
   set has no windows, so they do no harm yet, but a window would rock on them.
7. Trim the front half's brim flush all round its flat face, above all along the bottom edge, which sits in the stand's
   rails. Trim the top edge just as well, for when the half is turned over.
8. See that the small drain hole, in the middle of the half's bottom, is open right through. Push a wooden toothpick in
   gently from outside. If support or a thread is in it, push that out.
9. Check that the carrier's four screw holes and the front half's holes are empty.
10. Drop the stop into its slot in the stand by hand. If it is tight, sand it.
11. Set the empty front half in the stand once. It mustn't rock. Then lift it out again.

## Put the camera in the carrier

12. Shut the Pi down, wait for it to finish, and pull its power lead out.
13. Touch earthed bare metal before you pick up the bare camera board, and hold the board by its edges. The outside of an
    undamaged appliance with a three-pin plug will do, plugged in and switched off. Never touch anything inside a socket
    or a plug. Do the same each time you come back to the board.
14. Plug the wide end of the ribbon into the camera, its metal contacts toward the camera's board.
15. Close the camera's locking strip. Do this before the camera goes into the carrier. Nobody has tried yet whether the
    ribbon still goes in after that.
16. Lay the camera and ribbon together into the carrier from the back, the lens through the opening and the ribbon out
    through the notch. Let the ribbon bend in a round curve, never a sharp fold.
17. Hold the board in with a finger, turn the carrier lens up, and set it on a clean, dry table that doesn't conduct.
18. Plug the narrow end of the ribbon into the Pi.
19. Plug in the Pi's supply.
20. If the Eye's service is running, stop it before each test picture. Only one program can use the camera at a time.
    Take a test picture with `rpicam-still -n -o test.jpg`, and open `test.jpg`. Don't touch the camera or ribbon while
    the Pi has power.
21. Shut the Pi down and pull its power lead out.
22. Open the Pi's locking strip and pull the ribbon out of the Pi.

If the Pi found no camera, check both ends of the ribbon now, with the Pi unplugged, and go back to step 18. On the
bench, on 24 December 2026, the Pi found the camera only
[after its ribbon was seated again](../bench/2026-12-24-camera-pir-radar/README.md). This is the easy moment for it,
while the camera can still come out.

23. Hold the board in with a finger as you turn the carrier over, because nothing else holds it.
24. Lay the cover on the back of the camera, its four small posts down. It must lie flat by itself. Don't pull it down with
    the screws.
25. Turn in the two M2.5 x 6, at the two ears that stand closer together.
    With an Allen key, put it fully in, without play, with its long arm in the screw's head.
    Twist that arm with two fingertips. Never use it as a lever: it is far too strong for plastic, and it would sweep
    into the ribbon. With a cross head, press firmly and straight down and turn slowly. If the bit starts to climb out,
    stop, and press harder before turning on. Stop altogether if it needs a push your fingers can't keep up, or the
    plastic turns white. Whatever the head, stop when it touches, with no extra turn, because the plastic is the thread.

## Fit the carrier in the front half

26. Hold the carrier in the front half, the two ears that stand further apart and the ribbon at the top, the
    lens in the middle of its window hole.
27. Hold the ribbon aside, away from your tool.
28. Turn the two M2.5 x 8 through the ears into the two posts, with the tool straight and the ribbon still held aside.
    Turn them the same gentle way, and stop when each head touches.

    ![The carrier screwed into the front half, with the ribbon leaving over the camera's top edge](pictures/carrier-in-the-front-half.png)

The ribbon now bends back over the camera's top edge and leaves through the open back. About 170 of its 200 mm is left.

## Stand it on the table

29. Stick the stand's foot down with double-sided tape, the front of the foot at the table's edge. The camera sees the
    table from about 175 mm ahead, and a pull on the cable can carry a loose stand off.
30. Drop the stop into its slot, its two forks open to the top. One fork is in the middle and one is to the side.
    Seen from the back, the side one goes on the right, because it takes the post in step 31.
31. Lower the front half straight down, its flat face just behind the lip, until the post at the lower back sits in the
    side fork. Nothing is screwed here.

    ![The front half standing in the camera's stand, the ribbon leaving through the open back](pictures/camera-on-its-stand.png)

32. Stand the Pi flat about 50 mm behind the stand's foot. Much further, and the ribbon is taut and pulls on the half.
33. Tape the ribbon to the table behind the stand with plain tape, leaving its bend loose.
34. Plug the narrow end of the ribbon into the Pi.
35. Plug in the Pi's supply.
36. Take a second test picture, the same way as the first.

If the Pi finds no camera now, shut it down, pull the power lead and check the Pi's end first. Seating the camera's end
again means lifting the half out and taking the camera out of its carrier. When a screw goes back into a hole it has
been in, turn it backwards until you feel a small click, and only then forwards.

**The picture comes out upside down.** With the ribbon at the bottom the picture is the right way up, and in this
housing the ribbon side is up. For a test picture, `rpicam-still -n --rotation 180 -o test.jpg` turns it.

For Nagwag, set `CameraStill:Mounting` to `UpsideDown`, as
[the camera's settings guide](../../../docs/guides/set-the-camera-on-the-bench.md) shows. It is `Upright` until you do, and
a change takes a restart of the service. If your Eye's version is older than this setting, it doesn't have it: lift the
half out, turn it the other way up and set it back. The stop has a second fork for the post that is then at the bottom.
Do one or the other. With the setting on, the half stays ribbon side up. If you turn the half, leave the setting at
`Upright`.

## Mind the heat

**Until the bench has shown that the Eye slows down and stops when it gets too warm:** its program does so now, but
that has only been tried on pretend chips. A photo you take yourself with `rpicam-still` isn't held back by it at all.

- The back stays open, and somebody stays near, never overnight.
- The Eye's light stays off.
- The camera isn't kept open, and no photos are taken in a loop.
- Take one photo first, then ten. Read the camera's temperature each time, and take no more once it reads 50 °C.
- The power is off before the camera's ribbon cable is touched.

To read the temperature, take the photo with `rpicam-still -n -o test.jpg --metadata -` and look for the
`SensorTemperature` it prints. That is the camera chip's own reading, with no stated accuracy. Pull the plug at once if
anything smells or is too hot to keep a finger on.

By [the housing's sums](../housing.md#how-heat-builds-up), a closed ball with its light on warms the camera too much, and
they haven't been checked by a measurement. Nobody has run a heat test in the ball with its back open either. The heat
test comes before the ball is ever closed.

On 27 December 2026, on the open bench stand, seven single photos taken shortly after one another read 31 to 37 °C at the
camera's sensor. There is no bench record of those seven. On the same stand that day, 17 or 18 photos within a minute took
the camera from about 33 to 44 or 45 °C, as
[the bench record](../bench/2026-12-27-lens-places-and-camera-openings/README.md) shows. In the front half, with the back
open, ten photos in a row took it from 34 to 43 °C, the room's temperature not measured, as
[that run's bench record](../bench/2026-12-27-camera-in-the-front-half/README.md) shows. That one short run doesn't say
how warm it gets over longer, and in the housing it may warm faster. So take the photos slowly, and read the temperature
each time.

## If something doesn't fit

**A screw hole is too tight.** Open it by hand with a 2.2 mm drill bit, then with a 2.3. Never use a machine. The screw
test piece's "don't drill" is for that test only.

**The two holes for the carrier are too loose.** An M3 x 8 goes in the same hole, with the carrier's ears opened to
3.3 mm. M3 screws aren't in the list above.

---
[Docs index](../../../docs/README.md) · Related: [the camera's stand](../camera-stand/README.md), [connect the bench camera](connect-the-bench-camera.md), [the housing](../housing.md), [Eye guides](README.md)
