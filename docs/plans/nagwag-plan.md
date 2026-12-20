# Nagwag: the plan

> Historical reference. Read and update the [current plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/the-plan-ac7cf6d0.md) in the private planning repository.

5 December 2026. Approved by Louis on 5 December 2026, 20:49, in his words: "approved go". Nothing is built from it yet. Each part gets its own plan, which he approves before its first step.

## The short version

Nagwag is built emulator first: every device tool works against a pretend device before any hardware is bought, so the Farm Brain can be written, tested and measured from this week.

The plan has fifteen parts, numbered 0 to 14, and a sixteenth that is proposed and waits for your yes, part 15. The first six need no hardware except one small board on the desk. That board is a Raspberry Pi Zero 2 W, the same board as the siren's board in the wall disc. Parts 4 and 6 run the event broker, the state file and the record of events on it from their first steps, so what they measure is measured on the real thing. Buying it in December needs your yes, and PiShop showed it out of stock on 5 December. They give the framework the one thing it lacks for devices, which is using another machine's tools over MCP, and they give Nagwag a full night that can be replayed on a laptop: a cat on the wall, a man at the gate, a man over the gate, a disc that goes quiet, the internet gone. Only then does real hardware come in, one camera on the bench first, then the spotlight, then the wall at your home by 28 February 2027.

On 5 December you gave Nagwag a new shape in your own words. The brain is a round disc on a wall indoors, with a microphone, a speaker, a display and the house receiver in it. Our own camera stands outside and only serves its tools. A second disc, outside, is an adapter that makes a device you already own a tool of the agent. And there is the app. How each of those is put together, with its parts, prices, wiring and casing, is in [how it is built](nagwag-implementation.md).

This is one piece of work for both goals. Part 1 is the framework's own open row F36, and parts 4 and 5 widen two more rows the framework already has. Nothing in the framework is built for Nagwag alone.

Three things in the research change what you may have assumed.

- **The name is taken as a web address.** Both nagwag.co.za and nagwag.com are registered and show a parked page. Your pick of 5 December puts Nagwag at nagwag.louis-agent.dev, on a domain you own.
- **The law reaches the product before the pilot does.** The security industry's Act counts installing security equipment and monitoring its signals as a security service. Your own home is not a business, so the prototype is clear of that. A pilot on other people's farms needs an answer from PSIRA or a lawyer first.
- **The public repository still shows the old product.** The mail to AfriForum links it. Part 0 fixes that, and it is a day's work. Part 0 has since grown: it now also brings the framework's way of working to this repository, as six children with about 45 steps, in [their own plan](nagwag-way-of-working.md).

You approved this plan on 5 December. Each part still gets its own plan for you to approve before its first step, and what is listed under *Waiting for you* still waits. The picks that were yours are listed at the end, with the ones still open.

## Context

On 5 December 2026 you dropped the product film, pointed at the Rev J and Rev L design files, and said in your own words:

- "stop and align with this."
- "we need to focus on getting the framework done ASAP and then this becomes our focus", and "if we can do it together even better".
- "tools --> hardware tools discoverable via MCP? or what, need to explore other comms archtecture comms". On the card that followed you picked **MCP for tools, MQTT for events**.
- "then we need to look at creating those MCP tools with simulators, and make an formal plan for nagplan, research everything, branding, we need it all in the plan."
- "like testting the tools with emulators".

### What the mail to AfriForum commits to

The mail you sent at 16:04 that day is the brief this plan is held against. It says:

| The mail says | Where the plan answers it |
| --- | --- |
| An indoor Farm Brain runs Louis Agent and reaches the model over the internet | Parts 1, 3 and 4 |
| Cameras, radar, thermal, microphones, speakers, spotlights and alarms are network tools of that brain | Parts 1, 2, 7 and 8 |
| Some camera units can act as backup servers | Pick 9, and part 9 |
| An app, WhatsApp and a web page to manage it | The app is part 6, under an open pick on the freeze of the frontend. WhatsApp and a web page have no part yet. Each gets a part or a pilot item with a date before this plan closes |
| Farms' agents talk to each other and watch each other's health | Part 10 |
| Solar, battery, a 4G SIM and radio | Part 12, not researched yet |
| Detection and waking the household keep working with no internet | Parts 4 and 6 |
| A first prototype at your home by 28 February 2027, paid by you | Part 9 |
| Then a pilot on three to five farms with AfriForum | Part 12 |

### What your design files already decide

Rev L is the newest of the three pages. It settles the body of a disc (164 mm across, 26 mm deep, its own Raspberry Pi Zero 2 WH, a moving eye with the camera and the thermal sensor, radar, a heat sensor, sonar and two microphones in the fixed base) and a separate 20 W spotlight on its own ESP32 over Wi-Fi. It settles the events side: MQTT 5 over TLS through a site gateway, messages that expire, a relay between farms with signed messages, and a health check every 15 seconds where three misses mean a farm is unreachable. It lists the tools by name and marks them as not implemented, and it names no way for a tool call to travel. Your pick on the card fills that gap. Rev L's disc is what this plan now calls our own camera.

Rev L and the mail differ in two places. Rev L never says Farm Brain, it says site gateway, and it names no hardware for it. And Rev L has no backup servers. This plan reads the Farm Brain as the site gateway with the agent in it, and your pick of 5 December keeps the mail's backup servers: a camera unit can take over the brain's work, as an option per site.

Rev L also disagrees with itself: the eye pans 70 degrees in the text and 270 degrees in the build rules, and its labels say Rev H, I and K in places. Your pick of 5 December settles the eye at 70 degrees.

### What was looked up

The code of both repositories was read as it stands on their main branches today. The outside subjects were read at their own pages on 5 December 2026, and the Sources section lists each one. What could not be confirmed is listed under *Not confirmed*, each with the part that settles it.

## The system

One Farm Brain per farm runs the agent, in a disc on a wall indoors. Every device is a small server that offers its tools over MCP. Everything a device notices travels as an event over MQTT. Waking the house never depends on the internet.

![Nagwag: Orbi, the wall disc, in the middle with its main board and its siren board, the model, people and other farms around it, and four kinds of device below: Nagwag: Eye, Nagwag: Ray, the outside disc and a camera you already own](diagrams/nagwag-system.svg)

Solid arrows are questions the brain asks a device. Dashed arrows are things a device tells the brain without being asked. The house receiver is inside the wall disc, so waking the house needs no internet. It does need the house's own network, because a camera's event has to reach the wall disc. One pair of arrows is drawn too simply: a camera you already own speaks neither MCP nor MQTT. Its adapter runs in the brain and speaks the camera's own language, ONVIF, so those two lines stand for the adapter's work.

### The parts

- **The wall disc** is the Farm Brain, named Nagwag: Orbi in your words of 5 December: a round disc on a wall indoors. It runs louis-agent's API host, the Nagwag identity (who the watcher is and how it speaks), one MCP pack per device, the token server, the rules for what it may do alone, and the record of everything it did. It reaches the model over the internet. It is what Rev L calls the site gateway. It has a microphone and a speaker, so you can ask it things and it answers, a light ring for its states and a 5 inch touch display. It has no camera.
- **The house receiver** is inside the wall disc, by your words of 5 December: a sounder with a button. Rev L makes it the first way the household is woken, ahead of any phone. Because the brain and the receiver now share one box, the sounder has a small board of its own in the disc, by your pick of 5 December, so it keeps working when the agent's program or its board has stopped. The event broker runs on that small board too, so events still arrive with the main board down.
- **Our own camera**, named Nagwag: Eye in your words of 5 December, is a Raspberry Pi Zero 2 WH with its sensors, built into the camera. It holds no agent. A device service on it offers the camera, thermal, motion, sonar, infrared and audio tools, and publishes what it senses. Rev L has it keep watching on its own when the brain cannot be reached.
- **The spotlight**, named Nagwag: Ray by your pick of 5 December, has its own Pi Zero 2 WH, which runs the same C# device service as the camera, and one 20 W light on a pan and tilt yoke. Rev L drew an ESP32 here, and your pick of 5 December replaced it so that everything we write stays C#. It offers aim, brightness and status, and it goes dark when it loses its link.
- **The outside disc** is an adapter. It makes a device you already own, such as a camera, a motion detector or a light, a tool of the agent. A network camera needs no box at all, since its adapter is software in the brain. A wired device gets the disc, with a small computer inside.
- **Areas.** Many cameras and lights hang on one agent, and each belongs to an area such as the gate or the yard.
- **People** reach Nagwag by speaking to the wall disc and through our own app first, by your pick of 5 December, and WhatsApp later.
- **Other farms** are reached through a relay, never by opening a camera to the internet.

### One event, start to finish

1. The radar and the heat sensor on a camera agree that something moved. The camera publishes a motion event: a few facts, no picture, and a time after which it no longer counts.
2. The broker on the siren's small board in the wall disc receives it. A small service on that board runs a rule in code, not the model, that decides whether the event passes. That keeps the cost of a windy night near zero. The agent on the main board hears every event that passed, and if the agent is not there, the same service wakes the house.
3. The agent wakes with the event as its message. It calls `camera_capture_frame` on that camera. The camera keeps the picture and answers with a short reference to it, not the picture itself. The agent passes that reference to Nagwag's reading tool, which fetches the picture from the camera and has a model of its own read it into a typed record: nothing, an animal or a person, how many, and where. The agent reasons over that record. The picture never enters the conversation, so the conversation stays small and a night costs less, and the reading can be tested on its own. This is the idea the framework uses for a photo a person sends in a chat, applied to a picture a tool takes. *From the investigation of 5 December, yours to overturn.*
4. The agent decides. A cat is written down and it goes back to sleep. A person at the gate gets the spotlight and a spoken question, and you are asked on the panel or the phone. A person over the gate is handled by the standing rules you set beforehand: the siren, the house receiver and a message.
5. Every tool call is written to the record together with the event that caused it.

### How the agent and the siren's board share one event

*This section came from the investigation of 5 December, on the internal review's largest gap and the sixth outside review. Its centre is yours now: on 5 December you accepted decision record 0014, so the siren's board owns each event, the agent sends a verdict, and the board alone switches the house siren. The rest is still proposed and yours to overturn: the names of the event's states, the question by event id, one visitor as one incident, the clock for your answer, what a camera does alone, and the board's clock.*

The siren's board owns every event from the moment it writes the event down until the event's final word. When it writes an event down, it also writes a deadline: the number of seconds the agent has to give its verdict. The agent never switches the house siren itself. It sends its verdict to the board as a message that names the event, through the same broker, with its own name and key, on a topic only the agent may write. The board checks the verdict against the camera's own readings and against the armed state of the event's area. It writes down what it decided. It is the only part that switches the house siren.

If no verdict arrives by the deadline, the board treats the event as one the agent could not judge, and pick 6 applies: an event that passed the filter wakes the house. The agent's host sends "cannot judge" before the deadline when it already knows, for example when the model cannot be reached or a budget has stopped. To the board, a crashed program, a slow model, a spent budget and a dead internet all look the same, and none of them needs a way of its own to be noticed.

After the check, the board announces the level it settled on, and the agent's second session opens with the rule for that level, as pick 7 says. There the agent lights, speaks and sends messages. The camera's own alarm, `audio_play_alarm` on the camera, stays one of the agent's tools. The siren in the wall disc does not. So the siren's board runs the broker, the filter, the siren, the armed state, the keypad and the event record, and serves no tools.

