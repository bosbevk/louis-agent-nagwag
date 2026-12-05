# Nagwag: the plan

5 December 2026. A draft for Louis to approve. Nothing is built from it yet.

## The short version

Nagwag is built emulator first: every device tool works against a pretend device before any hardware is bought, so the Farm Brain can be written, tested and measured from this week.

The plan has fifteen parts. The first six need no hardware at all. They give the framework the one thing it lacks for devices, which is using another machine's tools over MCP, and they give Nagwag a full night that can be replayed on a laptop: a cat on the wall, a man at the gate, a man over the gate, a disc that goes quiet, the internet gone. Only then does real hardware come in, one camera on the bench first, then the spotlight, then the wall at your home by 28 February 2027.

On 5 December you gave Nagwag a new shape in your own words. The brain is a round disc on a wall indoors, with a microphone, a speaker, a display and the house receiver in it. Our own camera stands outside and only serves its tools. A second disc, outside, is an adapter that makes a device you already own a tool of the agent. And there is the app. How each of those is put together, with its parts, prices, wiring and casing, is in [how it is built](nagwag-implementation.md).

This is one piece of work for both goals. Part 1 is the framework's own open row F36, and parts 4 and 5 widen two more rows the framework already has. Nothing in the framework is built for Nagwag alone.

Three things in the research change what you may have assumed.

- **The name is taken as a web address.** Both nagwag.co.za and nagwag.com are registered and show a parked page. Your pick of 5 December puts Nagwag at nagwag.louis-agent.dev, on a domain you own.
- **The law reaches the product before the pilot does.** The security industry's Act counts installing security equipment and monitoring its signals as a security service. Your own home is not a business, so the prototype is clear of that. A pilot on other people's farms needs an answer from PSIRA or a lawyer first.
- **The public repository still shows the old product.** The mail to AfriForum links it. Part 0 fixes that, and it is a day's work.

Nothing is built from this plan until you approve it. The picks that were yours are listed at the end, with the ones still open.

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
| Some camera units can act as backup servers | An open pick, then part 9 |
| An app, WhatsApp and a web page to manage it | Part 6, and an open pick on the freeze of the frontend |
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

![Nagwag: Orbi, the wall disc, in the middle with its main board and its siren board, the model, people and other farms around it, and four kinds of device below: Nagwag: Eye, Nagwag: Ray, the outside disc and a camera you already own](pictures/nagwag-system.svg)

Solid arrows are questions the brain asks a device. Dashed arrows are things a device tells the brain without being asked. The house receiver is inside the wall disc, so waking the house needs no internet. It does need the house's own network, because a camera's event has to reach the wall disc.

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
3. The agent wakes with the event as its message. It calls `camera.capture_frame` on that camera, and the photo reaches a tool that reads it with a model of its own, the way the framework already does for a photo in a chat.
4. The agent decides. A cat is written down and it goes back to sleep. A person at the gate gets the spotlight and a spoken question, and you are asked on the panel or the phone. A person over the gate is handled by the standing rules you set beforehand: the siren, the house receiver and a message.
5. Every tool call is written to the record together with the event that caused it.

### With the internet gone

The model cannot be reached, so nothing can be judged. What still works has to be a rule in code: the camera keeps sensing, and the siren's board in the wall disc wakes the house when the radar, the heat sensor and the thermal picture agree that something the size of a person is inside the armed zone at night. That will wake you more often than the agent would. How much more is measured in part 3. Your pick of 5 December makes the rule simpler still: while the model cannot be reached, every event that passes the code filter wakes the house.

### Two kinds of traffic, two patterns

A tool call is a question with an answer. The pattern is Request-Reply: the brain asks, the device replies. It travels as MCP over HTTP, with the device's server in the SDK's stateless mode, which its documentation recommends for a server that never calls back.

An event is a broadcast. The pattern is a Publish-Subscribe Channel: the device says what happened and whoever cares is listening. It travels as MQTT 5. A device also leaves a last message with the broker, to be sent if it drops off without saying goodbye, which is how the brain learns that a camera has gone quiet. Home Assistant uses the same two messages for the same reason.

