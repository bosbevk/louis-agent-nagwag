# Connect the bench camera

> **How-to.** How to connect the Pi Zero 2 WH, its camera and its supply on a desk and take a first picture, for
> someone who can already set up a Raspberry Pi. **Elsewhere:** the sensors and power wiring are in
> [the wiring doc](../electronics/wiring-and-electrical-review.md); the casing is in [the housing doc](../housing.md).

> **Note.** The Eye has no infrared light. Fit no infrared part. One ordinary white light is planned in the moving ball, and
> a strong light on top of the body comes last; neither is built or designed yet. The camera is the standard Camera Module 3,
> 66 degrees across (75 degrees corner to corner).

![Connect the bench camera at a glance: the Pi, the camera and its ribbon, the supply and the first picture](diagrams/connect-the-bench-camera-overview.svg)

Start in daylight on a clean, non-conductive surface. Set out the Pi Zero 2 WH, a microSD card with Raspberry Pi OS
installed, the standard Camera Module 3, the 200 mm Standard–Mini camera ribbon and a dedicated 5 V, 2.5 A micro-USB
supply. You can take a first picture before printing the case.

[Download the picture guide with parts and numbered connections](../electronics/Eye-one-supply-wiring-guide.pdf). Only its camera and power pages apply. It lists the NoIR Wide and four 940 nm LEDs, and its LED pages are a record: wire none of them.

![The wall adapter cable goes into PWR IN. The wide ribbon end plugs into the camera and the narrow end into the Pi](../electronics/bench-camera-plugs.png)

![The five steps, from unplugging the Pi to the first picture, with the shutdown path if no camera appears](diagrams/connect-the-bench-camera-steps.svg)

1. **Unplug the Pi.** If sensor wires are on the Pi's long pins, take them off first: pins 2, 9, 16 and 18, and 8 or 10
   if anything is there. Nobody has measured those sensors yet, and 5 V on a signal pin can kill the Pi. Turn the board
   so the long double row of pins is at the top and the three metal sockets are along the bottom, as drawn. Slide the
   prepared microSD card into the slot on the short left edge. If the card is blank,
   [install Raspberry Pi OS](https://www.raspberrypi.com/documentation/computers/getting-started.html) first. Set up
   remote access if you will control the Pi from another computer.
2. **Wide ribbon end → camera.** Peel the blue film off the lens. If the camera came with a ribbon already in it, open
   the strip and take that ribbon out: its other end doesn't fit the Pi Zero. Turn the lens away from you. Find the long
   narrow socket on the back. Ease both ends of its locking strip out evenly until it stops. Leave it attached. Slide the
   wide end straight in with **15 metal contacts facing the camera board**. Push both ends of the strip back evenly to
   lock it.
3. **Narrow ribbon end → Pi.** Find the thin socket on the short right edge opposite the card. This is the camera
   connector, labelled CSI in the picture. Gently ease its locking strip out at both ends,
   evenly, until it stops, and leave it attached. This one is more delicate than the camera's. Slide the narrow end
   straight in with **22 metal contacts facing away from the locking strip**. Close the strip at both ends, evenly. Leave
   a gentle curve in the ribbon. If either end sits crooked, reopen the strip and reseat it before applying power.
4. **Pi supply → PWR IN.** Of the two matching small sockets along the bottom, use the one on the **right**, nearest the
   camera ribbon. Leave the USB accessory socket empty. Fix the camera in its stand or tape its board's edge down, so it
   can't fall or touch metal. Don't touch the camera or its ribbon while it has power. Plug the micro-USB lead into PWR
   IN and switch on the Pi supply. Pull the plug at once if anything smells or is too hot to keep a finger on. The Pi's
   own square chip getting warm is normal.
5. **Check the picture.** If the Eye's service is running, stop it first. Only one program can use the camera at a time.
   In a terminal on the Pi, run `rpicam-hello --list-cameras`. The list must show `imx708`. If
   the name also has `wide` or `noir` in it, it is the wrong camera, so stop. Then run `rpicam-still -n -o test.jpg` and
   open `test.jpg`. If no camera appears, shut down the Pi, wait for shutdown to finish and unplug it before checking
   both ribbon ends. Do the same before removing the camera. Open the strips before pulling the ribbon.

**Putting sensor wires back.** Shut down and pull the plug. Put back only the wire from breadboard row 12, on pin 2, and
the one from row 17, on pin 9. Don't plug in yet. Go on from step 1 of
[connecting the PIR and the radar](../electronics/connect-the-pir-and-radar.md), which says when each other wire may go
on.

See [Raspberry Pi’s illustrated setup](https://www.raspberrypi.com/quickstart/raspberry-pi-camera-module-3/)
for the latches and [The MagPi 139, page 57](https://www.roc-ham.net/wp-content/uploads/2024/03/MagPi139.pdf#page=57)
for the Pi ports.

## What comes next

Leave the other connectors empty and the integrated enclosure unpowered. The infrared lights, the four-LED desk demo
and [the infrared illuminator](../electronics/ir-driver/README.md) are dropped, so don't wire any of them. The earlier
850 nm stars, the LDD driver and the buck voltage converter belong to the held ring and stay disconnected. What each
needs checked first is in [the electrical review](../electronics/wiring-and-electrical-review.md#electrical-review-before-integration).

---
[Docs index](../../../docs/README.md) · Related: [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md), [Eye guides](README.md), [the housing](../housing.md)