The plan now has one number for its main path: the most seconds that may pass between the board writing an event down and the siren sounding, when the agent says nothing. Part 3 measures how long a first turn takes on real pictures, and you set the deadline above that. The camera's wait for its final word, from pick 23, is always longer than this deadline.

**The event's states.** Every event has one record on the siren's board, and the record is always in one of these states. A move from one state to the next is written to the board's file before the board acts on it, so a restart always finds the last thing the board meant to do. *Written down*: the board has saved the event, and this is the answer the camera gets under pick 21. *Refused*: the filter dropped it. *With the agent*: it passed the filter, and the agent's deadline is running. *Handled with no alarm*: the board checked the verdict and the siren stays off. *Alarm intended*: the board has decided to sound the siren and has saved that, before the relay is switched. *Alarm output switched on*: the relay is switched, and this is saved straight after. *Alarm ended*: the siren's bounded time ran out, or someone pressed the button. *Missed*: the event's time ran out before it could be handled. *Outcome uncertain*: found only after a restart, when the record shows an alarm intended and not switched on, or switched on and not ended. Pick 24 then sounds the siren for its bounded time and keeps the word uncertain on the record.

The record replaces the separate list of handled event ids: an event id that arrives again is answered with its current state, and nothing is done again. So an event that was only seen is never mistaken for one that was finished. We say "alarm output switched on" and not "alarm sounded", because the board knows its relay switched and cannot hear the siren. That changes a word in your pick 23, so it waits for your ok.

**The final word, when it is lost.** The board sends the final word once. A camera that has not heard it by the end of its wait asks the board what became of its event, by the event's id, using MQTT 5's own request and answer. The board answers from the record. Only a final state stops the camera's own alarm: refused, handled with no alarm, alarm ended or missed. An answer that is not final, such as written down, with the agent, alarm intended or outcome uncertain, tells the camera only that the board has the event. The camera then keeps asking until its wait is over, and if no final state has come by then, or a question goes unanswered, it sounds its own alarm, as your pick 23 says. *From the seventh outside review of 5 December, yours to overturn.* MQTTnet keeps what it has queued for a device in memory only, so a queue alone would lose a final word when the board restarts, and the question by id covers that.

**The check runs both ways.** A verdict of "a person over the gate" opens the siren's rule only when radar and thermal on that camera also show a person in the armed zone, as pick 7 says. A verdict of "an animal", or of nothing there, is accepted only when the readings do not show a person in an armed area. Wherever the verdict and the readings disagree, either way round, the house is woken and you are asked. A model that a sign or a story has fooled cannot send Nagwag back to sleep while its own sensors show a person.

**One visitor is one incident.** *This narrows your pick 5, so it waits for your yes as item 15 under Waiting for you.* One visitor makes many events, so the board gathers the events of one area into one incident. It opens with the first event of an area that passes the filter, and it closes when that area has been quiet for a set number of seconds. The agent is woken once when an incident opens, and again only when a new event shows more than the incident has seen so far. Grouping stops repeats and never a rise in level. The framework's day budget is the ceiling on what a night costs. It warns you well before it stops, and if it does stop, the agent's host says "cannot judge" and pick 6 wakes the house, so a spent budget is never a silent farm. Part 3 gets a night where a man stands at the gate for two minutes, and its marks are one agent wake, one question and one message.

**When you are asked and do not answer.** When Nagwag asks you about a person at the gate, the board starts a second clock on that incident. Your answer goes straight to the siren's board from the app, the way arming does. If no answer comes in time, the board moves the incident up a level and wakes the house. It is the alarm panel's entry delay, with your answer in place of the code typed at the door. The number of seconds is yours to set.

**A camera on its own knows whether its area is armed.** The board announces the state of every area as a message the broker keeps, so a camera that connects late still gets the last word. A camera that is alone sounds its own alarm only if its area was armed in the last state it heard. If it has not heard from the board for longer than a set time, or it has restarted and heard nothing since, it counts its area as armed, which is pick 20's rule seen from the camera's side. So a Wi-Fi drop on a Saturday afternoon leaves the disarmed yard quiet, and a jammed network at night still sounds the camera.

**The board's clock.** A Raspberry Pi Zero 2 W has no clock that keeps time when its power is off. After a power cut with no internet it starts again at the last time it saved, so it would judge an event's age wrongly. The investigation proposes a small clock module with its own battery on the siren's board, R79.90 including VAT at PiShop and out of stock on 5 December. It is a part to buy, so it waits for your yes. One question stays with you and has no pick: pick 24 sounds again "if the event has not expired". With a true clock, a power cut longer than the event's life means a decided alarm is not sounded. The report gives three ways to word that. The real test with the plug pulled also covers the event record: the power is cut once in each state, and after each restart every event is in exactly one state and none is half written.

### With the internet gone

The model cannot be reached, so nothing can be judged. What still works has to be a rule in code: the camera keeps sensing, and the siren's board in the wall disc wakes the house when the radar, the heat sensor and the thermal picture agree that something the size of a person is inside the armed zone at night. That will wake you more often than the agent would. How much more is measured in part 3. Your pick of 5 December makes the rule simpler still: while the model cannot be reached, every event that passes the code filter wakes the house.

### Two kinds of traffic, two patterns

A tool call is a question with an answer. The pattern is Request-Reply: the brain asks, the device replies. It travels as MCP over HTTP, with the device's server in the SDK's stateless mode, which its documentation recommends for a server that never calls back.

An event is a broadcast. The pattern is a Publish-Subscribe Channel: the device says what happened and whoever cares is listening. It travels as MQTT 5. A device also leaves a last message with the broker, to be sent if it drops off without saying goodbye, which is how the brain learns that a camera has gone quiet. Home Assistant uses the same two messages for the same reason.

A device proves who it is before the broker takes a word from it. By your pick of 5 December it sends its own name and its own secret key over an encrypted link, and it checks the broker's certificate first, so a stranger on the Wi-Fi cannot pose as the broker and collect keys. The broker's code then holds the device to its own topics. Nobody connects without a name and a key. The MQTT specification asks for the same three things: a check of who connects, a check that a client may use the name it gives, and a limit on which topics it may write and read.

One protocol for both was the second option on the card. The reason against pushing events through MCP is in the framework's own notes: the MCP client in the SDK we use never opens the stream that server messages arrive on.

A tool call travels over HTTPS, never plain HTTP, because it carries a token and sometimes a picture. Each device makes its own certificate. When a person approves a new device, the brain keeps that certificate's fingerprint, a short value that only that certificate has. From then on the brain checks the fingerprint every time it connects, and refuses a device that shows a different one, with the reason. This is how SSH remembers a server it has met. So someone on the Wi-Fi can neither read a call nor answer in a camera's place. Replacing a device, or giving it a new key, takes a fresh approval. The fingerprint is a setting of F36, part 1, and the device's certificate is part 2's. *From the investigation of 5 December, yours to overturn.*

### How a device is found

MCP has no way of its own to find a server on a local network. So a device is named in the brain's settings, and Rev L says the same thing in its own words: nodes are explicitly paired. A new device can announce itself on MQTT with the address of its MCP server, and a person approves it before the brain uses it. By F36's draft, which is not built yet, the framework will read a server's tool list once, when the host starts, and a chat keeps the list it opened with. So a device added later is seen by new sessions only after a refresh, which is step 9a of the framework's own draft for F36.

### Farm to farm

Rev L puts a relay between farms: signed messages, an allow-list of trusted farms, and a health check every 15 seconds. The framework already lets an agent on one server ask an agent on another by its address. The plan keeps both and gives each its own job: health checks and watch requests are events over the relay, and a question from one farm's agent to another's goes agent to agent. Part 10 proves it with three pretend farms first, the same three Rev L's own demo page shows. The relay is a small server on the internet that both brains dial out to, and by your words of 5 December you run it in your own Azure. What that costs is read when part 10 is planned.

## The device tools and their emulators

A device is one service with two sets of drivers behind the same tools: the real ones, and pretend ones. The brain cannot tell which it is talking to, and that is the point.

### The contract

The names are Rev L's, written with an underscore where Rev L has a dot: `camera_capture_frame`, where Rev L writes camera.capture_frame. MCP allows a dot, but the model providers do not. Anthropic takes letters, digits, underscores and dashes, and the framework's own rule for a tool's name is the same with at most 64 characters. Each tool keeps Rev L's dotted name as its title, which a person sees and the model does not. The framework puts a prefix for the device in front, so the gate camera's tool reaches the agent as `gate_camera_capture_frame`. *From the investigation of 5 December, yours to overturn.* Each tool declares its effect, as every tool in the framework does, so the host's policy can say run, ask or refuse.

| Server | Tool | What comes back, in Rev L's words | Effect |
| --- | --- | --- | --- |
| Camera | `camera_capture_frame` | Image, camera direction, exposure | Reads |
| Camera | `camera_set_pan`, `camera_set_tilt` | Angle within the calibrated limits | Acts |
| Camera | `thermal_read_grid`, `thermal_get_hotspots` | A 32 by 24 temperature grid, hot regions | Reads |
| Camera | `sonar_measure_distance` | Distance, echo quality, out of range | Reads |
| Camera | `motion_get_presence` | Radar and heat sensor, kept as separate evidence | Reads |
| Camera | `infrared_set_illumination` | The 940 nm lights on or off | Acts |
| Camera | `audio_get_events`, `audio_get_status` | Voice activity with times, never raw sound | Reads |
| Camera | `audio_listen`, `audio_stop_listening` | A bounded listening window, a transcript | Acts |
| Camera | `audio_speak` | Playback state | Acts, heard by a person |
| Camera | `audio_play_alarm`, `audio_stop_alarm` | Bounded volume and time | Acts, heard by everyone |
| Spotlight | `spotlight_aim_at`, `spotlight_set_brightness` | A request, local limits still apply | Acts, seen by a person |
| Spotlight | `spotlight_get_status` | Position, temperature, current, link | Reads |

That is eighteen tools on two servers. The wall disc serves the audio tools too, for its own microphone, speaker and siren, and an adapter serves the few that its device can answer. Rev L's thirteen `network.*` and `federation.*` names are not device tools in this plan. They describe what travels between nodes and farms, so they become events and agent to agent calls in parts 4 and 10.

Rev L puts the safety in the device and not in the model: "put angle limits, maximum movement speed, LED current limits, timeouts and manual disable controls in the device service. Do not let a model send raw GPIO or unrestricted PWM values." The framework's own rule says the same from the other side: a tool's arguments are data, checked in code.

The contract is one shared project of typed records. The real service and the emulator both build on it, so the two cannot drift apart without a compile error.

### Two kinds of emulator

**A pretend device.** The same service and the same MCP server, with each driver swapped for one that needs no hardware. Martin Fowler's name for this is a fake: an object with a working implementation that takes a shortcut. The pretend camera returns frames from a folder. The pretend spotlight keeps a position, takes time to travel and warms up. The pretend speaker records what was said. It runs on a laptop and in the repository's checks. This is part 2.

**A whole night as a script.** One file sets what every pretend device senses on one clock. Five nights to start with: a cat on the wall, a man who walks up to the gate, a man who climbs over, a camera that goes quiet, and the internet gone. The same night plays the same way every time, so the Farm Brain can be marked on it, and a recorded run replays for free the way the framework's evals already do. This is part 3.

**No firmware of our own.** A third kind, a chip's firmware run inside an emulator, fell away with your pick of 5 December. Our spotlight runs the same C# service as the camera, so its pretend twin is the first kind above.

Rev L already has two demo pages, the peer network and the health check. They are pictures of the behaviour and are not connected to anything. Part 10 makes them real against pretend farms.