A device proves who it is before the broker takes a word from it. By your pick of 5 December it sends its own name and its own secret key over an encrypted link, and it checks the broker's certificate first, so a stranger on the Wi-Fi cannot pose as the broker and collect keys. The broker's code then holds the device to its own topics. Nobody connects without a name and a key. The MQTT specification asks for the same three things: a check of who connects, a check that a client may use the name it gives, and a limit on which topics it may write and read.

One protocol for both was the second option on the card. The reason against pushing events through MCP is in the framework's own notes: the MCP client in the SDK we use never opens the stream that server messages arrive on.

### How a device is found

MCP has no way of its own to find a server on a local network. So a device is named in the brain's settings, and Rev L says the same thing in its own words: nodes are explicitly paired. A new device can announce itself on MQTT with the address of its MCP server, and a person approves it before the brain uses it. The framework reads a server's tool list once, when the host starts, and a chat keeps the list it opened with. So a device added later is seen by new sessions only after a refresh, which is step 9a of the framework's own draft for F36.

### Farm to farm

Rev L puts a relay between farms: signed messages, an allow-list of trusted farms, and a health check every 15 seconds. The framework already lets an agent on one server ask an agent on another by its address. The plan keeps both and gives each its own job: health checks and watch requests are events over the relay, and a question from one farm's agent to another's goes agent to agent. Part 10 proves it with three pretend farms first, the same three Rev L's own demo page shows. The relay is a small server on the internet that both brains dial out to, and by your words of 5 December you run it in your own Azure. What that costs is read when part 10 is planned.

## The device tools and their emulators

A device is one service with two sets of drivers behind the same tools: the real ones, and pretend ones. The brain cannot tell which it is talking to, and that is the point.

### The contract

The names are Rev L's, unchanged. Each tool declares its effect, as every tool in the framework does, so the host's policy can say run, ask or refuse.

| Server | Tool | What comes back, in Rev L's words | Effect |
| --- | --- | --- | --- |
| Camera | `camera.capture_frame` | Image, camera direction, exposure | Reads |
| Camera | `camera.set_pan`, `camera.set_tilt` | Angle within the calibrated limits | Acts |
| Camera | `thermal.read_grid`, `thermal.get_hotspots` | A 32 by 24 temperature grid, hot regions | Reads |
| Camera | `sonar.measure_distance` | Distance, echo quality, out of range | Reads |
| Camera | `motion.get_presence` | Radar and heat sensor, kept as separate evidence | Reads |
| Camera | `infrared.set_illumination` | The 940 nm lights on or dimmed | Acts |
| Camera | `audio.get_events`, `audio.get_status` | Voice activity with times, never raw sound | Reads |
| Camera | `audio.listen`, `audio.stop_listening` | A bounded listening window, a transcript | Acts |
| Camera | `audio.speak` | Playback state | Acts, heard by a person |
| Camera | `audio.play_alarm`, `audio.stop_alarm` | Bounded volume and time | Acts, heard by everyone |
| Spotlight | `spotlight.aim_at`, `spotlight.set_brightness` | A request, local limits still apply | Acts, seen by a person |
| Spotlight | `spotlight.get_status` | Position, temperature, current, link | Reads |

That is eighteen tools on two servers. The wall disc serves the audio tools too, for its own microphone, speaker and siren, and an adapter serves the few that its device can answer. Rev L's thirteen `network.*` and `federation.*` names are not device tools in this plan. They describe what travels between nodes and farms, so they become events and agent to agent calls in parts 4 and 10.

Rev L puts the safety in the device and not in the model: "put angle limits, maximum movement speed, LED current limits, timeouts and manual disable controls in the device service. Do not let a model send raw GPIO or unrestricted PWM values." The framework's own rule says the same from the other side: a tool's arguments are data, checked in code.

The contract is one shared project of typed records. The real service and the emulator both build on it, so the two cannot drift apart without a compile error.

### Two kinds of emulator

**A pretend device.** The same service and the same MCP server, with each driver swapped for one that needs no hardware. Martin Fowler's name for this is a fake: an object with a working implementation that takes a shortcut. The pretend camera returns frames from a folder. The pretend spotlight keeps a position, takes time to travel and warms up. The pretend speaker records what was said. It runs on a laptop and in the repository's checks. This is part 2.

