# Nagwag: how it is built

> Historical reference. Read and update the [current plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/how-it-is-built-e159018c.md) in the private planning repository.

5 December 2026. Approved by Louis on 5 December 2026, 20:49, in his words: "approved go". It stands beside [the plan](nagwag-plan.md). Nothing is bought or built from it yet.

![Nagwag: Orbi, the wall disc, in the middle with its main board and its siren board, the model, people and other farms around it, and four kinds of device below: Nagwag: Eye, Nagwag: Ray, the outside disc and a camera you already own](diagrams/nagwag-system.svg)

## The short version

The plan says what Nagwag is and in which order its parts are built. This page says how each piece is put together: which parts go in it and what they cost today, how they are wired, what holds them, what software runs on them, and the steps that get it from a bench to your wall.

On 5 December you gave Nagwag a new shape in your own words, and this page is written to it. There are four pieces.

**The wall disc** hangs indoors and is the Farm Brain. Its name is Nagwag: Orbi, in your words of 5 December: "make it Farm Brain can be called Orbi", "nagwag: orbi, nagwag: eye, etc". In your words: "the farm brain design will be a round disk mounted on a wall", "it will have a mic and speaker", "you will be able to ask it things and it will talk back", "with it's states and display". It is also the house receiver, the thing that wakes you: "the brain and receiver can be one thing mounted on the wall". It has no camera: "we do not need a camera on the brain, the brain has the screen mic and speaker for you to interact with".

**Our own camera**, Nagwag: Eye, stands outside with its small computer built in: "our own camera will have the hardware inside". It holds no agent. It only offers its tools to the brain: "it is to serve the tools only".

**The outside disc** is an adapter. It makes a device you already own a tool of the agent: "the outside disc is only for making say an eixsting camera a smart AI camera", "or an existing motion detector etc."

**The app** is the fourth: "and then the app on your devices".

Our own spotlight, which the plan already had, is named Nagwag: Ray by your pick of the same day.

Many cameras and lights hang on one agent, and each belongs to an area such as the gate or the yard: "now you can connect multiple cameras and lights to one agent in areas".

Three things in today's research change the design, and each is explained where it bites.

- A network camera you already own needs no box of ours outside. Its adapter is software that runs in the brain. Only a wired device, such as a motion detector or a light switch, needs the outside disc.
- The Raspberry Pi 5 has no sound output of its own, so the wall disc's microphone and speaker need a small board, and the one the local shop stocks is not confirmed to work on a Pi 5.
- Round screens of a useful size are not sold by the two shops read today. The one found costs four times as much as a rectangular one. Your pick of 5 December is Raspberry Pi's 5 inch rectangular touch screen, behind a round face.

Everything priced today comes to R5 470.60 for the wall disc with the 8 GB board, and R693.89 for one outside disc, both including VAT and before delivery. Both sums leave things out, and each parts list says what.

## How the pieces talk

Nothing here changes what the plan already settled, and this is the short reminder. The brain asks a device to do something with a tool call, which travels as MCP over HTTP and carries a short-lived token from the token server in the brain. A device tells what it noticed with an event, which travels over MQTT 5 to the broker on the siren's small board inside the wall disc. A small service on that board reads each event and applies the filter rule, and the agent on the main board is one more client of the same broker. The broker only carries messages. The filter and the siren's control are that service's work. Every device proves itself to the broker with its own name and its own secret key, over an encrypted link, and the siren's board checks the key itself, so events keep arriving with the main board down. That is pick 14 in the plan, with its four requirements. A device is named in the brain's settings and a person approves it before it is used.

Areas are new. My reading of your words is that every device gets a name and an area in the brain's settings, every event carries its area, and the agent can ask for "the lights at the gate" and get the tools of that area. How an area is written into an event and a tool's name is a design choice for part 4's own plan. By your pick 19 an area is also what is armed: the gate and the yard are armed and disarmed apart, the siren's board keeps the state of every area, and an event counts as armed or not by the area it carries.

## The wall disc

### What it does

The wall disc is one unit that does four jobs. It runs the agent, which is the Farm Brain of the plan. It wakes the house with a siren when the rules say so, which is the house receiver of Rev L. It listens and answers when you speak to it. And it shows what Nagwag is doing, with a light ring for the states and a touch screen for the rest.

One thing follows from putting the brain and the receiver in one box: if the agent's program stops, the part that wakes the house must keep working. Your pick of 5 December answers it with a second small board. A Raspberry Pi Zero 2 W in the same disc runs only the siren and its button, so it keeps working when the main board has crashed or is restarting.

A second pick the same day moves the event broker onto that small board. Cameras publish their events to it, and the brain on the main board is one of its clients. So with the main board down the events still arrive, and the siren's board applies the rule you picked for a brain that cannot judge: every event that passes the filter wakes the house. The pattern is Microsoft's Bulkhead, which keeps the parts of a system apart so that one failing leaves the others working. The part that must not fail stays small and is seldom changed.

### The parts and what they cost

The plan's pick 9 still stands: the brain runs on your PC through parts 1 to 6, and its board is bought after measuring what the brain uses. This page draws a Raspberry Pi 5 because the 5 inch screen you picked is made for it and because the outside review of 5 December named it. The board's size of memory stays open until the measurement.

Read at the shops on 5 December 2026. PiShop shows prices including VAT. Communica's are excluding VAT, so each is multiplied by 1.15.