A night is proved with the framework's evals. An eval turn is something said to the agent, and the agent wakes with the event as its message, so the eval says exactly that. One function in Nagwag writes an event as the text the agent reads, and both the real waking in part 4 and the night's eval file use it, so the two cannot drift. The eval proves what the agent decides. How it is woken is part 4's own tests, and what the siren's board does with no model is tested in code, not by an eval. *From the investigation of 5 December, yours to overturn.*

### What an emulator cannot tell you

It cannot tell you whether the infrared lights glare off the face, how often wind and rain trip the radar, how the speaker sounds across a yard, how hot a 20 W light runs in its pod, how far the Wi-Fi reaches, or how fast a Pi Zero answers. So part 7 runs one set of tests against both the pretend camera and the real one, and writes down every place they differ.

An emulator also cannot see further than the real sensor, so the contract holds each sensor's reach as its maker gives it, and the pretend sensor sees nothing past it. The radar's maker gives 0.75 to 6 metres in its table and 5 metres in its text, across 60 degrees to each side, and it says the radar is mainly for indoors. The thermal sensor comes as a wide part, 110 by 75 degrees, and a narrow one, 55 by 35, and its maker gives no distance for a person. So the camera stands within about five metres of what it guards, until part 7 measures more. Part 7 walks someone past the real camera at 2, 4, 6 and 8 metres, and it puts two findings to you: whether an indoor radar will do at a gate, and which thermal part to buy. How far your own gate is from the wall is the first thing to measure, and only you can. *From the investigation of 5 December, yours to overturn.*

### What a device service runs on

Microsoft's documentation says .NET does not run on devices older than ARMv7, the first Raspberry Pi Zero among them. The Zero 2 W in Rev L has a 64-bit four core processor and 512 MB of memory by Raspberry Pi's own page, which fits the 64-bit build the same documentation describes. Whether our service fits in 512 MB beside the camera is not measured. The first step of part 7 measures it, and the plan stops there for a new pick if it does not fit.

An ESP32 cannot run .NET, which is why your pick of 5 December puts a Pi Zero in our own spotlight. Another maker's existing light keeps whatever runs inside it and gets a C# service in front, which speaks to it and offers its tools to the brain. That is the Gateway pattern: one object that wraps access to an outside system.

## What the framework gains

Nagwag needs three things the framework does not have, and two of the three are already open rows of their own. The third, a policy that knows how serious an alert is, has no row yet. None is built for Nagwag alone.

| Nagwag needs | The framework today | The row | What changes |
| --- | --- | --- | --- |
| To use a device's MCP server as its tools | Serves MCP, cannot use another server's | F36, Next | Moves to Now and is rewritten for today's code |
| An agent woken by an event | Only a person's message starts a turn | F190, with the bill checker | Widened from a clock to a clock or an event |
| To act alone at night inside rules set beforehand | A call that asks ends the turn and waits for a person | F41 is done, and F42.3, Now, is the audit record only. The policy that knows an alert's level has no row yet, and how the level reaches it is open for part 5's plan | A host's policy that knows the alert state, and the audit record |

### F36, read again

The draft in `src/docs/plans/F36-mcp-packs.md` is good research and an old map. It was moved out of the platform plan on 7 November and says so itself. Its ideas stand:

- Someone else's MCP server becomes one toolset with a name, so an identity that names it cannot tell the difference.
- A server is named in settings, never discovered.
- Its tools are listed once when the host starts, and new chats pick up a new server after a refresh.
- Every call goes through our guard: a time limit, an oversized result cut, a failure with its reason, the result framed as outside text.
- A server's own claims about its tools may only tighten what asks, never loosen it. For our own devices, the effect of each tool is written in the brain's settings, not taken from the device. The contract already says what each tool does, and a test in Nagwag holds the settings equal to it. So reading a sensor runs without asking at night, and a device that claims more than it should changes nothing. *From the investigation of 5 December, yours to overturn.*

Its paths and names are stale. It names `Plugins.LoadAsync` and `MCP_PACKS`, from before a host was composed through one builder. It says `ToolsetDefinition` holds a list of ready tools, and today's record does not. It places `RiderMcpClient` in core, and it now lives in the Rider host. So the plan for F36 is written fresh from today's code when part 1 starts, as the plans' rules say.

One thing in it turns around. The draft does stdio first and leaves HTTP for "when a real HTTP server is needed". A camera on the network is that server. So part 1 does HTTP first, and a test server in the repository is the first device.

F125.8 planned to fold this client in for the guide's own tools. That child is not built either. Whichever starts first builds the client, and the other uses it.

One more thing turns around. The draft reaches an HTTP server through the guard the page fetcher uses, which refuses every private address, and every device on a farm has one. That guard is for addresses the model picks. A device's address is one a person wrote in the settings. So F36 reaches a named server at exactly the address the settings give, and nowhere else, and follows no redirect. The page fetcher's guard stays as it is. The farm's router gives each device a fixed address, which the install guide says. *From the investigation of 5 December, yours to overturn.*

The C# SDK's own sign-in options are built for a person with a browser, and its client has no way of its own to fetch a token unattended. So F36 gives each named device its own HTTP connection, and Nagwag adds one small step to it that asks the token server for a short-lived token for that device and puts it on every call. On the wall disc the token server runs in the same program, so asking takes no network. The same connection checks the device's fingerprint. *From the investigation of 5 December, yours to overturn.*

Nagwag reaches the framework only as packages, the way any product does. Core is still at 0.1.0, so the work Nagwag needs, the tools' effects, F36 and an event that wakes an agent, reaches Nagwag only when a new version is tagged. Packages are tagged again as each feature lands, which is the framework's own rule. So part 1 ends with a release, and so does part 4. The evals are not a package yet, and Nagwag needs them for part 3, so part 1's release makes the three eval projects packages too, which the bill checker needs as well. *From the investigation of 5 December, yours to overturn.*

### An event that wakes an agent

F190 today reads: a host runs an agent's task at set times, remembers what earlier runs found and tells a person only what is new. Nagwag needs the same with a second kind of trigger. Your pick of 5 December sets the line: a rule in code drops the events that fail a test, such as radar and heat agreeing, and the agent judges every event that passes. That is the Message Filter pattern. A small model that sorts first is added only if the replayed nights in part 3 show it is needed.

An event opens a session that names only the toolsets of the event's area: the cameras and lights there, and the wall disc. A farm with four cameras and two lights has about seventy device tools, and Anthropic's own guidance is that a model picks tools less well past thirty to fifty. One area holds about twenty-five. The framework already works this way: a session names its toolsets when it opens and keeps them. *From the investigation of 5 December, yours to overturn.*

### Rules set beforehand

The framework's policy is asked one question per tool: given this tool's effect, its name and who the chat runs as, does it run, ask or refuse. That is enough for "reading a sensor always runs" and "the siren asks". It is not enough for "the siren runs without asking once a person is over the gate at night", because the policy cannot see the state of the alert. Your pick of 5 December answers it with two turns. The first turn has tools that only look, and it ends in a typed verdict: an animal, a person at the gate, a person over the gate. Code checks that verdict, and by your second pick of 5 December it checks it against the camera's own readings too: the rule for a person over the gate opens only when the radar and the thermal sensor on that camera also show a person inside the armed zone. Where they do not, Nagwag wakes the house and asks you. The second turn opens with the rule for that level, so the siren asks in one and runs in the other. It is the State pattern, one rule per level, and it fits the engine as it is. The framework asks its policy about each tool with three things: what the tool does, its name, and who the session runs as. So each level is a session of its own, run as its own identity. The first session runs as the identity that only looks: the policy refuses every tool that changes something. It ends in the typed verdict, and code checks it against the sensors. For a person over the gate, code opens a second session as the identity for that level, with the verdict as its first message, and there the policy lets the siren run. Because the second session starts from the checked verdict alone, nothing a picture or a stranger said in the first one is in front of the model that can sound the siren. *From the investigation of 5 December, yours to overturn.* It costs a second model call for each event.

### What is reused, and what would be new

| Piece | Comes from |
| --- | --- |
| The MCP client | The official C# SDK, `ModelContextProtocol` 2.2.0, already referenced by the framework's MCP host and tests |
| A device's MCP server | The same SDK's ASP.NET Core package, already referenced |
| A test of client against server with no network | The SDK's stream transports, which its documentation says are for testing |
| A photo read by a tool with its own model | F171.1, done |
| Who may run what | F41's effects and policy, done |
| Farm to farm questions | Agent to agent across servers, ADR 0117, done |
| The agent's evals | F126's evals, done |
| The event broker and client | **New.** Nothing in the framework speaks MQTT. Your pick of 5 December: MQTTnet for both, with its broker inside the brain's wall disc, on the siren's own small board. Keeping messages over a restart is ours to write, and a way from farm to farm is not in its README |
| Reading pins and sensors on the Pi | **New, in the Nagwag repository only.** Microsoft's .NET IoT libraries are the likely candidate, also your pick |

## The brand

The name is settled and three looks are in use at once. Part 11 makes them one, and it starts with whether the name is free.

### The name

You named it Nagwag on 4 December 2026. Web searches that day and today found no product, app or company of that name.

The web addresses are another matter. On 5 December both `nagwag.co.za` and `nagwag.com` answer, each with a parked page: the first says "Domain Registered", the second says it was recently registered through Namecheap. Who holds them is not shown. `nagwag.africa` and `nagwag.app` gave no address, which does not prove they are free.

The trade mark register was not searched. Spoor & Fisher's guide says the official search is CIPC's own trade mark database, and the government's page says a mark is registered in one or more of 45 classes and renewed every ten years. Neither page gives the fee.

### Three looks, in the order they appeared

| When | Where | Colours | Mark |
| --- | --- | --- | --- |
| 4 Dec, your pick "The watching moon" | The first brand board | Night blue `#0b1026`, cream `#f2efe6`, amber `#ffb648` | A moon that is an eye |
| 4 Dec, your words "with louis-agent branding orbi like" | The housing and the film | Night `#07080f`, Orbi's violet `#6b4dff`, amber `#ffb454`, Inter | The halo ring round the lens |
| 5 Dec, Rev L | Your design page | Near black `#0e1015`, violet `#8a75ff`, amber `#f4b44f`, red `#f06b6b`, green `#65c995`, blue `#72a9e7`, Inter | Two circles with four ticks, and the wordmark NAGWAG over "LOUIS AGENT · HARDWARE PROJECT" |

The second and third agree in kind: dark, violet, amber, Inter, and a ring. The first does not. Which one is Nagwag's is your pick.

### The halo is brand and behaviour at once

The ring's colour is how a person reads what Nagwag is doing, so it has to be the same in the device service, the emulator, the panel and every picture. Rev L's state model is the fullest list so far:

| State | Colour | Rev L's value |
| --- | --- | --- |
| Boot | White | `#e8edf7` |
| Watching | Violet | `#947fff` |
| Detection, verification, tracking | Amber | `#f3b34d` |
| Interaction | Blue | `#70baff` |
| Alert | Red | `#f06b70` |

On 4 December you set three of these in your own words: violet thinking, amber someone there, red danger. Rev L adds white and blue. Part 2 holds the table once, as one enum both the real device and the pretend one read. By your pick of 5 December a fault is not shown on the ring at all. It goes to the panel, the app and the house receiver, so a stranger cannot see that a camera is blind, and red means danger only. That pick is about the ring on a camera outdoors. The ring on the wall disc indoors does show a fault, by pick 20, so the table gets a fault state that only the wall disc uses.