**A whole night as a script.** One file sets what every pretend device senses on one clock. Five nights to start with: a cat on the wall, a man who walks up to the gate, a man who climbs over, a camera that goes quiet, and the internet gone. The same night plays the same way every time, so the Farm Brain can be marked on it, and a recorded run replays for free the way the framework's evals already do. This is part 3.

**No firmware of our own.** A third kind, a chip's firmware run inside an emulator, fell away with your pick of 5 December. Our spotlight runs the same C# service as the camera, so its pretend twin is the first kind above.

Rev L already has two demo pages, the peer network and the health check. They are pictures of the behaviour and are not connected to anything. Part 10 makes them real against pretend farms.

### What an emulator cannot tell you

It cannot tell you whether the infrared lights glare off the face, how often wind and rain trip the radar, how the speaker sounds across a yard, how hot a 20 W light runs in its pod, how far the Wi-Fi reaches, or how fast a Pi Zero answers. So part 7 runs one set of tests against both the pretend camera and the real one, and writes down every place they differ.

### What a device service runs on

Microsoft's documentation says .NET does not run on devices older than ARMv7, the first Raspberry Pi Zero among them. The Zero 2 W in Rev L has a 64-bit four core processor and 512 MB of memory by Raspberry Pi's own page, which fits the 64-bit build the same documentation describes. Whether our service fits in 512 MB beside the camera is not measured. The first step of part 7 measures it, and the plan stops there for a new pick if it does not fit.

An ESP32 cannot run .NET, which is why your pick of 5 December puts a Pi Zero in our own spotlight. Another maker's existing light keeps whatever runs inside it and gets a C# service in front, which speaks to it and offers its tools to the brain. That is the Gateway pattern: one object that wraps access to an outside system.

## What the framework gains

Nagwag needs three things the framework does not have, and each is already an open row of its own. None is built for Nagwag alone.

| Nagwag needs | The framework today | The row | What changes |
| --- | --- | --- | --- |
| To use a device's MCP server as its tools | Serves MCP, cannot use another server's | F36, Next | Moves to Now and is rewritten for today's code |
| An agent woken by an event | Only a person's message starts a turn | F190, with the bill checker | Widened from a clock to a clock or an event |
| To act alone at night inside rules set beforehand | A call that asks ends the turn and waits for a person | F41, done, and F42.3, Now | A host's policy that knows the alert state, and the audit record |

### F36, read again

The draft in `src/docs/plans/F36-mcp-packs.md` is good research and an old map. It was moved out of the platform plan on 7 November and says so itself. Its ideas stand:

- Someone else's MCP server becomes one toolset with a name, so an identity that names it cannot tell the difference.
- A server is named in settings, never discovered.
- Its tools are listed once when the host starts, and new chats pick up a new server after a refresh.
- Every call goes through our guard: a time limit, an oversized result cut, a failure with its reason, the result framed as outside text.
- A server's own claims about its tools may only tighten what asks, never loosen it.

Its paths and names are stale. It names `Plugins.LoadAsync` and `MCP_PACKS`, from before a host was composed through one builder. It says `ToolsetDefinition` holds a list of ready tools, and today's record does not. It places `RiderMcpClient` in core, and it now lives in the Rider host. So the plan for F36 is written fresh from today's code when part 1 starts, as the plans' rules say.

One thing in it turns around. The draft does stdio first and leaves HTTP for "when a real HTTP server is needed". A camera on the network is that server. So part 1 does HTTP first, and a test server in the repository is the first device.

F125.8 planned to fold this client in for the guide's own tools. That child is not built either. Whichever starts first builds the client, and the other uses it.

### An event that wakes an agent

F190 today reads: a host runs an agent's task at set times, remembers what earlier runs found and tells a person only what is new. Nagwag needs the same with a second kind of trigger. Your pick of 5 December sets the line: a rule in code drops the events that fail a test, such as radar and heat agreeing, and the agent judges every event that passes. That is the Message Filter pattern. A small model that sorts first is added only if the replayed nights in part 3 show it is needed.