| Part | What it is for | Shop and stock | Price incl. VAT |
| --- | --- | --- | --- |
| [Raspberry Pi 5, 8 GB](https://www.pishop.co.za/store/raspberry-pi-5-model-b-8gb) | Runs the agent and the token server. The broker runs on the siren's board, by your pick 4 | PiShop, 69 in stock | R3 399.89 |
| The same board with 4 GB | The cheaper candidate, if the measurement allows it | PiShop | R2 099.90 |
| Raspberry Pi official 27 W supply | Mains to 5 V at 5 A over USB-C | PiShop | R239.90 |
| [Raspberry Pi 5 active cooler](https://www.pishop.co.za/store/raspberry-pi-5-active-cooler) | Keeps the board cool inside a closed disc | PiShop, 367 in stock | R96.90 |
| [Touch Display 2, 5 inch](https://www.pishop.co.za/store/raspberry-pi-touch-display-2-5-portrait) | The display, your pick of 5 December | PiShop, 99 in stock | R829.90 |
| [ReSpeaker 2-Mics Pi pHAT](https://www.pishop.co.za/store/respeaker-2-mics-pi-phat) | Two microphones in, a speaker out | PiShop, 7 in stock | R357.90 |
| 8 ohm 5 W speaker | The voice | PiShop, 2 in stock | R79.90 |
| Raspberry Pi Zero 2 W | The siren's own board, which also carries the event broker, your picks of 5 December | PiShop, read on 4 December | R315.91 |
| [Relay board, one channel, 12 V](https://www.communica.co.za/products/bdd-relay-board-1ch-12v-red-h-l) | Lets a pin switch the siren | Communica, available | R27.00 |
| [Siren CS-110](https://www.communica.co.za/products/siren-6-12-cs-110) | Wakes the house: 6 to 14 V, 105 dB | Communica, available | R71.30 |
| [Light ring, 24 lights](https://www.communica.co.za/products/hkd-ws2812-neopixel-ring-24-led) | Shows the states | Communica, available | R52.00 |
| **Parts, with the 8 GB board** | | | **R5 470.60** |
| **Parts, with the 4 GB board** | | | **R4 170.61** |

The display's page gives a picture area of 62 by 110 mm, 720 by 1280 pixels and five-finger capacitive touch, the kind a phone has. It is powered from the Pi, and the ribbon cable for a Pi 5 is in the box.

**Not priced.** The keypad of pick 17, whose kind is not chosen: at Communica on 5 December a [3 by 4 keypad](https://www.communica.co.za/products/hkd-3x4-membrane-keypad) with a 7-wire cable was R14.00 and a [touch keypad with 16 pads](https://www.communica.co.za/products/bmt-4x4-digital-touch-keypad) R50.00, both including VAT. Storage, which is a memory card or an SSD on the [M.2 HAT+](https://www.pishop.co.za/store/raspberry-pi-m2-hat--for-raspberry-pi-5) at R235.90 with the drive itself not read. A 12 V supply for the siren and the relay. A 5 V feed and a memory card for the siren's board. A backup battery. Wire, screws, standoffs and filament. Delivery from both shops, which each shows in the cart.

**Not verified.** Whether the broker fits in the Pi Zero's 512 MB of memory, which is measured before anything else is built on it. Whether the ReSpeaker board gives sound on a Pi 5: Seeed's page for version 2 lists no supported boards and says its button demo "is not available for Raspberry Pi 5", and which version PiShop sells was not checked. Whether the relay board switches from a 3.3 V pin: its page says "High/Low Level Trigger" and that it is powered by the relay's 12 V, and gives no trigger voltage. Whether the 27 W supply's plug fits your wall socket: PiShop sells the "Type EU" one. The outer size of the display's glass, which the shop's page does not give.

### What still works when something fails

The siren's own board protects the house against one kind of failure, the main board or the agent stopping. It does not make the alarm independent of everything, and this table says so plainly. A row that says "no answer yet" is a gap in the plan, not a promise.

| What fails | What still happens | Proved by |
| --- | --- | --- |
| The model cannot be reached | Every event that passes the filter wakes the house, by your pick 6 | Part 3's night with the internet gone |
| The agent's program crashes | The siren's board still gets events and sounds | Part 13, step 6 |
| The main board dies | The same. Arming and disarming still work, from the keypad and from the app | Part 13, step 6, with the Pi 5 unplugged |
| The broker or the filter service on the siren's board crashes | Linux's service manager starts it again after a short wait, and never gives up. Events sent in that gap are lost unless the camera sends them again, which part 4 settles | Part 13, step 6, stopping each one |
| A service on the siren's board hangs without crashing | It stops reporting that it is alive, and is killed and started again | Part 13, step 6, with a service frozen on purpose |
| Linux on the siren's board freezes | The chip's own timer restarts the board, within 15 seconds at most | Part 13, step 6, with the board frozen on purpose |
| The siren's board dies | No siren from an event. The main board notices that the broker is gone, shows a fault on the screen and the app, and can still message a phone | Part 13, step 6, with the Pi Zero unplugged |
| The relay or the internet is down | At home the app speaks to the boards directly and the keypad works. From away the app cannot arm or disarm, and it says so | Part 6 |
| The siren's board cannot read its state file | It announces fault, never disarmed, and acts as if every area is armed. The ring, the screen and the app show the fault until someone with the right recovers the whole farm in one step. A change to one area is refused until then | Part 13, step 6, with the file damaged on purpose |
| The Wi-Fi or the router fails | A camera's event cannot reach the wall disc. A camera can still sound its own alarm. The keypad still arms and disarms, because it needs no network | No answer yet for the house. The keypad: part 13, step 6 |
| The power fails | Both boards stop unless each has a battery | No answer yet. Backup power is an open pick |

Two things on the siren's board were still to be designed when this table was written, and you settled both on 5 December. The events it acts on are trusted because every device proves itself with its own name and key, which is pick 14 in the plan. And the board itself owns the armed state, which is pick 15: it keeps armed and disarmed in its own file, written so that a power cut cannot leave half a file, announces each new state with a version number and the time, takes a change only from a caller with the right to make it, and never reads a damaged file as disarmed. The broker only passes the announcements on, and the agent on the main board asks and reads.

One owner with several callers needs rules for a change, and a third outside review on 5 December asked for them. They follow from pick 15. The keypad, the app, the agent and a backup unit can all ask, and one piece of code on the siren's board takes their requests one at a time. Each change it accepts gets the next version number, and the number only ever goes up. The new state is saved before the caller hears that it worked. The same request arriving twice changes nothing the second time. And a request that was made against an older state cannot undo a newer one. How a request is recognised as a repeat or as too old is a detail of part 6's own plan, looked up first. A backup unit never puts back a copy of its own: it recovers the agent's state, and reads the armed state from the siren's board.

Two more picks of 5 December fill in what the board keeps. By pick 19 it keeps the state of every area, and announces the farm as armed, partly armed or disarmed. By pick 20 a file it cannot read puts it in a fault state of its own. Fault is neither armed nor disarmed. The board then acts as if every area is armed, by a fixed rule in code, and the fault stays on the light ring, the screen and the app until it is cleared. By pick 22 clearing it is an action of its own. A change to one area is refused while the fault lasts, with a message that says why. Someone with the right recovers the whole farm in one step, armed or disarmed, from the app or the keypad, and is shown that this ends a fault. That step writes a complete file, and only then are single areas changed again.

One question followed from that: how the household arms and disarms while the main board is down. Without a way of its own, the siren's board could keep the state through a failure and nobody could change it until the main board was back. Your pick 17 gives it two ways. A keypad on the disc is wired to the siren's board, and a code typed there is checked on that board. And the app always sends arm and disarm straight to the siren's board, so the app works the same whether the main board runs or not. The display is no help here, because it hangs on the main board and goes dark with it.

The app's name and key belong to one installation on one phone, so a lost phone is taken out on its own and no camera's key changes, which is the fourth requirement of pick 14. The key sits in the phone's own protected store: Microsoft's page for .NET MAUI's secure storage says Android keeps the values encrypted with AES-256 and iOS keeps them in its Keychain.

One thing about the app's path was not settled, and your pick 18 settles it. At home the phone is on the farm's Wi-Fi and reaches the siren's board at its own address. Away from the farm it cannot, because that address exists only on the farm's network, and the plan's rule is that nothing on the farm is opened to the internet. The same was true of the app's path to the agent, which the plan never spelled out. So both boards dial out to our own relay in your Azure and keep that line open, the app dials the same relay when it is away, and they meet there. It is the relay the plan already has between farms, and a first small version of it is built in part 6, before the wall. The relay only passes messages on, and the siren's board checks the app's name, key and right exactly as it does at home. When the relay or the internet is down, the app still works at home and the keypad always works.

The relay carries commands that arm and disarm a farm, so what it may see and do is written down as rules, and part 6 proves each one. The relay cannot read or change a command or its answer: they are closed from the app to the siren's board, and an encrypted link to the relay is not enough for that, because such a link ends at the relay. The relay never holds a board's key or a phone's key. The siren's board checks every command itself, whoever carried it. Each farm is kept apart from every other farm inside the relay. A command carries a time after which it no longer counts, and it cannot be played a second time. And a lost phone is taken out on its own. How the closing is done is part of the open pick on the relay's make.

### How it is wired

![The Raspberry Pi 5 in the middle, with the power supply, the display, the sound board and its speaker, the light ring, storage and a backup battery around it, and the siren's own board to one side with its relay, its siren and the keypad](diagrams/wall-disc-wiring.svg)

The display joins the Pi with one ribbon cable and takes its power from the Pi. The sound board sits on the Pi's 40 pins and the speaker plugs into it, because Raspberry Pi's own page for the Pi 5 lists no sound output. The light ring needs one data pin. The siren has a board of its own, joined to the Pi 5 only over the network. The siren runs on 12 V, far more than a pin can give, so a pin on that board switches a relay and the relay switches the siren.

The Pi's pins work at 3.3 V and are not safe at 5 V, by a summary of Raspberry Pi's own page. So every part is checked against that before it is wired, and the pin numbers are read from each part's own page in step 1, never from memory.

### The casing

![The wall disc's layers from front to back: face, light ring, display, sound board and speaker, the Pi and its cooler, the siren with its own board and relay, back plate, the wall](diagrams/wall-disc-assembly.svg)

The disc is printed at home, by your rule of 4 December. It lives indoors, so plain PLA is fine by Prusa's material page, which warns only about heat over 60 °C and sunlight.

Its size follows from the screen. The 5 inch picture area is 62 by 110 mm, which is 126 mm from corner to corner, so the disc lands at about 17 cm across by my estimate once the glass, the ring and a wall are added. That is close to the 164 mm disc Rev L drew. The real number waits for Raspberry Pi's drawing of the display.

The face is dark and round with the rectangular screen behind it, upright. The light ring shines through a clear printed ring at the rim. The rim also carries the microphone holes, the speaker's grille and the siren's sound slots. A back plate screws to the wall and the body hangs on it, so the disc comes off without tools at the wall.

Before anything large is printed, a thin fit-test piece is printed first, with only the screen's frame, the four posts for the Pi and the back plate's catch. That is the rule of the printed-part skill, and it saves a day of printing on a wrong hole. I still need one thing from you: which printer you have, since its bed decides whether a 17 cm disc prints in one piece.

### The software on it

The main board runs the framework's API host with the Nagwag identity, as the plan says, with the token server beside it. The siren's board runs the event broker, the filter rule, the siren, the armed state, the keypad and the record of events, and it serves no tools. Three more things are added by the new shape.

The disc is itself a device. Its microphone, speaker, light ring and display are offered to the agent as tools through the same device service our camera uses, The siren is not among them: only the siren's board switches it, on the agent's verdict or alone, as the plan's section on how the two share one event says. So the agent speaks through the wall disc with the same `audio_speak` it uses at the gate, and a pretend wall disc can stand in for the real one in every test.

It hears and answers. Turning speech into text and text into speech is not chosen yet. The plan's rules for microphones reach indoors now too: listening is bounded, there is a way to switch the microphone off, and the interception Act is on the list for part 12.

It shows pages on its screen. A screen's pages are frontend work, and the framework's frontend is frozen while the framework gets ready. So what the screen shows is asked of you when part 6 is planned, and until then the plan counts on the light ring and the voice alone.

### The steps

This is part 13 of the plan. By your pick of 5 December it comes after the wall, in March.

1. Read the sizes and the pins at the makers' pages: the Pi 5's drawing, the display's drawing, the sound board's page. Settle the sound board for a Pi 5. The order goes to you as one list.
2. On the bench, the broker runs on the Pi Zero and its memory is measured. Then the Pi 5 starts the brain's host as it stands after parts 1 to 6, and memory and heat are measured with the cooler on.
3. Sound in and out from C#: record five seconds, play them back.
4. The light ring shows each state of the halo from the one enum that part 2 holds.
5. The siren's own board sounds the siren through the relay for a bounded time, and stops on the button and on a timeout. A code on the keypad arms and disarms, and wrong codes lock it.
6. The failure test, which can be run again and again and gives the same answer. It starts with the farm armed and a pretend camera sending a valid event, and what must happen in each case is written down before the run, so a run passes or fails. With the Pi 5 unplugged, the siren still sounds. With the broker stopped, the event is delivered after the restart or, when it expired, is written down and shown as a missed event, in the way part 4 defines, and the siren never sounds twice for one event. With the filter service frozen, it is killed and started again. With the board's program stopped right after it answered "written down", the event is finished after the restart. With the board unplugged right after that answer, the camera gets no final word and sounds its own alarm. With Linux frozen, the chip's timer restarts the board: the test first checks that the timer is switched on, and it measures the seconds to the restart. With the router off, the keypad still arms and disarms. With the power cut during a save, the board comes back with the earlier state or the new one, whole, and never as disarmed by accident. With the state file damaged on purpose, the board comes up in fault, acts as armed, refuses a change to one area, and leaves fault only on the recovery step from someone with the right. With the real plug pulled in the moment of sounding, and not an error made up in code, the board sounds again after the restart for its bounded time and records the first try as uncertain. With arm and disarm sent at the same moment from the keypad and the app, one final state is recorded with one version number. With the Pi Zero unplugged, the main board shows the fault. Each result is written into the failure table.
7. The fit-test piece is printed, measured by you and corrected.
8. The body, the face and the back plate are printed and the disc is assembled.
9. It hears a question and answers it, in the way picked for the voice.
10. It goes on your wall and takes over from the bare board that carried part 9's seven nights.

## Our own camera

### What it is

Our own camera is the unit Rev L drew, with one change: it holds no agent. Its Raspberry Pi Zero 2 WH runs the device service and nothing else. It serves the camera, thermal, motion, sonar, infrared and audio tools of the plan's contract, and it publishes what it senses.

![The Raspberry Pi Zero 2 WH in the middle, with the camera, the thermal sensor, the radar, the heat sensor, the sonar, the infrared lights, the sound board, the eye servos and the power supply around it](diagrams/camera-wiring.svg)

### What it keeps, and what is open

By your pick of 5 December it keeps all of Rev L: the radar, the thermal sensor, the heat sensor, the sonar and the moving eye. Three of your earlier picks rest on them. The filter in code uses the radar and the heat sensor, the rule with no model uses the same, and the siren may sound alone only when the sensors back the verdict, which means radar and thermal. Building the first camera with everything also lets part 9's seven nights show what each sensor is worth, so a later camera can drop one on evidence.

Its body is still open. Rev L drew a disc, 164 mm across and 26 mm deep. In the new shape the disc outdoors is the adapter and the disc indoors is the brain, so whether our camera is still a disc is a question of the brand's look as much as of the casing, and it goes to part 11.

### The parts and the steps

Nothing for our camera was priced today. Rev L's own page lists four of its newer parts as its author read them, and the build document's older list no longer matches. The plan already says that part 7 prices the whole camera fresh on the day it starts, and that stands.

Its steps are part 7's, unchanged: the first measures memory and speed of the device service on the Pi Zero 2 WH beside the camera, and the plan stops there for a new pick if 512 MB is not enough. Then each sensor in turn is brought up against the same tests its pretend twin already passes, and every difference is written down.

Outdoors the casing is PETG, or ASA in full sun if your printer has an enclosure, never PLA. It is designed to shed water: the roof reaches past the front, the cable comes in from below and a drain sits at the lowest point.

## The outside disc, an adapter

An adapter makes something you already own into a tool of the agent. The pattern is the Gateway of the plan's pick 3: one small service that speaks the device's own language on one side and offers plain tools to the brain on the other. Today's research shows it comes in two kinds, and only one of them is a box.

### A network camera you own: software, no box

A camera on your network already has a computer and an address. ONVIF is the standard most such cameras follow, and its Profile T covers video in H.264 or H.265, "motion alarm and tampering events", sound both ways and, on cameras that have them, inputs and relay outputs. So the brain can ask such a camera for a picture and hear from it when it sees movement, with nothing of ours mounted outside.

Its adapter is a service that runs in the wall disc. To the agent it looks like our own camera: the same `camera_capture_frame`, and the camera's own motion alarm arrives as the same motion event.

Three things are not known. ONVIF's pages do not say which features every camera must have, so what your own camera offers is read from the camera itself. A C# library to speak ONVIF and to take a frame from a video stream is a new package, which is your pick with three options when this part is planned. And an older camera on Profile S only gives video, and ONVIF is retiring that profile, with the last new products accepted on 31 March 2027.

### A wired device you own: the outside disc

A wired motion detector has no network. It has a pair of wires. Honeywell's install guide for one such detector says its alarm contact is closed while all is quiet and opens on an alarm, rated 30 mA at 24 V, and that the detector runs on 8.5 to 15.4 V. That model is made for indoors, so an outdoor detector's own guide is read before it is wired.

![The Raspberry Pi Zero 2 W in the middle, a motion detector through an optocoupler on one side, a relay board and a light on the other, its power below and the brain over Wi-Fi](diagrams/adapter-wiring.svg)

The outside disc holds a Raspberry Pi Zero 2 W. The detector's two wires reach one of its pins through an optocoupler, a small part that passes the signal with light so that the long outdoor wire is never joined to the Pi electrically. That it belongs there is my judgement and not from a source: the Pi's pins take 3.3 V only, and a wire across a yard can pick up far more. In the other direction a relay stands in for a light's switch. The relay board read today is rated 250 V at 10 A, but joining it to a mains light is an electrician's work, and the rules for that were not read. On the bench it only ever switches a 12 V lamp.

| Part | What it is for | Shop and stock | Price incl. VAT |
| --- | --- | --- | --- |
| Raspberry Pi Zero 2 W | Serves the tools | PiShop, read on 4 December | R315.91 |
| [Sealed box, 120 by 80 by 55 mm](https://www.communica.co.za/products/enl120806p) | Keeps the weather out, rated IP65 by its maker | Communica, available | R143.75 |
| [PoE splitter to micro USB](https://www.communica.co.za/products/poe-splitter-micro-usb-pst) | Power from the network cable, 5 V | Communica, available | R194.35 |
| [Relay board, one channel, 12 V](https://www.communica.co.za/products/bdd-relay-board-1ch-12v-red-h-l) | Stands in for a light's switch | Communica, available | R27.00 |
| [Optocoupler KB814](https://www.communica.co.za/products/kb814) | Keeps the detector's wire apart from the pin | Communica, available | R12.88 |
| **Parts** | | | **R693.89** |

**Not priced.** A memory card, the two cable glands, a resistor or two for the optocoupler, a small board to solder it on, wire, the printed cover and delivery. The Pi Zero's price is the one read on 4 December and is read again before an order.

**Not verified.** The resistor values, which come from the optocoupler's data sheet in step 1. Whether the relay board switches from a 3.3 V pin. Whether a Pi Zero 2 W, which has Wi-Fi and no network socket, is the right board when the power comes down a network cable.

### Its casing

![The sealed box from above, drawn to scale, with the Pi Zero, the relay board, the optocoupler board and the power part inside and two cable glands below](diagrams/adapter-assembly.svg)

A printed housing is never called sealed, because a rating is a tested claim and ours is not tested. So the adapter's electronics go in a bought box with a rating, and the printed part is the disc that covers it and carries the brand. Both cables come in from below. The picture is drawn to scale for the three parts whose sizes were read: the box, the Pi Zero at 65 by 30 mm and the relay board at 53 by 18 mm. They fit with room over.

### The steps

This is part 14 of the plan. By your pick of 5 December it comes after the wall, in March.

1. You name the first devices to adapt: the camera and the detector you own. Their own pages and guides are read.
2. The software adapter serves a picture from a pretend network camera, then from your real one, with the library you picked.
3. The camera's own motion alarm arrives in the brain as a motion event.
4. On the bench, a detector's contact opens and the Pi publishes the event, through the optocoupler.
5. On the bench, a tool call switches a 12 V lamp through the relay, with a time limit in the device service.
6. Power, in the way you pick.
7. The box is drilled, the glands are fitted and the cover is printed, with a fit-test piece first.
8. It runs a week outdoors, and what it missed and what it raised falsely is written down.

## The app

The plan's pick 8 puts our own app first, on the shell that is one part of the framework's phone app, F171.6. Microsoft's page for .NET MAUI, updated on 8 September 2026, lists Android from version 5.0, iOS, macOS and Windows 10 or 11, and does not mention Linux. So one C# app covers your phone and your PC, and the wall disc, which runs Linux, shows its pages another way.

What the app does is in the plan: it shows an alert with its picture and two choices, it sounds its own alarm, and it lets you talk to the agent. By your pick 17 it also arms and disarms, and it sends that straight to the siren's board with a name and a key of its own, never by way of the agent, so it works the same when the main board is down. Three things are not planned here, on purpose. The shell it stands on, F171.6, is not built yet. The app is frontend work, and the frontend is frozen, so it is asked of you when part 6 is planned. And what it costs to put an app in Apple's and Google's stores, and how a push reaches a sleeping phone, were not read today.

## The order of work

![The parts in the order they are built, December 2026 to April 2027: the way of working first, a demo on your desk on 28 February, and the seven nights at your home ending about 12 April](diagrams/nagwag-parts-over-time.svg)

The new shape adds two parts to the plan's thirteen: the wall disc as part 13 and the outside disc as part 14. By your pick of 5 December both come after the wall. On 28 February the brain runs on a bare board with a plain siren beside it, which is all that part 9's seven nights need. The disc's casing, its screen, its voice and the outside disc follow in March. That keeps the date clear of new work, and it makes March the crowded month: farm to farm, the pilot's preparation and these two parts all sit in it, and their dates are my estimates.

Each part is bought when the step that uses it is planned, by the rule in the plan's *Why this order*.

Which Claude model does which kind of work in each part, and at what effort, is one table in the plan, under [which model does which work](nagwag-plan.md#which-model-does-which-work).

Part 15, proposed on 5 December, takes from part 13 what the seven nights need: the brain's own board, the siren on its relay, and the failure tests that need them both. The disc's casing, its screen, its sound and its light ring stay in part 13, after the wall.

## Open picks

Each of these comes to you on its own card with three options and the one I recommend, when its part is planned. They are listed in the order of the parts they belong to.

1. The keypad's kind and its place on the disc's face, and the rules for its code: its length, the lock after wrong tries, and whether there is a second code for someone who is forced to disarm. Parts 6 and 13.
2. The small message with which a service on the siren's board reports that it is alive: a few lines of ours, or a package. Part 6.
3. The relay's make: a small server of our own or Azure's Relay service, and how a message stays closed to the relay itself on its way through. It is weighed by the number of farms and connections, the cost and the rules above, and a ready service is taken if it does the job. Part 6.
4. The names of the outside disc and the app, after Nagwag: Orbi, Nagwag: Eye and Nagwag: Ray. Part 11.
5. The voice that hears and speaks. Part 6.
6. What the app shows, and later the wall disc's screen, both under the frontend's freeze. Part 6.
7. Whether our own camera's body is still a disc. Part 11.
8. The sound board for a Pi 5. Part 13.
9. The wall disc's backup power. Part 13.
10. The outside disc's power: from a network cable, or from the detector's 12 V. Part 14.
11. The library that speaks ONVIF and takes a frame from a video stream. A new package. Part 14.
12. The names of an adapter's tools, such as a plain light that only switches on and off. Part 14.

The plan's own open picks stand beside these: the token server's package at part 1, and the way farms reach each other at part 10.

## Picks that left this list

Eleven picks left this list on 5 December.

What the board does after a power cut in the moment of sounding is pick 24: it sounds again if the event has not expired, and records the first try as uncertain.

What happens to an event after it is written down is pick 23: the board finishes it after a restart, and the camera waits for the final word and sounds its own alarm when none comes.

How a fault is cleared is pick 22: recovery is an action of its own for the whole farm, and a change to one area is refused until it is done.

What a camera is told about its event is pick 21: the siren's board writes the event down before the broker answers, so the one answer a camera gets means received and recorded.

What the siren's board does with a state file it cannot read is pick 20: a fault state of its own, in which it acts as if every area is armed until the fault is cleared.

What arming covers is pick 19: each area on its own, with the keypad working on the whole farm and the app able to pick one area.

How the app reaches the farm from away is pick 18: our own relay in your Azure, which both boards and the app dial out to, with a first small version before the wall.

How the household arms and disarms with the main board down is pick 17: a keypad on the disc and the app, both speaking to the siren's board.

How the siren's board restarts itself is pick 16: the service manager, a report of "alive" from each service, and the chip's own timer. The report of "alive" is the service manager's own watchdog and no monitor of ours: a service sends it the message `WATCHDOG=1`, and a service that falls silent for longer than its set time is ended and started again. The message is sent only when the service's real work went round, never from a timer that would keep ticking in a service that hangs. What is open is only how C# sends that one message. The settings are read from the manuals of systemd 260, and the ones on the board's own Linux are checked against its version when part 6 is planned. One more setting is weighed there: systemd can let the wait between restarts grow in steps up to a longest wait (`RestartSteps` and `RestartMaxDelaySec`, both since version 254), so a service that keeps failing does not spin, and the longest wait is kept short because the siren is deaf for as long as it lasts. How the events are secured is the plan's pick 14: a name and a secret key for every device. Three details are settled in part 4's own plan, each looked up first: how the check value of a key is made, how a device is enrolled, taken out and given a new key, and how an event survives a broker that restarts. That last one needs every event to carry its own id and the time after which it no longer counts, a way for the broker to say it has the event, and a rule for sending it again, so that an event is neither lost in the gap nor sounds the siren twice. A fourth outside review on 5 December sharpened this, and the MQTT standard bears it out: a broker's acknowledgement is sent "having accepted ownership" of a message, which says that the broker has it and nothing about what happened next. So the plan names three moments and keeps them apart. Received: the broker has the event. Recorded: the siren's board has written the event and what it decided to do into its own file. Acted on: the siren has done it. A camera never reads the first as the last. By your pick 21 the first two arrive as one answer: MQTTnet's broker waits for our own code before it acknowledges, so that code writes the event down first, and a failed save gives the camera a refusal. A camera that hears nothing in time sends the event again and, after its tries, sounds its own alarm. That the siren acted is announced apart, on a topic of its own. A fifth outside review the same day added what the board's record must hold. Every event in it carries its state: written down and waiting, refused by the filter, handled with no alarm, alarm sounded, or missed. After a restart the board reads from it which events it must still finish and which it must never run again. By your pick 23 it does finish them: every event that was written down and is still waiting is handled after the restart, unless it has expired, in which case it is recorded as missed. The camera keeps its side too. After "written down" it still expects the final word on its event, which is one of those states, and when none comes in time it sounds its own alarm. The first covers a board that crashed and came back, and the second a board that never comes back. How long a camera waits is measured, because the agent needs some seconds to judge.

One doubt cannot be designed away. The board switches the siren on, and the power goes in that instant. A file and a relay cannot be made one step, so after the restart the record says the board was about to sound and cannot say whether the siren ran. By your pick 24 the board leans to the safe side: if the event has not expired, the siren sounds for its bounded time, and the record says that the first try is uncertain. One event can sound twice in this one case, and no alarm is missed because of it. How long an event's id is kept, and how the record is trimmed so that it does not grow for ever, are details of part 4's own plan. The board's record of events, in its file that survives a restart, also answers an event id that arrives again, with that event's current state and nothing done again, so a restart cannot make an old event sound again (the Idempotent Receiver pattern). There is no separate list of handled ids, as the plan's *The event's states* says. No event disappears in silence: one that expired, or could not be delivered in time, is written down and shown as a missed event. And because the standard lets a device send the same packet again only when it reconnects, a second try is a new message that carries the same event id. What the siren's board remembers is pick 15: the board owns the armed state. Its details are settled in part 6's own plan: what the state file holds, and how the board knows that the file is damaged.

## Not confirmed

- **The Pi 5's size and hole spacing.** A third-party copy of its brief gave 85 mm for the length, and the width came out unclear. Read from Raspberry Pi's drawing in the wall disc's step 1.
- **The display's outer size.** Not on the shop's page. Step 1.
- **Sound on a Pi 5** with the ReSpeaker board. Step 1, and an open pick.
- **The relay board's trigger voltage.** Not on its page. Proved on the bench before the siren is joined.
- **The Pi's pins.** The 3.3 V limit is from a summary of Raspberry Pi's page, which arrived cut short.
- **What every ONVIF camera must offer.** Its feature list is a PDF that was not opened.
- **An outdoor wired detector.** Only one indoor model's guide was read.
- **Mains wiring of a light.** Not read. An electrician's work.
- **The round 4 inch screen's real origin and delivery time.** It is sold through a marketplace.
- **Whether the name Orbi is free.** Netgear sells home network equipment under the name Orbi, seen in a search today and on its own site's address. Its trade mark page was not read. Part 11's name check covers it.
- **The broker in 512 MB.** MQTTnet's source shows that its broker can check a name, a key and a certificate when a device connects, and can refuse one device's message or subscription. What was not measured is how much memory it uses on the siren's board. Part 4's first step.
- **A write that survives a power cut, from C# on Linux.** Linux's manual says that moving a new file over the old one is all or nothing, and that data reaches the disk for certain only after its own flush, with one more flush for the folder's entry. Microsoft's page for the flush in .NET says the data is written to disk and says nothing about Linux or about the folder. Part 6's first step proves it on the siren's board by cutting the power during writes.
- **Your printer and its bed.**
- **Apple's and Google's fees, and push services.**
- **The price of our own camera's parts.** Part 7.
- **What the relay in your Azure costs.** Part 10. One figure was read on 5 December: Azure's own Relay service is charged for every listener, at 0.0196 US dollars an hour in the South Africa North region by Azure's public price list, which is about 14 dollars a month for each board that listens. A small relay server of our own is charged once for all farms, and its price is not read.
- **The version of systemd on the siren's board.** The growing wait between restarts needs version 254 or newer. Debian's and Raspberry Pi's pages for their current versions refused an automated reader on 5 December, so the version is read on the board itself in part 6.
- **That the chip's timer is switched on.** Raspberry Pi's firmware notes give the watchdog as on by default, and systemd feeds it only when `RuntimeWatchdogSec` is set. Whether it restarts our board, and in how many seconds, is measured in part 13's step 6.

## Sources

All opened on 5 December 2026 unless a line says otherwise.

- Raspberry Pi: [the Pi 5](https://www.raspberrypi.com/products/raspberry-pi-5/), [the Zero 2 W](https://www.raspberrypi.com/products/raspberry-pi-zero-2-w/) and its [mechanical drawing](https://datasheets.raspberrypi.com/rpizero2/raspberry-pi-zero-2-w-mechanical-drawing.pdf) (4 December), and [the pins](https://www.raspberrypi.com/documentation/hardware/raspberrypi/gpio), from a summary.
- ONVIF: [Profile T](https://www.onvif.org/profiles/profile-t/) and [Profile S](https://www.onvif.org/profiles/profile-s/).
- Honeywell's [IS2560 install guide](https://alarmgrid.com/documents/honeywell-is2560-install-guide), as hosted by Alarm Grid.
- Seeed, [ReSpeaker 2-Mics Pi HAT v2](https://wiki.seeedstudio.com/respeaker_2_mics_pi_hat_raspberry_v2/).
- Microsoft, [.NET MAUI's supported platforms](https://learn.microsoft.com/dotnet/maui/supported-platforms) and [the Bulkhead pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/bulkhead).
- For how a device proves itself, the sources are in the plan's own list under "Events over MQTT".
- For who keeps the armed state: Home Assistant's [MQTT alarm panel](https://www.home-assistant.io/integrations/alarm_control_panel.mqtt), where the panel holds the state, AWS IoT's [device shadow](https://docs.aws.amazon.com/iot/latest/developerguide/iot-device-shadows.html), the MQTT specification's section 3.3.1.3 on the last message a broker keeps, MQTTnet's [sample for keeping those messages](https://github.com/dotnet/MQTTnet/blob/master/Samples/Server/Server_Retained_Messages_Samples.cs), Linux's manual for [rename](https://man7.org/linux/man-pages/man2/rename.2.html) and [fsync](https://www.man7.org/linux/man-pages/man2/fsync.2.html), and .NET's [FileStream.Flush](https://learn.microsoft.com/en-us/dotnet/api/system.io.filestream.flush?view=net-9.0).
- For arming with the main board down: Ajax's manuals for its [keypad](https://ajax.systems/support/manuals/keypad/) and its [keypad with a tag reader](https://ajax.systems/support/manuals/keypad-combi/), read in part, and Microsoft's page on [target frameworks](https://learn.microsoft.com/dotnet/standard/frameworks). The manual of IDS, a South African alarm maker, could not be read: both sites that host it refused.
- For how the siren's board restarts itself: the Linux manual for [a service's watchdog](https://man7.org/linux/man-pages/man3/sd_watchdog_enabled.3.html), systemd's manuals for [a service](https://www.freedesktop.org/software/systemd/man/260/systemd.service.html), [a unit's start limit](https://www.freedesktop.org/software/systemd/man/260/systemd.unit.html) and [the hardware watchdog](https://www.freedesktop.org/software/systemd/man/260/systemd-system.conf.html), the source of [.NET's systemd package](https://github.com/dotnet/runtime/tree/main/src/libraries/Microsoft.Extensions.Hosting.Systemd/src), Raspberry Pi's [firmware notes](https://github.com/raspberrypi/firmware/blob/master/boot/overlays/README) and the [watchdog's driver](https://github.com/raspberrypi/linux/blob/rpi-6.12.y/drivers/watchdog/bcm2835_wdt.c).
- For the third outside review of 5 December: systemd's manuals for [a service](https://www.freedesktop.org/software/systemd/man/latest/systemd.service.html) (the growing wait between restarts, and `WatchdogSec`) and for [the messages a service sends](https://www.freedesktop.org/software/systemd/man/latest/sd_notify.html), the Linux kernel's `bcm2835_wdt.c` for the chip's timer (its longest time is 15 seconds), Microsoft's pages for [.NET MAUI's secure storage](https://learn.microsoft.com/en-us/dotnet/maui/platform-integration/storage/secure-storage) and for [Azure Relay](https://learn.microsoft.com/en-us/azure/azure-relay/relay-what-is-it), Azure's public price list for the relay's price, Tailscale's pages on [what it is](https://tailscale.com/kb/1151/what-is-tailscale), [its connections](https://tailscale.com/kb/1257/connection-types) and [its prices](https://tailscale.com/pricing), and Home Assistant's page on [reaching a home from away](https://www.home-assistant.io/docs/configuration/remote/).
- For the fourth outside review of 5 December: the MQTT 5 standard's sections 4.3.2 (what an acknowledgement means), 4.4 (when a packet may be sent again), 3.3.2.3.3 (a message's expiry) and 4.10 (request and reply), MQTTnet's source for when its broker sends the acknowledgement (after our own handler has run), [the Idempotent Receiver](https://www.enterpriseintegrationpatterns.com/IdempotentReceiver.html) in Enterprise Integration Patterns, Ajax's page on [restoring a system after a fault](https://ajax.systems/support/posts/configure-according-en-requirements/), and Microsoft's [protocol guide for Azure Relay](https://learn.microsoft.com/en-us/azure/azure-relay/relay-hybrid-connections-protocol).
- Prusa's material pages for PLA, PETG and ASA, as the printed-part skill quotes them (read on 4 December).
- [PiShop](https://www.pishop.co.za/) and [Communica](https://www.communica.co.za/), each part on its own page, linked in the tables. Three screens at PiShop were read and turned down: a [4 inch shield for Arduino](https://www.pishop.co.za/store/4inch-touch-lcd-shield-for-arduino), the [older 7 inch display](https://www.pishop.co.za/store/raspberry-pi-7-touchscreen-display-official) and the [10.1 inch Touch Display 2](https://www.pishop.co.za/store/raspberry-pi-101-touch-display-2-official).
- Desertcart, [a round 4 inch screen](https://www.desertcart.co.za/products/578226247-4inch-dsi-round-touch-display-720-720-resolution-ips-10.md) at R3 724.
- The pictures on this page are plain SVG files drawn for it, and they hold no measurement that the text does not.
