# Connect the bench camera

> **How-to.** How to connect the Pi Zero 2 WH, its camera and its supply on a desk and take a first picture, for
> someone who can already set up a Raspberry Pi. **Elsewhere:** the lights, sensors and power wiring are in
> [the wiring doc](../electronics/wiring-and-electrical-review.md); the casing is in [Assemble the Eye](assemble-the-eye.md).

![Connect the bench camera at a glance: the Pi, the camera and its ribbon, the supply and the first picture](diagrams/connect-the-bench-camera-overview.svg)

Start in daylight on a clean, non-conductive surface. Set out the Pi Zero 2 WH, a microSD card with Raspberry Pi OS
installed, the Camera Module 3 NoIR Wide, the 200 mm Standard–Mini camera ribbon and a dedicated 5 V, 2.5 A micro-USB
supply. Leave the infrared lights unplugged. You can take a first picture before printing the case.

[Download the picture guide with parts and numbered connections](../electronics/Eye-one-supply-wiring-guide.pdf).

![The wall adapter cable goes into PWR IN. The wide ribbon end plugs into the camera and the narrow end into the Pi](../electronics/bench-camera-plugs.png)

![The five steps, from unplugging the Pi to the first picture, with the shutdown path if no camera appears](diagrams/connect-the-bench-camera-steps.svg)

1. **Unplug the Pi.** Turn the board so the long double row of pins is at the top and the three
   metal sockets are along the bottom, as drawn. Slide the prepared microSD card into the slot
   on the short left edge. If the card is blank, [install Raspberry Pi OS](https://www.raspberrypi.com/documentation/computers/getting-started.html)
   first. Set up remote access if you will control the Pi from another computer.
2. **Wide ribbon end → camera.** Turn the lens away from you. Find the long narrow socket on
   the back. Ease both ends of its locking strip out evenly until it stops. Leave it attached.
   Slide the wide end straight in with **15 metal contacts facing the camera board**. Push
   the strip back evenly to lock it.
3. **Narrow ribbon end → Pi.** Find the thin socket on the short right edge opposite the card.
   This is the camera connector, labelled CSI in the picture. Open its locking strip. Slide
   the narrow end straight in with **22 metal contacts facing away from the locking strip**.
   Close the strip. Leave a gentle curve in the ribbon. If either end sits crooked, reopen the
   strip and reseat it before applying power.
4. **Pi supply → PWR IN.** Of the two matching small sockets along the bottom, use the one on
   the **right**, nearest the camera ribbon. Leave the USB accessory socket empty. Plug the
   micro-USB lead into PWR IN and switch on the Pi supply.
5. **Check the picture.** In a terminal on the Pi, run `rpicam-hello --list-cameras`.
   If it lists the camera, run `rpicam-still -o test.jpg` and open `test.jpg`. If no camera
   appears, shut down the Pi, wait for shutdown to finish and unplug it before checking both
   ribbon ends. Do the same before removing the camera. Open the strips before pulling the ribbon.

See [Raspberry Pi’s illustrated setup](https://www.raspberrypi.com/quickstart/raspberry-pi-camera-module-3/)
for the latches and [The MagPi 139, page 57](https://www.roc-ham.net/wp-content/uploads/2024/03/MagPi139.pdf#page=57)
for the Pi ports.

## What comes next

Add only the lights next. Use one 940 nm emitter in each of the four holders. Follow the wire-by-wire picture in
[the wiring doc](../electronics/wiring-and-electrical-review.md#wire-four-ir-leds-from-the-pis-5-v-pins), which wires the four IR LEDs from the Pi's 5 V pins. Start with the top two
emitters and leave the sensors unplugged for this test.

Leave the other connectors empty and the integrated enclosure unpowered. The Eye's real night light is
[the infrared illuminator](../electronics/ir-driver/README.md): forty 940 nm LEDs on a 24 V pack. It is drawn and
reviewed but not built, so it isn't part of this guide, and its bench checks come first. Its harness takes pin 4 (5 V)
and pin 14 (ground) of the Pi's header, so the four desk-demo LEDs on pins 4 and 6 come off before that harness is
fitted, as [the electrical review](../electronics/wiring-and-electrical-review.md#electrical-review-before-integration)
says. The earlier 850 nm stars, the LDD driver and the buck voltage converter belong to the held ring and stay
disconnected. What each needs checked first is in that review too.

---
[Docs index](../../../docs/README.md) · Related: [Eye guides](README.md), [Assemble the Eye](assemble-the-eye.md)