### Rules set beforehand

The framework's policy is asked one question per tool: given this tool's effect, its name and who the chat runs as, does it run, ask or refuse. That is enough for "reading a sensor always runs" and "the siren asks". It is not enough for "the siren runs without asking once a person is over the gate at night", because the policy cannot see the state of the alert. Your pick of 5 December answers it with two turns. The first turn has tools that only look, and it ends in a typed verdict: an animal, a person at the gate, a person over the gate. Code checks that verdict, and by your second pick of 5 December it checks it against the camera's own readings too: the rule for a person over the gate opens only when the radar and the thermal sensor on that camera also show a person inside the armed zone. Where they do not, Nagwag wakes the house and asks you. The second turn opens with the rule for that level, so the siren asks in one and runs in the other. It is the State pattern, one rule per level, and it fits the engine as it is, because the engine asks its rule once when a turn's tools are set up. It costs a second model call for each event.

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

On 4 December you set three of these in your own words: violet thinking, amber someone there, red danger. Rev L adds white and blue. Part 2 holds the table once, as one enum both the real device and the pretend one read. By your pick of 5 December a fault is not shown on the ring at all. It goes to the panel, the app and the house receiver, so a stranger cannot see that a camera is blind, and red means danger only.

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

### Microphones

The interception Act forbids intercepting a communication unless you are a party to it, one party agreed in writing, or it is in the ordinary course of business. When Nagwag speaks to a visitor and listens to the answer, it is a party. Listening to people who are talking to each other is the hard case. Rev L narrows it already: a bounded listening window, no continuous sound kept, and a physical switch that mutes the microphone. This also wants a lawyer's eye before the pilot.

### WhatsApp

Meta charges for each delivered template message, by kind and by the receiver's country. Since 1 October 2026 a utility template is charged even inside an open conversation. Replies to a person are free for the first 1 000 a month for each number. An alert that Nagwag starts is a template message, so every alert has a price. South Africa's rate is on Meta's rate card, which was not read.

## The parts, in order

Fifteen parts, each a plan of its own with at most ten steps, its own branch, pull request, done-when and write-up. This document is the parent. A part's own plan is written when that part starts, from the code as it stands that day.

![The parts as bars over time, December 2026 to March 2027, with 28 February marked, and parts 13 and 14 in March, after the wall](pictures/nagwag-parts-over-time.svg)

The dates are my estimates and not a measurement. They hold only if the parts without hardware move at about one reviewed step a day, beside the framework's other open work. They are checked again each time a part closes.

