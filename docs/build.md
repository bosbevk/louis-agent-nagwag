# Building a Nagwag

> **This guide is superseded. Do not build from it or order from it.** It describes an earlier design with two units, a camera in the main disc and a spotlight on an ESP32. The current design is in [the plan](plans/nagwag-plan.md) and in [how it is built](plans/nagwag-implementation.md). The prices here were read on 4 December 2026 and are kept as a record.

Read on 2026-12-04. Every price was read on the shop's own page that day and includes VAT unless a line says otherwise. Nothing has been ordered.

![The flat dark disc with the spotlight unit above it, thinking, someone there, danger](../hardware/pictures/nagwag-flat-disc-states.jpg)

The main unit is the flat dark disc. The other pictures in `hardware/pictures/` show earlier forms and are kept as the record.

## What a Nagwag is

A Nagwag is a night watcher for a gate or a wall. It is two units. The **main unit** is a flat dark disc, about 164 mm across, with the lens in its middle and a thin ring of light around its face that shows what the AI is doing: violet while it thinks, amber when someone is there, red for danger. It sees with a wide night camera, hears and speaks, and wakes when two sensors agree that something moved. The **spotlight unit** is a small ball that sits above it, turns to wherever the AI points it and shines a 10 W light at whoever is there. The two talk over Wi-Fi, so no wire runs between them.

The rule the whole build keeps is Louis's: every part is printed at home or bought in South Africa.

## What it costs

| | Incl VAT |
|---|---|
| Main unit, parts | R2 204.59 |
| Light strip for the halo and back light, a 5 m reel that serves about five units | R699.90 |
| Spotlight unit, parts | R928.98 |
| **First set, both units** | **R3 833.47** |
| Each later set, with its R118.98 share of the reel | about R3 252.55 |
| Once-off: printer and two rolls of filament | R5 099.93 |
| **First set with the printer** | **R8 933.40** |

Two things come on top. The dark face and the spotlight's small lens dome are cut or formed from tinted acrylic (see *What is made, not printed*). And each shop adds its delivery in the cart: PiShop and Communica show it only there, and the 3D Printing Store says an order over R1 500 may ship free.

## What is bought

### Main unit