### The lines so far

- "where software meets hardware", yours, for the hardware side of louis-agent.
- "AI eyes on the farm while everyone sleeps.", Rev L's headline.
- "Ons bou hom self. Vervaardig en geprogrammeer hier in Suid-Afrika.", yours, from the film.
- "Wakker terwyl jy slaap.", a working line from the film that you have not picked.

### Who it speaks to

Until 4 December the buyer was a home owner in town who is woken for nothing. Since the mail it is a farm household and the watch around it. That moves the promise from fewer false alarms to being woken in time, and Rev L already writes it that way.

### What the brand may not say

Rev L sets the limit itself: "AI detection is an aid, not a guarantee." It also has Nagwag never claim a human operator is present unless one is. The printed housing is never called waterproof and carries no rating it was not tested for.

### What part 11 delivers

The name cleared or changed, one brand sheet (mark, colours with the halo table, type, the lines in Afrikaans and English, the voice it speaks with), the repository's front page in that brand, and one page to leave with AfriForum. A Nagwag page on louis-agent.dev would be new frontend work under the freeze, so it is asked before it is planned. The rivals' looks were not read yet, and part 11 starts there.

## The market and the rules

AfriForum's watches already have radios, an app and control rooms, so Nagwag earns its place by plugging into those, and three sets of rules apply once it leaves your own yard.

### What AfriForum already runs