| # | Part | Lives in | Done when |
| --- | --- | --- | --- |
| 0 | The public repository says what the mail says | Nagwag | Someone arriving from the mail finds the Farm Brain, the cameras and lights as its tools, the farm network and the February date. The build document is marked as the earlier single unit until Rev L's parts are frozen |
| 1 | The framework uses a device's MCP server (F36) | louis-agent | A host that names a test server over HTTP lists its tools under our prefix. A call goes through the guard. A server that is down at start is shown unavailable with its reason, and a refresh brings it into new chats |
| 2 | The device tools and their pretend devices | Nagwag | An agent with the pretend camera and the pretend spotlight named can capture a frame and aim the light. A request past a limit is refused with its reason. The tests run on Linux in the checks |
| 3 | The night, replayed | Nagwag | Five scripted nights replay from recordings for free and the marks hold: the cat wakes nobody, the man at the gate gets light and a question, the man over the gate gets the standing rules, the quiet camera is reported, and with the internet gone the fallback rule fires |
| 4 | Events wake the brain | louis-agent and Nagwag | A motion event from the pretend camera starts a turn with no person involved. A repeated or expired event does not, and one event never sounds the siren twice, except after a power cut in the very moment of sounding, where pick 24 lets it sound again. An event that expires is written down and shown as missed. Pulling the pretend camera's plug gives a "camera quiet" event within its time limit. A device with a wrong key is refused, and so is a camera that writes as another camera or tries to command the siren |
| 5 | What Nagwag may do alone | louis-agent and Nagwag | In the night with the man over the gate the siren runs without asking. In the night at the gate it does not. The record shows every call with the event and the rule that allowed it |
| 6 | Wake the house, reach a phone | Nagwag | With the pretend internet cut, the pretend receiver still sounds. An alert reaches a phone with a picture and two choices. Pressing the receiver's button is recorded. From outside the farm's network the app arms and disarms through the relay, and a test shows that no port on the farm is open |
| 7 | Our own camera, on the bench | Nagwag | The same tests pass against the real camera and the pretend one, and every difference is written down. Its first step measures memory and speed on the Pi Zero 2 WH |
| 8 | The spotlight | Nagwag | The brain aims and dims the real light. It goes dark when its link drops, and its temperature limit cuts in |
| 9 | On your wall | Nagwag | Seven nights in a row at your gate with the count of true and false wake-ups written down, one night with the internet pulled, and the cost of each night read from the ledger. By your pick of 5 December the backup unit is on the wall too: with the brain stopped it takes over, it keeps the brain's state, and a test shows that two brains never act at once |
| 10 | Farm to farm | louis-agent and Nagwag | Rev L's health demo runs against three pretend farms: stopping farm B shows it unreachable at A and C after three missed checks, and a test proves no farm can fire another's siren |
| 11 | The brand | Nagwag | The name cleared or changed, one brand sheet, the repository's front page in it, and one page for AfriForum |
| 12 | Ready for the pilot | Nagwag | A written answer on each rule from the right body, power and the backup link designed, an install guide, the cost of one farm's kit, and an agreed way to hand an alert to AfriForum's own network |
| 13 | The wall disc | Nagwag | The brain runs in its disc on your wall. It hears a question and answers it, its ring shows the states, and its siren still sounds with the agent's program stopped. After the wall, by your pick of 5 December. Its steps are in [how it is built](nagwag-implementation.md) |
| 14 | The outside disc | Nagwag | A network camera you own gives the brain a picture and a motion event with no box of ours outside. A wired detector's alarm arrives as an event and a tool call switches a 12 V lamp, through the disc. After the wall, by your pick of 5 December |

### Why this order

Parts 1 and 2 can run side by side, because a pretend device serves its tools with the SDK alone and needs nothing from F36 until the brain calls it. Part 3 is the heart: once a night replays, every later part has a test to pass. Hardware is ordered in early January so that delivery does not sit on the critical path, and it reaches the bench only when the software it will be compared against already works.

Part 10 sits after the wall on purpose. The mail promises a prototype at your home by the end of February and a network of farms in the pilot, and one home has no neighbour to check.

### What can go wrong

- **The pace.** Thirteen parts in twelve weeks was already the largest risk in this plan, and the new shape adds two: the wall disc and the outside disc. Your pick of 5 December puts both after the wall, so they add nothing before 28 February. March now holds four parts, and its dates are the least certain in this plan. If it slips, part 8 can move after the wall, since a camera alone already watches, speaks and wakes the house. The backup unit on the wall by the same date adds to this risk: it needs a second, bigger board and the take-over work before 28 February. So does pick 18: a first small relay moves from March into part 6, which is more work before the wall and less in part 10. Part 6 now holds the app's link, the relay, the keys, commands from away and the alerts, so its dates are estimated again when its own plan is written.
- **The Pi Zero.** If the device service does not fit in 512 MB beside the camera, part 7 stops for a new pick: a lighter service, or a larger board in the camera.
- **The first real night.** Radar and heat sensors outdoors are the part an emulator knows least about. Part 9 is seven nights long for that reason.
- **The model's cost and speed.** Neither is known until part 3 measures them on real pictures.
- **The framework's own queue.** F42, F39 and the engine release are open now. Moving F36 to the front is your pick, on the roadmap card.

* **A sign held up to the camera.** Words in a picture are text from a stranger, and so is anything a visitor says. The framework's row F42.2 marks such text as outside text before the model reads it, and part 3 gets a night where a sign tells Nagwag to stand down.

## Verification, cost and what it teaches

The whole plan is done when part 9's seven nights are written down and every row of the mail's table has a part that is closed or a pilot item with a date.