| Part | What it does | Qty | Line incl VAT | Stock | Shop |
|---|---|---|---|---|---|
| [Raspberry Pi Zero 2 WH](https://www.pishop.co.za/store/raspberry-pi-boards/raspberry-pi-zero-2-wh-with-pre-soldered-header) | The board that runs it | 1 | R349.90 | 41 in stock | PiShop |
| [Camera Module 3 NoIR wide, 120°](https://www.pishop.co.za/store/raspberry-pi-cameras/raspberry-pi-camera-module-3-noir-wide-angle-120-lens) | Sees in the dark with infrared | 1 | R714.90 | 57 in stock | PiShop |
| [Camera adapter cable, 200 mm](https://www.pishop.co.za/store/csi-camera-cables/raspberry-pi-5-camera-adapter-cable-200mm) | Joins the camera to the board | 1 | R18.89 | 69 in stock | PiShop |
| [ReSpeaker 2-Mics Pi pHAT](https://www.pishop.co.za/store/respeaker-2-mics-pi-phat_0) | Two microphones and the speaker output, sits on the Pi | 1 | R357.90 | 7 in stock | PiShop |
| [HC-SR501 heat sensor](https://www.pishop.co.za/store/pir-infrared-motion-sensor-hc-sr501) | Feels body heat moving, up to 7 m | 1 | R21.90 | 310 in stock | PiShop |
| [M2.5 x 11 mm brass standoff](https://www.pishop.co.za/store/m25-x-11mm-male-female-hex-brass-standoff-spacer) | Holds the Pi off the dish. Sold in tens, enough for two units | 10 | R39.90 | 1 248 in stock | PiShop |
| [M2.5 nut](https://www.pishop.co.za/store/hex-nuts-m25-stst) | Locks the standoffs | 10 | R6.90 | 1 379 in stock | PiShop |
| [LD2410C radar](https://www.communica.co.za/products/bmt-ld2410c-24ghz-radar-sensor) | Senses movement through the plastic, up to 6 m | 1 | R115.00 | available | Communica |
| [32 GB microSD](https://www.communica.co.za/products/hkv-hs-tfc1-32gb-adpt) | Storage | 1 | R130.01 | available | Communica |
| [Infrared LED, 940 nm](https://www.communica.co.za/products/l-7113f3bt) | Night vision light the eye cannot see | 6 | R21.74 | available | Communica |
| [8 ohm enclosed speaker, 100 x 45 x 21 mm](https://www.communica.co.za/products/wvs-8-ohm-5w-enclosed-speaker) | Nagwag's voice | 1 | R89.00 | available | Communica |
| [5 V 3 A power supply](https://www.communica.co.za/products/psu-swmdt-5v-3a) | Feeds the whole unit | 1 | R195.50 | available | Communica |
| [PG7 cable gland](https://www.communica.co.za/products/cgp-pg7-01-bk) | Where the power cable enters, from below | 1 | R26.39 | available | Communica |
| [Wire](https://www.communica.co.za/products/cab01-22mbk), M3 screws and an [O-ring kit](https://www.communica.co.za/products/hkd-200pc-o-ring-kit-15-sizes) | Joining and sealing | 1 lot | R88.76 | available | Communica |
| [Threaded brass insert, pack of 5](https://3dprintingstore.co.za/products/threaded-bras-insert) | A metal thread melted into the print, so the screws can come out again | 2 | R27.90 | available | 3D Printing Store |
| **Main unit** | | | **R2 204.59** | | |
| [WS2812B colour light strip, 5 m, 160 LEDs a metre](https://www.pishop.co.za/store/5m-ws2812b-5050-rgb-non-waterproof-led-strip-individual-addressable-dc-5v-4144) | The halo (about 0.38 m) and the back light (about 0.47 m). One reel does about five units | 1 | R699.90 | 6 in stock | PiShop |

### Spotlight unit

| Part | What it does | Qty | Line incl VAT | Shop |
|---|---|---|---|---|
| [10 W white LED, 12 V](https://www.communica.co.za/products/bdd-rect-power-led-white-10w-12v) | The light, 900 to 1 000 lumens by its page | 1 | R49.00 | Communica |
| [1.5 ohm 5 W resistor](https://www.communica.co.za/products/knp5ws-1r5-5) | The LED's page asks for one on 12 V | 1 | R2.99 | Communica |
| [44 mm LED reflector](https://www.communica.co.za/products/acm-44mm-high-powr-led-reflector) | Narrows the light into a beam | 1 | R119.00 | Communica |
| [Heat sink SK427-50SA](https://www.communica.co.za/products/sk427-50sa) | Carries the LED's heat away | 1 | R62.10 | Communica |
| [Thermal paste](https://www.communica.co.za/products/wlp10g) | Between the LED and the heat sink | 1 | R36.80 | Communica |
| [MOSFET switch module](https://www.communica.co.za/products/hkd-mos-25a-max-heat-bed-module) | Lets the controller switch and dim the light | 1 | R100.00 | Communica |
| [D1 Mini ESP32](https://www.communica.co.za/products/bmt-d1-mini-esp-32-dev-board) | The spotlight's own Wi-Fi brain | 1 | R135.00 | Communica |
| [MG90 metal-gear servo](https://www.communica.co.za/products/cmu-micro-servo-4-8v-6v-mg90-180) | One turns the ball left and right, one tilts it | 2 | R110.00 | Communica |
| [16-LED colour ring](https://www.communica.co.za/products/bmt-ws2812-neopixel-ring-16-led) | The thin ring that shows the same state as the main unit | 1 | R32.00 | Communica |
| [12 V 2.55 A power supply](https://www.communica.co.za/products/psu-swm-12v-2-55a-smf) | Feeds the light | 1 | R166.75 | Communica |
| [USB car charger, 3.1 A](https://www.communica.co.za/products/bdd-usb-3-0-car-charger-3-1a) | Turns 12 V into 5 V for the controller and servos | 1 | R75.00 | Communica |
| [PG7 cable gland](https://www.communica.co.za/products/cgp-pg7-01-bk) | Where the cable enters | 1 | R26.39 | Communica |
| [Threaded brass insert, pack of 5](https://3dprintingstore.co.za/products/threaded-bras-insert) | Threads for the screws | 1 | R13.95 | 3D Printing Store |
| **Spotlight unit** | | | **R928.98** | |

### Once-off

| Item | Price incl VAT | Stock |
|---|---|---|
| [Creality Ender-3 V3 SE printer](https://3dprintingstore.co.za/products/creality-ender-3-v3-se-3d-printer), bed 220 x 220 mm, which the 164 mm dish fits | R4 499.95 | 6 available |
| [PETG 1 kg, black](https://3dprintingstore.co.za/products/creality-petg-filament-1kg-1-75mm-black) | R299.99 | 207 available |
| [PETG 1 kg, transparent](https://3dprintingstore.co.za/products/creality-petg-filament-1kg-1-75mm-transparent) | R299.99 | available |
| **Once-off** | **R5 099.93** | |

A soldering iron and solder are needed too, if there is none in the house. Communica's prices are shown before VAT in its product data and were multiplied by 1.15.

## What is printed

All of it in PETG, since the unit lives outdoors, and all of it fits the Ender's bed. A unit uses about 200 g of filament by our estimate, about R60.

| Printed piece | Unit | Filament | What it is |
|---|---|---|---|
| The body | Main | Black | The 164 mm round shell, 26 mm deep, with the thick rounded rim. Everything screws into it and it hooks onto the wall plate |
| The face carrier | Main | Black | The plate under the dark face. It holds the camera in the middle with the lens level with its collar, the infrared LEDs spread around it, and the radar |
| The halo diffuser | Main | Transparent | The thin ring just inside the rim that spreads the strip's light evenly |
| The back light channel | Main | Transparent | A ring behind the body that throws the glow onto the wall |
| The sensor cup | Main | Black | The small cup under the body that holds the heat sensor's 23 mm cap |
| The wall plate | Main | Black | Goes on the wall first, and the dish hooks onto it |
| The small dish | Spotlight | Black, sprayed silver | The 78 mm back plate with the thin light ring |
| The ball's two halves | Spotlight | Black | The 58 mm ball that holds the LED, reflector and heat sink |
| The pan and tilt bracket | Spotlight | Black | Holds the two servos and lets the ball turn and nod |

## What is made, not printed

Two pieces of dark smoke tinted acrylic, 3 mm thick, since a printer cannot make a clean see-through part.

- **The main unit's dark face**: a flat disc about 150 mm across with a hole in the middle for the lens. It is flat, so nothing is formed: [Plastic World](https://plasticworld.co.za/shop/perspex/) cuts Perspex to size on a quote, and a round disc can also be cut at home with a jigsaw and sanded.
- **The spotlight's lens dome**, 58 mm across. This is the only blown part left, and the two sections below say how it is made at home or by a maker. The main unit no longer needs a dome, so read the 110 mm sizes below as history.

## The dome, made at home

A dome is made by heating a flat piece of acrylic until it is soft, clamping it over a round hole and pushing air in from below, so it swells up through the hole like a bubble. This is called free blowing. The hole's width becomes the dome's width.

What the sources give as numbers, from a London art college's workshop page: the oven at 165 °C, the sheet in it for 10 minutes, and then 30 to 60 seconds to work before it cools. For a perfect half ball the height is half the width, and they set their height stop 6 mm above that. A school technology page adds the two things that make it work: a rubber mat under the sheet, since the seal "must be perfect", and air let in slowly, since too much makes the dome burst. A maker who wrote his up softened the sheet in a toaster oven and blew it with a rig made of pipe fittings.

**What to buy:**

| Thing | What for | Where |
|---|---|---|
| Dark smoke tinted cast acrylic, 3 mm, cut into squares of 170 mm and 110 mm. Ask for ten of each, since the first few will fail | The domes | [Plastic World](https://plasticworld.co.za/shop/perspex/), Johannesburg, an official Perspex stockist that cuts to size. Priced on its quote form |
| Two boards of 12 mm plywood, about 250 mm square | The jig. The top board gets the round hole, the bottom board gets the air inlet | A hardware store |
| A hole saw or a jigsaw | Cuts the 110 mm and 58 mm holes in the top boards, one board per size | A hardware store |
| A sheet of rubber or a silicone baking mat | The seal between the bottom board and the acrylic | A hardware or kitchen store |
| Four bolts with wing nuts, or four G-clamps | Clamp the top board down fast | A hardware store |
| A car tyre valve and a foot pump | The air. The valve is fitted through the bottom board | A hardware or motor spares store |
| A second-hand toaster oven with a thermostat | Heats the sheet. Use it outside, and never again for food | Second hand |
| Leather gloves and a face shield | The sheet is at 165 °C and a dome can burst | A hardware store |
| A stick marked at 61 mm and at 35 mm | The height stop: half the width plus 6 mm | Made |

**How to do it:**

1. Cut the hole in the top board and sand its edge smooth and slightly round, since the dome's rim copies it.
2. Fit the tyre valve through the middle of the bottom board and lay the rubber on top with a hole over the valve.
3. Peel the film off an acrylic square and heat it at 165 °C for 10 minutes.
4. With gloves on, lay it on the rubber, drop the top board over it and clamp. This has to take a few seconds.
5. Pump slowly until the top of the bubble reaches the mark on the stick, then hold the pressure until the dome is hard, about a minute.
6. Unclamp, cut the flange down to 10 mm (8 mm for the small one) and sand the edge.

The foot pump and tyre valve are our own choice for a home rig, and no source was read for them. The sources all use workshop compressed air. Expect the first few domes to be uneven, since every source says the height is learned by trying.

**If the home dome does not come out clean enough for the camera**, the fallback that still keeps the rule is a printed black shell with a small flat window of the same tinted acrylic in front of the lens.

## The dome, made for us

Three South African companies blow acrylic domes to order, by their own pages. A quote from one of them is the price.

| Maker | Where | What its page says | Contact |
|---|---|---|---|
| [Clear Design](https://www.cleardesign.co.za/custom-products/) | Maitland, Cape Town | Blows domes from heated acrylic, colours made to order. A minimum order applies to custom work, and its shop's own domes start at 200 mm | 021 511 0052, info@cleardesigndisplay.com |
| [Reflex Products](https://www.reflexproducts.co.za/services/) | Cape Town | Lists "Blow moulded domes" among its services | 021 511 9854, dionne@reflexproducts.co.za |
| [Plastic World](https://plasticworld.co.za/contact/) | Selby, Johannesburg | Custom Perspex work, one-offs or longer runs, with a quote form | 011 493 8492, info@plasticworld.co.za |

The request to send: two blown acrylic half domes with a flat flange, dark smoke tint, 3 mm thick. One 110 mm across and 55 mm high with a 10 mm flange, one 58 mm across and 29 mm high with an 8 mm flange. Two of each now, more later. Ask for their smallest dome, their minimum order and the price with delivery.

## What goes where

![The measured layout of the main unit](../hardware/pictures/nagwag-main-unit-layout-0.2-measured.png)

**Main unit, from the wall outwards.** (The layout picture above is the ball's, and is redrawn for the disc next. The parts inside are the same.) The wall plate is screwed to the wall and the body hooks onto it. Behind the body's rim, facing the wall, runs the back light strip in its clear channel. Inside the dish, flat against its floor, the Pi stands on four standoffs with the microphone board plugged on top of it. The speaker lies beside it along the bottom, facing a row of slots on the underside. The power cable comes in through the gland at the lowest point, next to a small drain hole. Under the dish, in its cup, the heat sensor looks down and out at the ground in front of the wall. Just inside the rim the halo strip runs in a circle under its clear diffuser. The face carrier closes the body. It carries the camera in its middle, with the front of the lens level with its collar so nothing clips the 120 degree view, the six infrared LEDs spread around the face away from the lens, and the radar flat behind the face. The dark acrylic face lies over the carrier, sealed with an O-ring, and hides everything but the lens.

**Spotlight unit.** The small dish is screwed to the wall about 150 mm above the main unit. In it sit the controller, the switch module and the 5 V charger, with the thin light ring around the edge. The bracket stands out from the dish. The first servo turns the ball left and right, the second nods it up and down. In the ball, from back to front: the heat sink, the LED pasted onto it, the reflector, then the small dark dome as the lens.

## How to build one

1. **Order the electronics first** and test them on a table: the Pi with its camera, the microphone board and the speaker, and the two sensors side by side at 6 m. This proves the parts before any plastic is printed.
2. **Get the acrylic.** Order the dark face disc cut to size, and either blow the spotlight's small dome at home or get the maker's real size. The printed parts are drawn to the acrylic that exists, not the other way round.
3. **Print the fit-test pieces**, thin slices that hold only the holes and posts: the Pi's four posts, the camera's seat, the face's seat. They take minutes. Change the fit and print again until each part drops in.
4. **Print the real pieces**, spray the two dishes silver, and melt the brass inserts into their holes with the soldering iron.
5. **Wire the main unit**: the camera cable to the Pi, the microphone board onto the Pi's pins, the speaker to that board's plug, the two sensors and the light strip to the Pi's pins, power to the Pi.
6. **Wire the spotlight unit**: 12 V to the switch module and through the resistor to the LED, the charger's 5 V to the controller and both servos, the controller's pins to the switch module, the servos and the ring.
7. **Close and mount**: O-ring, face, screws, then the wall plate on the wall and the unit on the plate, cable from below.
8. **Load the software**, join both units to the Wi-Fi, and aim the spotlight at the gate once so the main unit learns where it points.

## What to sell it for

These are our own estimates, not measured. They rest on what rivals charge in South Africa today.

| Rival | What it is | Price |
|---|---|---|
| EZVIZ, at [CCTV Direct](https://cctv-direct.co.za/collections/hikvision-ezviz-wireless-systems-cameras) | Outdoor Wi-Fi cameras | From R999.00 to R3 999.00 |
| Eufy, at [Hirsch's](https://www.hirschs.co.za/brands/eufy/outdoor-wifi-cameras) | SoloCam C37 and SoloCam E42 | R1 999.99 and R3 499.99 |
| [Ring](https://za-en.ring.com/pages/protect-plans) | Monthly plans, shown in dollars even on its South African site | $4.99, $9.99 and $19.99 a month |
| Armed response, by [JK Armed Response](https://jkarmedresponse.co.za/armed-response-monthly-cost-south-africa/)'s own article | A guard who comes out | R350 to R850 a month |

A camera that only records sells for R1 000 to R3 500. Nagwag is not that. It is a camera that understands what it sees, speaks to the person and points a light at them, so it sits between a camera and a guard, and its price can too.

| | Our estimate | Why |
|---|---|---|
| Main unit alone | R4 499 | Parts about R2 320, leaving about R2 180 for the domes, the build time, delivery and profit |
| Main unit with spotlight | R5 999 | Parts about R3 250, leaving about R2 750 |
| **Watch plan** | **R149 a month** | The AI watches, sends alerts with a sentence of what it saw, keeps a week of clips. Near Ring's middle plan |
| **Guard plan** | **R299 a month** | Adds speaking to visitors, the spotlight, a month of clips and a second unit. Just under the cheapest armed response |

The one number these plans depend on is what the AI costs us for one unit for one month, and that has not been measured. It must be measured on a real wall for a week before any plan is promised, since a busy street could cost more than the plan brings in. The monthly plan is where the money is: at R149 a month, 400 units would bring in about R60 000.

## What is not proven yet

Each of these is settled by holding the parts, so they are the first week's tests, in this order.

- Whether the radar sees through the acrylic face and stays quiet when nothing moves, and whether it and the heat sensor agree at 6 m.
- Whether the dark face lets enough infrared through for the LEDs behind it. If not, the LEDs get six small holes in the face.
- Whether the microphone board's 1 W speaker output is loud enough at a gate.
- Whether the small servos carry the ball with its heat sink, and whether that heat sink keeps a 10 W LED cool inside a 58 mm ball.
- Whether the reflector suits this rectangular LED.
- Whether the light strip takes its signal straight from the Pi's 3.3 V pin, and what a metre of it draws.
- How PETG holds up in full sun. Prusa's page does not say. ASA is surer but wants an enclosed printer.
- The camera's and the microphone board's hole positions, to be read from their drawings before the collar is drawn.

## Sources

- Shops: [PiShop](https://www.pishop.co.za/), [Communica](https://www.communica.co.za/), [3D Printing Store](https://3dprintingstore.co.za/), each part on its own page as linked above.
- Dome blowing: London College of Communication's 3D workshop, [How do I use the dome blower?](https://3dworkshoplcc.arts.ac.uk/books/dome-blower/page/how-do-i-use-the-dome-blower); Technology Student, [Doming](https://technologystudent.com/equip_flsh/doming1.html); Hackaday, [Quick and easy pressure forming makes Plexiglas domes](https://hackaday.com/2016/03/22/quick-and-easy-pressure-forming-makes-plexiglas-domes); Ing. Demurtas, [Thermoforming plastic domes with the electric heater](https://www.ingdemurtas.it/en/mechanic/thermoforming-plastic-domes-with-the-electric-heater/).
- Rival prices: the pages linked in the table.