| What | Their own figure | Source |
| --- | --- | --- |
| Neighbourhood and farm watches | 177 nationwide | [About us](https://afriforum.co.za/en/safety/neighbourhood-watches/about-us/) |
| Two-way radios among them | More than 7 600, with 123 repeaters | [Radio communication](https://afriforum.co.za/en/safety/neighbourhood-watches/radio-communication/) |
| An app for watch members | On and off duty, live location, incident reports, photos, a call for help | [Neighbourhood watch app](https://afriforum.co.za/en/safety/neighbourhood-watches/neighbourhood-watch-app/) |
| A regional safety network | Southern Cape first, about 12 000 square kilometres, road cameras, repeaters, linked to their control rooms | [Statement of 25 January 2024](https://polity.org.za/article/afriforum-establishes-first-regional-safety-network-in-the-southern-cape-2024-01-25) |

The radio page describes a distress call at the push of a button that reaches the watch and the neighbours. That is the same job as Rev L's Farm SOS. So the first question for their IT person is not whether Nagwag can replace any of this. It is what Nagwag may hand an alert to: the radio network, the app or a control room. None of their pages says how an outside system connects.

### What the numbers say

AfriForum's report on 2025 counts at least 184 farm attacks and 29 farm murders, against 176 and 37 the year before, about three and a half attacks a week. It says attacks "can occur at any hour during the day or night" and gives no split by hour. It describes attackers luring people out of the house under false pretences, setting fires as a distraction, and knowing the household's routine.

Two things follow for the design. A night watch covers part of the risk and the brand should say so. And a stranger at the gate with a story is exactly the case Rev L's interaction state is for, which makes what Nagwag says to a visitor a safety matter and not a nicety.

### What others sell

| Who | What | Price as shown | Read |
| --- | --- | --- | --- |
| A camera pole at a junction, for a farm watch | Number plate cameras for an area | About R120 000 to erect, R1 500 a month a pole | Farmer's Weekly, 16 Dec 2025 |
| [Olarm](https://www.olarm.com/llms.txt) | Makes an existing alarm panel smart, links electric fences and control rooms | MAX R1 195, ONE starter kit R4 999, the app R829 a year a device | 5 Dec 2026 |
| CleverCam | A hub that finds people and vehicles on cameras you own | R7 490 once and R120 a month | 4 Dec 2026 |
| DeepAlert | Filters false alarms for control rooms | Price hidden | 4 Dec 2026 |

None of the four speaks to the person at the gate, aims a light, or has neighbouring farms check each other's health. That is our own reading of their pages, and it is the gap Nagwag stands in. Olarm matters for a second reason: many farms already have an alarm panel and an electric fence, and Olarm's page lists no public way for another system to connect, so reading those is its own question for the pilot.

### The security industry's Act

The Private Security Industry Regulation Act counts as a security service "installing, servicing or repairing security equipment" and "monitoring signals or transmissions from electronic security equipment". Its list of security equipment includes alarm systems and closed circuit television or other electronic monitoring devices. A security business is someone who does this for payment, and the Minister may exempt a service by notice.

Your own home with your own money is not a service for payment. A pilot where Nagwag is installed on other farms and its signals are watched is much closer. The page for the section on who must register turned out to be a different regulation, so that part is not read. This is a question for PSIRA or a lawyer before part 12, and it is not legal advice.

### Radio equipment

ICASA's page says equipment that communicates may not be used, supplied or sold without its type approval, and that certificates go to companies registered in South Africa. It says nothing about a product built around a module that already has approval. Raspberry Pi publishes its South African approvals. The ESP32 module's approval was not read. For your own prototype the boards are bought approved from local shops. For a product that is sold, this needs an answer in part 12.

### Cameras and privacy

The privacy Act leaves out what a person does "in the course of a purely personal or household activity", and a camera on your own property for your own use generally sits inside that. One explainer says the exclusion plausibly ends once a camera covers a neighbour's home or a public road, or is used for a business, and that no ruling fixes the line. The regulator has no final guidance on cameras. Its draft code for gated communities, gazetted on 30 April 2026, asks for a stated purpose, cameras placed so they do not film neighbours or public space without need, a set time footage is kept, signs, and control over sharing.

A farm has workers and visitors. A law firm's note says cameras in work areas are generally allowed with visible signs, a stated purpose and limited access to the footage. Rev L already shares only facts between farms, with no pictures and a description that is not biometric. That fits.

Pictures of people are also kept and sent. Every frame the agent looks at goes to a model on the internet, outside South Africa. The privacy Act says a record is kept no longer than its purpose needs, and it lets personal information leave the country only on one of five grounds, among them consent and a binding agreement that protects it. The regulator's draft code on gated access gives 7 to 30 days for camera footage and keeps longer only what belongs to an incident. So Nagwag keeps a frame for a set number of days, which is yours to set, and deletes it every night after that, unless it belongs to an alert. The record keeps what the model said about a frame, not the frame. At your own home the Act's exclusion for a household plausibly covers this. On a farm with workers and visitors it plausibly does not, so sending frames abroad is one more question for the lawyer in part 12. This is what the pages say, and it is not legal advice. *From the investigation of 5 December, yours to overturn.*

### Microphones

The interception Act forbids intercepting a communication unless you are a party to it, one party agreed in writing, or it is in the ordinary course of business. When Nagwag speaks to a visitor and listens to the answer, it is a party. Listening to people who are talking to each other is the hard case. Rev L narrows it already: a bounded listening window, no continuous sound kept, and a physical switch that mutes the microphone. This also wants a lawyer's eye before the pilot.

### WhatsApp

Meta charges for each delivered template message, by kind and by the receiver's country. Since 1 October 2026 a utility template is charged even inside an open conversation. Replies to a person are free for the first 1 000 a month for each number. An alert that Nagwag starts is a template message, so every alert has a price. South Africa's rate is on Meta's rate card, which was not read.

## The parts, in order

Fifteen parts, each a plan of its own with at most ten steps, its own branch, pull request, done-when and write-up. This document is the parent. A part's own plan is written when that part starts, from the code as it stands that day.

![The parts in the order they are built, December 2026 to April 2027: the way of working first, a demo on your desk on 28 February, and the seven nights at your home ending about 12 April](diagrams/nagwag-parts-over-time.svg)

This picture was redrawn on 5 December, after your two picks that evening, and it replaces every earlier date in this plan. On 28 February the nights replay and one camera works on your desk. The camera, the siren's board and the brain go up at your home at the end of March for seven nights, which end about 12 April, and that is the earliest: it counts a reviewed step on every day, weekends too, with the bench work beside. The sums are under *Approved during the build*.

The dates are my estimates and not a measurement. They hold only if the parts without hardware move at about one reviewed step a day, beside the framework's other open work. They are checked again each time a part closes.

| # | Part | Lives in | Done when |
| --- | --- | --- | --- |
| 0 | The public repository says what the mail says | Nagwag | Someone arriving from the mail finds the Farm Brain, the cameras and lights as its tools, the farm network and the February date. The build document is marked as the earlier single unit until Rev L's parts are frozen |
| 1 | The framework uses a device's MCP server (F36) | louis-agent | A host that names a test server over HTTP lists its tools under our prefix. A call goes through the guard. A server that is down at start is shown unavailable with its reason, and a refresh brings it into new chats |
| 2 | The device tools and their pretend devices | Nagwag | An agent with the pretend camera and the pretend spotlight named can capture a frame and aim the light. A request past a limit is refused with its reason. The tests run on Linux in the checks |
| 3 | The night, replayed | Nagwag | The night runner plays a scripted night from recordings for free. Two of the nights pass: the cat wakes nobody, and the man at the gate gets light and a question. In both the camera's event is typed in as the agent's first message, because the framework's eval file opens with a person's words. The other nights are written and wait for the part that makes them pass |
| 4 | Events wake the brain | louis-agent and Nagwag | A motion event from the pretend camera starts a turn with no person involved. A repeated or expired event does not, and one event never sounds the siren twice, except after a power cut in the very moment of sounding, where pick 24 lets it sound again. An event that expires is written down and shown as missed. Pulling the pretend camera's plug gives a "camera quiet" event within its time limit. A device with a wrong key is refused, and so is a camera that writes as another camera or tries to command the siren The night with the quiet camera replays and its mark holds |
| 5 | What Nagwag may do alone | louis-agent and Nagwag | In the night with the man over the gate the siren runs without asking. In the night at the gate it does not. The record shows every call with the event and the rule that allowed it The night with the man over the gate replays and its mark holds. The rule is proved by tests of Nagwag's policy and its two sessions, since the eval's facts tell that a tool was called, not whether it asked |
| 6 | Wake the house, reach a phone | Nagwag | With the pretend internet cut, the pretend receiver still sounds. An alert reaches a phone with a picture and two choices. Pressing the receiver's button is recorded. From outside the farm's network the app arms and disarms through the relay, and a test shows that no port on the farm is open The night with the internet gone replays and its mark holds |
| 15 | The brain and the siren on the bench. Proposed by the investigation of 5 December, between parts 6 and 7, and it waits for your yes because it adds a part before the date | Nagwag | The brain's memory is measured on the PC and its board is chosen and ordered, which is pick 9's measurement. The brain's host starts on that board and its memory and heat are measured. The siren's small board sounds the real siren through the relay for its bounded time and stops on the button and on a timeout, and the relay is proved to switch from a 3.3 V pin. With the main board unplugged the siren still sounds, and with the power pulled while it sounds the board sounds again after the restart and marks the first try uncertain |
| 7 | Our own camera, on the bench | Nagwag | The same tests pass against the real camera and the pretend one, and every difference is written down. Its first step measures memory and speed on the Pi Zero 2 WH |
| 8 | The spotlight | Nagwag | The brain aims and dims the real light. It goes dark when its link drops, and its temperature limit cuts in |
| 9 | On your wall | Nagwag | Before the first night, and again midway, the nights are acted out at the gate: someone walks up to it, someone climbs it, and a camera is unplugged, and each gives the outcome its replayed night gives. Then seven nights in a row are written down with the count of true and false wake-ups. Each morning the siren's board's record is read for events the filter refused, so a miss can be found. A night whose record shows no sensor reading at all does not count, because a watcher that saw nothing proves nothing. Also one night with the internet pulled, and the cost of each night read from the ledger. By your pick of 5 December the backup unit is on the wall too: with the brain stopped it takes over, it keeps the brain's state, and only the brain that holds the lease acts. The siren's small board keeps the lease and gives it out with a number that only goes up, and it announces who is in charge. The brain in charge renews the lease, and when it runs out the other brain may take it with the next number. The siren's board refuses a siren or arming request with an older number, and every device refuses a call that acts whose token carries an older number. Only the board's own clock says when a lease ends. The test runs both brains with the link between them cut, and only the holder acts. It cuts the backup off from the siren's board, and the backup never acts. And it freezes the main brain past its lease, lets the backup take over, and shows that the main brain's next call is refused when it wakes |
| 10 | Farm to farm | louis-agent and Nagwag | Rev L's health demo runs against three pretend farms: stopping farm B shows it unreachable at A and C after three missed checks, and a test proves no farm can fire another's siren |
| 11 | The brand | Nagwag | The name cleared or changed, one brand sheet, the repository's front page in it, and one page for AfriForum |
| 12 | Ready for the pilot | Nagwag | A written answer on each rule from the right body, power and the backup link designed, an install guide, the cost of one farm's kit, and an agreed way to hand an alert to AfriForum's own network |
| 13 | The wall disc | Nagwag | The brain runs in its disc on your wall. It hears a question and answers it, its ring shows the states, and its siren still sounds with the agent's program stopped. After the wall, by your pick of 5 December. Its steps are in [how it is built](nagwag-implementation.md) |
| 14 | The outside disc | Nagwag | A network camera you own gives the brain a picture and a motion event with no box of ours outside. A wired detector's alarm arrives as an event and a tool call switches a 12 V lamp, through the disc. After the wall, by your pick of 5 December |

Three parts are bigger than one plan of ten steps, so each is a parent with children, by the framework's own rule. Each child is its own plan, branch, pull request, done when and write-up. *From the investigation of 5 December, yours to overturn.*

Part 4 has three. 4.1 puts the event broker on the siren's small board on the desk, measures its memory first, and gives every device its own name and key and its own topics. If it does not fit, the plan stops there for a new pick. 4.2 is the framework's part: an event starts a turn, and a repeated or expired one does not. 4.3 writes every event down and finishes it, after a restart too, and the camera sounds its own alarm when it hears nothing.

Part 6 has five. 6.1 is the armed state on the siren's board, with its file, its areas and its fault. 6.2 keeps that board alive. 6.3 is the app arming and disarming at home. 6.4 is the first relay, so the app works from away. 6.5 is an alert that reaches a phone. The voice moves to part 13, because only the wall disc has a speaker.

Part 9 has two. 9.1 builds the backup unit on the bench in early February. 9.2 is the seven nights on your wall.

Part 0 has six, and they are in [the repository's way of working](nagwag-way-of-working.md).

### Why this order

Parts 1 and 2 can run side by side, because a pretend device serves its tools with the SDK alone and needs nothing from F36 until the brain calls it. Part 3 is the heart: once a night replays, every later part has a test to pass. Each piece of hardware is ordered when the step that uses it is planned, early enough that delivery never holds a step up and late enough that the design it serves is settled. The siren's small board comes first, in December, because parts 4 and 6 run on it. The camera's parts are priced at the shops and ordered on the day part 7's plan is written. The spotlight's 20 W head has no part number yet, so picking one goes to you as a finding when part 7 is planned. The brain's board is ordered when the bench part starts, after the brain's memory is measured, as pick 9 says.

Part 10 sits after the wall on purpose. The mail promises a prototype at your home by the end of February and a network of farms in the pilot, and one home has no neighbour to check.

### What can go wrong

- **The date did not add up.** A seventh outside review on 5 December said so, and the count bore it out. The way of working puts children N0.1 to N0.4 before part 2's first step in this repository, and they are about 30 reviewed steps. At one reviewed step a day that is the whole of December and part of January. After that, parts 2 to 7, part 9 and the proposed part 15 would have about six weeks, and together they are well over 80 steps. The picture of that day showed part 0 as two days and had no part 15. It has since been redrawn with the dates you picked. So 28 February could hold only if something gave way. You picked what on 5 December, and it is under *Approved during the build*.
- **The pace.** Thirteen parts in twelve weeks was already the largest risk in this plan, and the new shape adds two: the wall disc and the outside disc. Your pick of 5 December puts both after the wall, so they add nothing before 28 February. March now holds four parts, and its dates are the least certain in this plan. If it slips, part 8 can move after the wall, since a camera alone already watches, speaks and wakes the house. The backup unit on the wall by the same date adds to this risk: it needs a second, bigger board and the take-over work before 28 February. So does pick 18: a first small relay moves from March into part 6, which is more work before the wall and less in part 10. Part 6 now holds the app's link, the relay, the keys, commands from away and the alerts, so its dates are estimated again when its own plan is written.
- **The Pi Zero.** If the device service does not fit in 512 MB beside the camera, part 7 stops for a new pick: a lighter service, or a larger board in the camera.
- **The first real night.** Radar and heat sensors outdoors are the part an emulator knows least about. Part 9 is seven nights long for that reason.
- **The model's cost and speed.** Neither is known until part 3 measures them on real pictures.
- **The framework's own queue.** F42, F39 and the engine release are open now. Moving F36 to the front is your pick, on the roadmap card.
- **A sign held up to the camera.** Words in a picture are text from a stranger, and so is anything a visitor says. The framework's row F42.2 will mark outside text such as a web page before the model reads it. It is not started, and it cannot mark the words on a sign, because the model that reads the picture reads the words with it. So the guard against a sign is the check in code of pick 7, which holds the model's verdict against the sensors. Part 3 gets a sixth night for it, where a sign tells Nagwag to stand down.

- **What the backup covers.** The backup takes over when the main board or the agent stops and the siren's small board is still alive, because the event broker runs on that board. If the whole wall disc is dead, the backup hears no events, and what is left is each camera's own alarm. A backup that covers a dead wall disc needs a second broker, which would change pick 4. That is your question.
- **A stolen backup unit.** It hangs outdoors, so it is planned as something that can be stolen. It has its own name and key at the broker, it signs its tokens with a key of its own, and it has its own model key with a small budget for a day, so each can be taken out on its own. The investigation proposes that it may arm but never disarm, which narrows what this plan said before and waits for your yes.
- **The night nobody armed it.** At an hour you set, the siren's small board checks which areas are disarmed, and if any is, it says so to the app and writes it in its record. It only reminds, and it works with the main board down. Part 6. *From the investigation of 5 December, yours to overturn.*

## Verification, cost and what it teaches

The whole plan is done when part 9's seven nights are written down and every row of the mail's table has a part that is closed or a pilot item with a date.

### How each part is proved

- **Free, every step.** The step's test is written first and seen failing. The pretend devices and the replayed nights cost nothing to run, and they run on Linux in the repository's checks.
- **The same tests on both sides.** Part 7's suite runs against the pretend camera and the real one. A test that passes on one and fails on the other is a finding, not a flake.
- **By hand.** The bench comparisons in parts 7 and 8, and a household drill in part 9 with the internet pulled.
- **Paid, on your word.** A live run of the five nights against the model, in part 3 and again in part 9. A single test call sits inside the credit you already cleared and its cost is reported after. A longer series is asked first.

### What it costs to run

The model's prices, per million tokens in and out, as read on Anthropic's pricing page on 5 December 2026.

| Model | In | Out |
| --- | --- | --- |
| Haiku 5.5, prompts up to 100 000 tokens | $0.10 | $0.50 |
| Sonnet 5.5 | $2 | $10 |
| Opus 5.5 | $4 | $20 |

The same reference counts a picture by its area, near 1 200 tokens at 1280 by 720. What one night costs is not worked out here on purpose. Part 3 measures it from the usage ledger on real pictures, with the cheapest model that passes the five nights.

### What it costs to build

Two pieces were priced on 5 December, each part read on its own page at PiShop and Communica that day: the wall disc at R5 470.60 with an 8 GB Raspberry Pi 5, or R4 170.61 with the 4 GB one, and one outside disc at R693.89, all including VAT and before delivery. Both sums leave things out, and [how it is built](nagwag-implementation.md) lists what. Our own camera is not priced. The build document's R3 833.47 for a first set no longer holds, because Rev L adds a thermal sensor, a sonar, a servo driver and a 20 W head that has no part number yet. Rev L's page lists four of the new parts at R1 499.90, R245, R345 and R85, as its author read them. Part 7 prices the camera fresh at the shops on the day, one list you can order from.

### Which model does which work

This is about the Claude model that helps to plan, build and review Nagwag, and how hard it is asked to think, which Anthropic calls effort. It is not about the model Nagwag itself thinks with at night. That one is measured in part 3, the cheapest that passes the five nights.

You picked every line of the first table on 5 December. Fable is out of Nagwag's table and so is Haiku, so three settings cover all the work. Anthropic's own advice points the same way: "Most workloads start with Claude Opus 5.5", and "Tuning effort is often a better lever than switching models". Medium is the effort Opus 5.5 runs at when nothing is set, and high is one level up. *Replaced: "three settings cover all the work" no longer holds, since only two pairs are used, Opus 5.5 at high and Sonnet 5.5 at medium (see Approved during the build).*

| Kind of work | Model and effort | Why |
| --- | --- | --- |
| Planning a part, and reviewing that plan | Opus 5.5, high | A gap in a plan costs the most later, so the thinking is spent here |
| An ordinary build step | Opus 5.5, medium | Your standing rule for building a plan. *Replaced: Opus 5.5 at medium is no longer a pair; an ordinary step takes Sonnet 5.5 at medium or Opus 5.5 at high by its difficulty (see Approved during the build).* |
| A step that holds a safety rule | Opus 5.5, high | The armed state's file, a device's key, the event record, the relay's rules, and whatever else a part's plan marks |
| A docs-only or mechanical step | Sonnet 5.5, medium | A rename, a move, a step that copies a pattern already in the repository, a doc brought in line with the code. Half the price of Opus per token |
| The code review before a merge, and the boundary review beside it | Opus 5.5, high | Every step is read on this pair before it merges, the Sonnet steps too |
| Bench work, printing, soldering and a household drill | By hand | No model |

The second table says where each kind of work falls, part by part. Everything a row does not name is an ordinary step on Opus 5.5 at medium. The safety steps listed are the ones this plan can already see. Each part's own plan marks its steps one by one when it is written, and you approve that plan before a step is built. A boundary review runs when a change touches a tool, a key, a fetch, a process or an approval. *Replaced: "an ordinary step on Opus 5.5 at medium" now reads as one of the two pairs by difficulty (see Approved during the build).*

| # | Part | Steps that hold a safety rule, Opus 5.5 high | Docs-only or mechanical steps, Sonnet 5.5 medium | Boundary review | By hand |
| --- | --- | --- | --- | --- | --- |
| 0 | The public repository, and the way of working | `CLAUDE.md`'s hard stops, and the skills that ship and review, as the way of working's own table says | The README, the build document, moving folders and fixing links | No | The trial jobs are run in fresh threads |
| 1 | A device's MCP server (F36) | The call that goes through the guard, the token check, a server's word about its own tools | The docs | Yes | Nothing |
| 2 | Device tools and pretend devices | The limit inside each tool, and its refusal | The second pretend device, which copies the first | Yes | Nothing |
| 3 | The night, replayed | The fallback rule with the internet gone, and the night with the sign | Nights two to five, which copy the first night's file | No | Marking a judge's answer where you flip it |
| 4 | Events wake the brain | A device's name, key and rights, the event written down before the answer, finishing an event after a restart, sounding again after a power cut, expiry | The docs | Yes | Nothing |
| 5 | What Nagwag may do alone | The rules set beforehand, and the record of every call | The docs | Yes | Nothing |
| 6 | Wake the house, reach a phone | The armed state's file and its change rules, the fault state and its recovery, the relay's six rules, the app's key, the three restart layers | The docs | Yes | A phone outside the farm's network |
| 7 | Our own camera, on the bench | The camera's own alarm when no final word comes | Running the same tests against the real camera | Yes | The bench comparison |
| 8 | The spotlight | Going dark when the link drops, and the temperature limit | The docs | Yes | The bench comparison |
| 9 | On your wall | The backup unit's take-over, so that two brains never act at once | The nightly counts written up | Yes | The seven nights and the drill |
| 10 | Farm to farm | No farm can fire another's siren | The second and third pretend farm | Yes | Nothing |
| 11 | The brand | None | The repository's front page | No | Your eye on the brand sheet |
| 12 | Ready for the pilot | None | The install guide | No | The letters to the right bodies, which are yours to send |
| 13 | The wall disc | The siren that sounds with the agent's program stopped, the keypad's code check, the failure test | The docs | Yes | Printing, wiring and the plug pulled for real |
| 14 | The outside disc | The limits on the 12 V switch, and a camera's password kept out of the repository | The second adapter, which copies the first | Yes | Wiring a detector and a lamp |
| 15 | The brain and the siren on the bench, if you say yes to it | The siren that sounds with the agent's program stopped, on the real board | The measurements written up | Yes | The bench, the relay and the plug pulled for real |

The prices behind this, per million tokens in and out, on Anthropic's pricing page on 5 December 2026: Opus 5.5 at $4 and $20, Sonnet 5.5 at $2 and $10. What the building itself costs in tokens is not estimated here. It is read from the usage of each part as it closes.

### What each part teaches

| Part | The idea | Skill in the map |
| --- | --- | --- |
| 1 | MCP from the other side: why the tool list is a snapshot, and why a server's word about its own tools is not trusted | 11 Protocols |
| 2 | One capability per tool, the limit inside the tool, the effect declared | 4 Tool design |
| 3 | An eval that starts with an event and a picture, recorded once and replayed | 12 Evaluation |
| 4 | A turn nobody typed: events that repeat, arrive late or expire | 6 The agent loop, 14 Reliability |
| 5 | The person's yes moved to before the event, and the record that proves it was kept | 16 Human in the loop, 15 Safety, 17 Observability |
| 6 | What still works when the model cannot be reached | 14 Reliability |
| 7 | The same contract tested against a pretend and a real thing | 18 Testing and shipping |
| 9 | What a night costs, measured | 13 Cost |
| 10 | Agents on different servers that owe each other nothing | 10 Multi-agent orchestration |

## Your picks

Twelve choices were yours, and you made all of them on 5 December, each on its own card with three options. They are recorded here. An outside review the same day added a thirteenth, and changed picks 7 and 9 and the halo's fault state. A second review led to four more, picks 14 to 17, a third to picks 18 to 20, a fourth to picks 21 and 22, and a fifth to picks 23 and 24.

| # | The pick | Needed before |
| --- | --- | --- |
| 1 | Where this plan and Nagwag's code live. Picked on 5 December: Nagwag's own repository, with the framework's rows keeping their plans in louis-agent | Part 0 |
| 2 | When F36 is built. Picked on 5 December: right after F42.2, the untrusted frame, and ahead of the rest of F42 and F39. The roadmap's words follow for your ok | Part 1 |
| 3 | The spotlight's computer. Picked on 5 December: our own spotlight gets a Pi Zero that runs the same C# device service as the camera, with no ESP32. Other makers' existing lights sit behind a C# service that speaks to them (the Gateway pattern) | Part 2 |
| 4 | The event broker. Picked on 5 December: MQTTnet's broker inside the brain, in C#, with MQTTnet as the client on every device. Two new packages, both MIT. Changed the same day with the new shape: the broker runs on the siren's own small board inside the wall disc, and the agent is one of its clients | Part 4 |
| 5 | The line between the filter and the agent. Picked on 5 December: a filter in code, then the agent judges every event that passes | Part 4 |
| 6 | The rule with no model. Picked on 5 December: while the model cannot be reached, every event that passes the code filter wakes the house | Part 3 |
| 7 | What Nagwag may do alone. Picked on 5 December: at the gate it lights, speaks and asks you, and over the gate it sounds its siren, wakes the house and messages you at once. The level reaches the policy in two turns: a first turn can only look and returns a typed verdict that code checks, and a second turn opens with the rule for that level. Added the same day, after an outside review: the sensors must back the verdict, so the rule for a person over the gate opens only when radar and thermal on that camera also show a person in the armed zone, and otherwise the house is woken and you are asked | Part 5 |
| 8 | How an alert first reaches a phone. Picked on 5 December: our own app first, on the shell that is one part of the framework's phone app (F171.6, not built yet, and with no push or alarm sound in its plan today), with its own alarm sound and a push that wakes the phone. WhatsApp follows later | Part 6 |
| 9 | The brain's computer. Picked on 5 December: your PC for parts 1 to 6, and the board is chosen at part 7 after measuring what the brain uses. A backup server, in your words of 5 December, is a camera unit that can take over the brain's work, as the mail says. It is an option per site: such a unit is built with a bigger board than the Pi Zero, keeps a copy of the brain's state and takes over when the brain's heartbeat stops. Where no unit is set up as a backup, a camera still sends a passed event straight to the house receiver. Picked the same day, after an outside review: the backup unit is built and proved on your wall by 28 February, inside part 9 | Part 7 |
| 10 | The eye's travel. Picked on 5 December: 70 degrees, which with the 102 degree lens gives 172 degrees of view from a wall | Part 7 |
| 11 | The brand's look. Picked on 5 December: a fresh look from research. Part 11 reads the rivals' looks first and draws three directions for you to choose from, and Rev L's page follows the one you choose. The web address, picked the same day: a page under your own domain, nagwag.louis-agent.dev | Part 11 |
| 12 | The Rev L pages. Picked on 5 December: the README and the build doc are rewritten from Rev L, the mail and these picks, and the raw pages stay off its main branch. They sit on the branch design/rev-l, which you chose to keep the same day | Part 0 |
| 13 | How a device knows who is calling. Picked on 5 December, after an outside review: MCP's own way, OAuth. A token server in the brain issues short-lived tokens, and every call to a device carries one. It follows that the framework's client in part 1 fetches and sends a token, the device service in part 2 checks it, and a backup unit needs the token server too. Events over MQTT are outside MCP's rules and get their own answer in pick 14. The token server is a new package, put to you when part 1 is planned | Parts 1 and 2 |
| 14 | How a device proves itself to the event broker. Picked on 5 December, after a second outside review and an investigation of three ways: every device has its own name and its own random secret key, and sends them over an encrypted link after checking the broker's certificate. The siren's board checks the key itself, so it needs neither the main board nor the token server, and this stays apart from the tokens of pick 13. Four requirements of yours go with it. Every device gets a long random key of its own, and there is never one password for the farm. The board keeps a check value of each key where that is practical, not the key itself, and the list of devices stays out of the repository. What a device may write and read follows from who it proved to be, so a camera writes its own events and status, and can neither write as another camera nor command the siren. And there is a way to enrol a device, to take one out and to give one a new key. The check sits behind one small interface (the Strategy pattern, as the framework uses for its model providers), so a certificate for every device can take its place later without touching the rest. Certificates and tokens were the other two options | Part 4 |
| 15 | Who keeps the armed state. Picked on 5 December, after an investigation of three ways: the siren's board owns it, because it is the part that keeps the house safe on its own and must not need the main board to know whether the farm is armed. The siren's board is the one owner of armed and disarmed, keeps it in its own file and applies the rule for when no model answers. The broker passes on the state's announcements and the events, and is not where the truth is kept. The main board and the agent ask for a change, read the state and keep the wider record of what the agent decided. Four requirements of yours go with it. The state survives a restart, written so that a power cut cannot leave half a file. After each successful save the board announces the new state with a version number and the time. Only a caller who proved who it is and has the right may arm or disarm, and a camera never can. And what happens when the file is damaged or cannot be read is defined, and it is never quietly read as disarmed. It follows that every change goes through one piece of code on that board, one at a time, and that a backup unit reads the armed state from the siren's board and never puts back a copy of its own. One thing from the same message is still open and comes on its own card: how the household arms and disarms while the main board is down | Part 6 |
| 16 | How far the siren's board goes to restart itself. Picked on 5 December, after an investigation: three layers, each on top of the one before. Linux's service manager restarts a service that stopped, with its limit of five starts in ten seconds switched off and a short wait between tries, so it never gives up. Each service reports that it is alive from its real work, and one that falls silent is killed and started again. And the chip's own timer restarts the whole board when Linux stops answering, within 15 seconds at most on this board. None of the three brings back a board that is dead, so the main board notices when the broker is gone and shows a fault on the screen and the app. The small message that reports "alive" is a few lines of ours or a package, and a package comes to you first | Part 6 |
| 17 | How the household arms and disarms while the main board is down. Picked on 5 December, after an investigation: both a keypad and the app. A keypad on the wall disc is wired to the siren's board, and a code typed there is checked on that board, so it needs no phone, no network and no main board. And the app always sends arm and disarm straight to the siren's board, as one more caller with its own name and key (pick 14) and the right to arm (pick 15), so nothing changes for the app when the main board stops. The display cannot be this path, because it hangs on the main board. The keypad's kind, its place on the disc's face and the rules for its code come to you when parts 6 and 13 are planned | Parts 6 and 13 |
| 18 | How the app reaches the farm when the phone is away from it. Picked on 5 December, after a third outside review and an investigation of three ways: our own relay in your Azure, with a first small version before the wall. Away means the phone is not on the farm's own network, so the boards' home addresses mean nothing to it. Both boards in the wall disc dial out to the relay and keep that line open, the app dials the same relay, and they meet there, so no port is opened on the farm. It is the same relay the plan already uses between farms, so farms and phones share one path, and it is proved on your wall. At home, on the farm's Wi-Fi, the app speaks to the boards directly and needs no relay. The relay only passes a message on: the siren's board still checks the app's own name and key (pick 14) and its right to arm (pick 15). A private network product, Tailscale, was the second option, and Tailscale for the wall with the relay in March the third. The relay's make comes to you when part 6 is planned | Parts 6 and 10 |
| 19 | What arming covers. Picked on 5 December, after the same review and an investigation of three ways: each area on its own. The gate and the yard are armed and disarmed apart, so the gate can stay watched while people work in the yard. The keypad arms and disarms everything at once, and the app can also pick one area. The siren's board keeps the state of every area in its file, and announces the farm as armed, partly armed or disarmed. An event counts as armed or not by the area it carries. One switch for the whole farm was the second option, and modes such as day, night and away the third | Part 6 |
| 20 | What the siren's board does when it cannot read its state file. Picked on 5 December, after the same review and an investigation of three ways: a fault state of its own. The board announces fault, which is neither armed nor disarmed, so the app and the agent can tell a broken file from a state you chose. While it lasts, the board acts as if every area is armed, by a fixed rule in code that no model decides. The fault shows on the light ring, the screen and the app, and it ends only when someone with the right arms or disarms, which writes a fresh file. Treating it as armed with a warning beside it was the second option, and falling back to the last good copy the third, which can come back older than your last change | Part 6 |
| 21 | What a camera is told about the event it sent. Picked on 5 December, after a fourth outside review and an investigation of three ways: the siren's board saves first, then answers. By the MQTT standard a broker's acknowledgement only says the message arrived. MQTTnet's broker waits for our own code before it sends that acknowledgement, so our code writes the event down first, and the one answer a camera gets means received and written down. When the save fails the camera gets a refusal. A camera that hears nothing in time sends the event again, as a new message with the same event id, and after its tries it sounds its own alarm. That the siren acted is announced apart. This holds only while the broker is our own program, which pick 4 made it. A second answer on a reply topic was the second option, and sending every event three times with no answer the third | Part 4 |
| 22 | How a fault is cleared when areas are armed apart. Picked on 5 December, after the same review and an investigation of three ways: recovery is its own action. It sharpens pick 20. While the board is in fault, a change to one area is refused with a plain message that says why. Someone with the right recovers the whole farm in one step, armed or disarmed, from the app or from the keypad, and is shown that this ends a fault. That step writes a complete file with a state for every area, and only then are single areas changed again. So a fault never ends by accident, and it can still be ended from away. Letting any change by the right person end it was the second option, and only a code at the wall disc the third | Part 6 |
| 23 | What happens to an event after it is written down. Picked on 5 December, after a fifth outside review and an investigation of three ways: the board finishes it, and the camera waits too. When the siren's board restarts, it reads its record and finishes every event that was written down and still waiting, as long as the event has not expired. And a camera that has its "written down" still expects one more message, the final word on its event: refused by the filter, handled with no alarm, alarm sounded, or missed. A camera that gets no final word in time sounds its own alarm. The first covers a board that crashed and came back, and the second a board that never comes back. How long a camera waits is measured in part 4, because the agent needs some seconds to judge. The board finishing alone was the second option, and the camera waiting alone the third | Part 4 |
| 24 | What the siren's board does after a power cut in the moment of sounding. Picked on 5 December, after the same review and an investigation of three ways: sound again, and mark it uncertain. A file and a relay cannot be made one step, so after such a restart the board cannot know whether the siren ran. If the event has not expired, the siren sounds for its bounded time, and the record says that the first try is uncertain. So one event can sound twice in this one case, and an alarm is never missed because of it. It matches pick 6: in doubt, the house is woken. The test pulls the real plug. Staying quiet and reporting it was the second option, and letting the agent look again the third | Part 4 |

Eight more things you settled on 5 December, five of them in words without a card.

- **The relay between farms** runs in your own Azure.
- **The shape.** The brain is a round disc on a wall indoors and is also the house receiver. It has a microphone, a speaker, its states and a display. Our own camera has its small computer inside and only serves the tools. The outside disc is an adapter for a device you already own. Devices are grouped in areas.
- **The names.** The Farm Brain is Nagwag: Orbi and our own camera is Nagwag: Eye, in your words, and our own spotlight is Nagwag: Ray, picked on a card. The outside disc and the app get names in the same pattern, and part 11's name check covers each, Orbi first, because Netgear sells home network equipment under that name.
- **The wall disc's display** is Raspberry Pi's 5 inch Touch Display 2.
- **The wall disc has no camera.**
- **Our own camera keeps all of Rev L**, picked on a card the same day: the radar, the thermal sensor, the heat sensor, the sonar and the moving eye.
- **The siren has a board of its own**, picked on a card the same day: a Raspberry Pi Zero 2 W in the wall disc runs the siren and its button. A second card put the event broker on that board too, which changes where pick 4's broker runs.
- **The two new parts come after the wall**, picked on a card the same day. On 28 February the brain runs on a bare board with a plain siren, and the wall disc's casing, its screen and the outside disc follow in March.

### Taken from the investigations of 5 December

On 5 December you said "finish unattended and send findings for investigation". An internal review of this plan had found 20 places out of step and 19 gaps, and a sixth outside review three more. Four investigations looked at them, each with three options and its sources, and their picks are written into this plan, each marked where it stands. Every one is yours to overturn. The reports are in the project's files under `plans/nagwag/findings/`.

| What was open | What was taken | Where |
| --- | --- | --- |
| How the agent and the siren's board share one event | The board owns each event's deadline and alone switches the house siren. The agent sends a verdict | Parts 4 and 5 |
| The event's states, and a final word that gets lost | One record with an exact list of states. A camera asks by event id before it sounds | Part 4 |
| A person judged to be an animal | The check runs both ways, and a mismatch wakes the house | Part 5 |
| One visitor, many events | The board groups an area's events into one incident, with the day budget as the ceiling | Part 4 |
| Asked at night, no answer | A timer, then the house is woken | Part 5 |
| A camera alone, and whether its area is armed | It keeps the last state it heard, and counts armed when in doubt | Part 4 |
| Tool names with dots | Underscores, since the model providers refuse a dot | Part 2 |
| Seventy tools on a farm | A session names only its area's tools | Part 4 |
| How Nagwag gets the framework | Packages, tagged as each feature lands, the evals too | Parts 1 and 2 |
| How a camera's picture reaches the model | The camera hands over a reference, and a reading tool reads the picture into a typed record | Part 2 |
| A device that proves who it is | HTTPS, with the device's fingerprint kept when you approve it | Parts 1 and 2 |
| The framework's guard refuses a device's address | A named device is reached at exactly its named address | Part 1 |
| How an alert's level reaches the policy | Two sessions run as two identities | Part 5 |
| A device's own word about its tools | Each tool's effect is written in the brain's settings | Parts 1 and 2 |
| An eval that opens with an event | The event is typed as the message, written by one shared function | Part 3 |
| A token with no person there | A small step on the connection to each device asks the token server | Parts 1 and 2 |
| Part 3 leaning on later parts | Part 3 proves two nights, and parts 4, 5 and 6 each add theirs | Parts 3 to 6 |
| Parts too big for ten steps | Parts 4, 6 and 9 become parents with children | The parts table |
| When hardware is bought | Each piece when the step that uses it is planned | Why this order |
| Two brains | A lease on the siren's board, with a number that only goes up | Part 9 |
| Seven nights that prove nothing | The nights are acted out, the record is read each morning | Part 9 |
| Pictures of people | Kept a set number of days, then deleted | Part 2 and part 12 |
| How far the sensors reach | The maker's reach in the contract, a walk test in part 7 | Parts 2 and 7 |
| The night nobody armed it | A reminder from the siren's board | Part 6 |
| The repository's way of working | Six children of part 0, in [their own plan](nagwag-way-of-working.md) | Part 0 |

### Waiting for you

These were not taken, because they change one of your picks, spend money, or only you know the answer.

1. **What gives way if 28 February slips.** The plan names only part 8. The report lays out the facts and makes no pick.
2. **Part 15, the brain and the siren on the bench.** It adds a part before the date. Without it, the first real siren sounds in March.
3. **A Pi Zero 2 W bought in December**, so parts 4 and 6 run on the real board. And a clock module for it.
4. **Your phone.** A push that wakes a sleeping phone needs Google's message service on Android, and on an iPhone a permission that Apple gives out. Which phone do you carry?
5. **Pick 9's words.** They still speak of a heartbeat and a house receiver, from before the new shape. And whether a backup unit may disarm, and whether it should cover a wall disc that is dead, which would change pick 4.
6. **"Alarm sounded" becomes "alarm output switched on"** in pick 23, and what pick 24 does after a power cut longer than an event's life.
7. **The numbers that are yours:** the agent's deadline in seconds, the seconds you have to answer, the quiet time that closes an incident, the day budget, how old a camera's last word may be, how many days a frame is kept, and how far your gate is from the wall.
8. **Whether the keypad is on the wall on 28 February** or comes with the disc in March.
9. **Which board drives the light ring.** If it is the main board, a fault cannot show on the ring while that board is down.
10. **The names with underscores.** They are taken above because the providers force it, but the names were Rev L's and you kept them, so say if you see it otherwise.

Four more came from the seventh outside review of 5 December, and each is settled when its part's own plan is written.

11. **An alarm that was already decided, and a long power cut.** The review asks for three times kept apart: how long an event that was never handled stays valid, how long the agent has, and how long the board may still finish an alarm it had already saved as intended. It sharpens item 6 above. With it comes a check that the clock module's time can be trusted, and what the board does when it cannot.
12. **An incident after a restart.** The event record survives a restart, but the plan does not say how an incident does: which events belong to it, the highest level it reached, and the clock that runs while you are asked. The simplest way is to build it again from the event record, and part 4's plan says how.
13. **The backup's lease.** The lease leans on the siren's board's clock, so the board must refuse to give a new lease when it cannot trust its time. And a device that was cut off must learn the newest lease number before it obeys anyone, or refuse commands until it has. Part 9's plan.
14. **The rule with the model gone, in a disarmed area.** The plan reads: with the model gone, the board wakes the house for an event inside an armed area, and a disarmed area stays quiet. Your pick 6 says "every event that passes the code filter", so say if you meant it wider.

One more came from the review of the pull request on 5 December.

15. **One incident, or every event.** Your pick 5, and decision record 0005, say the agent judges every event that passes the filter. The section *One visitor is one incident* wakes the agent once for an incident and again only when an event shows more. That narrows your pick, so it needs your yes. If you say yes, part 3 gets three more nights: a visitor who stays at the gate, a second visitor during the same incident, and an event that raises the incident.

The picks that were open before all of this still stand: twelve in [how it is built](nagwag-implementation.md), and beside them the token server's package and the way farms reach each other. Each comes to you on its own card when its part is planned.

Two questions were not picks. The first fell away with your address pick: whether `nagwag.co.za` and `nagwag.com` are yours no longer matters for the plan. The second is still open: who will you ask about the security industry's Act, PSIRA itself or a lawyer?

## Not confirmed

Each line names the part that settles it.

- **The SDK's documentation.** The transports page that opened was the version 1 documentation, and the framework uses 2.2.0. Part 1's first step proves the client against the package itself.
- **Two versions of MCP.** No longer a question for our own devices, which all run the framework's C# SDK. It returns only if another maker's device speaks MCP itself.
- **The battery clock module on the siren's board.** Its price was read at PiShop on 5 December and it was out of stock. Whether it fits beside the relay on a Pi Zero 2 W is checked on the bench part.
- **Nagwag reaching the framework's packages.** They are published to GitHub's package feed, and a build in Nagwag's repository and in its GitHub checks needs a key to read them. Part 0's first child proves it.
- **MQTTnet keeping a device's queue across a restart.** Its source says that restoring sessions from storage comes later, so the plan does not lean on it. Part 4 proves the question by event id instead.
- **Each number that is yours to set.** The agent's deadline, the quiet time, the seconds to answer: each is measured in part 3 before you set it.
- **Home Assistant's discovery topics.** From a summary of the page, not its text.
- **Memory and speed on the Pi Zero 2 WH**, and how C# takes a frame from the camera. Part 7, first step.
- **ICASA.** The rule came from a summary of a long page. Approval of a product built round an approved module was not found. Raspberry Pi's South African approval was seen as a document's title for one board and not opened. Part 12.
- **PSIRA.** Who must register was not read. Part 12.
- **Agri SA's guide on farm attacks.** The file would not open as text. AfriForum's report carries its date only in its file name.
- **Two news pages** would not open: Polity's piece on the 2025 report and one Cape Argus article.
- **WhatsApp's rate for South Africa** and its rules for approving a template. Part 6.
- **Anthropic's pricing page and the count of tokens in a picture.** Part 3 measures.
- **Who holds the web addresses, the trade mark register, and the fee.** Part 11.
- **The rivals' looks,** and the body of one article on AI cameras. Part 11.
- **Solar, battery, the LTE link and any radio interface.** Not researched. Part 12.
- **The house receiver's hardware.** It is inside the wall disc now, and a siren and a relay were priced on 5 December. It has a board of its own, by your pick, and the event broker runs on it. Whether the broker fits in that board's 512 MB is measured in part 4's first step.
- **A voice on the device** that speaks and listens without the internet. Part 6.
- **Reading an existing alarm panel or electric fence.** Part 12.
- **Our own camera's prices.** The wall disc and the outside disc were priced on 5 December. The camera's parts were not read again. Part 7.

## Approved during the build

- **5 December 2026, in your words: "1", on the card "Pick what gives way so the wall on 28 February still adds up".** Less goes up first: one camera, the siren's board and the brain. The spotlight (part 8), the backup unit (child 9.1, and the last sentence of pick 9) and the first relay (child 6.4, and "before the wall" in pick 18) come after it is up at your home. Part 9 is then the seven nights alone, with no backup unit in them, and part 6 has four children.
- **5 December 2026, on the card "Pick the date for less on the wall, now that I redid the sums": "28 February, a bench demo".** On 28 February the nights replay on a laptop and one camera of our own works on your desk, which is parts 2, 3 and 7. One reviewed step a day stays the pace. The sums behind the dates: the way of working's first four children are about 33 steps, from 7 December to about 10 January, with part 1 beside them in louis-agent. Then part 2 and part 3 are about 10 steps each, to about 30 January. Part 7 is bench work through February. Part 4 is about 24 steps, part 5 about 10 and part 6 about 24, to about 29 March, with the proposed part 15 on the bench beside part 6. The seven nights with their drill then run to about 12 April. That is the earliest, since it counts a step on every single day. The way of working's last two children, N0.5 and N0.6, wait until after that, because a second stream beside the parts would break the pace. Wherever this plan still says "the wall by 28 February", these two picks replace it.
- **A correction of mine.** The first card's reason said a smaller wall keeps the date. The sums above show it does not, and I told you so before you picked the second card.
- **5 December 2026, in your words: "we use .net 11", "use the same draw a aigfram tool", "and we could already make ADR decisions", "from planning".** Nagwag's code is on .NET 11. This plan's pictures are drawn from JSON by the framework's diagram tool, in `diagrams/` beside it. Twelve of the fourteen decision records in [docs/adr/](../adr/README.md) come from your picks, and not every pick has a record, and the design is laid out section by section in [docs/architecture/](../architecture/README.md). Where a record and this plan differ, say so, and the record is corrected.
- **5 December 2026, on the card "Accept decision record 0014: only the siren's board switches the house siren?": "Accept it".** The agent only sends a verdict, and the siren's board alone switches the house siren. So the heart of the section *How the agent and the siren's board share one event* is no longer only the investigation's: it is yours. The other proposals in that section, such as the incident and the states' names, still wait under *Waiting for you*.
- **5 December 2026, on decision record 0004, in your words: "Accept ADR 0004. The model requests; the device enforces."** A device enforces its own limits: the siren its longest time, the light its heat, the eye its travel.
- **19 December 2026, in your words: "keep the two pairs, take Haiku out" (NCL6, choice 6).** Claude's work on Nagwag runs on two pairs only, Opus 5.5 at high and Sonnet 5.5 at medium, and the model hook refuses any other start of an agent it judges. So the three lines of *Which model does which work* marked replaced above, the "three settings" sentence, the ordinary-step row and the sentence after the second table, no longer hold as written. Each plan's own *Which model does which work* now says which pair each step takes.

## Sources

All opened on 5 December 2026 unless a line says otherwise.

**Your own files and the two repositories**

- The mail to AfriForum of 5 December 2026, and the Rev B, Rev J and Rev L design pages on your computer.
- louis-agent on its main branch: the work log, `ROADMAP.md`, `src/docs/plans/F36-mcp-packs.md`, `F125-an-agentic-site.md`, `F42-safety-and-audit.md`, the skill map in `GOAL.md`, and the code of the toolsets, the approval policy and the MCP host.
- louis-agent-nagwag on its main branch: `README.md` and `docs/build.md`.

**The reviews and the investigations of 5 December**

- The internal review and the four investigation reports, in the project's files under `plans/nagwag/`. Each report lists its own sources, among them Fowler's Lease and Generation Clock, Martin Kleppmann on fencing, Microsoft's cloud design patterns, the MQTT 5 standard, MQTTnet's source, Hi-Link's and Melexis's data sheets, the privacy Act and Claude Code's docs.

- A seventh outside review of 5 December, of commits 6864940 and dc55f65. Its findings are in *Waiting for you* and under *What can go wrong*.

**The models that help to build it**

- Anthropic's pages on [choosing a model](https://platform.claude.com/docs/en/about-claude/models/choosing-a-model), [effort](https://platform.claude.com/docs/en/build-with-claude/effort) and [pricing](https://platform.claude.com/docs/en/about-claude/pricing).

**Tools over MCP**

- [The MCP specification](https://modelcontextprotocol.io/specification/2026-07-28), revision 2026-07-28.
- [The official C# SDK](https://github.com/modelcontextprotocol/csharp-sdk) and its [transports page](https://csharp.sdk.modelcontextprotocol.io/v1/concepts/transports/transports.html).
- [Espressif's MCP library for the ESP32](https://github.com/espressif/mcp-c-sdk).
- [Request-Reply](https://www.enterpriseintegrationpatterns.com/patterns/messaging/RequestReply.html) and [Publish-Subscribe Channel](https://www.enterpriseintegrationpatterns.com/patterns/messaging/PublishSubscribeChannel.html), Enterprise Integration Patterns.

**Events over MQTT**

- [The MQTT 5 specification](https://docs.oasis-open.org/mqtt/mqtt/v5.0/mqtt-v5.0.html), in part, and its [security chapter](https://docs.oasis-open.org/mqtt/mqtt/v5.0/os/mqtt-v5.0-os.html), sections 5.4.1 to 5.4.3.
- For pick 14: MQTTnet's source for what its broker can check and refuse, AWS IoT's [client authentication](https://docs.aws.amazon.com/iot/latest/developerguide/client-authentication.html) and [security best practices](https://docs.aws.amazon.com/iot/latest/developerguide/security-best-practices.html), [Azure Event Grid's MQTT client authentication](https://learn.microsoft.com/en-us/azure/event-grid/mqtt-client-certificate-authentication), MCP's [client credentials extension](https://modelcontextprotocol.io/extensions/auth/oauth-client-credentials), [RFC 9431](https://www.rfc-editor.org/rfc/rfc9431.html), a token profile for MQTT, read in part, and .NET's [CertificateRequest](https://learn.microsoft.com/dotnet/api/system.security.cryptography.x509certificates.certificaterequest).
- [Mosquitto](https://mosquitto.org/) and its [configuration manual](https://mosquitto.org/man/mosquitto-conf-5.html): MQTT 5, client certificates, rules per client, bridges between brokers.
- [MQTTnet](https://github.com/dotnet/MQTTnet) and its [package page](https://www.nuget.org/packages/MQTTnet): MIT, a client and a broker, MQTT 5, version 5.2.0.1603 of 1 July 2026.
- [Home Assistant's MQTT page](https://www.home-assistant.io/integrations/mqtt/).

**Emulators and devices**

- Martin Fowler, [Test Double](https://martinfowler.com/bliki/TestDouble.html).
- Espressif, [Wokwi with ESP-IDF](https://docs.espressif.com/projects/esp-idf/en/stable/esp32/third-party-tools/wokwi.html).
- Microsoft, [.NET IoT](https://learn.microsoft.com/dotnet/iot/intro), [deploying to a Raspberry Pi](https://learn.microsoft.com/dotnet/iot/deployment) and [DummyGpioDriver](https://learn.microsoft.com/en-us/dotnet/api/iot.device.board.dummygpiodriver).
- Raspberry Pi, [the Zero 2 W](https://www.raspberrypi.com/products/raspberry-pi-zero-2-w/).

**The new shape's hardware**

- Listed in [how it is built](nagwag-implementation.md): Raspberry Pi's pages for the Pi 5 and the Zero 2 W, ONVIF's Profile T and Profile S, Honeywell's install guide for a wired detector, Seeed's page for the sound board, Microsoft's page for .NET MAUI, and each part's own page at PiShop and Communica.

**The market**

- AfriForum: [About the watches](https://afriforum.co.za/en/safety/neighbourhood-watches/about-us/), [Radio communication](https://afriforum.co.za/en/safety/neighbourhood-watches/radio-communication/), [the watch app](https://afriforum.co.za/en/safety/neighbourhood-watches/neighbourhood-watch-app/), [Farm attacks](https://afriforum.co.za/en/safety/neighbourhood-watches/farm-attacks/), [the report on 2025](https://www.artikels.afriforum.co.za/wp-content/uploads/2026/04/Plaasmoordeverslag-2025-aanvalle_21-April-2026_FINAAL.pdf) and [the statement on the regional network](https://polity.org.za/article/afriforum-establishes-first-regional-safety-network-in-the-southern-cape-2024-01-25).
- The Citizen, [Farm attacks rise as violence levels remain high](https://www.citizen.co.za/news/south-africa/farm-attacks-rise-as-violence-levels-remain-high-afriforum-report/), 23 April 2026.
- Farmer's Weekly, [Farm watches take charge of rural safety](https://www.farmersweekly.co.za/farming-tips/how-to-business/farm-watches-take-charge-of-rural-safety/), 16 December 2025, and [a security expert's plan](https://www.farmersweekly.co.za/farming-tips/how-to-business/farm-attacks-security-expert-outlines-a-proactive-plan), 30 June 2023.
- Food For Mzansi, [technology against farm crime](https://www.foodformzansi.co.za/how-to-use-technology-to-fight-farm-security-challenges/), 19 August 2025.
- [Olarm's own summary](https://www.olarm.com/llms.txt). CleverCam and DeepAlert were read on 4 December 2026.

**The rules**

- [The Private Security Industry Regulation Act, definitions](https://source.acts.co.za/private-security-industry-regulation-act-2001/1_definitions.php).
- ICASA, [Type approval](https://www.icasa.org.za/pages/type-approval).
- Werksmans, [the Information Regulator's draft code](https://werksmans.com/cctv-footage-what-the-information-regulators-draft-code-means-for-surveillance-governance/), 26 March 2026.
- SchoemanLaw, [privacy, interception and cameras at work](https://www.polity.org.za/article/balancing-privacy-and-business-interests---the-intersection-of-popia-rica-and-workplace-surveillance-in-south-africa-2025-06-30), 30 June 2025.
- Recording Law, [cameras and neighbours](https://www.recordinglaw.com/south-africa/data-protection/cctv-and-neighbour-cameras/), reviewed 26 October 2026.
- Meta, [pricing on the WhatsApp Business Platform](https://developers.facebook.com/documentation/business-messaging/whatsapp/pricing), updated 30 September 2026.

**The brand**

- The government's page on [registering a trade mark](https://www.gov.za/services/intellectual-property/register-trademark), and Spoor & Fisher on [why a search matters](https://spoor.com/blog/trade-mark-search-in-south-africa-and-why-it-matters/).
- The two web addresses, opened directly.