### How each part is proved

- **Free, every step.** The step's test is written first and seen failing. The pretend devices and the replayed nights cost nothing to run, and they run on Linux in the repository's checks.
- **The same tests on both sides.** Part 7's suite runs against the pretend camera and the real one. A test that passes on one and fails on the other is a finding, not a flake.
- **By hand.** The bench comparisons in parts 7 and 8, and a household drill in part 9 with the internet pulled.
- **Paid, on your word.** A live run of the five nights against the model, in part 3 and again in part 9. A single test call sits inside the credit you already cleared and its cost is reported after. A longer series is asked first.

### What it costs to run

The model's prices, per million tokens in and out, from the Claude API reference that ships with my tools. Anthropic's pricing page itself was not opened today.

| Model | In | Out |
| --- | --- | --- |
| Haiku 5.5, prompts up to 100 000 tokens | $0.10 | $0.50 |
| Sonnet 5.5 | $2 | $10 |
| Opus 5.5 | $4 | $20 |

The same reference counts a picture by its area, near 1 200 tokens at 1280 by 720. What one night costs is not worked out here on purpose. Part 3 measures it from the usage ledger on real pictures, with the cheapest model that passes the five nights.

### What it costs to build

Two pieces were priced on 5 December, each part read on its own page at PiShop and Communica that day: the wall disc at R5 470.60 with an 8 GB Raspberry Pi 5, or R4 170.61 with the 4 GB one, and one outside disc at R693.89, all including VAT and before delivery. Both sums leave things out, and [how it is built](nagwag-implementation.md) lists what. Our own camera is not priced. The build document's R3 833.47 for a first set no longer holds, because Rev L adds a thermal sensor, a sonar, a servo driver and a 20 W head that has no part number yet. Rev L's page lists four of the new parts at R1 499.90, R245, R345 and R85, as its author read them. Part 7 prices the camera fresh at the shops on the day, one list you can order from.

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
| 8 | How an alert first reaches a phone. Picked on 5 December: our own app first, on the framework's MAUI shell (F171.6, not built yet), with its own alarm sound and a push that wakes the phone. WhatsApp follows later | Part 6 |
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

The new shape and three outside reviews leave twelve choices open, and each comes to you on its own card. They are listed in [how it is built](nagwag-implementation.md).

Two questions were not picks. The first fell away with your address pick: whether `nagwag.co.za` and `nagwag.com` are yours no longer matters for the plan. The second is still open: who will you ask about the security industry's Act, PSIRA itself or a lawyer?

## Not confirmed

Each line names the part that settles it.

- **The SDK's documentation.** The transports page that opened was the version 1 documentation, and the framework uses 2.2.0. Part 1's first step proves the client against the package itself.
- **Two versions of MCP.** No longer a question for our own devices, which all run the framework's C# SDK. It returns only if another maker's device speaks MCP itself.
- **MQTT 5's request and reply.** Seen in the specification's contents list only. Not needed while tools travel over MCP.
- **Home Assistant's discovery topics.** From a summary of the page, not its text.
- **Memory and speed on the Pi Zero 2 WH**, and how C# takes a frame from the camera. Part 7, first step.
- **Wokwi's price and licence.** Part 8.
- **ICASA.** The rule came from a summary of a long page. Approval of a product built round an approved module, and the ESP32 module's own approval, were not found. Raspberry Pi's South African approval was seen as a document's title for one board and not opened. Part 12.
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
- **Whether the framework's eval file can open with an event** in place of a person's message. Part 3.

## Approved during the build

Nothing yet.

## Sources

All opened on 5 December 2026 unless a line says otherwise.

**Your own files and the two repositories**

- The mail to AfriForum of 5 December 2026, and the Rev B, Rev J and Rev L design pages on your computer.
- louis-agent on its main branch: the work log, `ROADMAP.md`, `src/docs/plans/F36-mcp-packs.md`, `F125-an-agentic-site.md`, `F42-safety-and-audit.md`, the skill map in `GOAL.md`, and the code of the toolsets, the approval policy and the MCP host.
- louis-agent-nagwag on its main branch: `README.md` and `docs/build.md`.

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
