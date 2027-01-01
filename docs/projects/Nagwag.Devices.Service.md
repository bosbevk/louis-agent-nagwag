# Nagwag.Devices.Service

> **Explanation.** How the device service offers a device's tools over MCP, for the camera, the sensors, the
> speaker and the lights it is given, refuses what they mustn't do, serves back the pictures it took and the lights'
> latest reading, and keeps to this machine, and where to look in it. **Elsewhere:** the names and the interfaces it serves are
> [Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), the pretend parts it serves by default are
> [Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), and the real drivers are
> [Nagwag.Devices.Drivers](Nagwag.Devices.Drivers.md).

![Nagwag.Devices.Service at a glance: it starts on loopback only, shut until its addresses are checked and refusing a foreign Host or Origin, lets every tool call in only when the camera's state allows what it asks, offers camera_set_pan, camera_set_tilt, camera_capture_frame and camera_capture_adjusted, two readings as records, audio_speak within the speaker's limits and infrared_set_illumination, the lights on or off one switch at a time, serves the lights' latest reading at nagwag://infrared, does one camera job at a time, keeps its pictures in memory to be read back, serves the parts it is given, pretend by default, with each one's health, holds the one table that changes the camera's nine states, keeps a ledger of the camera's events and the alert's causes, and runs a controller that, once the addresses are checked, feeds the table one change at a time and lights the lights itself for a dark scene](diagrams/Nagwag.Devices.Service.svg)

It's a program, one of the five that `hosts.md` names. It's an ASP.NET Core web program that serves MCP, the
Model Context Protocol, over Streamable HTTP at `/mcp`.

## Purpose

A model can't turn a camera by itself. It asks for a tool, and the device service is what answers. The service lists
the tools its device offers, and when one is called it does the job or says why not. Today it offers eight tools, or six
on an Eye without motors, which has no pan and no tilt, and one more, `camera_watch`, where fast photos are switched on.
`camera_set_pan` turns a camera left or right to face an angle, and `camera_set_tilt` tilts it up or down, each
keeping the other axis. `camera_capture_frame` takes a picture and answers a link, which
the caller reads back through MCP's `resources/read`. `camera_capture_adjusted` takes one with settings of its own,
such as a closer part or a lens that looks for focus, and gives way to other work.
`motion_get_presence` reads whether anyone is there, by the
radar and the heat sensor apart, and `thermal_get_hotspots` reads where the thermal sensor sees warmth.
`audio_speak` says one plain utterance aloud, and `infrared_set_illumination` switches the infrared lights on or off.
Each part behind them is a pretend one unless a setting says otherwise: on the Pi bench the camera, and the radar with
the heat sensor, can each run on their real driver. The lights always run on theirs, over pretend hardware. A device is
given only the parts it has, and serves only their tools, but it won't start without a part its kind of device needs.
Once it runs, it keeps a record of how each of its parts is doing.

What matters most is what the service refuses. It turns down any tool the camera's state doesn't allow, such as a
pan while the camera sweeps its room. It turns down an angle past the camera's range, and any job, a pan or a
picture, while the camera is busy with another. It turns down an utterance too long, not plain, or asked while the
speaker speaks or rests, and cuts off one that runs past its deadline. Each is refused in its own code, before the
part is asked. So whatever a model asks, and whatever its prompt says, the device can't be told to do what it
mustn't. That's
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md): a device's limits live in the device.

The service also keeps to this machine. A tool call to a device must carry a token the device checks, by
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), and that check isn't built yet. Until
it is, the service listens on the loopback address only, so nothing beyond this machine can reach it. And it
answers only a request addressed to this machine, from no web page but its own.

The story below follows one run. The service starts, a request is checked for where it came from, a client lists its
tools, a pan works, two are refused, and one is cancelled halfway. Then a picture is taken, kept and read back, and
an address that finds no picture is answered not found. Then the two sensors are read, each answer a typed record.
Then the speaker says an utterance, refuses what it won't say, and is cut off past its deadline. Last come the
record the service keeps of each part's health, with the lights' reading, the table of what changes the camera's
state, the generation and lease that keep work inside its state, the ledger of what the camera knows of its events,
and the controller that puts them all to work, the lights among them. The gate comes last, which lets a caller's tool
in only in a state that allows it, and its action, which for the lights is their *on* or their *off*. The lights have
no part of their own: their turn is told with the start in part 1, their reading in part 12, the controller's own
lighting in part 16 and their tool in part 18. Part 19 tells the watch, a photo every half second, which is off as
shipped. The types and the settings come after it, to look things up.

## How it works

### 1. Starting on loopback, and shut until it's checked

![Where the device service runs today: one machine, listening on 127.0.0.1 and [::1] at port 5100 unless another is set, with the pretend thermal sensor and speaker, and the lights' driver over the pretend lights' hardware, in the same process and no address another machine can reach; the camera is the pretend one by default or, under Composition:Camera set to Real, the real driver over the board's own camera, and the radar and heat sensor are on the pretend presence sensor by default or, under Composition:Presence set to Real, on the real driver over the board's own pins and serial port](diagrams/Nagwag.Devices.Service-deployment.svg)

The camera's service is put together in one place, `CameraComposition.Compose`, which makes the pretend thermal
sensor and speaker and hands them to `DeviceHostBuilder`, with the lights' protecting driver,
`InfraredLightsDriver`, over the pretend lights' hardware. An internal overload takes that hardware from its caller,
so the service's own tests can watch it, while a program can only take the pretend lights.

Two of its drivers are chosen by settings, each a `DriverSource` that is `Pretend` by default. `Composition:Camera` says
what the camera runs on: the pretend camera, or, set to `Real`, the real `CameraDriver` over the board's own camera,
which has no motors. `Composition:Presence` says the same for the radar and the heat sensor: the pretend presence
sensor, or, set to `Real`, the real `PresenceSensorDriver` within its provisional limits. A real driver is made by the
container, as the paragraphs further on tell. The composition reads both settings once, through
`CompositionOptions.From`, from the very settings the builder runs with, bound strictly, so a word that names no driver
source, a number among them, stops the composition before anything is built, in words that name the key and never repeat
the word. A word left blank stops it too, in words of its own that name the setting. That check
matters most for a word that is there but empty, as a shell can export it. A `DriverSource` would quietly read that as
its first choice, `Pretend`, even over a `Real` set before it. A null, in these two or in any other setting of the
service's own, would be read the same way, so it stops the composition as well. So does a key that nothing takes, such
as a misspelt one, or one value where a group belongs, each in words of the service's own that name the whole key.
Only the bench's switch is let off: a null there leaves it off, as part 18 tells.

A third setting says what the camera sits on. `Composition:Head` is a `HeadSource`: `Pretend`, the default, a camera
that turns, or `None`, an Eye without motors. An Eye without motors is a kind of device, never one with a broken head.
So the setting picks the device's profile, `DeviceProfile.Camera` or `DeviceProfile.FixedCamera`, and the profile
settles the rest. With `None` the composition fits `PretendCamera.WithoutMotors()`, or the real camera when that is asked
for, and the health reads the head as not fitted, which is no fault, so the Eye is ready and watches. The controller gets
no sweep and no way home, so it never turns the camera by itself. It offers no turning either: `FittedCamera` registers
`HeadTools`, the pan and the tilt, only on a profile that turns. It asks the profile and never the head's health, so an
Eye with motors that lost its head keeps both tools. A caller with an old list can still ask for a turn by name, and the
tool gate refuses it before the server looks for the tool: where the state lets no turn in, for the state, and in
Detection, Tracking or Alert, where it
would, because the head is `not_fitted`. The picture, the other tools, the presence sensors and the states work as they
do on any other Eye.

The setting is read as strictly as the other two, so a blank or unknown word stops the composition. So does a pretend
head beside `Composition:Camera=Real`, since the real camera has no motors. A head that is left out is the pretend one,
so the real camera with nothing said of its head is refused too, and the service says to set `Composition:Head` to
`None`. The camera has to fit its kind too. As the service starts, `CameraKindValidator` asks the camera's own reach, and
refuses an Eye set up without motors on a camera that can turn, and an Eye set up to turn on a camera that can't. A
camera that turns on one axis alone is one that turns. An Eye without motors says so once in its start's log, at
Information: "This Eye has no motors, so it offers no turning."

A real part runs only beside the pretend event flow. When it builds, the builder looks at every driver it was given,
and refuses one from the drivers' project beside any flow but `PretendEventFlow`, however the parts were given and in
whatever order, naming every real part it found. So what a real camera or radar says, or fails to say, never reaches a
house. Decision record 0004 lets real parts run only on the Pi bench until N2.2.1.8, with every other part's hardware
pretend, and the board's link is one of those. The lights' driver alone is let off, since the only hardware there is for
it is pretend.

The builder knows a real driver by the project it is from, so one written anywhere else would pass for pretend.
`DriverPlacementTests`, in `tests/Nagwag.Rules.Tests`, closes that gap. It reads every compiled type in `src/` and
fails when one that is a part of the device, a driver or an interface of its own for one, lives outside the drivers and
the pretend devices. The contract may hold a part's interface, but never a driver: a class there would pass for pretend
too. It works the parts out from the contract, each interface that reports a health and does more, so a new part is held
the day it is added. It also fails the day any hardware for the lights' driver lives outside the pretend devices, since
the lights are let off only until then. What it can't see is a real driver written inside the pretend devices' own
project, so a review looks for that.

The real sensors run beside a camera that can stay open only when fast photos are on too. Such a camera slows down when it
is warm. Somebody who keeps asking could then take the photo meant for a person who just moved, since the Eye keeps no
place for that one. So `MovementPhotoValidator` looks as the service starts, and refuses in words that say so, before
anything is touched: no photo, no pin and no port. It asks the camera itself, by `MayKeepItsModuleOpen`, never a setting.
It is there for every camera, one handed in too. A camera that doesn't say counts as one that can stay open, and any sensors but
`PretendPresenceSensor` count as real. As shipped the real camera takes single stills, so it passes, though its heat slows
it just the same: the Eye takes no photo of a movement by itself today. A camera that can stay open passes beside the
pretend sensors, for a short try, but then the Eye notices nobody.

A watch is the one way past it. With `CameraFeed:KeepOpen` and `CameraFeed:FastPhotos` both on, the Eye's own camera driver
must stand beside its own real sensors, `PresenceSensorDriver`, and any others are refused. While such a watch runs, the
photos of whoever moved are the watch's own. What is left of the risk is a camera that is warm: it is slowed, and a caller
who keeps asking can then still get the next single photo before the watch does.

`ChatPhotoTests`, in `tests/Nagwag.Rules.Tests`, holds the chat to the same. For as long as that check stands, the chat's
`appsettings.json` may not turn `Pictures:OpenByThemselves` on, which it has as `false`. `DriverPlacementTests` holds
that in `src/` only the real camera's driver and the pretend camera are a camera, so a new one is seen, and says for
itself whether it can stay open.

A real driver chosen never falls back to its twin. One whose lines or port fail leaves the radar and the heat sensor
down and the device in Fault, and a camera whose first still fails leaves its module down for that reason, and the
device in Fault until a trial still comes back. The service takes that trial itself while in Fault, as part 17 tells, and
again for as long as the camera is broken, so nobody has to start the Eye again. A start that met another program at the
camera, one whose camera couldn't be closed and one too hot for its first photo come back the same way, and so does a
camera that started well and fails later. So does one whose proof ran past the qualification's own deadline, or broke
with something nobody foresaw, as told further on. One start still stays down until the device is started again: the one
whose watch over the heat couldn't begin. With a good first still the Eye is ready and watches, so a picture is refused
then as on any other Eye that watches, unless the bench's switch of part 18 is on.

The composition also tells the builder which parts it runs as pretend, through the internal `WithComposition`, as a
`FittedComposition` in `Hosting/Composition/`. The thermal sensor, the speaker, the lights, whose driver is real but
whose hardware is pretend, and the board's link are always among them. The camera's module and its head join them
under a pretend camera, and the radar and the heat sensor under pretend presence, so it is eight parts with both
pretend, six with either one real and four with both real. The frame store is never one of them, since it is the
service's own. That record keeps each part once, in
the order `DevicePart` names them, and refuses a part that isn't one of the contract's. The builder holds it and hands
its list down to the health resource as a plain value, never through the container, and a device put together by hand,
with no composition given, runs no part as pretend as far as its health says. The built host gets the composition too,
and once its addresses have passed the loopback check, before any driver is qualified, it tells whoever runs it at
Information: "The device service is starting with these parts pretend:" and their wire names, or, for a composition
with none, that it is starting with no part pretend. A device with no composition logs neither. Every device, composed
or not, then warns once if the bench's picture switch is on, is set on but opens nothing, or can't be read, as part
18 tells. The program gives it only the board's flow, and has `DeviceRun` build what comes back and run it to its end,
adding nothing. Because the building is in there too, a setting refused while the device is being put together, such as
a port outside its range, ends the program with its reason and code 1, as a run that fails does, and never as a crash.
The failing host the integration tests start does the same with a flow that fails, and started that way the
two programs differ in that flow alone, so neither can drift from the other. Asked for its
`StuckSensor`, a sensor that fails to stop, the failing host is another matter: it puts a camera together by hand around
that sensor, since the composition takes none from a program. That second way can drift from the real program, and no
test would say so. Inside the composition, the service is put together in three moves: `Create` with the device's
profile and the program's arguments, a `With` for each part the device has, then `Build`. `WithCamera` takes an
`ICamera` from the contract, one object that both turns and takes pictures, or a factory that makes a real one's driver.
`WithPresenceSensor` takes an `IPresenceSensor`, the radar and the heat sensor together, or a factory that makes the
real driver for them. This part tells of both factories further on. `WithThermalSensor` takes an `IThermalSensor`, and
`WithSpeaker` an `ISpeaker`.

The builder keeps the order the service is put together in, and hands each part to `FittedParts`, which holds the
parts fitted to this device and knows what each one brings: its tools, its settings, its store and its health. So
`Build` refuses what is missing, writes the addresses and the guards, and asks `FittedParts` once to register the
parts, and a new part changes `FittedParts` without touching the order.

The profile, `DeviceProfile`, says what a kind of device is made of. It gives each of the hardware's thirteen parts a
policy: required, optional, or not monitored. Not monitored means the device has the part, but no driver answers for
it yet. The camera's profile requires its camera module, its frame store, its head's position and its speaker. It
needs presence from the radar or the heat sensor, either will do, and takes the thermal sensor and the infrared
lights as optional, so the lights failing never takes the camera down; a device given no driver for them reads them
not fitted. Its two power supplies, its sonar, its microphones and its link to the siren's board are not monitored.
A part's policy is written in the profile, never worked out from whether a driver exists. So a driver that comes later
doesn't make its part required just by arriving; its policy changes in the profile, on purpose.

There are two such profiles. `DeviceProfile.FixedCamera`, for an Eye without motors, differs from `DeviceProfile.Camera`
in one policy alone: its head is optional. `Turns` says which kind a profile is, and `CameraParts` which parts its camera
answers for, the module alone or the module and the head. The kind comes from the profile, never from how the head is
doing, so an Eye with motors that loses its head still goes to Fault.

Each `With` tells the builder which parts it brings. The camera brings its module, its head's position on a device that
turns, and the frame store the service keeps its pictures in. The presence sensor brings the radar and the heat sensor,
and the thermal sensor and the speaker bring themselves. `Build` checks them against the profile first, before anything
else is built and before any listener opens. A required part that wasn't given stops it, naming the part by the name it travels
by: "The device service was built without its speaker, which the device needs, so it did not start." The first one
missing, in the inventory's order, is the one named. A capability with none of its parts given stops it too, naming
them as `radar or heat_sensor`. The check is of what was given, never of whether it works: only a part's driver can
say that, once the service runs, as part 12 tells.

What a part brings is registered only when it is given. The camera brings its range, its pictures' store, their
address and the resource that reads them, and its two tools. The sensors bring their readings' tools, one for each
sensor given. The speaker brings its settings, its limits, its turn and its tool. So a camera without its thermal
sensor starts, but doesn't list `thermal_get_hotspots`.

A test has one more move, `WithWebHost`, to change the web host, such as to serve the service in memory. It's
`internal`, and only four projects can see the service's insides, through `InternalsVisibleTo` in its project file: its
two test projects, `Nagwag.Bench.Testing`, a library under `tests/` whose pretend Eye reads the running service's state,
and the bench runner, `Nagwag.Devices.Drivers.IntegrationTests`, which puts the strip under real photos. None of the
four ships, and a test, `WallsTests`, fails when a fifth is let in. So a program using the builder
can't change the web host at all, and can't add a listener of its own in code. That's encapsulation, not a check
Kestrel makes: inside the service's own project, a listener added in code would still bind, and only the read-back below
would catch it.

`Build` applies every web host change first, then the rules that keep the service safe, so no change can come after
them. That's the Builder pattern. Its reason is in the class's own summary: every caller takes the same steps, and only
`Build` writes the safe parts.

An address can reach Kestrel, ASP.NET Core's web server, in more ways than code. Microsoft's
[Configure endpoints for Kestrel](https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel/endpoints) names
them. The host's `urls` key is set by `ASPNETCORE_URLS`, `--urls` or `UseUrls`. The `http_ports` and `https_ports`
keys stand for every address on a port. And Kestrel reads named endpoints from its `Kestrel:Endpoints` section, from
any settings source, an environment variable too. Those endpoints are added beside the ones written in code. Left to
its defaults, Kestrel reads that section again whenever a settings file changes, and binds a new endpoint while the
service runs.

So the listener is held three ways. First, the builder hands Kestrel a settings section of its own, empty and never
read again. Kestrel then takes no endpoint from the program's settings, at start or later, whatever a file, an
environment variable or an argument says. Settings may change what the service does, never where it listens.

Kestrel's section doesn't cover the host's `urls`, `http_ports` and `https_ports`, so the second wall is the guard.
Before anything is built, `LoopbackGuard`, in the `Guards` folder, looks for any of those settings: any entry under
`Kestrel:Endpoints`, a loopback one too, or `urls`, `http_ports` or `https_ports`. A key that's there but empty counts
as well. If it finds one, the program stops with a message that names the key. Then the builder writes the two
addresses in code, `127.0.0.1` and `[::1]`, both on the port `Connection:Port` gives, 5100 unless set. The port is the
one thing about them a setting may change, and it is read once, as Kestrel is made. One outside its range is refused
there, before anything listens. When another program already has the port on either address, the start stops and names
that address.

The last check comes once the server has started. `DeviceHost` reads back the addresses the server really
listens on, so an address that came by any way at all is caught. If the list is missing or empty, it proves
nothing, and the service stops. If any address isn't exactly `127.0.0.1` or `[::1]`, the service stops and names it.
A name such as `localhost` is refused too, since the program binds by address, never by name. And Kestrel reads a
name it doesn't know, such as `*` or `+`, as every address.

A call is held to a size as well, before anything reads it. The builder lets Kestrel take 64 KB at most, where its own
limit is about 30 MB, and no setting changes that. Reading a call costs many times its size in memory, and the Eye's small
computer has 512 MB for everything. A larger one is answered with HTTP's 413, "content too large", and no tool hears of it.
The largest call any tool has a use for is a text to say: 200 characters, each a whole family of emoji written out as
numbers, come to about 23,000 bytes. No tool takes a finished sound yet. One that does will need more room: 15 seconds of
speech is about 880,000 bytes as text.

That check runs after the server has opened its sockets, so for a moment the server already takes requests. The
startup gate, `StartupGate`, covers that moment. It's the first middleware the service adds, ahead of everything
else, and it starts closed: while closed, it answers every request 503 with no body, `/mcp` and any other path alike.
The gate reads one signal, `StartupSignal`, and `DeviceHost` opens that signal only when the check finds the two
loopback addresses and nothing else. A service the check refuses never opens it, so it serves nothing before it
stops. Nothing else can open it: the gate, the signal and the service's container are all internal to the service's
project, so a program using the service can reach none of them. The signal can only be opened, never closed again,
and the gate doesn't stop the server opening its sockets: it stops a request getting past. That's a fail-safe
default: shut unless the check says otherwise.

The camera's controller waits on the same signal, and only it waits: the gate just asks whether it is open and
answers 503 at once when it isn't. So the camera checks no part, reads no sensor and moves nothing before the
service knows where it listens, and a service stopped before then ends the controller's wait cleanly. Part 16 tells
what the controller does once the signal opens.

Between the check and the signal, the service has its drivers prove themselves. A driver that must qualify before its
part is used is an `IQualifies`, as all three real drivers are, the infrared lights', the presence sensor's and the
camera's, while the pretend parts have nothing to prove. `StartupQualification`, in
`Hosting/Qualification/`, runs every such driver side by side, each on a thread of its own, so one never waits for
another, not even for one that blocks the thread that called it. Each goes through `PartCalls`, so a fault it reports
marks its part down at once, as every call's does, and the start goes on without that part. Each has a deadline,
`Qualification:Deadline`, 17 seconds unless set, which `QualificationOptionsValidator` checks with `WaitLimits` as
the service starts. The wait is on the device's clock, and the start stops waiting at the deadline whether or not the
driver honours its token, since .NET's deadlines only cancel. A driver that misses it has its token cancelled, so a
late success counts for nothing, and the start goes on without it. What the driver does as it hears of that isn't waited
for, since it may hang or throw. Its attempt isn't left to run unseen: `StartupQualification` keeps it, logs it once as it
is abandoned and once as it ends, finished too late or failed. An attempt that ends in the very moment its deadline
passes is late too.

A driver can also break with something nobody foresaw, which names no part. That is its own trouble alone, a timeout or a
cancellation of its own too: the start goes on without it, and one warning, `AttemptBroke`, says which parts are
unavailable and why. Nothing starts the program again by itself, so one driver must never end the start for them all.

What being left out means depends on the driver. The lights and the head are held by the register until the program stops,
as part 12 tells: as `driver_timed_out` when their proof was late, and as `no_response` when it broke. Nobody can tell how
far such a proof came, so nothing they say later counts. The lights are also held dark by their inhibit from that moment
on, for 2 seconds of waiting at most, and the stop asks for it once more. Lights whose own fault ended their proof are held
dark the same way, though only marked down. An inhibit that fails or never answers is logged as an error,
`LightsNotHeldDark`, and the start goes on.

The radar and the heat sensor are only marked down. What they say rests on what they really read, so the next health check
that finds one well lets it back in, and until then its half is left out, never taken for nobody there.
`AttemptAbandonedUntilSeenWell` says so. A camera that owes trials, an `IProvesAgain`, is only marked down too, for the
same two reasons. It is told first, so its health checks go on saying that it is down, as `no_response`, and
one trial brings it back, as part 17 tells. The late photo itself never does, and no trial is taken while it still runs.
The start's own line, `AttemptAbandonedUntilATrial`, says so.

A stop of the program, or the caller's cancellation, ends the wait and the start, also when a driver breaks as it comes.
It is never taken for a broken proof. Only once every driver has qualified, failed or been left out does the signal open,
so the camera's work never starts before the lights know whether they may be used.

The lights come in through `WithInfraredLights`, which takes a factory rather than a driver. The container calls it
once the service's own parts exist, with a `LightsInputs`: the service's `ProtectionLog` for the driver's notes, the
history folder `Lights:HistoryFolder` names, with the writer for it, and the device's clock. The driver is made
before the address check and touches nothing until it qualifies; it asks for its writer only then. The program's
writer is `DurableWriter.Create`, and `WithHistoryWriter`, internal like `WithWebHost`, lets a test give another, so
the program can't reach it. `Lights:HistoryFolder` is empty in `appsettings.json`, and an empty folder names no
history: the driver asks for no writer, makes no history and locks the lights out, so the camera starts with its
lights unavailable for `protection_lockout`, which its first check in Boot reads.

The radar and the heat sensor can come in the same way. Besides a sensor given as it is, `WithPresenceSensor` takes
a factory, and the container calls it with a `PresenceInputs`: the heat sensor's line, the radar's output line, the
radar's serial port, the limits the driver keeps to, the service's `PresenceLog` for its notes, and the device's clock.
The container holds one `PresenceLimits`, made from the checked `PresenceSensors` settings, so the numbers the start's
check of the controller's settings reads are the very ones the driver runs on. The lines and the port
are the ones the `PresenceWiring` settings name, pins 23 and 24 and `/dev/serial0` unless set. The wiring is read
first, so a wiring its check refuses stops the service in its own words before any line is made. The lines come from
the container too, as one `ISensorLines`, the drivers' port for the board's set of lines, registered by a factory and
made only when a real driver asks for them, so a pretend sensor never opens a pin. Because the lines are made inside
the driver's factory, before the driver exists, the container lets the driver go first and the lines after it, since
.NET disposes what its container made in the reverse order it made them. The program's lines are the board's own,
`GpioLines.Create`, and its port a `SerialRadarPort` on the named port. `WithPresenceLines` and `WithRadarPort`,
internal like `WithHistoryWriter`, let a test give the pretend ones instead, so the program can't. A sensor given as it
is, the pretend one among them, is held as given and never let go by the container, and a driver the factory made is
let go by it when the service goes. The program fits the factory only under `Composition:Presence=Real`, and every
test that starts that composition gives the pretend lines and port first.

A real camera comes in that way too. `WithCamera` takes a factory for a driver that can prove itself and be stopped,
and the container calls it with a `CameraInputs`: the camera's hardware, the reader of the Pi's chip, the switch of the
camera's power, the service's `CameraLog` for the driver's notes, and the device's clock. From the second and the third the
driver is given a watch over the camera's heat, `BuildWatch`, which the driver starts and ends by itself, so the service
never does. The reader is the device's one `PiTemperatureReader`, the very one its health asks. So a health page may show
a number the watch read, at most 32 seconds old and with its own time, when a read of its own fails. The switch is
`SysfsCameraPower`, over the kernel's file, unless a test gave its own first. `FittedCamera` registers the hardware, the
switch and the log only for a factory, so a device given a camera as it is never has the board's.

The hardware is an `RpicamCameraHardware`, on the still's checked numbers from `CameraStill` and the camera's own
`RpicamLimits`. With `CameraFeed:KeepOpen` on it is a `FedCameraHardware` instead, a camera that can be kept open, over
that same `RpicamCameraHardware` and one `RpicamFeedPort`. `FittedFeed` makes each once, the container lets both go, and
the driver's watch is given that camera's own record of its heat. Making it starts no program; the first still, at the
start's qualification, does. The container made it, so the container lets it go. It reads the still's settings alone,
never the ranges under `Camera`, whose check needs the very camera being made. `WithCameraHardware`, internal, lets a
test give the pretend hardware instead, and every test that starts a real camera gives it. The program fits the factory
only under `Composition:Camera=Real`, which needs `Composition:Head` at `None`. The ranges under `Camera` aren't used
then, since nothing turns.

The service holds the lights' driver as the lights and as a driver to qualify, and nothing more. It never names the
driver's recommissioning, `IRecommissions`, which is a person's job after looking at the hardware, and it never calls
the lights' *on* from anywhere but `LightsTurn`, the one way the service switches them. The pretend devices never
call it. `WallsTests` reads both from the compiled assemblies: the recommissioning from the types they reference, and
the *on* from every method's own instructions, where a call, a method's address and an expression tree of the *on* all
count. So a use added anywhere else in either project fails it.

`LightsTurn` takes one switch at a time. A second switch waits for its turn, and is never refused as busy, since an
*off* turned away would leave lit lights someone asked to darken; that is Guarded Suspension, where the camera's and
the speaker's turns balk. An *on* goes ahead only while the state it was let in under still holds, checked with the
state held once its turn comes, and is cut off otherwise. A change after that check cancels the lease its token is
joined to, which the driver checks last, straight before it switches. Each switch runs through `PartCalls`, so a fault
the driver reports marks the lights down. Each switch that succeeds writes one line to the device's log naming the
output and who asked, a caller or the camera's own controller, `LightsRequester`; a second *off* in a row is written at
debug. A caller's switch that succeeded is remembered under the camera's generation once the driver answered, and
`CallerSwitchedIn(generation)` answers whether one did. The lights' inhibit, their health, their qualification and
their stop never take the turn, so nothing that protects the lights waits behind a switch.

The camera's own controller switches its lights on, and reads them back, through two ways of its own,
`TryTurnOnAsync` and `TryReadOutputAsync`. Each takes the turn first, then checks the state its ticket names with the
state held, and only then asks whether a caller switched in that generation. The checks sit inside the turn because a
caller's *off* already waiting for it could otherwise land between a check made outside and the controller's *on*,
which would then light the lights against it. A caller's switch in that generation makes the *on* answer false with
nothing switched and no line written, and the read answer nothing. A read-back writes no line, since a look isn't a
switch. `SwitchAsync` stays the way for a caller's switches and for the controller's *off*, which nothing holds back,
and it refuses the controller's *on* as a defect, so no *on* of the controller's can go round that check.

Who may ask the turn is held too. `WallsTests` reads the service's compiled instructions and finds `TryTurnOnAsync`
asked by `ControllerLights` alone, and `SwitchAsync` by `LightsTools` and `ControllerLights` alone, so a new caller of
either fails it. Each of these walls is seen catching a call and an expression tree, each tree in a class of its own
under the tests' `Lights/CaughtCases/` folder. A method reached only by its name in a string, through `GetMethod`,
`CreateDelegate` or `UnsafeAccessor`, is beyond what any reading of instructions can see.

Once refused, the service holds the lights dark first, through `LightsInhibit`, which asserts the driver's inhibit
through `PartCalls` and waits for no other call; a device with no lights has nothing to hold. It gives the lights at most
2 seconds to answer, a protection and so a number in code. After that it goes on without them and says that nobody can
tell whether they are dark. The call it gave up on is left alone, and still holds them dark if it gets there later. Then
it stops whatever its caller does. The stop doesn't take the caller's cancellation token, so a caller who gives up can't
cut the stop short or swap the refusal for a cancellation. The host's own shutdown timeout still bounds it. If the
inhibit or the stop fails, the caller still gets the refusal, with the failure as its inner exception, or both under an
`AggregateException`. A refused start qualifies nothing.

![Nagwag.Devices.Service, its start and its stop: StartAndStop registers the start's qualification, the lights' inhibit and the orderly stop, each with its checked deadline; the service runs the qualification, which reaches each driver through the part calls, leaves out a late or broken one in the health register and holds its lights dark through the inhibit, asserts the inhibit on a refused or failed start, and ends its run with the orderly stop, which asserts the inhibit, then stops lights that qualified and each driver with work of its own side by side, and waits for abandoned attempts, in its own messages; while it runs, the service listens for its window being closed](diagrams/Nagwag.Devices.Service-start-and-stop.svg)

The service's stop has an order of its own too. `RunAsync` waits for the host's shutdown, keeping any failure that
wait throws instead of throwing it at once, and then runs `OrderlyStop`, so it runs after the host's own stop has
taken down the web server and the controller, and also when that stop rethrows a controller that failed, whose
failure the caller still hears.

It holds the lights dark first, through `LightsInhibit`, and nothing else begins until they are, or until their 2
seconds are up. Then every part's own stop begins at the same moment. The lights get theirs only if they qualified in
this start, in time or in an attempt that finished past its deadline before the stop, since their safety loop may be
running. It goes through `PartCalls` and leaves them proved dark with the clean off saved, as the drivers' page tells.
Beside it goes the stop of every driver that runs work of its own. Such a driver says so through the contract's
`IStops`, and `FittedParts` finds each one among the parts it was given, as it finds the drivers that must qualify,
and hands it over as a `StoppingDriver`, the driver with the parts it answers for. Two of the drivers built today say
so: the real presence sensor's, since its loops watch the radar and the heat sensor, and the real camera's, since a
still in flight is a child process that may hold the camera. The pretend parts have nothing to stop, so a service of
pretend parts stops no driver here. This stop doesn't wait for the driver to have qualified, since a start that failed
or ran late may still have left its loops running. It goes through `PartCalls` with no deadline of its own, so a read
of the same parts that is still overdue can't refuse it. Once every stop has ended, or its time is up, the service
waits for any abandoned qualification.

The stops go side by side so that no part pays for another. Say a photo hangs, and the camera needs 9 seconds to be rid
of it. One after another, the sensor would have only the few seconds that are left, and could be told it had failed. Now
it has the same time as everyone. Each stop also has a thread of its own, so a driver that blocks its thread, as a call
stuck in the kernel does, blocks nobody else's.

The camera's driver ends the watch over its heat last, once its programs are gone. A round of that watch that is stuck
then gets 2 seconds more. With a photo that needs its whole 9 that is 11 seconds, which fit in the bound below.
The driver may also wait up to a second for a log that is stuck to write its last lines. That second isn't counted here,
nor in the check at the start: the service's log drops a line it has no room for, and could hold whoever writes only
after a write of it has failed.

All of it runs within one bound on the device's clock, `OrderlyStop:Deadline`, 12 seconds unless set, checked with
`WaitLimits` as the service starts, since the host's `ShutdownTimeout` has ended by then. Only the 2 seconds for the
lights are a number of their own, so a deadline set shorter than that doesn't shorten them. A step that fails, or runs
past the bound, is walked away from and logged, and the rest is still done: a stop of the lights that never finished
leaves their marker as found, a driver's stop that threw or hung is logged naming its parts, such as `radar,
heat_sensor`, and an abandoned attempt still running is logged as never completed, the process ending anyway. The log
has each failure as it comes. `OrderlyStop` throws nothing itself: it hands back what failed, always in the same order
whatever failed first. An inhibit that threw or never answered comes first, then the lights' stop, then each driver's
that failed or ran past the bound, and last an abandoned attempt still running at the bound. The run throws them. After a
host that stopped cleanly the run fails with `OrderlyStopFailedException`, what failed beneath it; after a host that
failed, an `AggregateException` holds the host's failure first and the stop's beside it; with a clean stop the host's own
failure comes through as it was thrown.

So whoever runs the program sees a fault whenever the lights weren't left held dark, even when the rest of the service
stopped well. The reverse doesn't hold, though: a failed stop says the device couldn't prove its stop, not that the
hardware is dark or that the work it walked away from has ended. An abandoned qualification or a pass walked away from
may still be running when the program ends; what keeps the LEDs dark then is the inhibit already asserted and, on the
real board, part 7's independent cutoff. The inhibit, once asserted, is never released. And when the inhibit itself never
answered, three things are left. The driver marked its lights inhibited before it asked the hardware, so no new *on* is
let through. The lights' own stop still runs, and switches them off by another call to the hardware. When neither comes
back, only that cutoff in the circuit is left. `StartAndStop` registers the qualification, the inhibit and the stop,
with the drivers to qualify and the drivers to stop, both read from the container once it is built.

A closed window stops the service as Ctrl+C does, and so does a lost SSH line. .NET's host listens for Ctrl+C and for
`kill`, but not for the signal a terminal sends as it goes, `SIGHUP`, which would end the program at once with no orderly
stop. So `RunAsync` listens for it itself, through `ClosedWindow`, from before the start until the orderly stop is over.
That is for a clean end: lights proved dark, a clean off saved and no camera program left behind. No protection may lean
on it, since a service can always die without a word, by `kill -9`, a crash or a power cut. It listens on Linux and macOS
only. On Windows a closed window ends the program as it always did. An Eye started with `nohup` runs on when its window
closes, since .NET leaves a signal alone that was ignored when the program began. With the log going through `tee`, its
last lines are lost, because `tee` ends with the window.

A start that fails once qualification has begun, a stop of the program during it included, takes the same road: the
app is stopped first, as the refusal does, and then `OrderlyStop` runs, so the lights are inhibited and an abandoned
attempt is waited for within the bound. The caller hears the start's own failure, alone when all else was clean,
or first in an `AggregateException` with a failed app stop and any failure of the orderly stop beside it.

The camera's ranges come from the settings as an option, .NET's options pattern: `CameraOptions`, bound from the
`Camera` section, holds one `AngleRangeOptions` for the pan and one for the tilt, each -35 to 35 unless set.
`CameraOptionsValidator` checks them, with `ValidateOnStart`, so a bad range is caught before the service serves a
call. In practice it's caught as the service is put together, since the MCP server reads its tools then, and the
tools need the range. Each axis is checked on its own, the pan first, by the same three rules. Its range must run
from a lower angle to a higher one. It must keep 0, the home angle the camera was calibrated to and returns to, so
5 to 30 is refused while 0 to 10 starts. And it must sit inside the camera's own reach on that axis, which the
camera states in code. So the settings can narrow how far the camera moves, never widen it. A range that breaks any
of these rules stops the program with an `OptionsValidationException` naming the axis, its two keys, such as
`Camera:Tilt:MinDegrees`, and the numbers, so the reader knows which line of the settings to fix.

An axis with no motor is its own case. Its reach is 0 to 0, home and nowhere else, so there is nothing for a setting to
narrow, and the third rule is skipped for an axis like that. The shipped -35 to 35 then starts a camera that can't
turn on it, with no key to change. The first two rules still hold there, since a range that runs backwards or leaves out
home is a mistake on any head. So 0 to 0 written in the settings is refused on every head, as a range that doesn't run
from lower to higher. An axis beside it that does turn is still held to its own reach.

What the camera is held to is never the settings alone. `CameraOptions.Within(reach)` gives the ranges in force: each
axis's settings with both ends kept within the head's own reach. They can't come out wider than the camera can move,
even from settings nobody checked, and on an axis that can't turn they are 0 to 0. The camera's tools, the controller's
turns and the sweep all read their ranges that way. So a caller who asks a camera that only tilts for a pan of 20, in a
state that lets a pan in, hears that its range is 0 to 0, and the head is never asked.

A key under `Camera` that no setting has stops the start with an `InvalidOperationException` naming it, an old key
such as `Camera:MinDegrees` as much as a misspelt one, as it does in every section of the service's own. A loose read
would drop such a key without a word, and a range someone narrowed would quietly widen back to the default. The
section is bound strictly too, with .NET's `ErrorOnUnknownConfiguration`. That binding counts every property as a key,
one the settings only work out too, and would take a key under it and throw the value away; so the two records hold
only settings a key can set, and the ranges they make are methods, `ToRange()` and `Within(reach)`, which no key can
reach. The defaults themselves
sit on the two records, so an axis a board's settings leave out, or a test where no `appsettings.json` is read, still
gets -35 to 35.

The device's own name comes the same way: `DeviceOptions`, bound from the `Device` section, with `Device:Id` set to
`camera` by default. Every address the device hands out for a picture carries it, so `DeviceOptionsValidator` checks
it as the service starts. It must be a plain name: one to 63 lowercase letters, digits and hyphens, neither starting
nor ending with a hyphen, as a host name's label is in RFC 1123. Such a name sits in an address or a log line as it
is, with nothing to escape. Any other stops the program, naming the setting and never what was written there.

The same section names the area the camera watches, `Device:Area`. It is the siren's board's own id for that area,
never a display name, since one camera watches one area and the board keeps the armed state area by area. It has no
default: `appsettings.json` writes it empty, and a camera whose settings leave it empty doesn't start, with a refusal
that names the setting. An area must be a plain name too, by the same rule as the id, and any other stops the program,
naming the setting. When both the id and the area are wrong, the refusal names both settings.

It names the time zone the camera hangs in too, `Device:TimeZone`, `Africa/Johannesburg` unless set. It is for the
time a photo's strip tells. The name is one from the IANA list, the worldwide list of time zones. An empty one,
or one this computer doesn't know, never stops the program, since a camera that is down over a line of text would watch
nothing. The camera starts, its log says once that photos come without their strip and how to mend it, and never repeats
what was written there. A computer with no list of time zones at all ends the same way.

The numbers the camera's controller runs by come the same way, as `ControllerOptions` from the `Controller` section,
checked by `ControllerOptionsValidator` as the service starts. Part 16 says what each is for and what the check
refuses.

The device runs on one clock, the system's. The builder registers it only when none is registered yet, so a test can
give the whole service a clock of its own first, and the camera's state, its pictures, its speaker and its
controller all read the same one. On it the builder makes the one store the pictures are kept in, `FrameStore`.
Beside the store it makes `FrameAddress` from the checked id, and the resource that reads pictures back,
`FrameResource`, which joins the MCP server's resources as the tools join its tools.

A camera runs its states on its events' outcomes too, which the siren's board sends on its event flow, an
`IEventFlow` from the contract. So a camera is given its flow with `WithEventFlow`, the pretend one today, and a
builder given a camera and no flow is refused before anything is built, saying the flow is missing.

Every stop here throws, with its words from `DeviceServiceStartMessage`, or from `SettingsMessage` when a setting the
options check is refused. Nothing is logged as a warning and carried past.

*Decided in:* [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md),
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md), [the framework's ADR 0024](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md)
(a setting that opens access fails shut).

### 2. A request from this machine, and only from it

Listening on loopback keeps other machines out, but not a web page open in a browser on this one, which can make the
browser send a request to the service. So before a request reaches `/mcp`, two checks look at where it came from.

The first is ASP.NET Core's host filter, which reads the `Host` header, the name a request is addressed to. It must
be one of this machine's three names, `localhost`, `127.0.0.1` or `[::1]`, on any port. Any other `Host` is answered
400, and so is a request with no `Host` or an empty one. The list is written in code. ASP.NET Core reads the
`AllowedHosts` setting only when that list is empty, so even `AllowedHosts` set to `*` changes nothing.

The second is `OriginGuard`, a middleware that runs on every request that reaches it, ahead of everything the service
maps. Today that is `/mcp` alone. A browser names the page a request comes from in its `Origin` header, and MCP's
[transport rules](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports) say a server must check
it, to prevent DNS rebinding attacks. A request with no `Origin` goes on, since a native MCP client sends none. One
with an `Origin` goes on only when it holds exactly one value, written character for character as one of the
service's own three: `http://127.0.0.1:5100`, `http://[::1]:5100` or `http://localhost:5100`. That's the form a
browser sends, so nothing is parsed or tidied first. The guard builds the three from the same three names and the
service's port, so with another port set the three carry that one.

Anything else is answered 403, with no body, and never reaches the tool: another site, `null`, a value that isn't an
origin, two values, a path, a trailing slash, capitals, a query, a user name, another port or `https`.
Nothing passes for only looking like this
machine, so `http://localhost.evil.example:5100` is another site too.

Neither check is authentication. They say where a request came from, not who sent it; the token every call will
carry is what says who.

*Decided in:* [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md).

### 3. Listing the tools

![A pan, a picture and their refusals: the client lists the tools, a pan of 30 turns the camera, a pan of 400 is refused, a picture is taken, kept in the store and answered as a link, and reading the link answers the picture or not found](diagrams/Nagwag.Devices.Service-sequence.svg)

A client, a test or the MCP Inspector today, sends `tools/list` to `/mcp`. The program gives all its parts, so the
service answers with eight tools: the camera's `camera_set_pan`, `camera_set_tilt`, `camera_capture_frame` and
`camera_capture_adjusted`, the sensors' `motion_get_presence` and `thermal_get_hotspots`, which part 10 tells, the
speaker's `audio_speak`, which part 11 tells, and the lights' `infrared_set_illumination`, which part 18 tells.
Their names come from the contract's `DeviceTool`, so the service, the brain and the tests can't
spell them differently. An Eye without motors answers with six, the same ones less the pan and the tilt.

The listing carries what a model reads to decide how to use each tool. The pan's title is `camera.set_pan`. Its four
hints say it isn't read-only, it destroys nothing, it's idempotent (the same angle twice leaves the camera where once
did), and it's open-world (it changes something outside the program). Its description says it turns the camera to an
absolute pan angle, not by an amount, keeping its tilt, or bringing the tilt to the nearest end of its range when it
is outside it, and answers the pan and the tilt the camera now faces. Its one input, `degrees`, says 0 is straight
ahead, negative is left and positive is right. It adds that the device checks it against the camera's range.

The tilt is its mirror. Its title is `camera.set_tilt`, with the same four hints. Its description says it tilts the
camera to an absolute tilt angle, keeping its pan, or bringing the pan to the nearest end of its range, and answers
both angles. Its `degrees` says 0 is the camera's home angle, negative is down and positive is up. The home angle is
where the camera was installed to look, which isn't necessarily level, so the description never calls it level.

The picture's title is `camera.capture_frame`. Its hints say it's read-only, it destroys nothing, it isn't idempotent
(each call takes a new picture), and it's open-world. Its description says it takes one picture where the camera faces
now, and answers a link to the JPEG, read with `resources/read` while the device still keeps it, with when and where
it was taken. It names no time, since `Photos:MaxAge` sets how long a picture is kept, and newer ones can push it out
sooner. It takes no input.

The server also says it serves resources. Asked with `resources/templates/list`, it lists one template, the pictures'
address with the capture's id left open, `nagwag://camera/{deviceId}/frames/{captureId}` with the device's id written
in, of type `image/jpeg`. Asked with `resources/list`, it lists one resource, the device's health at
`nagwag://health`, as part 12 tells. No picture is listed, since none is there until one is taken.

The service serves MCP stateless, so each request stands alone.

### 4. A pan inside the range

The client calls `camera_set_pan` with `degrees` set to 30. The camera is in Detection, a state that allows a pan, so
the gate lets the call in with its ticket, as part 18 tells. `HeadTools` asks the pan's range first, an
`AngleRange`, which answers whether 30 is allowed. It is, from -35 to 35 by default. Then it asks `CameraWork` to take
the camera for this job, a `CameraJob` moving the pan to 30, under the call's ticket. The camera is free, so the pan
goes ahead.

Only now, with the camera held, does the tool read where the head stopped, for the tilt it keeps. Reading it any
earlier could see a tilt another job was about to change, and a pan refused as busy or stale never reads it at all.
A tilt inside its range is kept as it is. A tilt outside it, left there before the settings were narrowed, is brought
to the range's nearest end, so the one aim the camera is sent, pan 30 with that tilt, sits inside both ranges and the
head only ever moves inward. The tool asks the camera to aim, passing on the call's cancellation token, and reads
where the head stopped while it still holds the camera. Once the move is done, however it ended, the camera is freed
for the next job. The answer names both angles the camera now faces: "The camera now faces pan 30 and tilt 0
degrees."

A tilt walks the same path. `camera_set_pan` and `camera_set_tilt` are two doors onto one private move, given the
axis to move, so the range asked, the job taken, the axis kept and the answer are the same code for both, and a
test set runs once for each tool. With both ranges narrowed to -20 to 20 and the head left at pan 30 and tilt 30, a
pan to 10 aims at pan 10 and tilt 20, and a tilt to 5 aims at pan 20 and tilt 5.

### 5. A pan past the limit, refused with isError

The client calls it with 400. The range doesn't allow 400, so the tool answers at once and the camera is never
asked. The answer names the axis and its range: "The camera can't turn its pan to 400 degrees, only -35 to 35. It
did not move." A tilt past its own range is refused the same way, naming the tilt.

The answer is marked `isError`, MCP's flag for a tool that didn't do what it was asked. That flag is what tells the
caller the camera didn't move. A plain answer that only reads like an error would be taken as a turn that happened.
The range is always asked first, so a pan past it is refused for the range even while the camera is busy.

An angle that isn't a whole number never reaches the range at all. The tool takes `degrees` as a whole number, and
the MCP SDK can't read 1.5, a number too big for one such as 1e400, a word such as `"NaN"`, or `null` as one, so
it throws before the tool begins, and the camera is never asked. A call missing its angle goes the same way. The
gate of part 18 stands around that reading, and it knows the tool never began, so the failure is the caller's. The
caller reads, marked `isError`: "The arguments for camera_set_pan couldn't be read against its input schema; check
each one and call again." The device logs it once at Information, with the SDK's exception cleaned. With no gate in
front of it, the SDK answers such a call itself with "An error occurred invoking 'camera_set_pan'."

### 6. One job at a time: a pan or a picture while the camera is busy, refused

A motor must never be told two things at once, and MCP's server handles requests side by side. A picture taken mid-turn
would show neither angle, too. So the camera does one job at a time. `CameraWork` knows the job under way, a
`CameraJob`: the controller's aim of the whole head, a caller's move of one axis, a picture, or the controller's read of
the scene's light, each a shape of its own, so no job can be two at once or none. A job that arrives while another is
under way is refused at once, marked `isError`, and never reaches the camera. The refusal comes from `CameraBusy`, the
job under way, which says what it is. The controller's aim names both its angles: "The camera is still turning to pan 20
and tilt 0 degrees. Ask again once it has stopped." A caller's move names its axis: "The camera is still turning its pan
to 20 degrees. Ask again once it has stopped." A picture under way says so: "The camera is taking a picture. Ask again
once it has taken it." So does a read of the scene: "The camera is judging how light the scene is. Ask again once it has
finished." That holds for a pan during a picture, a picture during a pan and a second picture during the first. The
trial still of a camera that failed, which part 17 tells of, is a picture's job too, and answers in the picture's words.

That's the Balking pattern: act only in the state that allows it, and refuse otherwise. The class's own summary gives
its reason for refusing rather than queuing. A job that waited in a queue would act on a moment that has passed. So
the caller hears what the camera is doing, and asks again.

One job is different: a *borrowed* picture, one with settings of its own, which `camera_capture_adjusted` asks for and
`CameraPictures.BorrowAsync` takes. Any other work the camera needs comes before it. So an ordinary picture that
finds a borrowed one under way calls it off and waits for its end, 3 seconds at most. If the camera is still taken
then, the ordinary one hears "The camera is taking a picture", as from any other. The Eye's own work, a turn, a read of
the light or a trial, calls it off too and waits as long as it takes, since only its state's end stops it. A caller's
pan or tilt calls nothing off, and is refused as before.

Calling off never means taking over. The camera is free only once the borrowed picture has really ended, so two
pictures never run at once. The real camera's program isn't stopped early: it runs to its own end, which can take
longer than the 3 seconds, and the ordinary caller then asks again.

The borrower hears one of two sentences. If its picture was called off: "The camera was needed for other work that
comes first, so this picture was called off and none was kept." If somebody already waits for the camera, its picture
never starts: "Other work that comes first needs the camera, so this picture wasn't taken." Both go on: "Nothing is
broken. Ask once more in a few seconds; if the camera is still needed, stop asking and say so." Both carry the
code `camera_busy`. A camera that fails while a picture is called off is still a fault, and says so to both.

A borrowed picture counts in the pace of a slowed camera like any other, from its end, also when it was called off
after it had started. So the ordinary one behind it can hear that it is too soon, with the seconds left.

An ordinary caller who is sent away does as it was told and comes back. So that no new borrowed picture is in its way
then, `CameraWork` keeps the camera from borrowers until it could be back: the seconds it was told, or none when the
camera was busy, and 5 more for its way here. It holds for every ordinary picture refused as too soon or as busy
behind another job, whatever that job was. A later refusal never shortens it, and a borrower who is refused keeps the
camera from nobody. A borrower who asks meanwhile hears the second sentence. It ends by itself, also when nobody comes
back, and it doesn't end sooner when somebody does, since the Eye can't tell one caller from another.

This is Preemption with Guarded Suspension: the work that matters more takes the turn, and waits for it without
polling.

### 7. A cancelled pan stops at the angle reached

A caller can give up on a pan halfway. Over stateless HTTP, the client's cancelled call ends its request, and the
request's end cancels the token the tool passed to the camera. The camera stops where it got to and faces that
angle. The tool frees it, and the next pan goes ahead as usual. The caller has stopped waiting, so it reads no answer:
its call ends cancelled. A cancelled picture isn't kept either, but a real camera isn't freed at once. A photo that is
called off runs on to its end, as [the drivers' page](Nagwag.Devices.Drivers.md) tells, by default within 9 seconds of
its start. Until then the next caller hears "The camera is taking a picture. Ask again once it has taken it.", while
the Eye's own work, such as its look at how lit the scene is, waits its turn. A camera that ignores its token and hands
back a picture anyway, after the call or the state it was let in under ended, has its picture dropped too: the tool
checks the call's token, joined to the state's lease, as soon as the camera answers and while the camera is still held,
so the picture is never kept, linked or shown. Over a changed state the gate answers "ask again", as part 18 tells.

This is the camera's job, through the contract: the service passes the token on, and a camera honours it. The
pretend camera turns at once, so it only honours a token already cancelled before it turns. The tests prove a
cancelled turn with a camera of their own, held mid-turn until the test cancels it. MCP's own
[cancellation rule](https://modelcontextprotocol.io/specification/2025-11-25/basic/utilities/cancellation) says a
receiver should stop processing a cancelled request and send no response.

### 8. A picture, kept and answered as a link

The client calls `camera_capture_frame`. `CameraTools` reads the ticket the gate let the call in with and hands it to
`CameraPictures`, which does all that needs the camera held. It takes the camera for a picture and asks it for a usual
one with the call's token: the contract's `PictureRequest.Usual`, the lens held, or with
`CameraStill:UsualPicturesSearchForFocus` on, one that looks for focus inside the usual time, over the whole range. A
camera that can be kept open is always asked for the held one. It reads the angle the camera faces while the camera
is still held, so no pan can move it in between. Then it frees the camera, however the picture ended, and hands back the
picture with its angle, or why there is none.

A camera can be busy on its own account too. One that is kept open says so while it starts or closes, for example, as
[the drivers' page](Nagwag.Devices.Drivers.md) tells in its section 35. It throws the contract's `CameraBusyException`,
and the caller hears it, marked `isError`: "The camera is busy with another picture, or is just starting or closing. No
picture was taken. Ask once more in a few seconds; if it is still busy, stop asking and say so." That is no failure. No
part is marked down, no trial is owed and the log gets no warning. If the call was cancelled, or its state ended,
meanwhile, it is answered as that instead.

A camera that its heat has slowed down takes one photo in ten seconds, as [the drivers' page](Nagwag.Devices.Drivers.md)
tells in its section 36. That is the driver's own rest, and it never gives. If anybody could ask at that pace all night,
somebody who only keeps asking could have the very photo a movement needs. So on a slowed camera `CallersPace` lets in all
callers together once in 60 seconds, counted from the end of the last caller's picture, one that failed or was cut off
too. In the ten minutes after a movement it steps back, and only the driver's ten seconds hold.

Who asks sooner hears, marked `isError` too: "The camera takes fewer pictures for now: it is too warm, or can't tell how
warm it is. No picture was taken. All callers together get at most one picture every 60 seconds. Seconds left before it
takes the next one: 55. If it takes none then either, stop asking and say so." In the ten minutes it says 10 seconds in
place of 60. The seconds are rounded up and never 0. They are the pace's own while it holds. Once it lets a caller on, the
driver may still rest after a photo, and then they are the driver's. If the ten minutes end before that rest does, the
minute holds again by then, so they hear 60 seconds as the pace and the later of the two ends. This is no failure either,
so the same holds as for a busy camera, a cancelled call and an ended state too.

`MovementSigns` says what a movement is here, from every reading of the sensors, the Eye's own and a caller's. One begins
when a sensor notices something and neither had for ten seconds. Each time both sensors notice within ten seconds, the ten
minutes begin again. The heat sensor doesn't feel somebody who stands still, so once both noticed them the radar alone
goes on for them, and an agent's later looks in one visit are never a minute apart, however long it lasts. One sensor that
says yes for hours, with never a word from the other, may be a loose wire. It gives its ten minutes once, and then the
minute holds again. An event that opens begins the ten minutes too. All of it happens before the health page or the
sensors' own tool shows anything, so nobody who asks because of what they read there is held for a minute.

The pace asks the camera how warm it is while it holds the camera, and waits a quarter of a second at most. A camera that
fails to say, or never answers, holds nobody back there, and the caller goes on to the driver, which keeps its own limits.
What the Eye photographs for itself, a trial or the photo after a stop, never passes the pace. One thing it can't do yet:
the device doesn't know one caller from another, so somebody who keeps asking within the ten minutes can still take a turn.

The service makes no check of its own for Watching, or for whether the camera is open. The gate decides who may ask, and
the driver of a camera kept open decides at each call whether the picture is the open camera's next one or a single
still. The service makes no such camera yet, so only its tests put one behind it and hear those two answers.

The picture goes into `FrameStore`, the one place the service keeps pictures, in memory. Unless you set otherwise, it
holds at most 20 pictures and 16 MiB in all, for ten minutes each. Those three are settings, told under
*Configuration*. When a new one doesn't fit, the oldest picture with settings of its own goes first, and an ordinary one
only when none of those is left. So a program that asks for many of them can't push out a movement's photo that nobody has
fetched yet. A timer lets go of each one as its time ends.
The store gives each picture a capture id, `FrameId`: 128 random bits written as 22 URL-safe characters. A picture
keeps its own copy of its bytes, so a camera that writes every picture into the same buffer can't change one already
kept. A picture larger than all the room the store has is refused, marked `isError`, naming its size and the cap, and
nothing is kept.

**A picture with settings of its own.** `camera_capture_adjusted` may be asked for whenever the ordinary picture may, in
Watching by the same switch. Its caller may choose the focus, the part shown and its width, the light and the sharpness,
each left as usual when nothing is said of it. `AdjustedPictureReader` reads all of that before the camera is asked, so a
call it refuses calls nothing off. Nothing is ignored or moved inside a limit: one mistake is named, and no picture is
taken. A width that isn't a multiple of 16 is such a mistake, and the refusal names the nearest two that are. Only the
part shown may differ a little from the part asked for, to fill whole blocks of 16 pixels with nothing stretched, as
[the contract's doc](Nagwag.Devices.Contract.md) tells, and the answer says which part it was. The settings hold for that
picture alone. The answer is a link and a line too, and the line goes on with what
`AdjustedPictureWords` makes of the camera's own report: what came of the focus, the part shown, how many of the pixels
are real, and that this isn't the camera's usual picture. What the camera didn't say is said not to be known, never
worked out from what was asked.

A program needn't read those words. Beside either picture's link, in its `_meta` under `nagwag/picture`, stands the
contract's `FrameReply`: when it was taken, the two angles on a device that turns, whether it had settings of its own,
the camera's report as values, and what became of the strip under the photo.

That strip says "louis-agent Eye", with the photo's date and local time under it, and "Pretend" too when a pretend camera
took it. Both tools' photos get it, close-ups as well. It is put on once the camera is free again, so nobody waits for
the camera while it is drawn, and it adds rows under the photo and changes none of the photo's own. So the part shown,
the size in the words and the real pixels all still tell of the photo alone. Only the link's size in bytes is the whole
picture's. The `FrameReply` holds how many rows are the strip's and how many the photo's, so a program can tell the two
apart.

The photo always comes. A strip that can't be drawn, is late, or meets another being drawn leaves the photo just as it
was, and so does a photo too narrow for the letters. The values then say `not_put_on`, and the words say so too. No
setting switches the strip off.

A strip gets two seconds at most, and never more than the photo left of the call's time. Whoever asks from the watch pack
waits 11 seconds for the answer and then leaves, and a photo nobody waited for is no use with a strip under it. So no
strip is drawn past 10 seconds after the call came in, counted on the steady clock. A photo that took up to 8 seconds
leaves the whole two. After that the strip gets what is left, and with less than three quarters of a second left none is
begun. On the Eye's own board the first drawing after a start took 1.15 and 1.18 seconds in two tries, and the later ones
0.21 to 0.73. So a drawing that is begun has the time it needs, but for a first one under a very slow photo. An
ordinary photo's longest way is 3 seconds of waiting for a borrowed camera, a quarter for the heat's reading and 7 for
the still, 10.25 in all, and the strip adds nothing to that. A close-up doesn't wait for the camera, so its longest is
9.25 with the strip. These numbers are in the code, in `StripLimits`, and no setting moves them, since the 11 seconds
can't be set either. `EventPhotoTests` holds the two sides against each other.

A caller may leave, or the camera's state may end, while the strip is drawn. The call's token and its state's are looked
at once more after the drawing, so such a photo is never kept, and the caller hears that the state changed and may ask
again.

Each picture is kept with its stamp, `FrameStamp`: the camera's state and its generation, copied from the ticket the
gate let the capture in under, never read again from the camera afterwards, and `IsAdjusted`, whether it had settings of
its own. That mark goes by the tool that was called, so a call that sets nothing is marked too. So a picture
taken in Recovery is stamped Recovery, even when the camera has moved on by the time the picture is
stored. The stamp stays with the picture until the store lets it go.

A capture, a read and the store's timer can all come at once, since MCP serves requests side by side. So every look
at the store and every change to it, the limits checked, the oldest pushed out, the new picture put in and the total
kept, runs inside one short lock. The id's random bits are drawn before the lock, and no picture's bytes are copied
or encoded inside it. Letting go of a picture drops the store's only reference to its bytes, and .NET's garbage
collector frees the memory later; the bytes aren't wiped first.

The answer is two parts. The first is a `resource_link`, MCP's way of pointing at a resource without sending it, to
`nagwag://camera/{deviceId}/frames/{captureId}`. It carries the type `image/jpeg` and the picture's size in bytes.
The second is a line of text: "Taken at 2026-12-06T21:30:05Z, facing pan 20 and tilt -5 degrees.", the time in UTC
as ISO 8601 to the second, and both angles, read while the camera is still held. An Eye without motors has no angle to
tell of, so its line is "Taken at 2026-12-06T21:30:05Z, by a camera that can't turn." The kind of device decides which
of the two it is, never how far the camera reaches.

The picture itself never travels in the tool's answer. Whoever needs it reads it through the link, so a caller that
only needs to know a picture was taken doesn't pay for moving its bytes. The address names a picture and grants
nothing: the token check that comes in N2.4 guards `resources/read` as it guards a tool call.

*Decided in:* [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md).

### 9. Reading a picture back, or not found

The client reads the link with `resources/read`. `FrameResource` is listed under `camera_frame`, the name the
contract gives a camera's picture in `DeviceResource`, so it can't be spelled differently anywhere. The MCP SDK asks
each resource whether the address is its own, and `FrameResource` answers by reading it with `FrameAddress` alone,
never asking the store. An address is the device's
own only when it reads back to itself exactly: the prefix with this device's id, then a capture id that writes back
the same 22 characters. So a query, a trailing slash, capitals, another device's id or an escaped character is never
its own. The read then reads the address again and asks the store. A picture still held is answered as one blob of
its bytes, of type `image/jpeg`, and read the same again as often as it's asked for.

Every other address is answered not found, and the answer is exactly what the SDK gives an address no resource
serves: the words "Unknown resource URI: '…'" with the address as sent, and no data. The code depends on the
protocol version the client and the server agreed. From `2026-07-28`, the version the SDK agrees by default, it is
-32602, invalid parameters; before it, as with a client that asks for `2025-11-25`, it is -32002, resource not found.
So a caller can't tell a guessed id from a picture pushed out or past its time, nor from an address that was
never the device's. That answer is built in one place, `ResourceNotFound`, which the read gate of part 18 answers
with too.

### 10. Who is there, and where it's warm: two readings as records

The client calls `motion_get_presence`, which takes no input. `SensorTools` asks the presence sensor for a reading
with the call's token joined to the lease of the state the call was let in under, which part 14 tells. A reading takes
no turn, but it still stops when the camera leaves that state, as a pan or an utterance does, and a sensor that
answers anyway, after the state or the call ended, is never answered: its reading belongs to a state the camera has
left, so the call ends cancelled instead. The answer is the
contract's `PresenceReply`, a typed record, sent as MCP's structured content: a JSON object with five parts,
`radar`, `heat`, `leftOut`, `unseen` and `changedDuringRead`. The radar says whether it saw something move and how
far away, in metres, and the heat sensor whether it felt a body's warmth. A radar that senses something with its
`metres` null can't say how far, and the tool's own words tell the model that distance is unknown, neither near nor
far, and never 0. The real heat sensor goes on saying so for about 2 seconds after the movement ends, and the tool's
words tell the model that too. They stay two parts, never folded into one
verdict, so a later check can see which of them agreed. Nothing detected is a reading too, both parts saying no,
and never an error.

A sensor that isn't working gives no reading at all, even when its driver still answers one. The tool reads through
`PresenceEvidence`, the one filter the controller's sampler reads presence through too, in part 16. It asks the
health register of part 12 how far each sensor can be trusted twice, once just before the read and once just after,
and keeps a half only when its sensor was trusted both times. A half it doesn't keep is empty. When its sensor is
down after the read, `leftOut` names it as the register holds it: the part, its condition and the code of why, with a
second one beside it if there is one, by their wire names, such as `radar`, `unavailable` and `no_response`. So a
radar marked down that still reads "someone at 2 metres" is left out, and the heat sensor's half comes back on its own.
This matters because a failed sensor's "nobody there" looks just like a working one's. With both sensors down, the gate
of part 18 refuses the call before it gets here.

A sensor can also be ok by its last health and still not be trusted, when its health check can't see it now, as part
12 tells. Its last ok is old news, and a sensor nobody can check might say "nobody there" for any reason. So a sensor
counts as trusted only while it is ok and its health check can see it. `leftOut` doesn't name an unseen sensor,
since its health isn't down. `unseen` names it instead, as the health reply's own `MonitoringFault`:
`health_check_failed` and the parts, such as `radar`. Only the health check's sight counts here, and only for the
radar and the heat sensor, so presence sampling failing, or the thermal sensor unseen, changes nothing in the reply.
Health and sight are kept apart, so a sensor that is down and unseen is named in both. Both lists say how each sensor
stands after the read.

Two snapshots alone could miss a change in between: a radar could go unseen during the read and be seen again before
the second look, and both looks would say trusted. So the register keeps a trust version for each part, which rises
each time the part's trust changes, whether its health or its health check's sight moved it, and both sensors' trust
is read together, under the register's lock, with their versions. A half counts only when its sensor was trusted
before and after, with the same version. A sensor whose version moved gives no reading this time, even when it is ok
and seen again by the end, and `changedDuringRead` names it, beside whatever `leftOut` and `unseen` say of it now.
That says the version changed between the two looks, not when the sensor took its sample. A change that leaves a
part's trust as it was, such as a down sensor's reason changing, moves no version. Once the sensor stays trusted
through a read, its half counts again. The tool's description tells the model the same: an empty half is never
evidence that nobody is there, nor that someone is; `leftOut`, `unseen` and `changedDuringRead` say why it is empty;
and a change during the read is no hardware failure, so asking again gives a fresh reading.

`thermal_get_hotspots` works the same way on the thermal sensor. Its answer is the contract's `ThermalReading`, which
holds the warm regions in the order the sensor found them. Each has its first column and row on the 32 by 24 grid,
its width and height in cells, and its peak temperature in degrees Celsius. With nothing warm, the list is empty, and
that isn't an error either. The list sits inside a record because MCP's structured content is always a JSON object,
never a bare list.

Both tools are made with the SDK's `UseStructuredContent`, so each lists an output schema, the shape of its record,
of type `object`, beside its input. The SDK also writes the same JSON as the answer's text, so a client that reads
only text still gets the whole reading. Their titles are `motion.get_presence` and `thermal.get_hotspots`. Their hints
say each is read-only, destroys nothing, is idempotent (reading twice changes nothing) and is open-world (it reads the
world outside the program).

A call cancelled by its caller passes its cancellation on to the sensor. Each tool is served only when its sensor was
given, so a device with only a presence sensor lists `motion_get_presence` alone. Like every tool, a reading is asked
only once the gate of part 18 has let its call in. A call that reaches either tool with no ticket is the device's own
defect, which the gate logs and answers with its fixed failure, and the sensor is never asked.

### 11. One plain utterance at a time: the speaker

The client calls `audio_speak` with one input, `text`, the words to say. An utterance is one call's text, whatever
it holds: "Hello. Please leave the property." is one utterance of two sentences, and the device never looks for where
a sentence ends. The caller can't choose the volume. The device speaks at 70 percent unless set otherwise.
The tool's title is `audio.speak`. Its hints say it isn't read-only, it destroys nothing, it isn't idempotent
(each utterance is heard again) and it's open-world. Its description says plain words only, one utterance at a
time with a short rest after each, and that the device checks it. Both the tool and its `text` input name the
limit in force, 200 characters unless set otherwise.

`SpeechTools` checks the text against `SpeechLimits` first. The four settings have ranges held in code, so no
setting can make one utterance longer, in words or in time, or louder than the defaults. Only the rest may be shorter,
so the device may speak again sooner. A blank text is refused,
saying there is nothing to say. A text over the limit is refused, naming how many characters it had and the most.
Characters are counted as a person counts them, as text elements. An emoji or a letter with its accent is one,
however many units the string spends on it. A `<` or a
`>` is refused, so no markup such as SSML reaches the speech engine, and so is a control character, a new line or a
tab among them. Each refusal is marked `isError`, and the speaker is never asked. The defaults were picked to be
safe. They haven't been measured on a real speaker.

Then the speaker's turn, `SpeechTurn`. One utterance plays at a time: a second while the first plays is refused at
once, saying the speaker is speaking, and never queued, the same Balking as the camera's work. After each utterance
the speaker rests five seconds unless set otherwise, counted from when it fell silent. An utterance in that rest
is refused, saying how many whole seconds are left, rounded up.

With the turn taken, the speaker is asked to say the text at its volume, with a token that the caller's cancellation,
the end of the state the call was let in under and the deadline all cancel. The deadline is 15 seconds unless set
otherwise. The contract's `ISpeaker` returns only once playback has stopped. If cut off, it throws its cancellation
only once silent. So the turn is freed and the rest starts only when the speaker is really silent, and the tool
knows a cut-off from an utterance said in full.
Past the deadline the answer is `isError`, saying after how many seconds the speaker was cut off, so not all of it
was said. A deadline of seven and a half seconds is given as `7.5`.
While a cut-off utterance still plays on, a new one is still refused as speaking. A caller who cancels gets the
cancellation back, as with a pan. An utterance cut off because its state ended answers in its own words, marked
`isError`: "The speaker was cut off as the camera's state changed, so not all of it was said." It never says "ask
again", since words already heard can't safely be said twice. An utterance said in full answers "The utterance was said
in full.", even when its state ended while the speaker finished, since speaking is an action, as a pan is, and the words
were heard; a reading or a picture that comes back late is dropped instead.

The device holds only how much it may say, never what. What the agent should say, polite, brief and never a threat,
is the watcher's identity's to hold, in part 3.

*Decided in:* [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md).

### 12. How each part is doing: the health register

![What a camera is, and how each part is doing: the builder holds the device's profile, with a policy for each part and the capability the radar or the heat sensor gives, and makes the health register, given each driver paired with its parts from one list, the frame store among them, which asks its profile for the readiness, by the parts' answers for the controller and, for what the device says, by what can be seen too, and asks each driver on its own, logging a failing check once through its lines, and the part calls, which hand the register a PartFailedException a driver throws so its part is marked down; the trust versions the register holds, and each part's trust it answers at one moment; and the health resource, which serves the register's report, the contract's HealthReply, at nagwag://health, with how warm the device is from EyeWarmth, by the camera's own watch where it has one; the refresher, which refreshes the register every refresh period from its options, and the health check, which reads the readiness the device says](diagrams/Nagwag.Devices.Service-health.svg)

The service keeps its own record of how each of its parts is doing, `HealthRegister`, one for the whole service. It
holds all thirteen parts of the hardware, in the inventory's order, and each starts from what the builder was given.
A part that was given starts unavailable, with the reason `not_checked_yet`, since nothing has asked its driver. A
part that wasn't given is not fitted, with the reason `not_fitted`. A part the profile doesn't monitor is not
monitored, with the reason `no_driver`, given or not, so it is never shown as healthy when no driver has said so.
How a part starts is the profile's to say, so the register asks `DeviceProfile.StartingHealth` for each. Every
reason is one of the contract's `PartReason` codes, so no driver's own words are ever kept in the register.

Only a part's driver can say the part is ok. The register is given each driver paired with the parts it answers
for, as a `HealthRegister.Source`: the camera with its module and its head's position, the frame store with itself,
the presence sensor with the radar and the heat sensor, and the thermal sensor and the speaker each with its own.
`FittedParts` says each driver's parts once, in one list, and both the parts fitted and these sources are read from
it, so the two can't drift apart. The register refuses sources that don't fit, with the words of
`SourcesDontMatch`: a source with no driver, a part with two drivers, a driver with no part, or a part the profile
doesn't watch. The parts the sources name are the parts fitted.

`RefreshAsync` asks every driver side by side and waits for them all, so a slow check holds up no other driver's, and
the frame store answers its own part ok for as long as the service runs. Each driver's check is held to a deadline
of the service's own, `Health:CheckDeadline`, 5 seconds by default: the builder wraps every driver in a
`BoundedHealthCheck` as it hands the register its sources, so the register itself knows nothing of deadlines. A
check that runs past it fails like any other check that throws, so a driver that hangs ends its refresh at the
deadline, with its parts as they stood and unseen, while every other driver is answered in that same refresh. A
driver's answer counts only when it holds exactly one health for each of the driver's own parts. The source itself
judges that, by `Source.AnswersWhole`, since it is the source that knows which parts are its driver's. An answer
that names a part of another driver's, names one of its own twice, or leaves one out is set aside whole, its own
parts' healths too, so a driver that answers wrong can never change another driver's part or a part of its own by
half. An answer that says one of the driver's parts is `not_fitted` or `not_monitored`, or gives one of the
register's own reasons, `not_checked_yet`, `not_fitted`, `not_monitored`, `no_driver` or `driver_timed_out`, under
any condition, is set aside whole the same way. A driver says how its parts work, ok, degraded or
unavailable, and why only by one of its
eleven reasons, as the contract's `PartReasonOwnership` writes them out. Whether a part is fitted, and whether it is
watched, is the device's setup to say, from its profile and the drivers it was given. So such an answer can never
turn a fitted part into one the register no longer asks about, nor show a reason only the register gives, and the
driver's next answer that holds is taken as usual, with no restart. A warning names the driver's parts, the part,
the condition and the reason it gave. A fault a driver throws holds to the same owners: the contract refuses one
with a register's reason, or a part that isn't one, before it is ever thrown. Each driver is asked on its
own. One whose check throws, or answers wrong, leaves its parts as they last stood, since an error that names no
part says nothing of the hardware. Its parts are shown as unseen, in the reply's
`Monitoring` list as `health_check_failed`, and the other drivers are still answered. Because the register knows each
driver's parts, even a driver that fails its very first check, before it ever answered, still names them. When it
answers again, only its own parts are seen again, so another driver still failing stays shown. A
`PartFailedException` from a check is the driver's answer for that part alone: the part is marked down with its code and
any second one, as a call's fault is, and is seen, while the driver's other parts keep their last health and are shown
unseen, since the check said nothing of them, until a whole answer sees them again. A one-part driver's fault is a whole
answer, so it leaves nothing unseen. A fault the check names for a part that isn't the driver's own is a
wrong answer: it marks no part down, its parts stay or become unseen, and a warning says which part it named, once,
as they become unseen. A driver's own cancellation, such as its timeout, is a failure like any other. Only the
caller's own cancellation goes back to the caller, and leaves nothing unseen.

Two refreshes can be under way at once, so one driver can have two checks out. When a check starts, the register
takes a new version for it under its lock, and that check becomes its driver's newest. Its result counts only while
it still is: an older check that ends after a newer one began changes nothing, whether it answered, answered wrong or
failed. So an old answer can't clear a newer failure, and an old failure can't hide a newer answer. A result that
counts changes the parts and what is seen in one step, under the same lock, so the health reply always reads them as
they stand together. What each way of watching can't see, and each driver's newest check, are kept by
`MonitoringState`, which has no lock of its own: only the register calls it, and only while it holds its lock.

The register logs these changes itself, and only once each, after it has let go of its lock. A driver's check that
starts to fail is logged as a warning naming its parts, with what it threw cleaned onto one line by `DiagnosticText`,
never the exception itself. A check that starts to answer wrong is a warning too, naming the driver's parts and the
parts it answered for, and so is one that answers with its own part's fault, naming the part and the others it left
unseen. A check that reports another driver's part failed is a warning of its own, saying the part isn't one of
its parts, that no part was marked down, and that the driver's parts remain unseen; a tool call's fault for a part
outside the call keeps the call's own line. Checks that go on failing log nothing more, and the first that answers
again is logged once, as information. So a camera whose check fails every 30 seconds for an hour and then answers
leaves two lines, not 121. The lines come from `HealthLines`, the one place the health log's words are put together.

From those answers the profile works out whether the device is ready, its readiness, one of the contract's
`Readiness` values: waiting, ready or lost. The register holds the parts and which of them have answered, and asks
`DeviceProfile.ReadinessOf`, since what the device needs is the profile's to know. The device is lost once a
required part has answered that it doesn't do its job, or once every part of a capability has failed or wasn't given.
It's ready once every required part and at least one part of each capability have answered that they do. Until then it
waits. So a radar that fails beside a heat sensor that works leaves the camera ready.

What the device says of itself goes one step further. A sensor's last answer can still be ok while its health check
fails or nobody can read it, and then its readings aren't believed, or never come. An Eye with no sensor left to go by
notices nobody, so it mustn't say it is ready. `DeviceProfile.SaidReadinessOf` therefore says ready only while each
capability also has a part whose word counts now: one that is ok, and seen in every way it is watched. When none has,
the device says it waits. It says so as soon as the register knows, and says ready again as soon as one sensor is back.
Nothing else is softened: a device that is lost says lost, seen or not. In the camera's profile only the radar and the
heat sensor weigh here, since they alone give a capability. A camera module, a head or a speaker its health check can't
see is still used by its last health, so the device stays ready, and the thermal sensor is optional.

The camera's controller never hears that said readiness. It goes by what the parts answered, `ReadinessOf`, so sensors
nobody can see move no state. The two are kept apart for the way out of Fault, too: Boot takes anything but ready back
to Fault, so an Eye that went there for its speaker could never watch again while its sensors were unseen.

Whether a part does its job is one question, `PartDuty.DoesItsJob`, in `Health/Trust/`. The readiness asks it, and so,
through the register's `Check`, do the gate of part 18 and the controller's own lights. A part that is ok does its job.
**The camera's module alone also does it while it is degraded**, so a camera that says it works less well than it should
still takes pictures and still judges the light, and the Eye doesn't go to Fault for it. It is named there, and every
other part is refused while it is degraded, a part added later too, until its name is added as well. A camera that is
unavailable doesn't do its job. The real camera's driver says it is degraded while its heat only slows it, for
`overheated` or `heat_unread`, and the pretend camera when a test sets it so.

The question says nothing of whether a sensor is believed. That stays with `PartTrust`, for which only ok will do. So a
degraded radar beside a working heat sensor leaves the Eye ready, and what the radar reads still doesn't count.

The other half is `PartCalls`, the one way a call is meant to reach a driver. It runs a driver's call for the parts
the call concerns. When the driver throws a `PartFailedException` for one of them, the register marks that part
unavailable at once, with the reason code the exception carries and the second one beside it, if any, and the caller
still gets the same exception. So a head that is locked out and lost is kept as both. The register logs the mark-down,
and only when it changed the part, once, as a warning naming the part and the first code, with the driver's own words, if
it gave any, cleaned onto one line by `DiagnosticText`. Of long words it keeps the last 200 letters, since a program such
as the camera's says why it failed at the end, after its start-up lines. So a
mark-down reads the same in the log whether a call or a health check found it. So a radar that fails at every
sample is logged once, not twice a second. A cancellation, an argument the driver refused, or any other error marks
nothing down, since none of them says the hardware failed.

A fault named for a part the call doesn't concern is the driver's own mistake, not a part's. The register decides
which it is: asked to mark a call's fault down, it answers `OwnedByCall` when the part is one of the call's, even if
the part was already down for that reason, and `NotInCall` when it isn't, changing no health and logging nothing. A
fault the call owns reaches the caller as the same exception. One it doesn't is thrown instead as a
`MisnamedPartFaultException`, whose message names the part and the call's parts, with the driver's fault inside it
for the device's log alone. So no caller can mistake it for a part already marked down, and each tells it as a
failure of its own: the head's turn fails as the head's, the presence sampler counts a failed sample, and a tool's
call is logged, cleaned, and answered with the one fixed failure.

A driver answers in its own time, and the register holds no lock while it waits, so news can arrive late. A check
that began before a part was marked down could answer ok after it, and that old ok mustn't bring the part back. So
every write to a part carries a version, a number taken under the register's lock when the news was asked for. A
check takes its version just before its driver is asked, and a mark-down takes one as it comes. A part keeps a write
only when its version is newer than the part's last one, and drops the rest. So a check begun before a fault can't
undo it, while a check begun after it can bring the part back. Of two checks under way at once, the later one's
answer stands, even when the earlier one answers last.

The register also says when the device's readiness changes, through its `ReadinessChanged` event. An answer that
leaves the readiness as it was says nothing. And the register speaks only once it has let go of its lock, so a
listener can never hold it up. Each change carries a revision, a number that only goes up, and `RefreshAsync`
answers the readiness it found with the revision it reached. Two changes made on two threads can be heard in either
order, since each is said after the lock is let go, but the revision still tells the newer one. So a listener that
just refreshed can tell the change its own refresh caused from a newer one. The camera's controller is that listener,
and it only queues what it heard, as part 16 tells. Both the event and the refresh's answer go by the parts' answers
alone, so a part that can't be seen now announces nothing, though the device may then say it waits.

Every call to a driver goes through `PartCalls`: the tools' pans, pictures, readings and utterances, and the
controller's presence sampler and its turns of the head, in part 17. Each call names the parts it asks, the head for
a pan, the camera module for a picture, the radar and the heat sensor for presence, and the thermal sensor and the
speaker for their own. So a picture whose module fails marks the module down at once, and the call after it is
refused at the gate, as part 18 tells; a caller's cancellation marks nothing down.

A call can also be given a deadline of the service's own, and every read of the radar and the heat sensor is: the
presence tool's and the sampler's alike run within `Presence:ReadDeadline`, 1 second by default. Every call to the
camera is too: a picture and a scene read within `Camera:CaptureDeadline`, 10 seconds by default, and an aim, a
caller's pan or tilt and the controller's own turn alike, within `Camera:AimDeadline`, 5 seconds by default; both are
provisional until the bench measures them. `OverdueCalls`, in `Health/TimedOut/`, keeps it, on the device's clock. It
runs the driver's call on a thread of its own, so a driver that blocks the thread it was called on holds no caller,
and hands the driver a token that is cancelled at the deadline or when the caller cancels. The caller is let go at the
deadline whatever the driver does, even one deaf to its token, with a `DriverTimedOutException`, a `TimeoutException`
that names the call's parts, and a timeout the driver throws of its own within the deadline comes back as itself.

What a caller that cancels waits for depends on what it holds, and each caller says which, as a `CallerRelease`. A
presence read and a health check hold nothing for the call, so they ask `OnCancellation` and are let go at once,
while the call goes on behind them. A camera call holds the camera itself, through `CameraWork`, so the camera's four
callers, the pan and tilt, the picture, the scene read and the controller's turn, ask `WhenTheCallEnds`: the
cancellation still reaches the driver, but the caller waits for the driver's call to end, its deadline at most, and
only then frees the camera. So the camera is never freed, and never taken by the next job, while its driver is still
inside a call, and a driver's failure as it stops still reaches its caller.

A call that misses its deadline and still runs fences its parts: any other call with a deadline for one of them is
refused at once, with the same exception, without reaching the driver, while calls for other parts run as usual. The
fence closes the moment the call's caller is let go at the deadline, or the moment the deadline has passed on the
clock's steady time, whichever comes first. It takes both because the caller is let go by a timer, and a timer can
fire a fraction early or late by the steady time: early, the steady time alone would leave a gap in which a new call
reaches a driver still busy, and late, the timer alone would. The time of day is never asked, since it can jump when
the device's clock is set right: a jump forward would refuse a call for nothing, and a jump back would let one through
to a driver still busy.

The call is left to end on its own; it is logged once as a warning when it misses its deadline and once when it
finally ends, as information or, when it ends in a failure, as a warning with its words cleaned by `DiagnosticText`,
and a refusal logs nothing. A `PartFailedException` it ends in still marks its part down with the driver's own reason,
though the caller has long left. Once it has ended, its parts are reached again. Calls without a deadline never ask the
fence, so the lights' inhibit at the stop still runs while a check of the lights is overdue.

Whether a call missed its deadline is judged in one place, once, as the wait for it ends, so the log and a caller who
still waits always hear the same. That matters for a driver that gives up exactly at its deadline. Its token and the
caller's wait end by two timers, and either can fire first, so the driver may have ended before the wait sees the
deadline. It timed out all the same. Its caller is told so, and the log has both lines whichever came first: the first
says that the parts can't be reached until the call ends, so a reader needs the second. A caller who cancelled, and whose
driver then gave up, missed no deadline and leaves no line, but if the driver runs on past the deadline, the call fences
its parts and has both. An answer, or a failure of the driver's own, that comes just before the wait sees the deadline
still counts as it is.

When a call with a deadline misses it or is refused, `PartCalls` marks each of its parts down, unavailable as
`driver_timed_out`, and throws the exception on. That is a plain mark-down, versioned like any other, never the hold
a qualification keeps: the next check that answers for those parts brings them back. The health checks share the
fence, since they run through the same `OverdueCalls`: while a presence read is overdue, a check of the radar and the
heat sensor is refused and leaves them unseen, and while their check is overdue, a read is refused and marks them
down. So a hung presence sensor reads as down, never as nobody there, and with both its parts down the camera goes
to Fault, as the profile says of a capability with no part left. The thermal sensor, the camera and every other
part are reached as before, since none of their calls waits on the presence sensor.

A real camera is the one part a check alone doesn't bring back. `PartCalls` holds the camera's driver when it is an
`IProvesAgain`, and tells it of a missed deadline through `KeepTimeout`, before it marks the parts down. The order
matters. A check begun before the mark is too old to undo it, and one begun after it finds a driver that knows already.
So once the late still has ended, the check answers `no_response`, and the module stays down until a still comes back. A
caller who gave up is not told of as a timeout when the driver stops before the deadline, since that says nothing about
the camera. It is when the driver runs on past the deadline: the call missed it, so the module is marked down, and stays
down until a still comes back.

Boot's check is the first refresh, and `HealthRefresher` keeps the register fresh after it. It's a background service
of every device that waits for the start signal, so no driver is asked before the service has checked where it
listens. Then it makes a `PeriodicTimer` on the device's clock and calls `RefreshAsync` once each
`Health:RefreshPeriod`, 30 seconds by default, never at once, so its first refresh comes one period after the signal
opens. The loop awaits each refresh before it waits for the next tick, so two refreshes never overlap, and the timer
keeps at most one tick waiting, so a slow refresh is never followed by a burst of them. A stop ends the wait and the
timer with no failure. One more refresh comes from elsewhere: `CameraTrials` asks for one straight after a trial of a
failed camera that ended well, as part 17 tells.
`HealthOptionsValidator` checks the period and the check's deadline as the service starts, before the signal opens. The
period may be from 5 to 30 seconds. A shorter one asks every driver more often, and lets a sensor that mended count
again sooner. A check of a healthy part changes nothing a presence reading rests on, so asking more often costs no
reading. The check's deadline may only be its 5 seconds for now, which is never longer than the period, so one check has
ended before the next is due. With both at 5 seconds, a part whose check always hangs for its whole deadline has the
next one due as soon as one is given up. Nothing piles up then: one check of it runs at a time, and a round that begins
before the last check has quite ended leaves that part out. People are noticed and pictures taken meanwhile, unless the
hanging part is the presence sensors, whose word doesn't count until a check of them answers. A call to the part in the
very instant its check is given up is refused, and marks the part down until a check answers, so a camera like that ends
in Fault sooner or later, where whoever comes is still written down. All of this is the same at 30 seconds, only with
fewer such instants, and with fewer lines in the log, two for each check that was given up.

`PresenceOptionsValidator` holds the presence read's deadline to its 1 second in the same way, whether or not the
sensors are fitted. A refusal names the setting, its value and what it may be.

The register keeps one more thing, beside the parts and never as one of them: the controller's own work, once it has
failed too often to try again. `HeldWork` is that report, the contract's `HeldWork` record of the state the work
belonged to and the `WorkFailure` code of where it failed, never an exception's text, which stays in the device's own
log. `MarkWorkHeld` keeps it and `ClearHeldWork` forgets it,
under the register's own lock. Neither moves the readiness or its revision, and neither raises `ReadinessChanged`, so
held work never takes the camera to Fault. Part 17 tells when it is kept and when it is forgotten.

It also keeps what it can't see right now. A part's last health can be old news when the way the device watches it
keeps failing, so `MarkMonitoringFailed` keeps, for one `MonitoringKind`, the parts that way can't see, and
`ClearMonitoringFailed` forgets them once it sees them again. Each part is kept on its own within its kind, so one
driver's checks coming back leaves another's still unseen, and no single flag stands for a whole kind. The parts' last
health stays exactly as it was, and so does the revision, since nothing is announced. What the device says of itself
becomes waiting when no sensor's word counts any more. The presence sampler is the one that marks it today, as part 16
tells.

A driver that never proved itself at the start is held apart, all but a camera that owes trials and the presence sensors.
So `driver_timed_out` means one of two things: held until the program stops when the start's qualification missed its
deadline, or marked down until a later check answers, when a call missed its deadline while the service ran, as told
above, or the camera's or the presence sensors' proof did at the start. `Hold(parts, reason)` marks a held driver's parts
unavailable, with the reason `driver_timed_out` for a late proof and `no_response` for one that broke, and keeps them
so until the program stops. Nothing lifts the hold: a later answer of ok, even from a check begun before the hold, is set
aside, and a later fault doesn't replace its reason. The register stops asking that driver at all, so a driver that hangs
can't hold a refresh, nor the camera in Boot. A held part counts as answered, so an optional part, such as the infrared
lights, leaves the camera ready without it. The hold reads the same everywhere the parts are read: the health reply, a
need the gate checks, and the parts a reading leaves out. The register's memory of each part, its health, its version,
whether it answered and whether it is held, is `KnownParts`, with `HeldParts` beside it in `Health/Parts/`; the
register's lock guards both.

And the register writes a line when a driver's answer changes a part's condition or its reason: information when it
is ok, a warning when it isn't, with the reason when there is one. A part's first answer of ok isn't news, since that
is how each healthy part starts, so it writes none; the same answer again writes none either.

Anyone outside reads all of this at one address, `nagwag://health`, through MCP's `resources/read`. `HealthResource`
serves it, for every device, listed under `health`, the name the contract's `DeviceResource` gives it.

A read starts with how warm the device is, which `EyeWarmth` knows. On an Eye with the real camera it waits for nothing.
The camera's driver watches the heat all the time and keeps what it read, so `EyeWarmth` asks it, as the contract's
`IReportsWarmth`, and hands on its whole answer. A thermometer that hangs just then keeps nobody waiting.

The pretend camera watches no heat, and neither does a device without a camera. There `EyeWarmth` reads the thermometer in
the Pi's chip for the page, through the drivers' one `PiTemperatureReader`, and waits 2 seconds for it at most. Nothing is
held while it waits: no hold of the camera's states, no lock of the register, no part's turn. So a thermometer that hangs
makes only the health late. A part that breaks in those 2 seconds still takes the camera to Fault, and a photo still comes.

Then come the camera's state and the newest event, taken together under one hold of the camera's states, so
the camera can't change state between the two. Without that hold, a later event could stand beside an earlier state, and
the page could say `verification` for an event nobody accepted. The hold is let go before the register is asked, so the
camera's states never wait for it.

Last the register answers its `Report`: the readiness the device says, every part in the inventory's order, the held
work, if any, and a `MonitoringFault` for each way of watching that fails, each kind in its own order with its parts in
the inventory's, all taken in one go under the register's lock. So a page that says waiting because no sensor can be
relied on also says why, in `monitoring`. Beside them are the parts the device runs as pretend,
the list the resource was made with: empty for a composition with no pretend part, and empty too for a device put
together by hand, which is given no composition and so names none, whatever it runs. Then comes how the bench's picture
switch stands, in `picturesInWatching`, which is what the gate goes by and never what the setting asks for.

After it stands `newestEvent`, the newest event the camera opened. It is null before the first event, and null again
after a restart. Otherwise it holds four values: `eventId`; `noticedAtUtc`, when the sensors were read; `noticedBy`,
which of `radar` and `heat_sensor` noticed something, the radar first; and `isDriving`.

The page also names the newest event the Eye opened, and `isDriving` says whether that event is the one that sets the
Eye's state at the moment you read it, on an Eye that can't turn too. A no doesn't mean that nobody is
there, that the area is quiet or that the event is over.
The Eye may be in Alert or in Fault, where no event drives it, an older event may have its turn, or this one may be
waiting for its own and read yes later. An event noticed in Fault, in Boot, or while the Eye is busy with an earlier
visit, is on the page like any other, and its first word is always a no. A yes doesn't mean that somebody is still
there: with the radar out, a quiet motion sensor can't say that they left, so the page can go on saying yes for hours in
an empty yard.
To know whether somebody is noticed now, ask `motion_get_presence`, which no state refuses but Boot and Tracking.

The page is for looking. No alarm and no record of events may rest on it: it holds one event, in memory, and a restart
empties it.

The last field is `warmth`, how warm the device is, and it is there in every state, Fault above all. Ask one with the
pretend camera at six in the evening and this is what stands there, the Pi's own chip alone:
`{"answeredAtUtc":"2027-01-10T18:00:07Z","temperatures":[{"of":"pi_chip","celsius":{"measured":true,"value":58.532},"readAtUtc":"2027-01-10T18:00:01Z","missing":null,"limits":null}],"camera":null}`.
The number is 58.532 °C, just as it was read, and it was six seconds old when the Eye answered. Here it is usually as good
as new, since each read of the page asks the thermometer again. When no newer number comes, the last one stands in for up to
32 seconds, always with its own time. After that, and on a computer with no such chip, there is none: nothing measured,
no number, no time, and `unreadable` as the reason. It is never a 0.

`readAtUtc` is worked back from the answer by the number's age on the clock that only runs forward. So the two times
always differ by the true age, even when somebody set the Pi's clock an hour forward in between.

An Eye with the real camera says more, since its driver watches the heat. Say the Pi got warm in the afternoon sun, a few
seconds after a photo. Then this stands there:
`{"answeredAtUtc":"2027-01-10T18:00:07Z","temperatures":[{"of":"pi_chip","celsius":{"measured":true,"value":71.204},"readAtUtc":"2027-01-10T18:00:03Z","missing":null,"limits":{"warmFrom":70,"stopFrom":75,"coolUnder":65}},{"of":"camera_chip","celsius":{"measured":true,"value":44},"readAtUtc":"2027-01-10T18:00:01Z","missing":null,"limits":{"warmFrom":48,"stopFrom":50,"coolUnder":45}}],"camera":{"stage":"slowed","reason":"overheated","lastStop":null,"seesTheCameraOff":true}}`.
Both chips are there, each beside its own three limits, and both numbers may be some seconds old, since nobody read them
for the page. The camera's chip speaks only with a photo. So 32 seconds after the last one it has no number, or at once
after a photo that came without one, and while the camera is seen off the reason is `resting`.

`stage` is what the heat lets the camera do now: `normal`, `slowed`, which is one photo in ten seconds, or `stopped`.
`reason` says why it isn't normal, `overheated` or `heat_unread`. The stage goes by heat alone. A camera whose program is
broken takes no photos and may still say `normal` here, and its own line among the parts says what is wrong with it.
`lastStop` is when the newest stop for heat began and ended, with no end while it lasts, and
`seesTheCameraOff` is whether the driver can read the switch of the camera's power. The limits stand in code, and the page
only tells them. No setting reaches them, and nothing a caller sends does.

Without a camera that watches its heat nobody holds the number against anything, so `limits` and `camera` are null, as
above. The service itself does nothing because of any of this. The real camera's driver does: it slows or stops the
camera by what the two chips say, or when one can't be read, as part 1 tells. A chip that can't be read is still no part
that is down, since
the thermometer is no part of the device's profile. So it isn't among the parts, and the camera goes
on watching. For the same reason `pretendParts` never names it:
a test that wants a pretend thermometer gives its own, and any other device has the real one. Decision record 0004 lets
no real part run before N2.2.1.8 but by its bench exceptions. This thermometer is none of those parts, by our reading of
the record: it is inside the very computer the service runs on, and nobody wires it on. That reading covers only reading
what the board says of itself. Anything somebody wires on, such as a motor's probe, and anything that switches something,
still needs its exception.

The start doesn't wait for this thermometer either, and a read that hangs never holds the stop up past its own 2 seconds.

All of that is the contract's `HealthReply`, and the resource writes it as one JSON text, `application/json`, with the
MCP SDK's own JSON settings, so every state, part, condition and code is written by its wire name, such as
`camera_module`, `not_fitted`, `camera_operation_failed` and `presence_sampling_failed`. When a part's `reason` would
hide a second one, that one is in its `beside`. But for the thermometer, where no camera watches the heat, a read only
reports what is already held. It has no driver check its part, and the camera's only says what it knows of the heat, so
reading the health never takes a photo, turns, lights or listens to anything. The read gate lets it through in every
state, Fault above all, as part 18 tells.

When the infrared lights are fitted, their latest reading has an address of its own, `nagwag://infrared`, listed under
`infrared` with the title `infrared.reading`. `LightsResource` serves it from the driver's memory: `ReadLatest` gives
the newest pass the driver's loop trusted, so a read takes neither the lights' turn nor the hardware. The read goes
through the part calls, as every call to a driver does, so when the driver refuses it, because that pass is older
than the stale age or the loop has stopped, the read fails and the lights are marked down, `unavailable` with
`no_response`. A failed read never hands back an older value. What a read answers is the contract's `LightsReply`,
written as one JSON text with the MCP SDK's own settings: the current in amps and the board's temperature in °C, each
saying whether it was measured and carrying its number only when it was, and the UTC time of the pass, ending in `Z`.
So a pass with the lights dark that measured no current reads as
`{"currentAmps":{"measured":false,"value":null},"boardCelsius":{"measured":true,"value":25},"readAtUtc":"2026-12-12T21:00:01Z"}`,
and that is no failure: a value not measured says so. The service makes no decision of its own from a reading, however
far it lies from the lights' limits; protecting them is the driver's. The read gate lets it through in every state.

.NET's own health checks read the register too, through `RegisterHealthCheck`, added with `AddHealthChecks` under
the name `register`. It reads the readiness the device says, the same one its report holds: ready is healthy, waiting
degraded and lost unhealthy, as is any readiness it doesn't know. It asks no driver and no thermometer, and changes
nothing. The service adds no health endpoint and no publisher, and .NET runs a check only when one of those asks, so
nothing runs it yet.

*Decided in:* [decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 13. What makes the camera change state: one table

![The camera's nine states and the transitions between them, each arrow named with its input: Boot to Watching or Fault, Watching to Detection, Detection to Verification or Recovery, Verification to Tracking or Recovery, Tracking to Interaction or Recovery, Alert from every state but Boot and Fault on danger or an alert request, Alert to Recovery, Recovery to Watching or Detection, every state but Boot and Fault to Fault, and Fault to Boot; the rows that keep the state are named in its caption](diagrams/Nagwag.Devices.Service-states.svg)

The camera is always in one of the contract's nine states, and one table says what moves it from one to another,
`TransitionTable`. It has twenty-six rows. Each names the states it leaves, one kind of input, a guard on that input,
and the state it enters, with Rev L's words above it in the code, or ours where Rev L has none. So "a candidate
confirmed in Verification" is row 7: `Confirmed`, for the event that drives the camera, enters Tracking.

An input is a `StateInput`: what happened, one of eighteen kinds of `InputKind`, and the one fact its row's guard
reads. Each kind is made by its own method, so an input can't be sent without its fact: `Accepted` says whether it's
for the driving event, `PresenceSensed` whether its visit has no event yet, `AlertCleared` whether it clears the last
cause, `WorkFailed` whether the work belongs to the state the camera is in now. Whoever sends the input knows the fact;
the table only reads it. A promoted event's recorded outcome is sent again as the same kind it was, so it takes the same
row.

`TryFind` looks up the row an input takes from a state, and answers it as a `Transition`: the row's number, the
state left and the state entered. Seven rows keep the state on purpose. In Alert, a new danger or request joins the
others, and a cleared cause that leaves another keeps the alert. In Watching and Recovery, a failure or a retry of the
state's own work leaves the state as it is. In Boot and Fault, a danger, a request or a clear changes the alert's
causes and never the state. And somebody sensed is written down as an event that waits, as part 15 tells: every time in
Fault, and in Boot, Detection, Verification, Tracking, Interaction and Alert when it is a new visit. An input with no
row for the state, or one whose guard isn't met, finds nothing, and the state stays where it is: the table never picks a
destination of its own.

Boot is careful. Its parts are ready, or its required part lost, only after its own first check, so a part that
hasn't answered yet during Boot is never read as a failure. Every other state but Fault goes to Fault the moment a
required part is lost, and Fault goes back to Boot only once every required part does its job again.

A fault overrides the state while the hardware is unhealthy, but never the alert's causes. They outlive Fault and
Boot, and a danger or a request that comes then is kept. So when the camera is back in Watching with a cause still
open, `AlertStanding` takes it straight back to Alert, by row 23, before a pending event can take it to Detection.

![The table that changes the camera's state: TransitionTable reads a StateInput, which holds its InputKind, and answers a Transition, which holds the OperatingState it leaves and the one it enters](diagrams/Nagwag.Devices.Service-transitions.svg)

`CameraStates` changes the state by the table, the event ledger answers with the inputs to feed it next, and the
camera's controller, in part 16, is what feeds it.

*Decided in:* [decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 14. A generation and a lease: work that can't outlive its state

![A generation and a lease: CameraStates uses the TransitionTable, makes the StateTicket of the state now and the Held guard, which alone asks whether a ticket is current; CameraWork and SpeechTurn hold CameraStates and take their turn under its gate](diagrams/Nagwag.Devices.Service-lease.svg)

The table says where the camera goes; `CameraStates` is where it is. It holds the state now, starting in Boot, with
two things beside it. The generation is a number that goes up by one at every change, starting at 1. The lease is a
cancellation token that lives exactly as long as the state does. Together they make a `StateTicket`, which anything
that starts work in a state can carry.

`TryChange` reads an input through the table, under one lock, the gate. When the row moves the state, the state, the
next generation and a new lease are swapped in together, so nothing can ever see a new state with an old generation.
Then, once the gate is let go, the old lease is cancelled and let go, because cancelling runs whatever was registered
on it and that must never happen under the lock. A row that keeps the state, such as a second cause joining an alert,
keeps its generation and its lease, so the work running in it carries on. An input with no row changes nothing.
Fifty asking for the same change at once make exactly one.

That's the lease pattern from Fowler's patterns of distributed systems. Work started under a state holds a token
that dies with the state, so it can't outlive it. The generation adds what a token alone can't: it tells a call from
an earlier state apart from one of this state, even when both still hold a ticket.

The camera's and the speaker's turns take their turn under that same gate, so checking a ticket and taking the turn
happen as one step, with no change of state between them. They reach the gate only through `Hold()`, which enters it
and hands back a guard, `CameraStates.Held`. Only the guard can ask whether a ticket is still current, so no turn can
ask without the gate held. The guard is a ref struct, so the compiler refuses to keep it across an `await`: no turn
can hold the gate while it waits. That's the Scoped Locking idiom, the gate held for exactly the guard's scope, and
the gate itself never leaves `CameraStates`.

So each turn has a second way in, with a ticket. `CameraWork` takes the camera for a job under the ticket it was let
in with, and `SpeechTurn` the speaker. A ticket from an earlier state is refused first, before busy or resting is
even looked at, and it marks nothing: "The camera's state changed after this call was let in, so the camera wasn't
asked. Ask again." The speaker's refusal says the same of the speaker. A current ticket then meets the turn's own
rules as before, so a busy camera still says what it's busy with. Once taken, the turn hands back the call's own
token joined to the ticket's lease. Work that runs on it stops when the caller cancels or when its state ends: a turn
caught by a change of state stops where it reached, as a cancelled pan always does.

A ticket's lease may already be ended and let go by the time it is joined, and its token still reads as cancelled and
still cancels what it is joined to, so work that starts that late stops as it starts.

There is one short moment the other way round. `TryChange` moves the generation on inside the gate, but cancels the old
lease only after letting the gate go, so for that moment a ticket is no longer current while its lease still reads as
live. A turn that checks its ticket just then is refused all the same: the controller's take of the camera and the
lights' turn each throw a cancellation on the ticket's own lease. Whoever reads that failure can't tell it from the
state's end by asking the lease alone, since the lease isn't cancelled yet. So the ticket answers it itself, through
`IsEndedBy`: a failure is the end of the ticket's state when its lease is cancelled, or when it is a cancellation on
that very lease. The controller's lights, the scene read they wait on, the controller's own work and the gate all ask
the ticket this way, so a turn refused in that moment is read as the state's end everywhere, never as a failure.

Every turn is taken with a ticket now. A caller's tool brings the one its call was let in with, as part 18 tells, and
the controller's own turns of the head bring their state's, as part 17 tells. A failed camera's trial brings Fault's.
The camera's tools, the controller and the trials' runner are given the one `CameraWork` the builder makes, rather than
each making their own, so one camera has one turn.

*Decided in:* [decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 15. What the camera knows of its events: the ledger

![The event ledger: EventLedger holds an EventRecord for each event it opened, the AlertCauses with their focus, and is handed the ClosedRequests store; it reads a FlowInput and follows a Transition, answers the StateInputs the table is fed next, and tells CameraStates when the camera looks afresh](diagrams/Nagwag.Devices.Service-ledger.svg)

The siren's board answers about the events the camera makes, and can ask for Alert and clear it, all on one flow.
`EventLedger` is where the camera keeps what it knows of all that. It never changes the state itself. It reads each
input the flow brings with the state the camera is in, and follows each row the table takes, and every time it
answers with the inputs to feed the table next. So the table stays the only thing that moves the camera.

An event is opened before anything can refer to it. When someone is sensed and the camera wakes into Detection, the
ledger opens an `EventRecord` with a new id and the camera's area, and that event drives the camera. Every outcome the
board sends later finds its record, and each is written there in the order it came. An outcome for an event the camera
never made, or one naming another area than its event's, is logged as a correlation problem and changes nothing. A
duplicate is ignored, an outcome late for a finished event changes nothing, and a `Confirmed` with no `Accepted`
before it is an invalid sequence, logged and never written. A `NotConfirmed` after an `Accepted`, and the end of an
alert's cause, also make the camera look afresh, though the event waits.

In Fault, movement doesn't wake the Eye, but it is written down as an event that waits. Once the Eye is back, such an
event takes its turn only if the event flow has accepted it. That is row 25 in Fault, and row 26 where the camera is
busy with an earlier visit or its parts are being checked in Boot. Of the rows that keep the state only these two open
an event, and only the ledger's `Follow` knows so. The event drives nothing in Fault, nor in the Boot after it, so
opening it turns, lights and sounds nothing. What the board says of it meanwhile is written on its record like any other
outcome, and a danger confirmed for it takes the camera to Alert once it is back. When the camera fails while somebody
is there, that one visit has two events: the one from before the fault, and one noticed in it.

Somebody new who comes in the Boot after a fault has an event too, though the check there lasts only a few seconds, at
most five at the default `Health:CheckDeadline`. Without it, somebody who passed in those seconds would leave no trace.
The controller hears of them once the check has ended, so the event holds nothing up. It keeps the time they were sensed,
and its line on the log says Boot. Back in Watching it still waits, `isDriving` says no, and by itself it wakes nothing.
Whoever is in view then is a new visit, since the camera looks afresh, and that visit's own event wakes it. So somebody
who comes in Boot and stays has two events as well. And somebody written down in Fault who is still in view has no other
one in Boot, since row 26 takes only a new visit.

An accepted event takes its turn however old it is, since a record holds no time. The camera verifies it like any other,
so with lights fitted its own light may come on in the dark, and a caller may ask for pictures. While an event drives,
somebody new opens another, which waits, and Verification ends only by the board's word or a lost part. And no event is
ever dropped from the ledger's list, a finished one included.

The ledger also keeps the health page's newest event, and nobody else writes it. As it opens an event, one that waits too,
it hands `NewestEvent` the event's id with the time and the sensors of the reading that noticed somebody. Each time the
driving event changes, it tells `NewestEvent` that too. And it writes one information line for each event it opens, "The
camera opened event {EventId} in {State}, noticed by {NoticedBy}.", where the state is the one it was noticed in. An
event that takes its turn later was opened long before, so its turn writes no second line.

One event drives at a time, and only while the camera is in Detection, Verification, Tracking or Interaction. The
moment it leaves them, Recovery and Alert included, nothing drives, and a wake in Recovery opens a new event. The others
wait as pending events. One earns a turn when an `Accepted` is written for it, or a `Confirmed` after one, while it
isn't driving; a `NotConfirmed` alone never does, and `Finished` takes any turn away. On every entry into Watching the
oldest event that earned a turn, by the order its record was opened, is offered, and at once if one earns it while the
camera waits there. Taking the turn uses it up. Then the ledger feeds the event's written outcomes through the table
again, in their order, each as the kind it was. That's the idea of Event Sourcing: an event accepted and confirmed while
another drove goes on to Tracking, instead of waiting in Detection for outcomes that already came.

The alert's causes are in `AlertCauses`: one for each event whose danger was confirmed, and one for each authorised
request. A danger goes straight to Alert from any state that can, and adds its cause beside any other, never replacing
one. The first danger is the alert's focus, and when its cause ends the oldest danger left takes it; a request is a
cause but never the focus, since it names no event to look at. Only an event's own `Finished` ends its danger, and
only a clear naming a request ends that request. The last cause ended takes the camera through Recovery, and one
ended while another is left keeps it in Alert. Being a cause, being the focus and being the driving event are three
roles, kept apart: an event can be the focus without ever having driven, and a finished event that still drives keeps
driving until the camera's own states let it go.

A clear closes its request for good, in `ClosedRequests`, a store of its own the ledger is handed, before the
request's cause is removed. So a request that arrives after its own clear is ignored, a repeated clear changes
nothing, and a clear of a request the camera never heard of is logged and still closes it. The store lives in memory
today: a ledger made again over the same store keeps its markers, but a restart of the process doesn't.

A fault overrides the state, never the causes. In Fault and Boot a danger or a request still adds its cause, and a
`Finished` or a clear still ends its own, while the state stays. Back in Watching, a cause still open goes first:
the ledger answers `AlertStanding`, which takes the camera back to Alert, and only with none open is a pending event
offered.

*Decided in:* [decision record 0009](../adr/0009-an-event-is-written-down-before-it-is-answered.md) and
[decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 16. The camera's controller: one queue, one change at a time

![The camera's controller: CameraController waits for StartupSignal, holds the ControlQueue, ControllerActions, the FlowReader, which opens the event flow again after each loss, and the PresenceSampler; the queue holds ControlInputs, a made or sensed one carrying its StateTicket, a sensed one its Sighting too; the sampler makes each Sighting and PresenceEdges, which make the PresenceChanges; the actions and the sampler write into the queue and read ControllerOptions, which ControllerOptionsValidator checks, each number with a range against it and the sweep's rest against WaitLimits; with lights fitted, ControllerActions holds ControllerLights, which switches the lights through LightsTurn and reads the scene through SceneReads](diagrams/Nagwag.Devices.Service-controller.svg)

The table says where the camera may go, and the ledger what its events say. `CameraController` is what puts them to
work. It's a background service the builder adds for a camera, so it starts with the service, and the first thing it
does is wait for the start signal from part 1. Until the addresses are checked, it checks nothing, reads nothing and
moves nothing.

Once the signal opens, the controller begins listening to the health register, then runs what Boot does on entry:
it asks every part how it is, through `RefreshAsync`. A device that comes back ready gives `PartsReady`, which takes
the camera to Watching. Anything else, lost or still waiting on a part, gives `RequiredLost`, which takes it to Fault.
The sensors are first read once that check has ended, so nobody is noticed in the Boot of a service that has just
started. Only the Boot after a fault can notice somebody, as part 15 tells.

From then on everything the camera hears goes through one queue, `ControlQueue`, and the controller is its only
reader. The event flow's outcomes and controls are put on it as they come. So are the presence sampler's changes,
the register's changes of readiness, and what the controller's own work makes, such as Boot's answer. Nothing else
changes the state. The controller takes each input to its end before it reads the next. It feeds the input to the
table. An input no row took, since none is there or its guard said no, is logged at information and changes nothing: "No
row took {Input} in {State}, so the camera's state stays as it is." A row that keeps the state goes to the ledger, which
opens an event when somebody was sensed, and then to the state's own work, as part 17 tells. It ends there: the state
isn't entered anew, so what runs in it, such as a failed camera's trial, isn't called off. A real change first forgets
any held work and waits for the old state's work to end, since the change has already stopped it. Then the ledger
follows, and its answers are fed first. Then the new state's entry runs, and after it the new state's work, unless a
follow-up already moved the camera on, so a state the camera only passed through never acts. That's the Event-Driven
Consumer from Enterprise Integration Patterns, with a single reader, so two changes can never interleave.

The board's outcomes and controls reach the queue through `FlowReader`, which opens the flow before it reads it. The
contract's `OpenAsync` ends only once the flow is connected and its subscription accepted, and a read before that is
refused. When the connection is lost, or can't be made, the flow throws the contract's `FlowLostException`, and that's
the one failure the reader tries again. It waits `Retries:BoardFirstWait` first, then twice as long each time, up to
`Retries:BoardLongestWait`: unless set, one second, then two, then four, and every four seconds after that until the
flow opens. Once it opens, the next loss starts again from the first wait. The outage is logged once, as a
warning with why, cleaned by `DiagnosticText`, and its end once, at information. So a board away for an hour leaves
two lines, not nine hundred. Any other failure, such as an open the board refuses or an input that can't be read,
isn't tried again: it stops the reader, and the controller with it, since trying a fault in the code again would only
loop. A flow that ends while the camera still reads it does the same, and so does a read cancelled by anything but the
service's own stop, because either would leave the camera deaf to the board. The service's stop ends the reader at
once, with no further try. That's Microsoft's Retry pattern, with a capped exponential backoff, kept to the transient
fault alone.

What the board sends while the flow is down isn't lost: the flow keeps it, and the reader puts it on the queue, in its
order, once the flow opens. The flow doesn't promise to hand an input on exactly once, though, so an input can come
again after a new connection. The ledger already holds for that, as part 15 tells: a duplicate outcome is ignored, and
a request already open or already cleared is no new cause.

An input the controller's own work made carries the `StateTicket` of the state that made it, and counts only in that
state. When its generation isn't the camera's now, it is dropped before the table, logged at debug. That's a fencing
token: the lease of part 14 stops old work, and the generation stops what that work already queued. The board's
outcomes and controls carry no ticket, nor does a change of readiness, so a danger confirmed while the camera is in
Fault is still kept, as part 15 tells.

A change the presence sensors made also carries a `Sighting`: when that reading was taken and which sensors noticed
something in it, and the number of the visit it belongs to. The number goes up with each new visit and never only
because the state changed, so somebody sensed just as the state changes is still the same visit in the next one, unless
the camera looks afresh there. A reading has no time of its own, so the sampler takes it just after the read. A sensor
left out of the reading is never named, whatever it said. The sighting travels with the input to the ledger, which opens
an event from it on a wake, in Fault, and for a new visit in Boot or while the camera is busy with an earlier one. Only a
sensor's reading notices somebody, so an event to open with no sighting is a fault in our own code, and the ledger
refuses it at once. A sighting on a dropped input is dropped with it.

A change of readiness only ever arrives as a queued input; the register never changes the state itself. Lost gives
`RequiredLost`, which takes the camera to Fault from any state but Fault itself, and ready again gives
`FaultCleared`, which takes Fault back to Boot to check again. Boot's own check raises a change too, and the controller
already read it in the check's answer, so a change whose revision Boot's last check already reached is skipped. The
controller also keeps the newest revision it has read, and since the register's changes can be heard out of order, a
change no newer than that one is skipped too. So a lost heard after a newer ready can't take the camera to Fault.
Only a change newer than both counts.

Four states act on entry today, all through `ControllerActions`. Boot checks every part, as above. Watching and
Verification start the lights' work, which the next paragraphs tell. Recovery starts its clear period, a timer
`StartEntryTask` hands back to the controller: it waits `ClearPeriod`, 30 seconds by default, on
the device's clock, then queues `ClearPeriodEnded`, stamped with Recovery's ticket, which takes the camera back to
Watching. It counts time alone, not time with nobody there: someone sensed ends Recovery first, but while presence
can't be read, with the radar out or unseen, the wait goes on all the same, so someone standing still then doesn't
hold the camera in Recovery. Whether it should is the policy for presence the radar can't settle, decided with
N2.2.1.7. A Recovery that ends sooner, or the controller's stop, cancels the wait, so its end is never said, and that
is no failure. The controller watches the timer as one of its own tasks, beside the sampler, the flow and the queue,
without waiting for it, so it reads its next input at once. Any other failure of the timer, such as a clock that
can't make it, fails the controller, and it is seen at once, even while the controller waits for its next input.

With lights fitted, the camera looks after them itself, in `ControllerLights`. Watching switches them off. Verification
switches them on only when they were off, the scene is dark and no caller has switched them in that Verification, and
it says once, as information, why it left them as they were: already lit, the scene light enough or not judged, a
caller's switch, Verification ending before it decided, an output that couldn't be read back, or lights that aren't
ok. Each state's lights' work is a task of its own, which the controller starts and watches like the clear period but
never waits for, so a slow switch or a camera that hangs never holds back a change of state. Each task follows the one
before it, so Watching's *off* always comes after the Verification before it, never beside it. Watching's *off* runs
on the program's stop alone, so a quick move out of Watching can't cut it off, and nothing holds it back, not a
caller's switch and not lights that aren't ok. These tasks end with no failure: one that fails with no part at fault
is warned of once, a part's own fault was marked down by its call, and the program's stop is no failure at all.

Verification's decision goes in a fixed order, on a token that ends with Verification or the program. First it asks
the register what the gate asks for a caller's *on*, the needs `ActionNeeds` names for the lights' *on*, so latched,
inhibited or failed lights take neither the turn nor the camera, and the one line names each failing part with its
condition and reason, in the gate's own words. Then it reads the output back under the turn. Lights already on are
left on without a look at the scene, since a frame lit by their own infrared can't judge it. Then the scene is read
once, through `SceneReads`, which takes the camera once a caller's job has ended and reads it through `PartCalls`,
within `Camera:CaptureDeadline`, so a module that fails, or a read past that deadline, marks the camera module down
and the camera leaves for Fault, with no warning from the read, since its call marked the module down. The camera's
call is asked to stop when Verification ends or the program stops, but the camera stays taken until the call returns
or misses its deadline, past which the overdue call keeps the module from every other call: the read's own end frees
it and reports a failure once, and `SceneReads` waits for the answer only as long as Verification lasts, so
the decision is never held by a camera that hangs and an answer that comes later is dropped. The read's end reports
first and frees the camera after, but the freeing happens whatever the report does: a logger that throws while it
writes the warning still leaves the camera free for the next job, never busy for good. Only on dark does it
switch on, through the turn's own *on*. A driver that refuses, as a latch after the last check makes it, is said once
with the driver's reason, the lights having been marked down by the call.

Verification ending before the decision is said once too, "Verification ended before the camera decided on its
lights", however it was found out: the token ending, or a turn refused because the state had already changed in the
moment before its lease was cancelled, as part 14 tells. A read-back or a take of the camera refused in that moment is
asked of the ticket, so it is never warned of as lights' work that failed, and the scene read never swallows it as a
failed read that says nothing. The one exception is the wait for the scene read: when Verification ends during it and
the register holds the camera module down, the lights say nothing, since the module's own mark-down already said why.
The register is written before the state can change, so it doesn't matter whether the read's failure or Verification's
end came back first.

Who is there comes from `PresenceSampler`. Every `PresenceSamplePeriod`, half a second by default, it reads the
radar and the heat sensor through `PartCalls`, so a sensor whose driver throws for its part is marked down at once and
asked again at the next sample. Each read is held to `Presence:ReadDeadline`, as part 12 tells, so a read that hangs
lets the sampler go at the deadline with nothing read, both sensors marked down as `driver_timed_out`, and a failed
sample counted, since nothing was read. The next good health check marks both ok again, so it is the count that says
nobody reads them: three late reads in a row mark sampling failing until a reading comes in time. The samples after it
are refused without reaching the sensors until the hung read ends, and the controller's stop never waits for it. The
sampler reads the camera's ticket before
the sensors, so what a reading says is stamped with the state it was taken in. If the state ends while a reading is
under way, what that reading says is dropped, and the next one is heard in the new state, half a second later. Nobody
real is missed by that: the motion sensor's sighting is held for 2 seconds, longer than two sample periods, and the
start refuses a sample period that would break that.

The sample period may only be half a second for now. Slower, a short movement could be missed. Faster sounds better, but
it isn't: a visit is over once whole readings cover ten quiet seconds, and at a period that doesn't divide ten seconds
they cover them a little later. A faster one also allows less time between two readings than a slow read may take. So of
two people who come close together, the second would have no event of their own a little more often. The note beside
its range in `ControllerOptions` says what to mend before it can become a range.

A real heat sensor's line can go high and low again between two samples. The sampler still hears of it, because the real
driver holds a sighting for 2 seconds after its line was last read high, longer than two sample periods.
[The drivers' page](Nagwag.Devices.Drivers.md) tells how, in its part 18. Two sample periods must be shorter than that
hold, so a short movement is still heard when one sample is missed. The start checks that beside the setting's range,
under the pretend sensor too, so a wider range could never let a period of 1 second or more in. A person's visit may
end up to those 2 seconds later, never sooner. A sighting that is still held when Recovery begins can open a second
event for the same movement, which is settled in N2.6.

A reading can also fail with an error that names no part: a driver's lost link, its own bug, or a cancellation of its
own while the service runs on. That sample is thrown away. It says nobody is there no more than it says someone is:
the sampler hands the edges a reading where nothing counts, the same as a reading with both sensors down, so the gap
starts the window again and a stretch of failed samples can never add up to a visitor gone. The controller runs on,
and the failure is logged once, as a warning, when a streak of them starts, the error cleaned by `DiagnosticText`,
and once, as information, when a reading comes back. Three failed samples in a row are more than a stumble, so the
sampler then marks presence sampling failing on the register for the radar and the heat sensor, and the next reading
clears it. The three are `Controller:FailedReadsToTell`, which may be 1 or 2 as well and never more. A lower number
costs no reading. It only makes the health page say sooner that the sensors aren't being read, so a single stumble shows
there too.

A part's own fault marks that part down, and costs the sample too, since neither half was answered. A read past its
deadline costs it the same way, and both sensors then stand as `driver_timed_out` on the page. A fault has its line in
the log already, and a read that missed its deadline always has. A read that is refused, since an earlier call to the
sensors still runs late, has no line of its own and goes by that call's. That call can lack one only if it answers in the
moment between its deadline and its timer, which can fire a little late. So a streak isn't warned about for any of these
until the third sample, or the one `Controller:FailedReadsToTell` names, when the other sensor has gone unheard long
enough for sampling to count as failing. One fault or one late read as it begins, with good reads after it, isn't logged
by the sampler at all unless that setting is 1, and a streak that was never warned about isn't said to end. A fault the
driver names for a part it wasn't asked about, a misnamed fault, marks nothing down, so it is a failed sample like any
other, warned about at once, and no absence either. Only the service's own stop ends the sampler.

A sensor that has failed can still answer a reading, and a failed radar saying "someone a metre away" would wake the
camera again and again, opening a new event each time. So the sampler hands each reading to `PresenceEvidence`, the
same filter the presence tool answers by in part 10, taking the sensors' trust just before each read and keeping only
the halves whose sensor was ok and seen by its health check both before and after, with no change of trust between.
A half left out is no evidence either way: it can't say someone is there, and it can't say nobody is. So sensors
whose check has stopped answering, or whose trust changes during each read, never end a visit by reading "nobody
there". When its sensor answers ok again, its check sees it, and it stays trusted through a read, its readings count
again.

`PresenceEdges` then turns what is left into the four changes the table hears. Someone is sensed when a half that
counts detects them. Nobody is there only when the radar counts and says so, with the heat sensor agreeing whenever
it counts too. The heat sensor is a PIR, which feels a change as warmth moves across it, so someone standing still
feels like nobody: on its own, its movement still says someone is there, but its quiet is unknown. Someone is in the
zone when the radar sees them within `InteractionDistanceMetres`, 3 metres by default, since the radar alone knows
how far someone is, and with the radar left out nothing is said of the zone at all. A radar that senses someone with
no distance, because only its output line says so and no frame measured how far, is someone sensed, but it says
nothing of the zone either: never in it, since nobody measured, and never out of it, since a zone nobody can measure
is not an empty one. With no half that counts, or
only the heat sensor feeling nobody, nothing is said, neither someone nor nobody: unknown is not absence.

So with the radar out, a visit the camera is in can't end by presence. Detection still moves on through the board's
outcomes, but Tracking and Interaction stay until the radar counts again, the board's outcome arrives or another row
applies. That is accepted, as decision record 0017 says, over ending a security visit because someone stood still;
how such a visit is shown and bounded in operation is not decided yet.

Sensed and in the zone are said at the first reading that shows them. Gone and left are said once
`CorroborationWindow`, 10 seconds by default, has passed with nobody there. The window counts from whichever came last:
a sighting, the moment the state began, a reading where nothing counted, or a reading that came more than two sample
periods after the one before it. A clock that is set back takes nothing off the quiet so far. Only the time between the
two readings around it isn't counted, so gone comes one reading late. So one reading out of range never ends a visit, a
slow first sample never cuts a state's window short, and a stretch with no evidence never counts as time nobody was
there. That last holds for a read that hangs too: it is let go of after its second with nothing read, as part 12 tells.
Reads that each take their whole second still prove a door quiet, since two of them come no further apart than two
sample periods. That is why `Presence:ReadDeadline` may only be a second for now: with a longer one, slow reads would
never prove that nobody is there. The edges guard themselves all the same: a reading of nobody that comes too long after
the one before starts the window again. One hole is left: if the clock also goes back far enough to hide how late that
reading is, gone may be said early, which can cost an extra event, never a missing one. A sighting
counts at once, however late its reading came. In the zone and left are each said at most once in a state, and gone once
for each visit. A new state hears it all again, since it may have missed what was said before it began. That's edge
detection with a debounce. Gone tells the table whether the driving event was accepted, which the ledger knows, so
Detection with nobody left goes to Recovery, by row 6, only while the board hasn't accepted its event.

Someone sensed is said again for each new visit. Say somebody walks past, and half a minute later somebody else does. In
between, gone was said. Once gone was said, the next sighting is a new visit, so sensed is said again, and gone can be
said once more after it. The ten quiet seconds behind it go on through a change of state, so somebody who comes in the
first seconds of a new state is new too.

Sometimes gone can't be said, because the radar doesn't count or a stretch couldn't be read. Then time decides. The next
sighting is a new visit when somebody was last written down two minutes ago or more, and the last sighting is at least
`CorroborationWindow` old, or two minutes old if that is set longer. So with the radar out, a movement every minute is
said every second minute, and one person may be said more than once. People closer together than ten seconds, at the
default window, share one visit for as long as they keep coming, since nobody is out of view for long enough in between.
Unknown never says gone, but it may not hide who comes after it either. Someone who stays in view is said once, however
long they stay, but for what the next paragraphs tell.

The two minutes here and below are the setting `Controller:NewVisitAfter` at its default. It may be anything from ten
seconds to two minutes, and never longer, since a longer time would make the camera notice less. A shorter one changes
little while the radar works, since gone is said by then. With the radar out it opens more events, and never fewer. More
people get one of their own, and one person who moves about gets more of them. Which people get one can change, though.
Say somebody comes, somebody else 95 seconds later, and a third 25 seconds after that. At two minutes the third has an
event and the second has none. At thirty seconds the second has it, and the third comes too soon after.

Written down is not the same as said. Say somebody wakes the camera with the radar out, and moves again 110 seconds
later. The camera is in Detection by then, a new state, so that movement is said once more. But it is still the same
visit, so it opens no event, and the two minutes go on from the wake: whoever comes 125 seconds after the wake has an
event of their own. Only a new visit starts the two minutes again, or a repeat in a state that writes repeats down.
`PresenceEdges` asks the transition table which state does, and in practice it is Fault, by row 25. So with the radar
out, people ten seconds or more apart can share one visit for just under two minutes after it was last written down. A
camera that watches then writes down as much as one that stands in Fault, at the same readings. One that fails and mends
now and then doesn't keep to the same readings, since each fault and each fresh look may add an event. But wherever the
one in Fault opens an event, it opens one there too, or opened one less than two minutes before.

And whoever is sighted after the camera began to look afresh is a new visit. It looks afresh when it enters Watching or
Recovery, when the board says an accepted event isn't confirmed, and when a cause of the alert ends, whichever event
drives at that moment. So somebody who stays in view has one event more for each time.

Leaving the door ends a visit too, once the board has confirmed anybody since the service started. Somebody was in the
zone, and then the radar counted `CorroborationWindow` with nobody in it: whoever is in view at the next reading is a
new visit. Before the board has confirmed anybody it doesn't, so somebody who comes to the door and steps back again and
again stays one visit.

What still counts as one visit is somebody who comes before gone was said, less than about ten seconds behind the one
before at the default window, or while another is seen without a break. Leaving the door is the exception, as above.
With the radar out gone is never said, so there it reaches further: somebody who comes less than two minutes after the
last one was written down has no event of their own. Say the Eye stands in Fault, its motion sensor feels a cat, and a
person comes 100 seconds later. The only event there is the cat's, with the cat's time, and nothing is said of the
person.

The other end is a radar that flickers. It can start a visit each time it falls quiet for that window, one every 10.5
seconds at the default settings, so at most about 340 an hour by arithmetic. With the radar out it is at most 30, but
for the fresh looks above and a camera that goes into Fault. With `Controller:NewVisitAfter` at thirty seconds that 30
is 120, and at ten seconds it is 360.

One long stay can be several events while the sensors can't be read properly: with the radar out, or with a health
check that keeps failing and answering again. That is true in every state but Watching, though Boot seldom lasts long
enough for it. Somebody who moves now and then with the radar out, or who stays while the check sees the sensors for only
30 seconds in every minute, is one more event about every two to four minutes. In Detection, Verification and the states
after them such an event waits, by row 26. It is on purpose: an extra event, never a missing one, since a stretch nobody
could read may hide somebody new. A check alone does it only when the stretches it can't see them are long, ten
seconds or more at the default window: with 5 seconds seen and 5 unseen a stay is one event, and with 25 and 25 it is
one more every two and a half minutes.

There is one exception, a clock that is set back. The edges see it when a reading's time is earlier than the time of the
reading before it. Nothing then tells how long ago anyone was sighted or written down, so the next sighting counts as a
new visit, however soon it comes. Otherwise a visitor could go unsaid because the last one seemed too recent. The price is
that somebody who is in view when the clock is set back is said once more. In the zone and left are not said again for
it.

A clock that is set forward needs no exception, since the edges simply go by what it says, but it isn't free. A jump
looks like a stretch nobody looked at, so the quiet so far is lost: gone and left come a whole window later, and
somebody who arrives in that longer wait counts with the visit before, unless by the new time somebody was last written
down two minutes ago or more. And somebody who is in view across a jump of about ten seconds or more, at the default
window, is said once more when by the new time they were last written down two minutes ago or more.

Each state does its own thing with it. Watching and Recovery wake into Detection. Fault stays Fault, and each time it is
heard there opens an event of its own, which waits, as part 15 tells. So a camera that stands in Fault for hours still
has an event for each new visit it noticed. In Boot, Detection, Verification, Tracking, Interaction and Alert, somebody
new is written down as an event that waits. The state stays, and so does the event that drives the camera, if one does.
The same visit heard again there opens nothing. Gone again in Fault, Verification or Alert writes its line on the log and
changes nothing.

What presence says only moves the camera's own states. It never finishes an event or ends the alert: an event is
finished only by the board's outcome, and the alert's causes are released only by the board, as part 15 tells. So
a visitor the radar sees leave ends Interaction in Recovery, while their event stays open until the board says.

The numbers they run by are `ControllerOptions`, from the `Controller` settings, and `ControllerOptionsValidator`
checks them as the service starts. Six of the nine have a range of their own, which `ControllerOptions` holds beside
them, and a refusal names both ends of it. Two of the six may only be what they are for now, `PresenceSamplePeriod` and
`CorroborationWindow`, and their refusal says that one value. `NewVisitAfter`, `FailedReadsToTell`, `ClearPeriod` and
`RecoveryObserveTime` may each be less than their default and never more. At ten seconds a new visit still waits for
the corroboration window or the ten seconds, whichever is shorter, out of view, so nobody who stays in view is new
again and again. A shorter clear period brings the camera back to Watching sooner and changes nothing of who has an
event, since somebody sensed is written down in Recovery too. A shorter observe time only turns the head home sooner.

No two numbers inside their ranges work against each other, so the start doesn't compare them. The longest gap between
two readings, two sample periods, is shorter than the corroboration window it would restart, or one late reading of
nobody could end a visit; the options say it once, as `LongestReadingGap`, which the edges ask too. And Recovery has
always finished observing before its clear period ends. A test holds both over the ranges themselves. One check stays
beside them: two sample periods must be shorter than the motion sensor's hold, `PresenceLimits`' own `SightingHold`,
which the service holds whichever presence sensor is fitted.

The other three numbers have no range of their own. The sweep's rest must be a wait the device's clock can make, from
1 millisecond to 4,294,967,294 milliseconds, about 49.7 days, the range .NET's delay and timer take, which
`Settings/WaitLimits` holds once for the waits the service itself times. A wait outside it would pass the start and then
fail when its timer is made, so it is refused here instead. A bare `"30"` still reads as thirty days, which is within
the clock's range, so for that one only how the setting is written guards against it. The interaction distance and the
sweep step must each be more than zero. The sweep step may be no wider than the camera's checked pan range,
since the sweep turns on the pan alone; its refusal names the pan's two keys, `Camera:Pan:MinDegrees` and
`Camera:Pan:MaxDegrees`, with their values. The interaction distance must be within what the radar can sense, which
the presence sensor states for itself as `RadarReachMetres`, 5 metres for the pretend one. A reading further off is
still kept as data; only the setting is refused. Any number that breaks a rule stops the program, naming the setting
and its value, and *Configuration* below says how to write each.

If the sampler fails in the controller's own code, or the flow, the queue or a state's timer fails, the others are
stopped and the failure ends the controller. A controller that ends this way stops the whole service, so it never
serves tools under a state that no longer moves: the builder sets the host's `BackgroundServiceExceptionBehavior` to
`StopHost` itself, after every change a test or a setting made, rather than lean on .NET's default. On .NET 11 the
service's run then fails with the controller's own failure, instead of ending as if all went well, and the program ends
with code 1, so whatever runs it sees a fault, never a clean stop. It ends only once the device's own stop is over and
its parts are let go. Then it writes the failure to its error output, and waits at most 2 seconds for that, since an
output nobody reads would hold it for ever. When the service stops, the controller ends only once the state's work and
its timers have. The queue has no bound and is never closed, so a write into it is never refused, before the controller
reads it, while it does and after it stops, and no input is lost on the way in.

*Decided in:* [decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 17. The controller's own work: the sweep, the return and their supervisor

![The controller's own work: CameraController holds OngoingWork, which runs Watching's Sweep or Recovery's RecoveryReturn and asks WorkRetries how long a failed work rests; both turn the head through HeadTurns, which takes the camera through CameraWork with the state's ticket and asks it through PartCalls, creating HeadTurnFailedException when the driver fails; OngoingWork codes a failure through WorkFailures and words it for the log through DiagnosticText; the controller keeps held work, its state and code, on the HealthRegister; beside it CameraTrials tries a failed camera again through CameraWork and PartCalls, and has the HealthRegister refreshed once a trial has come back](diagrams/Nagwag.Devices.Service-work.svg)

Two states keep working the head for as long as they last, and that work lives in `Control/Work/`. Once a state's
entry has run, and the camera is still in that state, the controller hands the state and its ticket to
`OngoingWork`, which runs the state's work. Watching sweeps, and Recovery holds its view and comes back. Every other
state has no work, so in Detection, the holds, Alert and Fault the head stays where it reached.

An Eye without motors has no head to work. `FittedCamera` registers `Sweep`, `RecoveryReturn` and `HeadTurns` only for a
profile that turns, and hands `OngoingWork` nothing in their place, so there no state has any work. Watching just
watches, and Recovery waits its time and goes back to Watching. The camera is never taken for a turn, so a caller's
picture never waits for one.

Watching's sweep is `Sweep`. It starts from home. A caller's move, a stopped turn or a fault may have left the head
anywhere, so a head that isn't home is first aimed home, both axes in one aim, before anything else. A head already
home makes no such aim, and its first move is the first step. Then the head rests for `SweepDwell`, 2 seconds by
default, and pans `SweepStepDegrees`, 5 degrees, at tilt 0, across the pan range in force, which it reads from
`HeadTurns`, -35 to 35 by default. Each step is one aim of both axes, the pan one step on and the tilt at 0. At an end
of the range the next step would go nowhere, so the sweep turns back. From home it goes to 5, 10 and on to 35, then
back to 30 and down. On a head that can't turn the range is 0 to 0, so every step is home again and nothing fails.

The home aim is a turn like any other, so everything below holds for it too. Someone sensed while the head goes home
brings Detection, and the aim stops where it reached, with no step after it. A home aim that fails with the driver
knowing where it stopped is Watching's work failing, rested and tried again like any failure, and the retry starts
the sweep from its top, so it aims home again before any step. A head that loses its position is marked down and
brings Fault, where nothing moves the head. When the parts come back, through Boot to Watching, the first move is one
aim home. Recovery's work is `RecoveryReturn`. It holds the view for `RecoveryObserveTime`, 3 seconds
by default, then aims the head back home, pan and tilt at 0 in one aim, the calibrated home. Someone sensed in that time
brings Detection, and the head stays where it was.

Every turn goes through `HeadTurns`, the controller's one way to move the head, both axes in one aim. It holds the
camera's two ranges in force itself, its `Ranges`, as the camera's tools do, since the device keeps its limits whoever
asks: an aim past either one throws
`ArgumentOutOfRangeException` before the camera is taken or asked, and the supervisor holds it as the controller's
own work failing, never the head's. Inside the ranges, it takes the camera through
`CameraWork` with the state's ticket, then asks the camera to aim through `PartCalls`, for the head. So a head whose
driver throws `PartFailedException` is marked down at once, and the lost readiness takes the camera to Fault, as part
16 tells. A driver that fails in any other way, a fault it names for another part among them, fails the turn as the
head's own, `HeadTurnFailedException`, with the
driver's failure inside it, so wherever the failure is read it is known to have come from the head. Only a
cancellation that the state's end or the service's stop asked for passes as it is. A cancellation the driver makes of
its own, such as its own deadline passing, is the head failing, since nothing asked it to stop. The service's own
deadline is different: a turn that runs past `Camera:AimDeadline` marks the head down as `driver_timed_out`, as a
fault the head reports does, and is never a failure of the work. It passes as it is, and the supervisor only stops
the work, as it does for a part's fault, so the readiness the head lost moves the camera to Fault and nothing is
retried or held. Only the driver's call is wrapped, never the wait for the camera. The camera is freed however the
turn ended, once the driver's call has ended or missed its deadline.

A caller and the controller take the camera differently. A caller that finds it busy is refused at once and asks
again, which is Balking. The controller's turn waits instead, through `TakeWhenFreeAsync`, which is Guarded
Suspension. Under the gate of part 14 it checks that its ticket is still current, and takes a free camera. If a
caller's job holds the camera, it calls that job off if it is a borrowed picture, as part 6 tells, finds the wait the
next free will end, lets go of the gate and waits. Woken, it
tries again from the start. A change of state or the service stopping ends the wait as cancelled, and the camera is
then never taken. A short job can win the camera between a free and the controller's next try, so the controller
isn't served first. While the controller's turn runs, a caller's pan is refused, hearing the camera is turning.

The work runs on a token joined to its state's lease and to the service's stop. So a change of state stops a turn
where it reached, and no new turn starts. The controller waits for that work to end before anything of the new state
begins, so two states' work never overlap. A turn refused because the state had already changed, in the moment before
its lease was cancelled, ends the work the same way: `OngoingWork` asks the ticket, as part 14 tells, so that refusal
is the state's end, neither warned of nor queued as a failure.

When the work fails with anything but a cancellation or a part's fault, `OngoingWork` doesn't decide what the failure
means. It gives the failure two names, one for the world and one for the device's own log. What the failure is comes
from `Control/Work/Failures/`, apart from the work itself, and how a word of why is made safe for the log comes from
`Diagnostics/`, which the whole service shares and which depends on nothing in it.

The first is a code, a `WorkFailure` from the contract, which `WorkFailures.Of` picks by where the failure came from.
The head's turn failing is `camera_operation_failed`, and everything else is `controller_work_failed`. It is never
picked by the exception's type, since the same type can come from the driver or from the controller's own code: a
refusal past the camera's reach and a delay too long to wait are both an out-of-range argument. The code is what
leaves the device, as part 12 tells.

The second is a short word of why for the log: the kind of error and its message, never the stack.
`WorkFailures.Cause` says which failure is told: the head's turn failing is told by the driver's own failure inside
it, never by the wrapper, which says nothing of its own. `DiagnosticText` then makes the word, made to be safe in a
log. Every control character, line break, line or paragraph separator and direction control in the message becomes a
space. White space collapses to one space and is trimmed, and the whole is cut to 200 letters on the edge of a whole
character, so an emoji is kept whole or left out whole. So a message can't write a line of its own into the log, or
turn the rest of a line around. A zero-width joiner stays, since it holds an emoji's parts together.

`OngoingWork` logs the failure as a warning, with the state, the code and the clean word, and there is no other path
for the raw text to reach the log. It keeps the code for the controller. Then it queues `WorkFailed`, stamped with its
state's ticket, and the controller reads it like any other input its work made. A failure from a state already
left is dropped. In the state now it keeps the state, by row 21, and `WorkRetries` says how long the work rests: 1
second, then 2, then 4, and 4 after every failure from then on. At the end of its rest the work queues `RetryWork`,
row 22, and runs again from its start, the sweep's dwell included. A change of state during a rest cancels it.

How often it is tried again is `Retries:WorkTriesAgain`, three times unless set, up to six. The failure after the last
of those earns no rest, so with three it is the fourth. The controller then holds the work: it keeps the state and the
code on the register, as part 12 tells, and logs it as an error with how often it failed and the code; the warnings
before it carry the word of why. The camera stays in its state, its readiness unmoved and no part marked down. The next
real change of state forgets the held work before
anything of the new state begins, and the new state's work starts with its failures forgotten.
That's a supervisor, as Erlang's OTP has one: the work reports, and the controller, the one reader, decides.

Fault gives the head no work, but a camera that failed gets a try there. A real camera's module stays down after a
failed still, or one past its deadline, until a still has come back, as
[the drivers' page](Nagwag.Devices.Drivers.md) tells. Every caller
is refused until then, so somebody has to ask for that still. That is `CameraTrials`, in `Camera/Trials/`, a background
service of its own beside the controller. It only asks a camera whose driver is the contract's `IProvesAgain`. The
pretend camera owes no trials, so with it the runner ends at once.

A camera that was stopped over its heat comes back the same way. It is down as `overheated`, or as `heat_unread` when
nobody could tell how warm it was, so the device is in Fault, and once it has rested for ten minutes beside a cool Pi its
driver says that a trial is due. The runner needs to know nothing of heat for that. The still is taken to hear how warm the
camera is, nobody gets the picture, and the log has one line about it, as information. An Eye that was too hot at its start
gets out of Fault by it too. While the camera is stopped its sensors go on noticing, and a call for a picture is refused
at the gate, naming the part and why, such as `camera_module is unavailable, overheated`.

Once the start signal opens it looks every `Retries:CameraLookPeriod`, a second unless set, down to a quarter of one.
Looking faster only finds a due trial sooner: the driver still rests a failed camera between two tries, and only a
trial that is due takes a still. It asks the driver first whether a trial is due, whatever the state.
A program the driver couldn't end counts as the camera in use only when the driver is asked, so the rest after it is
measured outside Fault too. Then it reads the state with its ticket, and only in Fault does it go on.

The trial takes the camera through `TakeWhenFreeAsync` as a picture's job, with Fault's ticket. So it waits for a
caller's job under way, and a picture let in just before it hears that the camera is taking one. It runs through
`PartCalls` within `Camera:CaptureDeadline`, and holds the camera to the call's end. The end of Fault or the service's
stop calls it off.

A trial that ended well, with a photo or without, is followed at once by one refresh of the health, so callers are let in
without waiting for the next. With every part ok, that refresh takes the camera out of Fault, through Boot to Watching.
There the sweep starts, so a good trial can be what sets a head with a motor turning.

A trial that failed, or missed its deadline, has marked the module down, and the runner looks on. A late still keeps its
module at `driver_timed_out` until it ends, since the health check runs over the same fence, as part 12 tells. Only a
trial that broke with no part at fault writes a line of its own, `TrialBroke`, a warning with the failure's clean word. It
is written once, and again only after a trial's photo has come back, so a camera whose trials break for days doesn't fill
the log. A trial that ended well without a photo, such as beside another camera program, doesn't count as one that came
back, which `TakeTrialAsync` answers.

A look can break too, such as at the question itself or at the refresh after a good trial. Then nothing but the stop
ends the looking, since a runner that died would leave a failed camera down until a restart. The first look that breaks
writes one warning, `LookBroke`, and the next ones write nothing. Once a look has ended well, a new streak is told again.

The runner never holds up the controller, whose queue it has nothing to do with. While a trial hangs, an alert the board
asks for is still kept, and the sensors are still read. A picture asked for meanwhile is refused at the gate, naming
`camera_module`. And a trial leaves nothing behind: the runner has no frame store, no lights and no event to touch.

*Decided in:* [decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md) and
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md).

### 18. The gate: a tool only in a state that allows it

A camera that's sweeping its room shouldn't be turned away by a caller, and one that has only just started shouldn't
take pictures for anyone. So every tool call meets the gate before it reaches its tool. The gate, `ToolGate`, is the
call filter the builder hands the service's MCP server, so it runs in front of every tool there is, and a tool added
later can't skip it.

The gate first reads the call's name as one of the device's tools, the contract's `DeviceTool`, by the exact name the
tool is served under, letter for letter. A name that isn't one is refused there and then: "camera_fly isn't a tool of
this device, so nothing was asked." So is a name only like a tool's, such as `CameraSetPan`, `CAMERA_SET_PAN` or the
name with spaces around it, so no other spelling can get a tool's permission. Then it reads the camera's
ticket, once. Part 14 tells how a ticket is made: it holds the state's generation, its lease and, since the gate needs
it, the state itself, all copied together under `CameraStates`' lock. So the state the gate checks and the ticket the
tool carries can't come from two different moments.

Before it decides anything, the gate reads what the call does: its action, a `DeviceAction`. `ToolActions` finds it
from the tool and its arguments. Most tools do one thing, so the name says it all, and the action is that one thing;
the arguments are left to the tool, which checks them against its schema. The lights' tool, `infrared_set_illumination`,
does two, on and off, so its action is read from its arguments before anything is decided: exactly one argument, named
exactly `output`, holding a JSON string that is exactly `on` or `off`. Any other shape, spelling, case or kind of value,
or no argument at all, is refused before the SDK's own binder reads it, `isError`, saying the arguments don't match
the input schema exactly, so nothing was asked, and to call again with each value as the schema lists it. So
permission is never given to a tool's name alone, only to the action the call asks for.

The lights' tool then checks that the output it was given is the action its call was let in for, a check that the two
agree, never a second decision. Only a defect can make them differ, or leave a call let in with no action at all, so
either throws, each in its own words, and the gate logs it at Warning and answers its fixed failure, as for any other
defect. An *on* is joined to its state's lease, so one still waiting for the lights' turn when its state ends is cut off
and the caller is told to ask again. An *off* runs on the caller's token alone, whatever the state does meanwhile, and
one whose lights fail is answered as the lights' failure, never "ask again". A switch that succeeds answers the output
the lights now have, such as "The infrared lights are on now." The tool's description says what the model needs: the
lights light the scene for the camera alone, people can barely see them so they warn no one, an *off* is allowed at any
time and an *on* only while the camera is verifying an event with the lights ok. It also says the camera switches the
lights on itself when the scene is too dark, so a picture needs no call first. The tool's title is
`infrared.set_illumination`. Its hints say it changes the world outside, destroys nothing, gives the same result asked
twice, and reaches beyond the device.

The gate asks `CallPermissions` whether that state allows that action. Its answers are the table of [decision record
0017](../adr/0017-the-camera-keeps-its-own-operating-state.md), a row for each action. A pan and a tilt are allowed in
Detection, Tracking and Alert. A picture is allowed in every state but Boot and Watching, and in Watching too under the
bench's switch below. A presence reading is allowed in every state but Boot and Tracking. The thermal reading is allowed
in Watching, Verification, Tracking, Interaction, Alert and Fault, and the speaker only in Interaction and Alert. The
lights' *on* is allowed only in Verification. A cell the table leaves empty is refused. `CallPermissions` also keeps a
list of actions let in whatever the state and whatever their parts, for an action such as a stop. The camera's list
holds one, the lights' *off*, since it can only darken. So in Boot nothing is let in but that.

On the bench a person often wants a picture of a quiet room, where the camera is watching and the table refuses it. One
switch opens that single cell, and it is on unless somebody writes otherwise, so an agent that looks into a movement can
take a second photo once the camera is watching again. While it is on, a caller, the AI too, may take a picture in
Watching. A pan, a tilt,
speech and the lights' *on* stay refused there, and so does a picture in Boot. The camera keeps watching meanwhile:
somebody noticed takes it to Detection as always, a picture still running is stopped, and its caller is told to ask
again. A picture that fails takes the camera to Fault, as in any other state. The switch is
`Bench:PicturesInWatching` in the device's settings, so whoever starts the service or writes its settings files can set
it. No tool and no caller can, and the tool list is the same whether it is on or off.

It has a cost. A camera slowed by heat gives all callers together one photo a minute while nothing moves, and rests ten
seconds after each photo. So a photo taken while the Eye watches can hold up the next movement's photo by up to ten
seconds. A program that keeps asking after a movement can take that photo's turn. The movement is still noticed.

`PictureSwitch` decides whether it is on, once, as the service is built, so a setting that changes while the service
runs changes nothing. It is on when the setting says `true`, as it does by default, or isn't there at all, and only
beside the pretend event flow and with no real motor.
Any driver in the drivers' project that answers for the head counts as a real motor, so a new one there keeps the switch
off without being named. A driver that lives anywhere else counts as pretend. The real camera's driver answers for no
head, so it never keeps the switch off. A motor that is wired up with no driver fitted
can't be seen from here, and the service never turns it. In every other case the switch is off, and its state, the
contract's `SwitchState`, says why. A setting that is neither true nor false, or is empty, is off as unreadable, and the
service still starts. So it is with one value, such as `"Bench": "false"`, a `null`, or an empty `{}` or `[]` where the
whole `Bench` section belongs, in any file, even when another file says `true`. A list with something in it there stops
the start, as a key the section hasn't does. When the switch is on, `CallGates`, which puts both gates
in front of the MCP server, gives the tool gate a copy of the camera's permissions, `WithPicturesInWatching()`, with
that one cell open, and nothing else in the service asks for one. The table itself never changes, and the gate stays
the one place that decides. It is on by default wherever the event flow is pretend and no real motor is fitted, on the
Pi's bench or not, and only a setting of `false`, which Louis alone gives, turns it off.

So the service says how the switch stands, in two places, and both go by the same `PictureSwitch` as the gate. The
health at `nagwag://health` always says it: `off`, `on`, `off_with_a_motor`, `off_beside_this_flow` or `off_unreadable`.
The start's log warns of it once, before any driver is qualified: "Bench:PicturesInWatching is on: any caller, the AI
too, may take a picture while the camera watches, until it is turned off and the service restarted." A switch that is
set on but opens nothing, or that can't be read, gets a warning too, with the reason, so nobody looks for a picture
that never comes. That includes an Eye with a real motor or a real event flow left at its defaults. A switch that is
simply off isn't mentioned in the log. The tool list never tells of it, so what a
caller may do still shows only in the gate's answer and in the health.

A call the state doesn't allow is answered by the gate itself, marked `isError`, with words that name the tool and
the state, and its tool never runs. So a caller's pan while the camera sweeps in Watching is refused, and the sweep
carries on where it was.

A call the state allows then meets its parts. `ActionNeeds` says what each action needs: a picture needs the camera
module and the frame store, a pan or a tilt the head's position, presence the radar or the heat sensor, the thermal
reading the thermal sensor, the speaker the speaker, and the lights' *on* the lights. The *off* needs nothing, so the
driver alone answers it, whatever the lights' health. Each need is a `CapabilityRule`, met by any one of its parts, so
presence is one rule with two parts and a picture is two rules of one part each. For each need, the gate asks the health
register of part 12 whether it's met, and the register alone decides. A need is met only by a part that does its job, in
every state: one the register holds as ok, or the camera's module while it is only degraded. So an ordinary photo asked
of a degraded camera is let in, and the camera itself answers it. Any other part that is degraded fails the need, and
unavailable, not checked yet, not fitted and not monitored fail it for every part. When a need isn't met, the register
hands back each of its parts as it holds them, and the gate refuses the call in those words: "thermal_get_hotspots needs
a part that isn't ok, so nothing was asked: thermal_sensor is unavailable, no_response." So with the radar down and the
heat sensor fine, presence still runs. With both down it's refused, naming each sensor with its own reason.

Deciding is the gate's own work, so a failure while it reads the state or asks the register leaves as its own one
fixed failure, the same one a tool's failure leaves as below, and never as the SDK's words or the failure's. The gate
logs it at Warning, cleaned: "Deciding whether thermal_get_hotspots may run failed, so the call was answered as
failed", then the cleaned error. No tool is reached.

A call its state and its parts allow is let in: the gate puts the ticket and the action it let in in the call's own
request context, through `AdmittedCall`, and hands the call on. The SDK shares that context's items between a
request's filters and its handler, so what the gate puts there goes with this one call and no other.
The gate keeps the action itself too, for when the
call is settled, and never reads it back from the call, since a filter can clear what the call carries.

Every tool then looks for that ticket before anything else. The camera's tools and the speaker's take their turn
under it, as part 14 tells, so a call let in just before the state changed is refused as stale at its take, and the
camera isn't asked. A call that reaches a tool with no ticket can only come from a defect of our own, such as a filter
after the gate clearing what the call carries, so no tool answers it as a refusal: every tool takes its ticket
through `AdmittedCall.TicketFor`, which throws "A call of camera_set_pan reached the tool with no ticket from the
gate, so nothing was asked." for the gate to log at Warning and answer with its fixed failure, as the next paragraphs
tell. That's the Gatekeeper pattern, one place deciding what may pass, with every tool failing closed behind it.

The gate also stands behind every call it let in, because the MCP SDK would log whatever a tool threw at Error, the
exception whole, with its message, its inner exceptions and its stack. A driver's words can hold a path, a key's name
or anything else. So when a tool throws, the gate catches it and decides what leaves, in a fixed order.

First, the caller's own token. A caller who gave up gets a cancellation of the gate's own, on that caller's token,
and nothing of the tool's. That fresh cancellation is the one the SDK knows as the caller's, and it holds no inner
exception and no driver's words. This comes first, so when the caller gave up and the state changed too, the caller's
cancellation wins.

Next, whether the tool began. Every tool takes its ticket first, through `AdmittedCall.TicketFor`, and that
marks the call as begun before it looks for the ticket, so a tool that found none still began. The SDK reads a
call's arguments inside the gate's filter, before the tool's own code runs. So a failure before the mark is the
call's, whatever the exception's type: a caller's angle of 1.5 and a broken reading inside a tool can both throw
an argument exception, and only when it was thrown can tell them apart. An `McpProtocolException` the SDK threw
before the tool began, such as "Unknown tool", is thrown on as it was, so the SDK answers it as a protocol error.
Any other failure before it gets the gate's own answer, marked `isError`, by the tool's registered name: "The
arguments for camera_set_pan couldn't be read against its input schema; check each one and call again." The gate
logs one line at Information, the SDK's exception cleaned by `DiagnosticText` and never handed over whole:
"camera_set_pan's arguments couldn't be read, and its caller was told to check them", then the cleaned error. No
lease reaches a call before its tool began, so a change of state can't be why it failed, and the lease isn't read.

Next, the lease of the ticket the call was let in under, for an action bound to its state. `CallPermissions` says
which actions are: for the camera, every action but the lights' *off*, which belongs to no state and is never stale.
When the camera left the state of a bound action while the caller still waits, the work was cut off on purpose, as
part 14 tells. The gate asks the ticket whether the failure ended its state, so a tool refused by a turn in the moment
before the old lease is cancelled, a cancellation on that lease, counts as cut off too.

A state that ended doesn't settle it alone, since the call's own part may be what ended it: a camera module that fails
under a picture brings Fault, and Fault ends the state the picture was let in under. "Ask again" would be bad advice
then, because the gate would only refuse the next call. So once the state has ended the gate asks the register whether
the parts the action needs still do their job, the same needs it checked at the door. When they do, the state alone cut
the call off. That's no failure of the device, so the gate answers the call itself, marked `isError`: "The camera's state
changed while this call ran; ask again." It logs one line at Information, naming the tool and the state it was let in
under, read from that ticket, never the state now: "camera_set_pan was cut off as the camera left Detection, and its
caller was told to ask again." No exception is handed to the log or to the SDK. When a need isn't met, the call takes
the path below and is answered as failed. One presence sensor down is still "ask again", since the other can answer,
and so is a part the action doesn't need.

The order of the two questions is what makes the answer sure. A part's fault is written in the register before the
state it brings can end the lease, so whoever sees the lease ended by that fault, and asks the register after it, finds
the part down, whichever thread was first. Asked the other way round, a part that went down between the two questions
would be missed.

That "ask again" carries a code beside its words, `state_changed`, in the answer's `_meta`, so a program can ask again
without reading the sentence. [The contract](Nagwag.Devices.Contract.md) has its form. The camera's take, which refuses a
picture or a turn let in just before the state changed, gives the same code. A call the gate refuses because the state
doesn't allow its action has a code too, `state_refused`. With it, whoever listens to the Eye's sensors knows that the
Eye is there and won't be read now, which is something else than silence. Speech refused that way has it as well, since
nothing was said. Two more go with the camera: `camera_busy` when it does another job, starts or closes, and `too_soon`
when it takes fewer pictures for now, with the seconds left as a whole number beside it. No other refusal has a code: not
a part that isn't ok, not a camera that takes no pictures until it is cool, not an angle past its limit.

A code only says why. It lets nobody in and keeps nobody out. The device never does anything twice by itself, and
whether to ask again is for whoever reads it. Speech that was cut off never carries `state_changed`, even when its
speaker breaks as the state ends and the gate answers for it, because some of the sentence was already heard. Every
refusal of the gate and the camera's tools is made by `RefusedAnswer`, which has to be told the code or that there is
none.

An action that isn't bound, failing after the state changed, failed on its own, so it takes the path below too. An
utterance cut off by its state never reaches this far: the speaker's tool answers that cut-off in its own words, as
part 11 tells. A speaker whose part goes down does reach it, and is answered as failed, never "ask again".

Anything else, once the tool began, is a failure, a driver's own cancellation with neither token cancelled too. The
gate logs it at Warning in the device's own words. A part's failure is logged by its code alone:
"thermal_get_hotspots failed with its part's fault, no_response." A missed deadline is logged the same way, as
`driver_timed_out`, and so is a call that only ended in a cancellation because its part went down: that one names no
part itself, so the gate writes the reasons of the parts that are down, each once. Any other is logged cleaned by
`DiagnosticText`, its type and message on one line of at most 200 characters, and never as an exception object. Then
the gate throws `ToolFailedException`, an `McpException` with one fixed message and no inner exception. The SDK shows an
`McpException`'s message to the caller, so the caller reads "An error occurred invoking 'camera_set_pan': The device
failed this call. Diagnostic details are recorded in the device log." The SDK's own Error line then holds only that
wrapper, never the driver's exception.

A read of a resource never passes the call filter, so a second gate stands in front of every `resources/read`. The read
gate, `ReadGate`, is the read filter the builder hands the same server. By the time it runs, the SDK has already matched
the address to the resource that serves it. When nothing serves the address, the gate lets the read go on, and the SDK
answers it exactly as it would with no gate there. The gate logs nothing of its own; the SDK writes its usual two lines
for any read that fails, an Error saying the read threw and a Warning that the request handler failed.

Otherwise the gate finds the matched resource by its exact contract name, one of `DeviceResource`'s, and asks that
resource's rule, by the camera's state now. It matches the name as the tool gate matches a tool's: the same case,
with no alias, so a resource served as `Health` or `CameraFrame` has no rule and is refused. A picture,
`camera_frame`, is read in every state, Boot and Fault too: its capture was let in, and the state since doesn't
take its link back. So a picture taken in Recovery is read there, read the same once the camera is back in
Watching, and its stamp still says Recovery. The device's health, `health`, is read in every state too: Fault is
where it matters most, since it says which part took the camera there and why. The lights' reading, `infrared`, is
read in every state as well, latched or not, since it only reports what the driver last trusted. A watch's photos,
`camera_watch_photos`, are the one resource the state can refuse: they are read only where `camera_watch` may be asked
for. The reader then hears the same not-found as for any unknown address, and the log names the state. Such a read may
wait for the answer before it to be gone, so the gate asks the state again once the photos are read, and refuses them the
same way when the state has ended meanwhile.

A read the gate let through can still fail, as the lights' reading does when it is stale. The gate settles that
failure as the tool gate settles a call's. The SDK's own answers, its not-found among them, leave as they were thrown.
A read its caller cancelled ends as that caller's cancellation, with nothing logged by the gate. Anything else the
gate logs at Warning in the device's own words: a part's failure by its code alone, "nagwag://infrared failed with its
part's fault, no_response.", and any other cleaned by `DiagnosticText`, never as an exception object. Then it throws
`ReadFailedException`, an `McpException` with one fixed message and no inner exception, so the reader hears that the
device failed this read and that the details are in the device's log, with the JSON-RPC code for an internal error.
The SDK's two lines then hold only that wrapper, never what the resource threw. The part calls have already marked
the part down, so the register keeps its one line.

A resource the service serves under a name the gate has no rule for is never read. The reader hears the same
not-found an address nothing serves gets, "Unknown resource URI: '…'", from `ResourceNotFound`. The service logs a
warning naming the address: "nagwag://probe/secret is served, but the read gate has no rule for it, so it was
answered as not found." So an unknown resource is refused by default, and a new one is read only once it has its
own rule. The gate knows a resource only by its name, never by its type, so it needs nothing from the folders of
the resources it guards.

*Decided in:* [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md) and
[decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 19. A watch: a permission that runs out, and photos kept for a moment

A program on another computer can ask for a watch: a photo every half second for as long as somebody is there. Two parts
hold its rules, and the rest of this part tells what puts them to work. As shipped none of it is on.

The first is `WatchLease`, the rule for how long a program on another computer may keep the camera open. It works as a
lease: a permission that ends by itself. The program asks again and again with `Renew`, and 10 seconds after it last
asked the watch is over. So a program that dies never leaves the camera open. There is no way to stop a watch early,
since all programs share the one lease and one of them could close the camera on another.

Asking never opens the camera. `Renew` only notes that somebody asked, and answers what the Eye's last look gave. The
Eye itself looks, with `Look`, and hands it what holds at that moment. Only that look ever changes the answer to open, so
a program that asks in the middle of a heat stop can't open the camera by it. The first answer to a new watch may
therefore still say `not_renewed`.

Asking isn't enough either. The camera may open only when the Eye's own sensors noticed something in the last 10
seconds, and an open watch ends some time after the last of them, however often somebody asks. `Read` takes each reading of the sensors, with only the halves that count. A sensor that is broken or can't be counted gives no sign,
and it never means that nobody is there: when the radar's word doesn't count, the answer is `sensors_not_counted`, not
`no_sign`. The heat sensor's quiet alone gives the same answer.

How long it goes on depends on who noticed, which `WatchSigns` keeps. Both sensors within 10 seconds of each other give
five minutes, and each time they do it again the five minutes begin again. Either sensor alone is enough to open the
camera too, and nothing waits for the other. But one sensor that says yes for hours may be a loose wire, so alone it
gets one minute for each new movement. For the radar a new movement is a yes that follows a no. For the heat sensor it is
a rise of its own line, which [its driver counts](Nagwag.Devices.Drivers.md), since the driver holds a yes for two
seconds and may join several movements into one. So somebody who keeps moving has a new minute with each rise, though
the sensor says yes all the while. A wire that is stuck on yes has its one minute and no more, and the answer after it
is `one_sensor_alone`.

A radar whose word doesn't count for a while is no radar that says no: what it said last still holds. What the heat
sensor counted while its word didn't count is taken up once it counts again, but only while it still says yes. And at
the start of the service nobody has seen either of them quiet yet, so a yes that is already there is no movement.

A wire that comes and goes looks like one movement after another. So `TimeAlone` counts how long the camera was open by
one sensor alone, one count for both sensors together, and no hour may have more than fifteen minutes of it. The time is
gone for an hour and comes back about a minute at a time. Time that both sensors together allow isn't counted, nor is
that of a slowed camera, which has no fast photos. When it is used up, a new movement hears `one_sensor_used_up`, so a
program can say that there was a movement and why it has no fast photos. Both together still open the camera then. The
count is kept in memory, so a service that starts again begins with a fresh one.

The heat and the Eye's state come first, and `WatchConditions` holds both. A camera stopped by its heat is `stopped`
whatever else is true, and so is one nobody can tell the heat of. One slowed by its heat is `slowed`, and only a camera
that is `open` may be kept open. When it is held back because a thermometer can't be read, the reason is `heat_unread` and
never `heat`. To open again after a stop, a refusal by the Eye's state or a slowing, the watch needs a fresh sign. Every
answer says since when it holds, by the Eye's time of day. That clock can be set meanwhile, so `SinceUtc` is no way to
count how long something lasted.

The second part is `KeptPictures`, a bounded queue in memory. It draws its own `StartName`, and each photo gets the next
number of it as it comes in. A photo is given to a reader only once its strip is on it. One worker takes the photos in
turn with `TryTakeForStrip` and hands each back with `FinishStrip`, or says with `NoteStripFailed` that it couldn't. When
the photos pass 12 MiB together, the oldest goes. A photo also goes by a timer, with nobody asking, once it is as old as
`Photos:MaxAge` lets any photo get, and after ten minutes at the latest, whatever that setting says.

A read ends before the first photo that has no strip yet, so a reader never steps over one. That is why a photo may not
wait long for its strip. At most four wait, beside the one being drawn. When a fifth comes, the one that waited longest
goes, told as `strips_behind`, so strips that are a little slower than the camera cost some photos and not all of them. A
photo with no strip 15 seconds after it came goes as `strip_failed`, by the timer, whether a worker has it or not.

`FrameStrip` draws one photo at a time, and a caller's single photo goes before a watch's. A caller waits for the turn
inside the two seconds its strip may take, as long as 0.75 s stay for its own drawing, and a turn that comes free goes
straight to whoever waits. A watch's photo never waits there: when the turn is taken it comes back at once, without a
strip and with `WasTurnTaken` set. For the queue that is no failure: the photo waits again, and keeps the time it came.
The worker must pause before it takes the next, or it would spin until the turn is free. A drawn photo that isn't the one
with that number, by the moment it was taken, is told as `strip_failed` and never given.

A reader asks for all after the number it had last, and gets at most four, with the numbers in between that have no
photo and why. Reading removes nothing, so an answer that got lost is asked for again. A photo that was due and never
taken gets a number as well, by `NoteMissing`, so each loss is counted. At most a hundred separate gaps are kept with
their reasons. Past that the oldest ones that touch are told together as `reason_forgotten`, and the count stays exact.
Gaps with a photo between them can't be told together, so there can be more of them until those photos go. The count ends
with the start: photos nobody had read when the service starts again are lost, and nothing counts them.

It follows the rules of `FrameStore`, the store behind a picture's address, where they fit, and differs in four ways.
Its room is 12 MiB and not 16, it has no limit on how many photos, no photo with settings of its own goes first, and it
tells a photo's age by the steady clock, not the time of day. Its limits are in code, in `KeptLimits`, and the one
a setting can change is the age, which `Photos:MaxAge` can only make shorter.

`WatchLoop` puts the two to work. Twice a second, and at once when the Eye's state changes, it asks the lease what the
watch may have now, and sees that the camera follows. While the answer is `open` it tells `WatchedCamera`, the one owner
of the open camera, until when the camera is wanted: `HeldUntil`, ten seconds after somebody last asked, or the end of the
time its signs give if that is sooner. The camera closes at that moment by itself, and after 5 seconds with no word from
the loop as well. So a loop that freezes never makes a watch longer. An opening that takes a while follows the newest such moment
too: it goes on while somebody asks, is called off once nobody has for ten seconds, and never takes longer than
`CameraFeed:OpeningDeadline`. With any other answer the camera is let go, and one that was let go is never told to hold on
again, even if it didn't hear. After an opening that failed, the next try waits 10 seconds. Whatever breaks in a look, the
log and the clock too, stays in that look: the camera is let go, and the next look comes half a second later.

With `CameraFeed:AlwaysOn` on, the camera stays open between watches too. `AlwaysOnCamera` gives the loop a hold of 5
seconds at every look, so a loop that freezes still lets the camera close. The lease decides as before, but now only about
the photos: with no sign, with nobody asking or in a state that allows no photos, the camera stays open and nothing is
kept. So a watch has no opening to wait for, and a caller's usual photo is the open camera's next one. Heat comes first.
The camera closes as soon as it is too warm, and for 30 minutes after the heat last held it back it opens on a sign
alone, as with the setting off. While its warmth can't be read it isn't held either. A photo that asks for its own focus,
zoom or light needs the camera to itself, so it is refused as busy for as long as the camera stays open.

The signs reach the lease from `PresenceSampler`, which hands `WatchSenses` each reading with only the halves that count,
how many movements the heat sensor has counted and the number of the visit. `EyeConditions` says the rest: how warm the
camera is, from its driver, and whether the state lets a photo be asked for, from the gate's own table. A pretend camera has no thermometer, so its health says it.

`HeldPhotos` picks the photos. It keeps one every half second, however fast the camera is, and tells each one that was
due and didn't come as missing. A photo that came too early to be the next one is passed over, and takes the place of the
next one when that doesn't come. Until the first photo that is for `camera_opening`. A camera that fails is always told
as `camera_failed`, as at least one photo even when the watch ends before one was due. A watch that ends as it should,
less than 1.5 seconds after its newest photo, misses none: nobody can tell whether another would have come. After a
longer silence the photos that were due are told as `camera_failed`. A photo taken after the watch's own end is dropped,
since the camera may still be open then, and one taken before it that only had to wait is kept. While the camera is `slowed`
there is no open camera at all: `SlowedPhotos` asks for single ones, by the same turn and the same pace as any caller,
so a caller may be told to come back later because of it. `WatchPhotos` puts either kind in the queue with its heat and
its movement, and keeps none once the state allows none.

`StripWorker` draws the strips, one after another, beside the camera. When another photo has the turn it waits a tenth of a
second and tries again. A program's first drawings take several times as long as its later ones, since .NET compiles the
code as it is first used. So before it draws a real one the worker has `StripWarmUp` draw under a picture that
`MadeUpPhoto` makes, of the camera's own size and showing only noise. It stops when a drawing is hardly faster than the one
before, at the fifth, after 10 seconds, or when a real photo waits. Nobody can get such a picture: it goes to a painter of
its own, whose answer is thrown away. When it fails, one line in the log says so. How long each strip of a watch took, how
many got one and how many were lost for want of one is a line at Debug, which shows once `Logging:LogLevel` lets the
worker's own lines through.

A program has two ways in. The tool `camera_watch` takes nothing, renews the lease and gives the contract's `WatchReply`.
The photos are the resource `camera_watch_photos`, at `nagwag://camera/<device>/watch`, or with `/<start>/<place>` behind it
for the ones after that number. An answer begins with a `KeptGroupReply` as JSON, and then comes one JPEG for each photo,
in the same order. `KeptGroupResource` puts at most 4 MiB of photos in one answer, and always at least one photo. Both are
let in only where the state lets a photo be asked for, so with the camera in Watching both need the bench's picture switch.
Each photo's facts say how old it is as the answer is made, by the steady clock. So the waiting for its strip counts, and
a reader never takes an old photo for a new one.

Only one such answer exists at a time, from when it is written out until the last of it is sent. Otherwise a few readers
who ask and then don't take their answers would fill the Pi's memory. `AnswerTurn` sees to it. It goes around every web
call, so it knows when an answer is really gone or its reader is. Whoever asks meanwhile waits two seconds at most and is
then told that the device is still sending to somebody, and to ask again in a moment. A reader who takes longer than 30
seconds over one answer has the connection cut, so nobody can keep the others out by being slow.

All of it is there only with `CameraFeed:FastPhotos` on. Off, as shipped, the service makes none of these parts and lists
neither the tool nor the resource. On, the start says so in one line. It is refused without `CameraFeed:KeepOpen`. With the
real camera it is also refused unless the presence sensors are the Eye's own real ones, by `MovementPhotoValidator`, since
only what they notice may open that camera. A camera the service doesn't know is refused by `FastPhotosValidator`. The
event flow must still be the pretend one, as beside any real part. A watch has run on the real camera since 1 January
2027, in a heat test of ten minutes and for the chat. A camera that stays on has run on the pretend one only.

Quiet mode and a person's yes to photos are kept on the main computer. The Eye knows neither, and to it both look the same:
nobody asks any more. Closing then begins ten seconds after the last time somebody asked, at the latest, and the camera's
program may take up to 5 seconds more to end. The photos already taken stay readable until they are too old. The Eye also
can't tell one program from another, so any program that calls `camera_watch` keeps the watch going for all of them.

The 12 MiB hold the photos alone. The memory for drawing a strip and for the one answer on its way out comes on top.

*Decided in:* [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md) and
[decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md), and by the rule of
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) that a device's limits live in its own code.
Record 0004 lets a watch keep the camera open by such a permission, and record 0016 lets the Eye keep its photos on their
way to the PC. That one sensor's word alone does so only within limits in the code is approved by Louis on 26 December
2026, not in the record yet.

## Structure

This is the place to look things up. Older write-ups call `DeviceHost` by its earlier name, `DeviceService`.

![Nagwag.Devices.Service, its types: the program, the camera's composition, which makes the lights' driver from the lights' inputs the builder gives it, and the real camera's and presence drivers from theirs, the builder with the fitted parts and the service it builds, the start signal the service opens, the gate reads and the controller waits for, the service's own settings, which the builder checks before it builds, the loopback guard they ask, the camera's options and the device's, each with its validator, the camera's tools with what takes their pictures, its work, its job and why it is busy, the sensors' tools with the two sensors and the thermal reading, the speaker's tool with its limits, its turn and the speaker, the frame store with each picture's stamp, the address and the frame resource, and the message enums, and the call gates the builder uses, which ask the picture switch and make the tool gate, which asks the call permissions, answers in the gate's words and lets a call in through the admitted call with the ticket it carries, and settles a call that throws, logging in its own words and making the one fixed failure, which every tool reads, and the read gate, which lets a picture be read in every state and answers anything else with the SDK's own not-found](diagrams/Nagwag.Devices.Service-classes.svg)

| File | What it is |
|---|---|
| `Program.cs` | Hands `CameraComposition` the pretend event flow, and has `DeviceRun` build what comes back and run it to its end, adding nothing |
| `Hosting/Logging/UnfailingWriter.cs` | A writer round another output that swallows a failed write or flush, and passes each text on in one piece; `WrapTheConsole()` puts one round the program's output and one round its errors, so .NET's logger never hears of a failed write and never gives up its queue |
| `Hosting/DeviceRun.cs` | Wraps the console first, then builds the device and runs it to its end; a build that is refused or a run that fails is written to the error output within 2 seconds, after the device's own stop and the letting go, and ends the program with code 1 |
| `Hosting/CameraComposition.cs` | `Compose(args, flow)`: the camera's service put together once, its profile, which the head's setting picks, and the pretend thermal sensor and speaker given to `DeviceHostBuilder`, the lights' `InfraredLightsDriver` over `PretendLightsHardware` made by the factory `WithInfraredLights` takes, the board's flow it is handed, and the camera and the presence driver `Composition:Camera` and `Composition:Presence` choose, read once from the builder's own settings: the pretend twin given as it is, the camera the one without motors when `Composition:Head` is `None`, or the real `CameraDriver`, with a watch over a `CameraHeat` of its own, or `PresenceSensorDriver` through the factory `WithCamera` or `WithPresenceSensor` takes; and the parts those choices leave pretend, eight, six or four, and one fewer with no head, as a `FittedComposition` given to `WithComposition`, never the frame store; the program and the failing host both build from it; and, internal, `Compose(args, flow, lightsHardware)`, the same over the hardware a test gives |
| `Hosting/Composition/FittedComposition.cs` | How a device was put together: `PretendParts`, the parts it runs as pretend, each once in the order `DevicePart` names them, a part that isn't one of the contract's refused |
| `Hosting/Composition/DriverSource.cs` | Whether a part runs on its pretend twin, `Pretend` (wire `pretend`), the default, or its real driver, `Real` (wire `real`), read from a setting by the framework's `SettingChoiceConverter`, so a number or an unknown word is refused |
| `Hosting/Composition/HeadSource.cs` | What the camera sits on: a pretend head that turns, `Pretend` (wire `pretend`), the default, or `None` (wire `none`), an Eye without motors |
| `Hosting/Composition/CompositionOptions.cs` | The `Composition` section, one `DriverSource` for each driver, today `Camera` and `Presence`, and `Head`, a `HeadSource`; `ToProfile()`, the kind of device those choices make; `From(configuration)` binds it strictly, so an unknown word or a blank one stops the composition, naming the key, as does the real camera with a pretend head, asked for or left out, and so does a null, a key nothing takes, a value nothing can read or one value where a group belongs in any section `OwnSettings` holds |
| `Hosting/Composition/DeviceWebHost.cs` | `CreateBuilder(args)`, .NET's web host builder with its settings files read once and never followed: .NET's own switch for that goes in as the last argument, so no argument or variable undoes it, and a last argument that has no value is left out first, as .NET itself would |
| `Hosting/Composition/OwnSettings.cs` | `Sections`, the seventeen sections of the service's own, each with the options type it fills, where a null, a key nothing takes, a value nothing can read or one value where a group belongs stops the start, the bench's left out since a switch nobody can read is off; `Check(configuration)`, which the builder asks before it builds anything and which refuses a setting that would give the service an address, then those, then a log queue that is no number or has no room for a line, and then a blank `CameraStill:Mounting`; and `RefuseNullsAndUnknowns(configuration)`, those alone, which the composition asks before it reads its choices; each refusal names the key and never the value |
| `Hosting/DeviceHostBuilder.cs` | `Create` with the profile, or, internal, with the profile the settings' own choices make, which it hands back, `WithCamera`, given a camera as it is or a factory given a `CameraInputs`, `WithPresenceSensor`, given a sensor as it is or a factory given a `PresenceInputs` over the lines and port the wiring settings name, `WithThermalSensor`, `WithSpeaker`, `WithInfraredLights` with its factory, given a `LightsInputs`, `Build`, and `WithWebHost`, `WithHistoryWriter`, `WithCameraHardware`, `WithPresenceLines` and `WithRadarPort` for the tests alone, the program's own being the `RpicamCameraHardware` `FittedCamera` makes, `GpioLines.Create` and a `SerialRadarPort`, and `WithComposition`, internal, which holds the composition and never puts it in the container, and `Configuration`, internal, the settings the service will run with, for the tests: each `With` hands its part to `FittedParts`; then a part or a capability the profile needs and wasn't given refused, a camera given no event flow, and any real driver, made or given as it is, beside any flow but `PretendEventFlow`, the web host changes, then the setting check, `OwnSettings.Check`, Kestrel given no settings to read, the two loopback addresses on the port `Connection:Port` gives, the device's id as a checked option, MCP, a hosted part's failure stopping the service, a full log dropping its lines, the camera's state, the presence lines by a factory, made only when a real presence driver asks, the fitted parts registered with the composition's pretend parts, or none, both gates by `CallGates`, then the host filter's three names, `StartupGate` first and `OriginGuard` in front of `/mcp` |
| `Hosting/FittedParts.cs` | The parts fitted to a device of one profile, whose `CameraParts` say what its camera answers for, read from `Fittings`, the one list of each driver given with its parts, which the health's sources are read from too; each `Fit` keeping its driver, and the camera, the presence sensor and the lights kept with the driver's own type beside a `ServiceDescriptor`, its instance form for one given as it is, which the container never lets go, and its factory form for one the container makes and lets go; `FitEventFlow`, `CameraLacksEventFlow`, `FlowIsPretend`, `HasARealMotor`, whether any real driver given answers for the head, by `TurnsAHead(driver, parts)`, `TryFindRealPartsBesideAnotherFlow`, which names the parts of every driver whose type is from the drivers' project, the `InfraredLightsDriver` alone let off, on any flow but `PretendEventFlow`, and `Register`: for a camera `FittedCamera`, and for the sensors `FittedSensors`; for a speaker `FittedSpeaker`; and the health register with each driver given paired with its parts, the frame store among them, and the register's own logger, the part calls, handed the camera when it is an `IProvesAgain`, and the health's resource, made by a factory with the pretend parts `Register` is given and the `PictureSwitch`'s state, each resource put in the server's list by `AddResource`; for the lights `FittedLights`, with their settings, the `ProtectionLog`, the driver the factory makes, their turn and their tool; and the start's qualification of every driver given that is an `IQualifies`, with its checked deadline, the lights' inhibit, and, through `StoppingIn`, every driver given that is an `IStops` handed to the orderly stop |
| `Hosting/DeviceHost.cs` | Starts the service, reads back the addresses it listens on, and if they're loopback only logs its pretend parts at Information when its builder was given a composition, says that a device without motors offers no turning, warns of the bench's picture switch when it is on, is set on but opens nothing, or can't be read, each way by its own message from `WarningOf(state)`, warns when a caller's photos are set to look for focus, or that the setting does nothing beside a camera that can be kept open, names the settings that aren't at their default at Information, then qualifies its drivers, its token tied to the program's stop, and then opens the startup gate, its run listening for a closed window through `ClosedWindow` and ending with `OrderlyStop` after the host's stop, failed or not, and then throwing the host's failure and the stop's; otherwise asserts the lights' inhibit, then stops it, whether or not its caller still waits, a failing inhibit or stop beneath the refusal |
| `Hosting/Qualification/` | `StartupQualification`, every `QualifyingDriver` side by side through `PartCalls` within its deadline on the device's clock, one that misses it cancelled and kept until its attempt ends, logged once abandoned and once ended, with `AbandonedEndedAsync`; one that misses it or breaks left out, a camera that is an `IProvesAgain` told and marked down until a trial, the presence sensors marked down until they read well, any other driver's parts held, as `driver_timed_out` or `no_response`, and lights left out or down by their own fault held dark through `LightsInhibit`; `QualificationOptions`, the `Qualification:Deadline`, and its validator, by `WaitLimits` |
| `Hosting/Fitting/FittedCamera.cs` | What the camera brings once fitted: its range, its still's numbers and the controller's numbers as checked options, the frame store, the address, the frame resource and the camera's tools, `HeadTools` among them only on a profile that turns, then its flow, the closed requests, the ledger for its area, the queue, the actions, and, on a profile that turns, the head's turns, the sweep and Recovery's return, the ongoing work, the sampler and the controller, and `CameraTrials`, handed the camera when `ProvingIn` finds it is an `IProvesAgain`, and `WarmthIn`, the camera when it is an `IReportsWarmth`, each tool and resource put in the server's list by `FittedParts.AddTools` and `AddResource`; and, for a camera the container makes, what its driver is made with, `InputsIn`: the board's `RpicamCameraHardware` and `SysfsCameraPower` unless a test gave its own, the device's one `PiTemperatureReader`, the `CameraLog` and the clock, with the check of its three deadlines |
| `Hosting/Fitting/Opening/FittedFeed.cs` | The board's camera as `CameraFeed` wants it: single photos alone, or a `FedCameraHardware` over the same camera and one `RpicamFeedPort`; `ProofDeadlineIn` and `TrialDeadlineIn`, how long it may take to prove itself, the second as a `TrialDeadline` |
| `Hosting/Fitting/Checking/CameraKindValidator.cs` | One of `Checking/`'s three checks of whether the fitted camera suits the rest of the device: checks, as the service starts, that a device set up without motors has a camera whose reach is fixed, and one set up to turn a camera whose reach isn't, or the start is refused, each way in words of its own |
| `Hosting/Fitting/CallGates.cs` | Puts the tool gate as MCP's filter on every tool call and the read gate as its filter on every resource read, and picks the permissions the tool gate decides by: `CallPermissions.Camera`, or its copy with a picture let in in Watching when `PictureSwitch` is on for these settings and parts; it registers that switch, so the health and the start's log go by the same one |
| `Hosting/Fitting/Checking/RealCameraDeadlinesValidator.cs` | Checks, for a real camera alone, that `Camera:CaptureDeadline` is longer than the longest of its warm still, its cold one and one that looks for focus may take and `Qualification:Deadline` longer than its cold one, each with the time a killed program may take to go, `RpicamLimits.LongestCapture`, and the cold one with the wait for an older camera program too, `RpicamLimits.LongestFirstCapture`, and before that the wait for the heat watch's first round, `HeatLimits.FirstRoundDeadline`, or the start is refused naming both settings; and that `OrderlyStop:Deadline` is longer than the longest of the three may take, by the same sum, with the end of the heat watch after it, `HeatLimits.WatchStopDeadline`, or the start is refused naming it |
| `Hosting/Fitting/Checking/OpenCameraProofValidator.cs`, `Hosting/Fitting/Checking/OpenCameraStopValidator.cs` | For a real camera that can be kept open alone: `CameraFeed:OpeningDeadline` is longer than a whole proof, and `OrderlyStop:Deadline` longer than its program's ending with the heat watch's |
| `Hosting/Fitting/Checking/MovementPhotoValidator.cs` | Refuses the start when the camera says it may keep its module open and the presence sensor isn't `PretendPresenceSensor`, whoever gave them. With fast photos on, the device's own camera driver passes beside `PresenceSensorDriver` alone. It is checked with the controller's numbers |
| `Hosting/Fitting/FittedSensors.cs` | What the sensors bring once fitted: the presence sensor's descriptor, with the `PresenceLog`, the one `PresenceLimits`, made from the `PresenceSensors` settings, that the start's checks read and the real driver is given, and those settings and the `PresenceWiring` ones with their checks as the service starts, under a pretend sensor too, and for either sensor `PresenceEvidence` and `SensorTools`, given the presence sensor the container holds, put in the server's list by `FittedParts.AddTools` |
| `Hosting/Fitting/FittedStrip.cs` | What puts the strip under the camera's photos: a `FrameStrip` that tells the time in `Device:TimeZone`, and says "Pretend" for a pretend camera alone; an empty zone or one this computer doesn't know is told once in the log, and every photo then goes without |
| `Hosting/Fitting/FittedSpeaker.cs` | The speaker and its settings, checked at the start, one `SpeechLimits` shared by `SpeechTurn` and `SpeechTools`, and the tool put in the server's list by `FittedParts.AddTools` |
| `Hosting/Fitting/FittedLights.cs` | What the lights bring once fitted: their settings, the `ProtectionLog`, the driver the factory makes, `LightsTurn`, `SceneReads` and `ControllerLights`, since lights come with a camera today, and `LightsTools`, the tool served beside the other parts', and `LightsResource`, their reading, put in the server's list by `FittedParts.AddResource` |
| `Hosting/Fitting/Warmth/FittedCallersPace.cs` | The one `CallersPace` of a device, given the camera when its driver watches the heat, and the one `MovementSigns` that tells it |
| `Hosting/Fitting/Warmth/FittedThermometer.cs` | What every device has for its warmth: the Pi's own thermometer, `SysfsPiThermometer`, unless a test gave another first, the one `PiTemperatureReader` over it on the device's clock, which a real camera's heat watch asks too, and `EyeWarmth`, given the camera when its driver watches the heat |
| `Lights/Reporting/LightsResource.cs` | The lights' latest trusted reading through `resources/read`, at `nagwag://infrared`, listed under the contract's `infrared` with the title `infrared.reading`: the driver's `ReadLatest` through `PartCalls`, as the contract's `LightsReply`, one JSON text written with the MCP SDK's settings; a stale or stopped reading is a failed read that marks the lights down |
| `Lights/LightsTurn.cs`, `Lights/LightsRequester.cs` | The one way the service switches the lights: one switch at a time, waiting and never refused as busy, an *on* only while its state holds, each through `PartCalls`, each success one line naming who asked, a caller's remembered under the camera's generation for `CallerSwitchedIn`, and the controller's own *on* and read-back, `TryTurnOnAsync` and `TryReadOutputAsync`, held back inside the turn after a caller's switch in that generation, which `SwitchAsync` refuses to stand in for; and who asked, `Caller` or `Controller` |
| `Tools/LightsTools.cs` | `infrared_set_illumination`, its title, hints and description: a call with no ticket, or let in with no action, or with one that isn't its output, thrown in its own words for the gate to log; an *on* joined to its lease, an *off* on the caller's token; the switch through `LightsTurn`; and the output the lights now have |
| `Messages/Lights/LightsToolMessage.cs` | What the lights' tool answers a caller in words: the output the lights now have |
| `Lights/LightsOptions.cs`, `Lights/LightsInputs.cs`, `Lights/LightsInhibit.cs` | The `Lights:HistoryFolder` setting, empty by default; what the lights' factory is given, the journal, the history's location with its writer and the clock; and the inhibit a refused start, a start that leaves the lights out and every stop assert through `PartCalls`, on a thread of its own and waited for at most 2 seconds, nothing for a device with no lights |
| `Hosting/StartAndStop.cs` | Registers the start's qualification with its checked deadline, the lights' inhibit, and the orderly stop with its checked deadline, given the drivers to qualify and the drivers to stop as the container finds them; the checked `Retries` numbers too, whatever parts are fitted, and `PinReleaseIn`, the wait the presence lines are made with |
| `Hosting/Stopping/` | `OrderlyStop`, run after the host's stop: the inhibit, then, side by side and each on a thread of its own, the stop of lights that qualified and each `StoppingDriver`'s stop through `PartCalls`, qualified or not, then the abandoned attempts, within one bound, each failure logged and handed back for the run to throw; `ClosedWindow`, which asks for that same stop when the service's window closes, on Linux and macOS; `StoppingDriver`, a driver that is an `IStops` with the parts it answers for; `OrderlyStopFailedException`, the run's failure when only the stop failed; `OrderlyStopOptions`, the `OrderlyStop:Deadline`, and its validator, by `WaitLimits` |
| `Messages/Stop/` | `StopMessage`: a stop deadline the clock can't make, an inhibit, a lights' stop or a driver's stop that failed, lights that never answered the inhibit, and abandoned attempts that never completed, and the stop that didn't finish cleanly, which the run fails with; its five holes in `Holes/` |
| `Messages/Qualification/` | `QualificationMessage`: a deadline the clock can't make, an attempt abandoned, its parts held or, for a camera, down until a trial or, for the presence sensors, until they read well, an attempt that broke, lights that couldn't be held dark, and an abandoned attempt that finished or failed; its eight holes in `Holes/`, those of the sensors and of the lights in `Holes/LeftOut/` |
| `Settings/AngleRangeOptions.cs` | One axis's range from the settings, `MinDegrees` and `MaxDegrees`, -35 to 35 by default, `ToRange()`, the two as one `AngleRange`, and `Within(reach)`, the range in force on an axis that can turn that far, each end kept within its reach |
| `Settings/CameraOptions.cs` | The camera's ranges and waits from the `Camera` settings, an option bound strictly: `Pan` and `Tilt`, each an `AngleRangeOptions`, `CaptureDeadline` and `AimDeadline` with their keys, `Within(reach)`, the two ranges in force on a camera with that reach, as one `AimReach`, and `KeysOf(axis)`, the two keys that set an axis, as an `AxisKeys` nested in it |
| `Settings/CameraOptionsValidator.cs` | Checks each axis's range as an option, the pan first: it runs from lower to higher, keeps 0, and, on an axis that turns, stays within the camera's own reach, a refusal naming the axis and its keys; then each deadline, a wait `WaitLimits` allows, a refusal naming its key |
| `Settings/Stills/CameraStillOptions.cs` | The real camera's working settings from the `CameraStill` section, an option bound strictly: a still's size, quality, most weight, two timeouts, settle and lens position, with the settle and timeout of a still that looks for focus, and how the camera sits, each the driver's own `StillSettings` default unless set, `UsualPicturesSearchForFocus`, the service's alone, with `ToUsualPicture()`, the request a caller's photo is taken with, `ToSettings()`, the numbers as that driver takes them, and `KeyOf(setting)`, a setting's key |
| `Settings/Stills/CameraStillOptionsValidator.cs` | Checks them as an option by the camera's own `RpicamLimits`, the ones its driver refuses them by, a refusal naming the first key outside |
| `Settings/Feed/CameraFeedOptions.cs` | Whether the real camera may be kept open, from the `CameraFeed` section, an option bound strictly: `KeepOpen`, off by default, `FastPhotos`, whether a watch may be asked for, off too, `AlwaysOn`, whether the camera stays open between watches, off too, `PicturesPerSecond` and `OpeningDeadline`; `ToSettings(still)`, as the driver takes them |
| `Settings/Feed/CameraFeedOptionsValidator.cs` | Checks them by the open camera's own `FeedSettings`, a refusal naming the key, a photo's size only when the camera is to be kept open, `FastPhotos` only beside `KeepOpen`, and `AlwaysOn` only beside `FastPhotos` |
| `Settings/Bench/BenchOptions.cs` | The bench's switches from the `Bench` settings, each kept as text, today `PicturesInWatching`, `True` by default; `ReadFrom(configuration)` reads it strictly, a key the section hasn't refused by name, and a null, a list or an object where the word belongs, or one value, a null or an empty object where the whole section does, in any file, read as no text |
| `Settings/DeviceOptions.cs` | The device's id and the area it watches, from the `Device` settings, as an option: the id `camera` by default, the area with no default; and `TimeZone`, the zone the camera hangs in, `Africa/Johannesburg` by default |
| `Settings/DeviceOptionsValidator.cs` | Checks the id and the area as an option: each a plain name, one to 63 lowercase letters, digits and hyphens, no hyphen at either end, and an area that is set |
| `Settings/Connection/ConnectionOptions.cs` | The port the service answers on, from the `Connection` settings, an option bound strictly, with its range, and `KeyOf(setting)`, a setting's key; the address is no setting |
| `Settings/Connection/ConnectionOptionsValidator.cs` | Checks the port against its range as Kestrel is made, a refusal naming its key |
| `Settings/Logging/LogQueue.cs` | How many lines may wait for the log, in .NET's own `Logging:Console:MaxQueueLength`: a queue with no room for a line is refused, a longer one than 2,500 held to that, and a full one drops lines |
| `Settings/Retries/RetriesOptions.cs` | The tries and their waits from the `Retries` settings, an option bound strictly: the board's first and longest wait, how often failed work is tried again, how often a failed camera is looked at, and how long a pin's letting go is waited for, each with its range, and `KeyOf(setting)`, a setting's key |
| `Settings/Retries/RetriesOptionsValidator.cs` | Checks each against its range as the service starts, a refusal naming its key |
| `Settings/WaitLimits.cs` | The waits the device's clock can make, `Shortest` 1 millisecond to `Longest` 4,294,967,294 milliseconds, and `Allows(duration)`, both ends included; every wait the service itself times is checked against it as the service starts, while the still's five times under `CameraStill` are held to the camera's own limits |
| `Guards/LoopbackGuard.cs` | Knows a loopback address, and finds a setting that would open one or an address that isn't loopback |
| `Guards/NullSettingGuard.cs` | Finds a setting that is there but holds nothing, a null or an empty object, in the sections it is given, by its whole key |
| `Guards/OriginGuard.cs` | A middleware on every request that reaches it, ahead of everything mapped, which is `/mcp` alone today: no `Origin` goes on, one of the service's own three goes on, anything else gets 403 |
| `Guards/StartupGate.cs` | The first middleware: answering 503 with no body until the start signal is open, never waiting for it |
| `Guards/StartupSignal.cs` | The one-way signal `DeviceHost` opens once the addresses are checked: `IsOpen`, `Open()` for the service alone, and `WaitUntilOpenAsync`, which the controller awaits |
| `Guards/UnknownSettingGuard.cs` | Finds a setting that would fill nothing, by its whole key, in the sections it is given with their options types, each section's name compared in any case: a name no settable property has, a key under a single value, one value where a group belongs, or a value nothing can read, each its own `Fault`; and `FindUnreadable(setting, filled)`, the last for one setting alone, such as the log's queue |
| `Control/CameraController.cs` | The background service that runs the camera's states: it waits for the start signal, runs Boot's entry, then samples presence, reads the event flow through `FlowReader` and reads the queue side by side, watching every timer a state starts beside them, feeding each input to the table; a real change forgets held work and waits for the old work to end, then the ledger's follow-ups, the new state's entry and its work; a row that keeps the state goes to the ledger too, then rests, holds or runs again the state's work, and enters nothing anew; an input its own work made counts only in the state that made it; a change of readiness counts only when it is newer than the newest one read and Boot's last check |
| `Control/Work/OngoingWork.cs` | Runs the work of the state the camera is in, under its lease and the service's stop, and none at all on a device without motors, which has no sweep and no way home: `Start`, `RunAgain`, `TryRetry`, which rests a failed work or says it is held with the code of where it failed, and `WaitUntilEndedAsync`; a part's fault or a missed deadline, which its call marked down, only stops the work, and a failure with no part at fault is logged with its code and clean word of why, and queued as `WorkFailed` with its state's ticket |
| `Control/Work/Failures/WorkFailures.cs` | The code a failed work is held with, `Of(failure)`: `CameraOperationFailed` for the head's turn failing, `ControllerWorkFailed` for anything else; and `Cause(failure)`, the failure the log tells, the driver's own inside the head's turn |
| `Control/Work/Failures/HeadTurnFailedException.cs` | The head's driver failing a turn without naming a part, carrying the driver's own failure as its inner exception and saying nothing of its own |
| `Diagnostics/DiagnosticText.cs` | A word of why for the log, `From(failure)` or a driver's own words, `FromEnd(detail)`, cleaned by the one rule: a failure's type and message, or the words alone, on one line, controls, separators and direction controls made spaces, white space collapsed and trimmed, and cut to 200 letters at a whole character, a failure keeping its start and a driver's words their end; `NameOnOneLine(name)`, another program's name by the same rule, cut to its first 64 letters; and `WhatWasSent(sent)`, what a caller sent, by the same rule, cut to its first 100 letters, for the refusal that says it back to that caller |
| `Control/Work/WorkRetries.cs` | How long a failed work rests: 1, 2 and 4 seconds after the first three failures and 4 after any more it may be tried again after, and none once it has been tried again as often as it may |
| `Control/Work/Sweep.cs` | Watching's work: a head away from home aimed home in one call, then a dwell and a step at tilt 0 across `HeadTurns`' pan range, turning back at each end |
| `Control/Work/RecoveryReturn.cs` | Recovery's work: the view held for the observe time, then the head aimed home, pan and tilt at 0 in one aim |
| `Control/Work/HeadTurns.cs` | The controller's one way to turn the head: `Ranges`, the ranges in force on the camera, an aim past either refused before anything else, the camera taken through `CameraWork` with the state's ticket, waiting for a caller's job, the turn asked through `PartCalls` for the head within `Camera:AimDeadline`, held to the call's end, a driver's failure that is neither a part's fault, nor a missed deadline, nor an asked-for cancellation thrown as `HeadTurnFailedException`, and the camera freed after |
| `Control/ControlQueue.cs` | The one queue every input goes through, with a single reader, no bound, and never closed, so a write is never refused |
| `Control/ControlInput.cs` | An input on the queue, by where it came from: `Made` and `Sensed`, each with the ticket of the state that made it, a `Sensed` with its `Sighting` too, `FromFlow` and `HealthChanged` |
| `Control/ControllerActions.cs` | What a state does on entry: Boot checks every part and answers `PartsReady` or `RequiredLost`, keeping the revision it read as `CheckedRevision`; `StartEntryTask` starts each state's one entry task, Recovery's clear period, which answers `ClearPeriodEnded`, or the lights' work of Watching and Verification when lights are fitted, and hands it to the controller to watch |
| `Control/Lights/ControllerLights.cs` | The camera's own lights: off as it watches, and on as it verifies only when the lights were off, the scene is dark and no caller has switched them, after the register's check of what the lights' *on* needs; each Verification that changes nothing says why once, and each state's work is a task of its own, chained after the one before |
| `Control/Lights/SceneReads.cs` | The controller's one way to read the scene's light: takes the camera once a caller's job has ended, reads through `PartCalls` within `Camera:CaptureDeadline`, held to the call's end, and frees the camera and reports a failure once when the read ends or misses its deadline, a module's fault or a missed deadline saying nothing, since its call marked the module down |
| `Control/ControllerOptions.cs` | The controller's nine numbers from the `Controller` settings, with their defaults, the ranges of six of them, two of which hold one value alone, and `LongestReadingGap`, two sample periods, the longest a reading may follow the last and still count |
| `Control/ControllerOptionsValidator.cs` | Checks them as the service starts: each of the six with a range inside it, the sweep's rest within `WaitLimits`, the interaction distance and the sweep step more than zero, two sample periods shorter than the motion sensor's hold, the sweep step within the camera's pan range, and the interaction distance within the radar's reach |
| `Control/Presence/PresenceSampler.cs` | Reads the radar and the heat sensor through `PartCalls` every sample period, each read within `Presence:ReadDeadline`, one past it nothing read and a failed sample, keeps only the halves `PresenceEvidence` finds trusted from before the read to after it (ok and seen by its health check, with no change of trust between), and queues each change, stamped with the state the reading was taken in, then writes it as one information line naming the change, that state and what each half said by `HalfEvidences`, so a reading that changes nothing writes none; each change also carries the reading's `Sighting`; a reading that fails is nothing read; a streak of them is logged once, at the first that is neither a part's own fault nor a late read, or else at the one `FailedReadsToTell` names, and once more as it ends if it was logged; and that many in a row mark presence sampling failing on the register |
| `Control/Presence/Sighting.cs` | When one reading was taken and which sensors noticed something in it, the radar first, the list empty when neither did; `SightingOf(kept, takenAt, visit)` makes it from the halves that count, so a sensor left out is never named, and the number of its visit |
| `Control/Presence/PresenceEdges.cs` | Turns the halves that count into changes: sensed and in the zone said at once, gone and left once the window has passed with nobody there by the radar and every half that counts, in the zone and left once in a state, and sensed and gone again for each new visit: the next sighting once gone was said, or, where it can't be said, once somebody was last written down the options' `NewVisitAfter` ago (as a new visit, or as a repeat in a state whose row in `TransitionTable` takes one) and the last sighting is the window old, or `NewVisitAfter` old if that is less, or at the next sighting after the clock was set back, which takes nothing off the quiet so far, or after the ticket's `Look` went up, or, while the ticket's `HasConfirmed` is true, after somebody was in the zone and the radar counted the window with nobody in it; the zone by the radar alone, and unknown when it senses someone at no distance; with no half that counts, or only a quiet heat sensor, or a reading more than two sample periods after the last, nothing said, and the window started again; `Visit`, the number of the visit, which a new state alone never touches |
| `Control/Presence/PresenceChange.cs` | The four changes the sensors make: `Sensed`, `Gone`, `InZone` and `Left`, written on the log as `sensed`, `gone`, `in_zone` and `left` |
| `Control/Presence/HalfEvidence.cs`, `Control/Presence/HalfEvidences.cs` | What one half of a presence reading said, as a presence change's log line names it: `seen`, `not_seen`, or `not_counted` for a half that wasn't kept; and `HalfEvidences.Of`, which reads it from the radar's or the heat sensor's kept reading, seen when it detected someone, not seen when it didn't, and not counted when there is no reading |
| `Gate/ToolGate.cs` | The call filter in front of every tool call: a name that isn't exactly one of the device's tools' served names refused, then the camera's ticket read once and the call's action resolved by `ToolActions`; an action always allowed let in; otherwise an action its state doesn't allow refused `isError` naming the tool and the state, then one with a need the register calls unmet refused naming each failing part, how it is and why, in words `PartsInWords` gives the controller's lights too; and an allowed call admitted with the ticket and the action and handed on, the action kept for its settling. A call let in that throws is settled in order: the caller's cancellation a fresh one on the caller's token; before its tool began, the SDK's `McpProtocolException` thrown on as it was, and any other failure `isError` "check each one and call again" by the tool's name, with one Information line, cleaned; a cut-off lease of an action bound to it, with the action's needs still met by the register, asked after the lease, `isError` "ask again" with one Information line; anything else logged at Warning, a part's failure by its code, a missed deadline as `driver_timed_out`, a cancellation whose part went down by the codes of the parts down, and any other cleaned, then `ToolFailedException` |
| `Gate/RefusedAnswer.cs` | `Create(words, code, secondsLeft)`, a refusal as its caller gets it: the words, marked `isError`, and the contract's `RefusalNote` beside them when there is a code, with its seconds left if it has them. The gate, `CameraTools` and `HeadTools` make every refusal with it |
| `Gate/Failures/ReadFailedException.cs` | A read's failure as it leaves the device: an `McpException` whose message is the fixed `ReadToolMessage.ReadFailed`, with no inner exception |
| `Gate/Failures/ToolFailedException.cs` | A tool's failure as it leaves the device: an `McpException` whose message is the fixed `GateToolMessage.ToolFailed`, with no inner exception and nothing of the failure |
| `Gate/Actions/DeviceAction.cs` | What a call does once its arguments are read: one action for each tool whose name says it all, and the lights' on and off |
| `Gate/Actions/ToolActions.cs` | `TryResolve(tool, arguments)`, the call's action, or why it can't be read as one: each tool of one action that action, the lights' tool its *on* or *off* from exactly one argument, `output`, exactly `on` or `off`, anything else refused as `ArgumentRefused`; and `For(output)`, the lights' action for an output |
| `Gate/Actions/CallPermissions.cs` | What each state lets a caller do, action by action, by record 0017's table, a cell it leaves empty refused, the lights' on only in Verification; `AlwaysAllowed`, the actions let in whatever the state and their parts, the lights' off for `Camera`; `LeaseBound`, the actions a change of state cuts off, every action but the off for `Camera`; `Pictures`, the actions that take a picture; `WithPicturesInWatching()`, a copy that lets those in in Watching too and nothing else; and `Allows(state, action)` |
| `Gate/Actions/PictureSwitch.cs` | The bench's switch for a picture in Watching, as it stands on this device: `ReadFrom(configuration, flowIsPretend, hasARealMotor)`, its `State`, the contract's `SwitchState`, and `IsOn` |
| `Gate/Actions/ActionNeeds.cs` | `For(action)`, what each action needs as one `CapabilityRule` per need: a picture the camera module and the frame store, a pan or a tilt the head's position, presence the radar or the heat sensor, the thermal reading its sensor, the speaker its own and the lights' on the lights; the off nothing. The controller asks the lights' on's needs too, before its own on |
| `Gate/ReadGate.cs` | The read filter in front of every `resources/read`: an address nothing serves left to the SDK; a matched resource read only when its exact name, case and all, is a `DeviceResource` whose rule, `Allows(resource, state)`, lets it in, before the read and again after it, a picture, the health and the lights' reading in every state; anything else answered by `ResourceNotFound` and logged as a warning; a read that fails logged at Warning by its part's code or cleaned, and left as `ReadFailedException`, a cancelled one as the caller's cancellation |
| `Gate/ResourceNotFound.cs` | `For(uri, version)`, the SDK's own not-found for an address: its words, and -32602 from the protocol version `2026-07-28`, -32002 before it |
| `Gate/AdmittedCall.cs` | Carries the ticket a tool call was admitted under, and its action, read by `ActionOf`, from the gate to its tool, in the request's own items under a key of its own; a call with no ticket, or anything else under that key, has none; `TicketFor`, which every tool asks first, marks the call as begun before it looks, then gives the ticket or throws the device's own defect, naming the tool; `HasBegun` tells the gate whether the tool began |
| `State/TransitionTable.cs` | The twenty-six rows of the camera's states, each with its guard and Rev L's words, and `TryFind`, which answers the row an input takes from a state, or none |
| `State/Transition.cs` | The change one row allows: the row's number, the state left and the state entered |
| `State/StateInput.cs` | One thing that happened, with the one fact its row's guard reads, made by a method for each kind |
| `Control/Events/EventLedger.cs` | What the camera knows of its events: it opens an event from the reading's `Sighting`, one that drives on a wake and one that waits where the state stays, reads each outcome and control the flow brings, follows each row the table takes, and answers the inputs the table is fed next; it tells `CameraStates` when the board's word makes the camera look afresh, and when the board confirmed somebody; it alone writes `NewestEvent`, and it logs each opened event once; `Driving`, `DrivingAccepted`, `IsNewVisit(sighting)`, `Causes` and `Find(id)` |
| `Control/Events/EventRecord.cs` | One event: its id, area and opening order, its outcomes in order, whether it is finished and whether it earned a turn, and `TakeTurn()` |
| `Control/Events/AlertCauses.cs` | The open reasons to be in Alert, one per danger and one per request, with the oldest danger left as the focus |
| `Control/Events/ClosedRequests.cs` | The requests the board has cleared, handed to the ledger so a late request can't open Alert; in memory today |
| `Control/Events/FlowReader.cs` | Opens the event flow, then puts each input on the queue; a `FlowLostException` is tried again after the first wait, then twice as long each time up to the longest, from the first again once it opens, its outage logged once and its end once; any other failure, a flow that ends or a read cancelled by no stop of the service's stops it |
| `Messages/Events/EventLedgerMessage.cs` | What the ledger logs: each event the camera opens, `EventOpened`, at information; an unknown event, another area, a `Confirmed` before its `Accepted`, and a clear of an unknown request |
| `Messages/Events/Holes/` | One record for each of the ledger's texts' holes, such as `OtherAreaHoles` |
| `Messages/Events/Holes/EventOpenedHoles.cs` | The opened line's holes: `EventId`, the `State` it was noticed in, and `NoticedBy`, the sensors by their wire names |
| `Messages/Control/ControllerMessage.cs` | What the controller logs: an input no row took in the state, an input from a state already left, dropped, the state's work failed, the state's work held, presence sampling failed and presence sampling reading again, a presence change with the state its reading was taken in and what each half said; each new movement the heat sensor counted, on an Eye with fast photos; and the event flow lost, open again, and ended, the last the words of the failure it stops the controller with; and why Verification left its lights as they were: already lit, the scene light enough or not judged, a caller's switch, Verification ending first, an output not read back, lights not ok, the driver's refusal, and lights' work that failed with no part at fault |
| `Messages/Control/Holes/` | `InputRefusedHoles`, `StaleInputDroppedHoles`, `WorkFailedHoles`, `WorkHeldHoles`, `PresenceSamplingFailedHoles` and `EventFlowLostHoles`; and in `Holes/Lights/`, `LightsNotOkHoles`, `LightsOnRefusedHoles` and `LightsWorkFailedHoles`; and in `Holes/Presence/`, `PresenceChangedHoles`, the change, the radar's word and the heat sensor's word by their wire names, with the state typed |
| `Messages/ControllerSettings/ControllerSettingsMessage.cs` | Why a controller setting was refused, but for one outside its range, whose words are in `Messages/Settings/Ranges/`: a wait the clock can't make, with the range allowed, a number not more than zero, two sample periods not shorter than the motion sensor's hold, a sweep step wider than the pan's range, naming the pan's two keys, and an interaction distance past the radar's reach |
| `Messages/ControllerSettings/Holes/` | One record for each of those texts' holes, such as `SettingNotPositiveHoles` and `InteractionPastRadarReachHoles`, and in `Holes/Sampling/` the sample period's, `SamplePeriodPastTheHoldHoles` |
| `State/InputKind.cs` | The eighteen kinds of input, from the health register, the sensors, the clock, the events, the event ledger and the camera's own work |
| `State/StateTicket.cs` | What a call was admitted under: the generation of the camera's state, the state itself, `Since`, when the state began, its lease, a token cancelled when that state ends, `Look`, how many times the camera began to look afresh, and `HasConfirmed`, whether the board has confirmed anybody since the service started; and `IsEndedBy`, whether a failure is that state's end, its lease cancelled or a cancellation on that lease |
| `State/CameraStates.cs` | The camera's state now, starting in Boot on the device's clock, with the state, its generation, lease, start and look, and whether the board has confirmed anybody, read together under its lock as `Ticket`; `TryChange`, which swaps the first four by the table, cancels the ended lease, and counts one look more on entering Watching or Recovery; `LookAfresh()`, which counts one look more and keeps the state, its generation and its lease; `NoteConfirmed()`, which notes for as long as the service runs that the board has confirmed somebody; and `Hold()`, the gate, through the nested guard `Held`, which alone asks `IsCurrent(ticket)` |
| `Tools/CameraTools.cs` | `camera_capture_frame` and `camera_capture_adjusted`, their titles, hints and descriptions, a call with no ticket thrown for the gate, what was sent to the second read before the camera is asked, a picture asked of `CameraPictures`, kept and answered as a link, with the contract's `FrameReply` in its `_meta`, and a line, which names the two angles only on a device that turns, and a picture too large refused |
| `Tools/Adjusting/Answering/AdjustedPictureWords.cs` | `Describe(reading, asked)`: what is said of a picture with settings of its own, by the camera's report: its focus, the part it shows and its real pixels, each said not to be known when the camera left it out |
| `Tools/Adjusting/` | What a caller may ask of one picture with settings of its own. `AdjustedPictureReader` turns what was sent into a `PictureRequest`, or names one mistake, always in the same order: a text with half a character in it, a name it doesn't know, the focus's mode, a value of another mode, a value of the wrong kind or a missing side, and at last a value past its limit, read from `PictureLimits`. `AdjustedPictureArguments` and its groups, `FramingArguments`, `PartArguments`, `LightArguments` and `FinishArguments`, each hold their words for the caller, check their own limits and make their own part of the request |
| `Tools/Adjusting/Focusing/` | `FocusArguments`, the focus with its rule of which value goes with which mode, and `FocusMode`: held, automatic or at a distance |
| `Tools/Adjusting/Reading/` | How the arguments travel. `ArgumentForm` makes the schema and gives the reader its names and words, both from the same records. `SentGroup` and `SentValue` look at what was sent before any of it is read, since the MCP package drops an unknown name and takes the text "2.5" for a number without a word |
| `Tools/HeadTools.cs` | `camera_set_pan` and `camera_set_tilt`, served only on a profile that turns, with their titles, hints and descriptions, a call with no ticket thrown for the gate, the two moves over one private move given the axis, each answering both angles, a move's refusal past its axis's range, the camera taken for a move under the call's ticket and the head asked through `PartCalls` within `Camera:AimDeadline`, held to the call's end |
| `Camera/CameraPictures.cs` | A caller's picture: the camera taken under the call's ticket, the module asked through `PartCalls` within `Camera:CaptureDeadline` and held to the call's end, the angle read while the camera is held, the camera freed, and the picture with its angle handed back, or why there is none, a camera that says it is busy, or that this was too soon, among the reasons; `BorrowAsync` takes one with settings of its own, which gives way to other work |
| `Camera/Pace/CallersPace.cs` | How often all callers together may have a picture of a slowed camera, 60 seconds apart, or only the driver's 10 in the ten minutes after a movement: `Quicken()`, `NoteStillEnded()`, `FindWaitAsync()`, a `CallersWait` or none, and `WaitOf(restLeft)` for the driver's own rest, or the minute when that holds again by then and ends later |
| `Camera/Pace/CallersWait.cs` | How long a caller must wait and the pace that holds, both in whole seconds, the wait rounded up |
| `Camera/Pace/MovementSigns.cs` | What in the sensors' readings begins a movement or says its picture is due, told to `CallersPace` by `PresenceSampler` and `SensorTools` before anybody is told what was read |
| `Camera/CameraWork.cs` | The job the camera is busy with, so one job reaches it at a time, refused at once otherwise, kept under the gate of `CameraStates`; every take brings a ticket, a job from an earlier state is refused, each `Refusal` with its code, and a taken one hands back the call's token joined to the lease; `TakeWhenFreeAsync`, the controller's take and a trial's, waits for a caller's job instead, until its state changes or the service stops; `TakeForPictureAsync`, an ordinary picture's take, waits 3 seconds at most for a borrowed one and for nothing else; both call a borrowed picture off; `TryBorrow` takes the camera for one, refused while anybody waits or was told to come back, which `KeepForReturnAfter` says; `Free` wakes whoever waits |
| `Camera/Borrowing/BorrowedCamera.cs` | The camera as a borrowed picture has it: the token its work runs on, ended by the caller, the state's end or a call-off, and `HasGivenWay`, whether it was called off |
| `Camera/CameraJob.cs` | One job for the camera, a closed set of four records made by the controller's `AimAt(aim)`, a caller's `Move(axis, degrees)`, `Capture`, a picture, or `ReadScene`, the controller's read of the scene's light: `Aiming`, `Moving`, `Capturing` and `ReadingScene` |
| `Camera/CameraBusy.cs` | The job under way, which says why the next one is refused |
| `Camera/CameraLog.cs` | The camera driver's `ICameraJournal`: each `CameraNote` written as one line in the program's own words, a failed still told by its `CameraCause`, another program at the camera told on one line with its name, cleaned and cut to 64 letters, its number and its memory in two looks, and an error once it is stuck, an open camera that was lost told with that cause's name, a child that may still hold the camera an error, as a camera that stays on without its program is, the camera proving itself again information, and the rest a warning, a round of the heat's watch that broke among them, with the end of what the camera's program said, or else the failure underneath, through `DiagnosticText` on the same line, registered only for a camera the container makes and handed to its driver in its `CameraInputs` |
| `Camera/Openings/OpeningLine.cs` | `Tell(opening)`: the log's line about one opening of the camera, by how far it came |
| `Camera/CameraInputs.cs` | What a real camera's factory is given: the camera's hardware, the device's one `PiTemperatureReader`, the switch of the camera's power, the `CameraLog` and the device's clock; and `BuildWatch(heat)`, a watch over that heat for the driver |
| `Camera/Trials/CameraTrials.cs` | The trials of a camera that failed or was stopped by its heat: a look every `Retries:CameraLookPeriod` once the service has started, the driver asked before the state, and in Fault one trial under its ticket, within `LongestTrial`, called off by the end of Fault or the stop; one refresh of the health after a trial that came back, and a warning for the first of a streak that broke with no part at fault; a look that breaks told once a streak and never the end of the run; ends at once for a camera that isn't an `IProvesAgain` |
| `Camera/Trials/TrialDeadline.cs` | `Longest`, how long a trial may take: `CameraFeed:OpeningDeadline` for a camera that can stay open, `Camera:CaptureDeadline` for any other |
| `Tools/SensorTools.cs` | `motion_get_presence` and `thermal_get_hotspots`, each served only when its sensor is given, with their titles, hints and descriptions, a call with no ticket thrown for the gate before the sensor is asked, each sensor asked through `PartCalls` on the call's token joined to its ticket's lease, presence within `Presence:ReadDeadline`, a reading that comes back after either ended dropped, each answering its record as structured content with its schema; presence as a `PresenceReply` from `PresenceEvidence`, each half kept only when its sensor is trusted from before the read to after it (ok and seen by its health check, with no change of trust between), and a half not kept named in `leftOut` |
| `Tools/SpeechTools.cs` | `audio_speak`, its title and hints, and the descriptions of the tool and its `text` input with the set character limit. A call with no ticket throws for the gate. The tool checks the limits, then takes the turn under the call's ticket, each refusal `isError`. It asks the speaker at its set volume through `PartCalls`, with a token cancelled by the caller, the end of the state or the deadline, and frees the turn once the speaker is silent |
| `Presence/PresenceEvidence.cs` | The one filter presence is read through, by the presence tool and the controller's sampler alike: `TrustNow()`, both sensors' trust taken before the read, and `KeepTrustedHalves(before, reading)`, which takes it again after, pairs each sensor's two by its part, never by their order, and keeps a half only when its sensor was trusted both times with the same trust version, each sensor not ok after the read named as the register holds it in `leftOut`, each unseen by its health check in `unseen`, and each whose version moved in `changedDuringRead` |
| `Presence/PresenceOptions.cs`, `Presence/PresenceOptionsValidator.cs` | The `Presence:ReadDeadline` setting, 1 second by default, the deadline of every read of the radar and the heat sensor, with the range that holds it there for now, and its check as the service starts |
| `Presence/Wiring/PresenceWiringOptions.cs`, `Presence/Wiring/PresenceWiringOptionsValidator.cs` | The `PresenceWiring` section: the heat sensor's pin 23, the radar's output pin 24 and the radar's serial port `/dev/serial0`, bound strictly so a key no setting has stops the start, and its check, both pins usable ones, GPIO2 to 27, the two pins different and a port named, registered whenever a presence sensor is fitted and read by the builder when it makes a real presence driver |
| `Presence/Driver/PresenceSensorsOptions.cs`, `Presence/Driver/PresenceSensorsOptionsValidator.cs` | The `PresenceSensors` section: seven of the real presence driver's numbers, each at the driver's own unless set, with the range of each and `ToLimits()`, which puts them into a `PresenceLimits`, bound strictly so a key no setting has stops the start, and their check as the service starts, registered whenever a presence sensor is fitted |
| `Presence/PresenceInputs.cs` | What a real presence driver's factory is given: the heat sensor's line, the radar's output line and serial port, the container's `PresenceLimits`, the `PresenceLog` and the device's clock |
| `Presence/PresenceLog.cs` | The presence driver's `IPresenceJournal`: each `PresenceNote` written as one line in the program's own words, the heat sensor's lockout an error, a fault of either part a warning, and a recovery, an unreadable radar line not yet a fault, or a lost radar link information, with the note's failure through `DiagnosticText` on the same line, registered whenever a presence sensor is fitted and handed to a real presence driver in its `PresenceInputs` |
| `Messages/Presence/` | `PresenceMessage`, one line for each `PresenceCause` and `NoteFailed`, the same line with its failure, whose holes are `Holes/NoteFailedHoles` |
| `Speech/SpeechLimits.cs` | The defaults and ranges for the length, deadline, rest and volume, and `TryAccept`, which counts characters as a person does and says why a text is refused |
| `Speech/SpeechOptions.cs` | The `Speech` section, bound strictly, and `ToLimits()`, the speaker's limits from it |
| `Speech/SpeechOptionsValidator.cs` | Refuses at the start each of the four settings outside its range |
| `Speech/SpeechTurn.cs` | Whose turn it is to speak: one utterance at a time, refused at once otherwise, then the rest from when it fell silent, kept under the gate of `CameraStates`; every take brings a ticket, an utterance from an earlier state is refused, and a taken one hands back the call's token joined to the lease |
| `Camera/Watching/WatchLease.cs` | Whether the camera may be open for a watch: `Read(kept)`, `Renew()`, which never opens it, and `Look(now)`, with its five times in code, `HoldsFor`, `OpensWithin`, `GoesOnWithoutASign`, `GoesOnAlone` and `AnHourAlone`, and `HeldUntil`, the moment the last look lets the camera be held until |
| `Camera/Watching/WatchSenses.cs` | What the sampler tells a watch: each reading's halves that count, handed to the lease, and `Movement`, the number of the newest movement |
| `FastPhotos/WatchLoop.cs` | Looks twice a second, and at once when the state changes, and has the camera opened, held or let go by the lease's answer; a look that breaks lets the camera go and never ends the loop, with one line in the log for a streak of them |
| `FastPhotos/StayingOn/AlwaysOnCamera.cs` | How long one look holds the camera open with no watch: 5 seconds with `CameraFeed:AlwaysOn` on and the camera cool, and none for 30 minutes after the heat last held it back |
| `FastPhotos/WatchedCamera.cs` | The one owner of the open camera: `Keep(until)`, which an opening under way follows too, `LetGo(why)` and `WhyNone`, why it gives no photos; 10 seconds of rest after an opening that failed, and one information line, `WatchWaitsForRest`, for each rest after a closing that keeps a watch waiting |
| `FastPhotos/EyeConditions.cs` | What comes before any watch: the camera's heat and whether the state allows photos, and how warm the camera is, for a photo's facts |
| `FastPhotos/Keeping/HeldPhotos.cs`, `SlowedPhotos.cs` | An open camera's photos, one kept every half second and each missing one told; and a slowed camera's single ones, by the callers' own turn and pace |
| `FastPhotos/Keeping/WatchPhotos.cs`, `StripWorker.cs` | Puts a photo in the queue with its facts, none in a state that allows none; and draws the strips beside it, one at a time, a tenth of a second apart while another photo has the turn |
| `FastPhotos/Reading/KeptGroupResource.cs` | `camera_watch_photos`: the facts of a few photos as JSON and then the photos, at most 4 MiB of them |
| `FastPhotos/Reading/AnswerTurn.cs` | One such answer at a time until it is sent: `CarryAsync`, around every web call, and `WriteAsync`, which waits 2 seconds at most and then refuses with `WatchPhotosBusy`; an answer still being sent after 30 seconds has its connection cut |
| `Frames/Strip/Warming/StripWarmUp.cs`, `MadeUpPhoto.cs` | Draws strips before the first real photo until they are as fast as they get, at most five and for at most 10 seconds; and the picture of noise it draws them under |
| `Tools/WatchTools.cs` | `camera_watch`, which renews the lease and answers with the contract's `WatchReply` |
| `Hosting/Fitting/Opening/FittedWatch.cs`, `Hosting/Fitting/Checking/FastPhotosValidator.cs` | Adds all of a watch's parts when `CameraFeed:FastPhotos` is on, and else none of them, and puts `AnswerTurn` around the web calls; and refuses it for any camera but the pretend one and the device's own driver |
| `Camera/Watching/WatchSigns.cs` | What the sensors' signs still allow: `MayOpen` and `MayGoOn`, with both together, or with one alone, which has a minute for each new movement; `IsTheHourUsedUp`, when there was one and no time is left |
| `Camera/Watching/TimeAlone.cs` | Counts how long the camera was open by one sensor alone: `Add(open)` and `FindLeft()`, what is left of the fifteen minutes an hour |
| `Camera/Watching/WatchConditions.cs` | What comes before a watch: the camera's `Heat`, a `CameraHeatReply` with its stage and reason, none when nobody can tell, and `IsAllowedByState` |
| `Kept/KeptPictures.cs` | A watch's photos in memory, each under its number of its own `Start`: `Add`, `NoteMissing`, `TryTakeForStrip`, `FinishStrip`, `NoteStripFailed`, `ReadAfter(after, most)`, `TotalBytes` and `LostToStrips`, how many went for want of a strip |
| `Kept/KeptLimits.cs` | How much it keeps, in code: 12 MiB, ten minutes or, by `CreateWithin`, the shorter `Photos:MaxAge`, four photos in one read, a hundred gaps, four photos waiting for a strip and 15 seconds to get it |
| `Kept/KeptShot.cs`, `KeptPicture.cs`, `KeptGroup.cs` | A photo as it comes in, with what was known then; the same with its strip and its `KeptFacts`; and what one read gives: the start, the photos, the gaps, the number read up to and the first still held |
| `Kept/Holding/` | `HeldPhoto`, one photo in the queue, `StripStage`, how far it is on its way to its strip, and `KeptGaps`, the places without a photo |
| `Frames/FrameId.cs` | A picture's capture id: 128 random bits, written as 22 URL-safe characters, read back only from that exact form |
| `Frames/FrameLimits.cs` | How much the store keeps, 20 pictures, 16 MiB in all, ten minutes each unless set, made by `Create`, and the range each of the three may take |
| `Frames/Keeping/PhotosOptions.cs` | The `Photos` section, bound strictly, and `ToLimits()`, the store's limits from it |
| `Frames/Keeping/PhotosOptionsValidator.cs` | Refuses at the start each of the three that is outside its range |
| `Settings/Ranges/RangeRefusal.cs` | `Find(key, value, range)`, the words that refuse a setting outside its range, and `ResultOf`, the start's answer made of them |
| `Messages/Settings/Ranges/RangeMessage.cs` | The two texts for a setting outside its range, or off the only value it may have, each naming its key and never its value, their holes in `Holes/` |
| `Settings/Changed/ChangedSettings.cs` | `DescribeFrom(configuration, sections)`, the start's line that names each setting of those sections, and the bench's switch, whose value isn't its options' default |
| `Messages/Settings/Changed/ChangedSettingsMessage.cs` | The two texts of that line, with names and with none, the holes in `Holes/` |
| `Frames/FrameStore.cs` | The pictures in memory, each kept with its stamp, the oldest with settings of its own let go first, then the oldest of all, and each let go after its time, found by capture id, and its stamp found the same way; it answers its own part, the frame store, ok |
| `Frames/FrameStamp.cs` | What a picture is kept with: the camera's state and generation from the ticket its capture was let in under, and `IsAdjusted`, whether it had settings of its own, made by `Of(ticket, isAdjusted)` |
| `Frames/FrameAddress.cs` | A picture's address on this device, its template, and reading one back only when it rebuilds to itself |
| `Frames/FrameResource.cs` | The pictures through `resources/read`, listed under the contract's `camera_frame`: an address of its own read from the store, anything else answered by `ResourceNotFound` |
| `Frames/Strip/FrameStrip.cs` | Puts the strip under a photo, by `PutOnAsync(frame, calledAt, token)`, for `CameraTools`, which takes `NoteCall()` as each call comes in. With no words to put there, since nobody knows the time zone, every photo goes without. One is drawn at a time, on a thread of its own. A photo that comes while the turn is taken waits for it, but only while 0.75 s stay for its own drawing, and then goes without; one given by `PutOnIfFreeAsync`, a watch's, goes without at once, as does one whose call has no time left. After 2 seconds, or what is left, the drawing is told to stop and the photo comes as it was; the turn goes back only when the painter has really ended. A failed drawing, a failure around it such as a timer that can't be made, a photo over 3 MiB or a picture more than 128 KiB larger than its photo gives the very same photo too, and a call that ends gets its cancellation |
| `Frames/Strip/IStripPainter.cs`, `PaintedStrip.cs`, `FrameWithStrip.cs`, `StripLimits.cs` | The port a painter fills and what it gives; the photo that comes out, with `HasStrip`, `WasTurnTaken` when it has none only because another was being drawn, how many of its rows are the strip's and the photo's, and `WriteReply()`, the contract's `StripReply` of it; and the two sizes with the times, whose `FindWaitAfter(sinceTheCall)` says how long a strip may still take, if at all |
| `Frames/Strip/StripLog.cs` | Tells each reason for no strip once, a warning, and once that photos have it again; a log that fails holds no photo back. A turn already taken is no fault and isn't told |
| `Frames/Strip/Words/` | `StripWords`, the photo's time in words and whether the camera is pretend, and `StripLabel`, which makes them for one zone from the photo's own time, cut to the minute, always in English: "24 December 2026, 14:35" |
| `Messages/Strip/` | `StripMessage`, the log's lines about the strip, which name an error by its kind alone and tell nothing of a picture or its time; its hole in `Holes/` |
| `Frames/Strip/Jpeg/` | Where a photo's coded data ends, read without opening the photo, for a strip to be joined under it. `PhotoHeadReader` and `PhotoWalk` take the camera's kind of JPEG alone, within fixed limits, and refuse anything else with `UnknownPhotoException` |
| `Frames/Strip/Drawing/` | `JoinedStripPainter`, which draws the strip and joins it under the photo. `StripLayout` sizes it by the photo: 4.7% of the photo's height, or of its width times 9/16 where that is less, and never under 24 rows, with the name at the left, "Pretend" after it on a pretend camera's photo and the time at the right. Its letters come from the largest baked sheet that fits, so between the sheets' sizes they are a little smaller than the look's shares. A photo too narrow for the words, or whose strip would be 122 rows or more, gets `UnknownPhotoException`. `StripCanvas` paints the dots, `BlockTransform` turns them into blocks in the photo's own rounding, and `LetterSheet` reads a sheet, throwing on a missing or damaged one |
| `Frames/Strip/Letters/` | The four sheets of baked letters, `strip-24.pgm`, `strip-27.pgm`, `strip-34.pgm` and `strip-61.pgm`, drawn from the Geist fonts by `BakedLettersTests` in `Nagwag.Pictures.Tests`, and the fonts' licence, `OFL.txt`; the build copies them beside the program |
| `Frames/Strip/Joining/` | `StripJoiner`, which the painter calls: a photo of at most 3 MiB with a strip's blocks written on under it in the photo's own codes, at most 128 KiB longer, its height raised, its Exif left out and a JFIF mark put in where it had none; a whole picture or `UnknownPhotoException` |
| `Health/DeviceProfile.cs` | What a kind of device is made of: a policy for each of the thirteen parts, its capabilities, the first thing it needs that the parts given don't give, `Fits`, whether the drivers' part lists fit it, none twice, none empty and only parts it watches, `StartingHealth`, how a part stands before any driver answers, `ReadinessOf`, the readiness the parts as they stand give, and `SaidReadinessOf`, the one the device says, ready only while each capability also has a part that is ok and seen; `Turns`, whether it needs its head, and `CameraParts`, what its camera answers for; `Camera` is the camera's, and `FixedCamera` the same without motors, its head optional |
| `Health/PartPolicy.cs` | What a profile says of a part: required, optional, or not monitored |
| `Health/CapabilityRule.cs` | What any one of several parts gives, such as presence from the radar or the heat sensor |
| `Health/HealthRegister.cs` | Every part's health, as it was given and as its driver last answered, a part marked down at once, and `Readiness`, whether the device is ready as it says it to the outside, by the parts' answers and by what can be seen; its drivers, each a `Source` with its parts, whose `AnswersWhole` says whether an answer holds exactly one health for each of them, the sources refused with `SourcesDontMatch` when one has no driver or their parts don't fit the profile; `RefreshAsync` asking every driver not held side by side and waiting for them all, a check that throws, its deadline's failure too, or answers anything but exactly its own parts, leaving its parts as they stood and unseen by `HealthCheck`, a `PartFailedException` for its own part marking that part down and seeing it alone, the driver's other parts unseen, and one for another's part seeing none, only a driver's newest check counting, its result applied to the parts and to what is seen in one step under its lock, and only the caller's cancellation going back to it; `MarkDown(parts, failed)`, a call's fault marked down when the call held its part, answering `OwnedByCall` then, even with the part already down, and `NotInCall`, changing nothing and logging nothing, when it didn't; its quick reads and marks each taken under its lock through one `Locked`; each mark-down that changed a part, each check that starts to fail or to answer wrong and each that answers again logged once, after its lock is let go; each write to a part carries the version taken when its news was asked for, a check's before its driver is asked and a mark-down's as it comes, and a part keeps only a write newer than its last; `ReadinessChanged`, raised outside its lock when the readiness by the parts' answers alone changes, with a `ReadinessReport` of that readiness and its revision, which `RefreshAsync` answers too; `HeldWork`, the contract's record of the state and the code of where it failed, kept by `MarkWorkHeld` and forgotten by `ClearHeldWork`, apart from the parts and the readiness; the parts each `MonitoringKind` can't see, held in its `MonitoringState`, kept by `MarkMonitoringFailed` and forgotten by `ClearMonitoringFailed`, each answering whether it changed anything, beside the parts' health, each mark moving the trust versions it changed; `TrustOf(parts)`, each part's `PartTrust`, its health, whether the health check sees it and its trust version, all read at one moment under its lock, with every health write and health-check mark moving the version of each part whose trust it changed, through its `TrustVersions`; `Report(state, pretendParts, pictures, newestEvent, warmth)`, the contract's `HealthReply` of the state, the readiness the device says, every part, the held work and each failing way of watching, read in one go under its lock, with the pretend parts, the picture switch's state, the newest event and the warmth it is given beside them; `Check(rule)`, a `CapabilityCheck` of whether a need is met by a part that does its job, and when it isn't, each of its parts as the register holds it; `Hold(parts, reason)`, each part held unavailable for this reason until the program stops, its driver never asked again; and one line for each answered change of a part's condition or reason, all but a part's first ok |
| `Health/Parts/` | `KnownParts`, the register's memory of each part, its health, its version, whether it answered and whether it is held, with `Apply(answers, asked, holding)` answering each `PartChange`, `Readiness`, by the parts' answers, and `SayReadiness(sees)`, the one the device says; `HeldParts`, the parts whose driver never proved itself at the start, `Hold(part)` and `Holds(part)`, never lifted; and `PartChange`, a part's health before and after, whose `IsWorthALine` leaves out a part's first ok |
| `Health/TimedOut/CallerRelease.cs` | When a caller that cancels is let go of a call with a deadline: `OnCancellation`, at once, for presence and health, or `WhenTheCallEnds`, once the driver's call ends, its deadline at most, for the camera's callers, which hold the camera for the call |
| `Health/TimedOut/OverdueCalls.cs` | Runs a driver's call within a deadline on the device's clock, on a thread of its own with a token cancelled at the deadline or with the caller: the caller let go at the deadline with a `DriverTimedOutException`, and on its own cancellation at once or once the call ends, as its `CallerRelease` asks, a driver's own timeout or fault within it given back as itself, a call still running once its caller was let go at the deadline or the deadline has passed fencing its parts so a call with a deadline for one of them is refused until it ends, and each overdue call logged once at its deadline and once at its end |
| `Health/TimedOut/BoundedHealthCheck.cs` | A driver's health check held to `Health:CheckDeadline` through `OverdueCalls`, wrapped around each driver only as the builder hands the register its sources, so a driver's qualification is untouched |
| `Health/Trust/` | `PartDuty`, whose `DoesItsJob(health)` says whether a part does its job: any part that is ok, and the camera's module while degraded; `PartTrust`, a part's health, whether its health check sees it and its trust version at one moment, trusted while ok and seen, whose `HeldUntil(after)` says a reading taken between two snapshots counts; and `TrustVersions`, each part's trust as last looked at and a version that rises each time it changes, which only the register calls, under its lock |
| `Health/Monitoring/MonitoringState.cs` | What each `MonitoringKind` can't see, each part on its own, and each driver's newest health check, by its place in the register's list: `CheckStarted`, `IsNewestCheck`, `Mark(kind, parts, seen)` and `MarkSeenOnly(kind, parts, seen)`, which sees some of a driver's parts and not the rest in one step, each answering whether it changed any, `Sees(kind, part)`, whether one way of watching can see a part now, `SeesInEveryWay(part)`, whether they all can, and `Faults()`, a copy in kind order with the parts in the inventory's; it holds no lock, and only the register calls it, under its own |
| `Health/Reporting/HealthRefresher.cs` | Refreshes the register every refresh period on the device's clock, once the start signal opens, never at once and never two at a time |
| `Health/Reporting/HealthOptions.cs` | How often the register is refreshed, 30 seconds by default, and how long one driver's check may take, 5 seconds by default, from the `Health` settings |
| `Health/Reporting/HealthOptionsValidator.cs` | Checks the refresh period and the check's deadline as the service starts, each against the range `HealthOptions` holds beside it, each refused on its own |
| `Health/Reporting/RegisterHealthCheck.cs` | .NET's health check of the device, by the readiness it says to the outside, the same as its report's: ready healthy, waiting degraded, lost unhealthy; it asks no driver |
| `Health/Reporting/HealthResource.cs` | The device's health through `resources/read`, at `nagwag://health`, listed under the contract's `health`: `EyeWarmth` asked first with nothing held, then the camera's state and `NewestEvent` read together under one hold of `CameraStates`, then the register's `Report`, with the pretend parts and the picture switch's state it was made with, as one JSON text written with the MCP SDK's settings; a read has no driver check its part |
| `Health/Reporting/EyeWarmth.cs` | How warm the device is, for its health: `ReadAsync(cancellationToken)`, the contract's `WarmthReply`. A camera that is an `IReportsWarmth` gives it whole and at once. Without one it is the Pi's chip alone, from the drivers' `PiTemperatureReader`, a number with the time worked back from its steady age, or `unreadable`, and may take the reader's 2 seconds |
| `Health/Noticed/NewestEvent.cs` | The newest event the camera opened, for the health page, and none of the ones before it: `Open(noticed)`, `Drive(driving)` and `In(state)`, which says it drives only in a state an event can drive in; written by the ledger alone, empty until the first event and after a restart |
| `Health/PartCalls.cs` | Runs a driver's call for its parts, and hands the register a `PartFailedException` the driver throws: one the call owns is marked down, logged, and thrown on as it is, and one for a part not in the call is thrown as a `MisnamedPartFaultException`; and, given a deadline and a `CallerRelease`, runs it through `OverdueCalls`, a call that misses it or is refused told to the camera's driver when it is an `IProvesAgain`, then marking each of its parts down as `driver_timed_out` until a later check answers |
| `Health/Failures/` | `FaultOwnership`, whether a call's fault was for one of its parts, `OwnedByCall` or `NotInCall`; `MisnamedPartFaultException`, a driver's fault for a part not in the call, its message naming both, the fault inside it for the log alone; and `DriverTimedOutException`, a `TimeoutException` naming the parts of a call that missed its deadline or was refused while an earlier one ran past its own |
| `Health/HealthLines.cs` | The health log's lines, the same from a call and from a check: a part marked down, with the driver's words cleaned by `DiagnosticText`, a fault named for a part the call didn't hold, a check that fails, with what it threw cleaned, a check that answers for the wrong parts, naming them, a check that answers only with its own part's fault, naming the parts it left unseen, at its level, and a check that answers again |
| `Messages/Start/DeviceServiceStartMessage.cs` | What the service tells whoever runs it as it starts, `PartsPretend` naming its pretend parts or `NoPartsPretend`, `NoMotors` for an Eye without them, a warning for each way the bench's picture switch can stand but plain off, and why it didn't start or stopped as it started: a part or a capability missing, a camera with no event flow, real parts beside a flow that isn't the pretend one, naming them, a camera that can stay open beside the real sensors, a blank word for the camera's or presence's driver, for the head or for how the camera sits, the real camera with a pretend head, a camera that turns on a device without motors and one without them on a device that turns, drivers that don't match the parts, an address setting, an address that isn't loopback, and no address to check |
| `Messages/Start/Holes/` | One record for each start text's holes, such as `RequiredPartMissingHoles`, `AddressNotLoopbackHoles`, and `PartsPretendHoles` and `RealPartsWithoutPretendFlowHoles`, each its parts' wire names joined |
| `Messages/Settings/SettingsMessage.cs` | Why a setting the options check was refused: an axis's camera range backwards, leaving out its home angle 0 or past the camera's reach, each naming the axis and its keys, a still's setting outside the camera's own limits, naming its key, a deadline a real camera's still may outlast, naming both keys, a start's deadline its first still may outlast, naming both keys and the wait for an older camera program, a stop's deadline a stuck still may outlast, naming its key, an id that isn't a plain name, no area, and an area that isn't a plain name |
| `Messages/Settings/Holes/` | One record for each settings text's holes, such as `CameraRangeBeyondReachHoles`; and in `Holes/Stills/`, `StillSettingOutsideLimitsHoles`, the key, and `StillOutlastsDeadlineHoles`, `FirstStillOutlastsStartHoles` and `StillOutlastsStopHoles`, what a capture's, a start's and a stop's deadline too short are refused with |
| `Messages/Camera/CameraMessage.cs` | What the log says of the camera's driver: one line for each `CameraFinding`, a failed still's by each `CameraCause`, and `NoteFailed`, the same line with what came with the failure; and `TrialBroke` and `LookBroke`, which the service writes itself, for the first of a streak of trials that broke with no part at fault and for the first of a streak of looks that broke |
| `Messages/Camera/CameraToolMessage.cs` | What the camera's tools and resource answer a caller in words: past an axis's limit, where the head now faces, still turning, taking a picture, a camera that says it is busy itself, one that is slowed and says how many seconds are left, a borrowed picture that was called off or not started for other work, the state changed since the call was let in, a picture too large, when and where one was taken, when one was taken by a camera that can't turn, and that a photo's strip couldn't be put on |
| `Messages/Camera/Holes/` | One record for each camera text's holes, such as `CameraTurningHoles`, a caller's axis and angle, `CameraAimingHoles`, the controller's pan and tilt, and `FrameTakenHoles`; in `Holes/WithoutMotors/`, `FrameTakenFixedHoles`, the time alone; in `Holes/Notes/`, the driver's log lines' `NoteFailedHoles` and `SensorTimeOutsideCallHoles`, the sensor's time in UTC to the millisecond, `CameraLostHoles`, why an open camera was lost, in `Openings/`, `CameraOpenedHoles`, `CameraOpenedUnsettledHoles` and `CameraOpenedInVainHoles`, an opening's beginning and the seconds it has, and a broken trial's `TrialBrokeHoles` and a broken look's `LookBrokeHoles`, each the failure's clean word; in `Holes/Programs/`, `ProgramHoldsCameraHoles`, another program's name, number and memory in two looks, and `ProgramWontEndHoles`, a stuck one's name and number; and in `Holes/Pace/`, `TooSoonHoles`, the seconds a slowed camera's caller has left |
| `Messages/AdjustedPicture/AdjustedPictureToolMessage.cs` | Why a picture with settings of its own wasn't taken: a name, a kind or a choice that isn't the tool's, a mode or a side that is missing, a value of another mode, and each value past its limit, which it names; and what is said of one that was taken: its focus, the part it shows, its real pixels and that it isn't the usual picture |
| `Messages/AdjustedPicture/Holes/` | One record for each of those texts' holes: in `Arguments/` for what can't be read, in `Framing/` for the part and the picture's size, in `Limits/` for the lens, the light and the sharpness, and in `Answers/` for a picture that was taken |
| `Messages/Speech/SpeechToolMessage.cs` | The descriptions of the tool and its input, and what the speaker's tool answers a caller in words. Too long, blank, not plain, a control character, speaking, the state changed since the call was let in, resting, cut off, cut off as the state changed, and said in full |
| `Messages/Speech/Holes/` | `MostCharactersHoles` for both descriptions, `TooLongHoles` for the length and limit, `CoolingDownHoles` for whole seconds left and `CutOffHoles` for the deadline in seconds, including a fraction |
| `Messages/Health/HealthMessage.cs` | What the log says of a part's health: a part marked down by a call's fault with its code, with or without its driver's words, the warning for a fault named for a part the call didn't hold, and a part whose driver answers a new condition, with or without its reason |
| `Messages/Health/Holes/` | `PartMarkedDownHoles`, `PartMarkedDownSayingHoles`, `FailedPartNotInCallHoles`, `PartAnsweredHoles` and `PartAnsweredBecauseHoles`, the five lines' holes |
| `Lights/ProtectionLog.cs` | The lights' `IProtectionJournal`: each `ProtectionNote` written as one line in the program's own words, a lockout an error, a trip, a hold, a current not measured or a recommissioning that didn't hold a warning, and the rest information, with the note's failure through `DiagnosticText` on the same line |
| `Messages/Lights/` | `LightsMessage`, one line for each `ProtectionCause` and `NoteFailed`, the same line with its failure, whose holes are `Holes/NoteFailedHoles`; `Switched`, one line for each switch that succeeded, naming the output and who asked, in `Holes/SwitchedHoles`; and the words of the two defects the lights' tool throws for the gate to log: `NoAdmittedAction`, naming the output, in `Holes/NoAdmittedActionHoles`, and `NotTheAdmittedAction`, naming the output and the action, in `Holes/NotTheAdmittedActionHoles`; `ControllerOnAsASwitch`, the turn's refusal of the controller's on asked as a switch; the tool's own answer's holes are `Holes/IlluminationSetHoles` |
| `Messages/HealthCheck/HealthCheckMessage.cs` | What the log says of asking a driver how its parts are doing: a check that fails, one that answers for the wrong parts, one that answers again, one that answers only with one part's fault, one that reports a fault for a part not its own, and one that says a part isn't fitted or isn't monitored |
| `Messages/HealthCheck/Holes/` | `HealthCheckFailedHoles`, `HealthCheckAnsweredWrongHoles`, `HealthCheckAnswersHoles`, `HealthCheckAnsweredOnlyFaultHoles`, `HealthCheckNamedAnotherPartHoles` and `HealthCheckAnsweredSetupHoles`, the six lines' holes |
| `Messages/NullSettings/` | `NullSettingsMessage`: a setting that holds nothing, naming its key; its holes in `Holes/` |
| `Messages/UnknownSettings/` | `UnknownSettingsMessage`: a setting that nothing takes, one value where a group belongs, and a value nothing can read, each naming its key and never its value; their holes in `Holes/` |
| `Messages/PresenceWiring/` | `PresenceWiringMessage`: a pin outside GPIO2 to 27 (one line for each pin), two lines set to one pin, and a radar port with no name; its three holes in `Holes/` |
| `Messages/TimedOut/` | `TimedOutMessage`: a call that missed its deadline, a call refused while an earlier one is overdue, and an overdue call that finished or failed; its four holes in `Holes/` |
| `Messages/Gate/GateToolMessage.cs` | What a caller hears when the gate doesn't let a call in: not allowed in the state now, not a tool of this device, and a part it needs that isn't ok, each such part in its own words; and of a call let in, its arguments couldn't be read, the state changed while it ran, and the device's one fixed failure |
| `Messages/Gate/Holes/` | `StateRefusedHoles`, `NotAToolHoles`, `PartsNotOkHoles`, `PartNotOkHoles` and `ArgumentsUnreadableHoles` |
| `Messages/GateLog/GateLogMessage.cs` | What the gate logs of a call it let in that didn't end as its tool answered: its arguments not read, cleaned; cut off by a change of state; failed with its part's code, or the codes of the parts that went down; and failed with no part at fault, cleaned; of a call it failed to decide on, cleaned; and the words of a call that reached its tool with no ticket |
| `Messages/GateLog/Holes/` | `ArgumentsNotReadHoles`, `CallCutOffHoles`, `ToolPartFailedHoles`, `ToolFailedHoles`, `AdmissionFailedHoles` and `NoTicketHoles` |
| `Messages/Reads/ReadMessage.cs` | The warnings the service logs for a served resource the read gate has no rule for, and for a read it let through that failed, by its part's code or cleaned |
| `Messages/Reads/ReadToolMessage.cs` | What a reader hears when a resource isn't found, the SDK's own words kept exact, when a read failed, one fixed message, and when a watch's photos are still being sent to somebody else |
| `Messages/Reads/Holes/` | `ResourceNotFoundHoles` and `NoReadRuleHoles` |

The project takes `ModelContextProtocol` and `ModelContextProtocol.AspNetCore` at 2.4.1, the framework's
`LouisAgent.Abstractions` 0.4.0 for `MessageText`. It references `Nagwag.Devices.Drivers`, since it builds the lights'
driver and the real camera's and presence drivers, and checks the still's settings by the camera's own limits,
`Nagwag.Storage`, since it makes the history's durable writer, and `Nagwag.Devices.Emulators` for the pretend
devices; the contract comes with them.

## Configuration

`appsettings.json` holds eighteen sections. One is `Logging`, .NET's own, and each of the seventeen options types
has one. `AppSettingsTests` in `tests/Nagwag.Rules.Tests` checks that each setting is at its type's default.
`Logging`, `Camera`, `Device`, `Photos` and `Speech` are told here, and the others each have a part of their own
below. `Logging:LogLevel` sets `Default` to
`Information` and `Microsoft.AspNetCore` to `Warning`. One thing about the log is no setting. If nobody reads it, a
queue of lines waits, and once it is full new lines are dropped, so a stuck log never holds a sensor's loop. The queue
is 2,500 lines long, as `Logging:Console:MaxQueueLength` stands in the file. That setting can make it shorter, never
longer, since a queue with no end would fill the memory and drop nothing: a bigger number is quietly held to 2,500. Zero
or less, a queue with no room for a line, stops the start, naming the key. Once there is room again, the log says how
many it dropped. .NET's own words for that advise a longer queue, and here that advice does nothing.

That queue also has to survive a line that can't be written, on a full card when the log goes straight to a file, say.
.NET's logger gives its queue up for
good at the first failed write it hears of. From then on each line is written by whoever logs it, and a log nobody
reads would hold that one, and the Eye with it, until a restart. So the program puts a writer of its own round its
output and its errors, before the device and its log are made. That writer lets no failure through. The line that
failed is lost, nothing says so, and the next one is tried as usual. .NET sends a line on in pieces of 256 characters,
though, so a long line whose later piece fails may leave its beginning, and the next line then follows on the same row.

The service reads its settings files once, as it starts, and never follows them. So anything you change in one, a log
level too, counts from the next start. That keeps a wrong value saved while it runs from doing harm later. The stop's
deadline, say, is first read as the service stops, and a refused one would end that stop before the lights are held dark
and the camera and the sensors are asked to stop. No argument, no variable of the computer and no line of the file can
turn the following back on.

A setting of ours that is there but null, or an empty object, stops the start, naming its key, because .NET would read
it as zero. That holds for one setting, a group such as `Camera:Pan` or a whole section, also over a file that filled it
before, and also when another source put a key beneath the null. Only the bench's switch doesn't: it is then off, as its
own part below says.

A setting that nothing takes stops the start too. It may be a misspelt name, such as `Health:RefreshPeriud`, or a
number the service only works out, such as `Controller:LongestReadingGap`. Left in, it would change nothing, and
whoever wrote it would believe it holds. The refusal names the whole key and never what was written there:

```text
No setting takes Health:RefreshPeriud, so the device service did not start: what is written there would change
nothing and say nothing. Check its name and where it stands, or take it out.
```

A time written as an object, such as `{ "Seconds": 2 }`, is refused in the same words, which name the key inside it.
Write a time as text: `"00:00:02"`.

One value written where a whole section or a group belongs, such as `"Pan": 5`, stops the start in words of its own,
since the name may well be a right one:

```text
One value stands at Camera:Pan, where a group of settings belongs, so the device service did not start. An
environment variable of that name does this too. Take it out, or write the setting under it that was meant.
```

A variable another tool left in the shell can do it: `DEVICE=/dev/ttyUSB0` is one value at the Eye's `Device`
section.

The service checks each of its own sections against that section's options before anything is built, whether or not
this device has the part that reads it, and in whatever case the section's name is written. So a misspelt key under
`Lights` stops an Eye with no lights too. Two things it doesn't refuse. A section whose own name is misspelt, such
as `Helth`, is nobody's section, so nothing reads it. It isn't refused because every variable of the computer lands
among the settings, and refusing the unknown ones could stop the Eye over another program's. And the bench's switches
look after themselves, as their own part says.

So that such a slip is still seen, every start logs one line that names each setting that isn't at its default:

```text
Not at their default: Device:Area, Photos:MaxAge.
```

A setting you wrote that isn't in the line is either misspelt or written at its default. The line holds names and never
a value, spelt as the options spell them, in order. A value is compared as the service reads it, so `0:10` and
`00:10:00` are the same ten minutes. It covers every section of the service's own and the bench's switch, not the
log's own `Logging`. A camera has no default area, so on a running Eye `Device:Area` is always there; with nothing
changed at all the line would read `Not at their default: none.` The line comes once the addresses are checked, so a
start refused before that says only why it was refused.

One slip isn't refused, and counts as left out, so the value from an earlier file stands, or else the default: an empty
list, `[]`, or an empty text, `""`, where a whole section or a group such as `Camera:Pan` belongs.

A value that names a setting rightly but can't be read, such as `abc` for a time, stops the start too, in whatever
section of the service's own it stands. .NET's own words for that quote the value, and it may be a key somebody pasted
on the wrong line. So the service says it in words of its own, which name the setting alone:

```text
Photos:MaxAge can't be read, so the device service did not start. What is written there isn't repeated here, since
it may be a key pasted in the wrong place. Write a time as "00:00:10", a number with no unit after it, and a choice
as one of its names.
```

The log's queue, `Device:Id`, `Device:Area` and every number held to a range on the settings page
are refused the same way, by name and never by value. A few refusals, such as a deadline's or a pin's, do
say the time or the number they read, and that is never a key, since it was read as one of those first. .NET's own
settings under `Logging`, such as a log level, are not: a word .NET can't read there is still quoted in its error.

`Camera:Pan:MinDegrees` and `Camera:Pan:MaxDegrees` set the camera's pan range, and `Camera:Tilt:MinDegrees` and
`Camera:Tilt:MaxDegrees` its tilt range, each -35 and 35, read as `IOptions<CameraOptions>`. They may narrow each axis
within the camera's reach, and a range that runs backwards, leaves out 0 or reaches past it stops the program, as does
any other key under `Camera`. On an axis that can't turn, a
range past its reach is no fault: the camera stays at home, and the setting isn't used until a head that turns is
fitted. Two waits sit beside the ranges: `Camera:CaptureDeadline`, how long a picture or a scene read may take, 10
seconds, and `Camera:AimDeadline`, how long an aim may take, 5 seconds, each written and checked like the
controller's waits below, a wait the clock can't make stopping the program with words that name its key.
`Device:Id` is the device's name, `camera`, read as `IOptions<DeviceOptions>`; an id that isn't a plain name
stops the program. `Device:Area` is the area the camera watches, written empty because it has no
default, so a camera started with no area stops at once. `Device:TimeZone` is the zone the camera hangs in,
`Africa/Johannesburg`; an empty one, or one this computer doesn't know, costs the photos their strip and nothing else.

So a fresh checkout doesn't start until you give it an area. Either name one on the command line, as
`--Device:Area=front-yard`, or make your own `appsettings.Development.json` beside `appsettings.json`, holding only
`{ "Device": { "Area": "front-yard" } }`, or another plain name. That file is yours alone: `.gitignore` leaves it out,
so it isn't in the repository. A run from Rider reads it because `launchSettings.json` holds one profile, whose
`commandName` is `Project`, so it runs the program itself, and which sets only `ASPNETCORE_ENVIRONMENT` to
`Development`.

| Setting | Default | What it is |
|---|---|---|
| `Camera:CaptureDeadline` | `00:00:10` | How long a picture, a scene read or a failed camera's trial may take before its caller is let go and the camera module marked down as `driver_timed_out`, a real camera's until a still comes back, from 1 millisecond to about 49.7 days; provisional until the bench measures a capture |
| `Camera:AimDeadline` | `00:00:05` | How long an aim, a caller's or the controller's own, may take before its caller is let go and the head marked down as `driver_timed_out`, from 1 millisecond to about 49.7 days; provisional until a head with a motor is measured |

The `Photos` section says how the service keeps its pictures. `Photos:MaxAge` is how long one is kept, ten minutes
unless set, and it may be from one minute to an hour. `Photos:MaxFrames` is the most kept at once, 20, from 2 to 100.
`Photos:MaxBytes` is the most memory they take together, 16777216 bytes, which is 16 MiB, from there to 33554432, or
32 MiB. A longer time or a higher number means pictures of people stay in the Eye longer, or more of them do. The
least room holds two of the largest pictures the camera's settings allow. The most is 32 MiB because the Pi has 512 MB
for everything, and more hasn't been measured there. One outside its range stops the start, naming the setting and the
range:

```text
Photos:MaxAge is outside its range: it may be from 00:01:00 to 01:00:00.
```

The store gets the three once, as the service starts, so a change needs a restart. None of them changes what the
device lists, so a person's yes to a tool still stands after one is changed.

The `Speech` section sets how much the speaker may say at once. `Speech:MaxCharacters` defaults to 200 and may be
from 20 to 200. `Speech:Deadline` gives it 15 seconds to speak, from 5 to 15. `Speech:Cooldown` gives it 5 seconds
to rest, from 1 to 60. `Speech:VolumePercent` sets the volume at 70 percent, from 10 to 70. A number outside its range
stops the start, naming the setting and the range. A change needs a
restart. Changing `Speech:MaxCharacters` changes the words of the tool and its input, so whoever accepted the
tools must read and accept them again. The other three settings change nothing the device lists.

The `CameraStill` section holds the real camera's working settings: how big a still is, how hard it is squeezed, how
much it may weigh, how long it may take, where the lens is held, whether a caller's photo looks for focus and how the
camera sits. It stands apart from `Camera`
for a reason. The ranges under `Camera` are checked against the camera's own reach, so the camera must exist before they
can be read, and the numbers a camera is made from can't wait for the camera. So a still's setting written under
`Camera` stops the start, naming it. The section is bound strictly too, so a misspelt key stops the start. As the
service starts, with a pretend camera too, each number is checked by the limits the camera's driver holds in code, and
one outside stops the start with words that name its key. Only a real camera, under `Composition:Camera=Real`, takes a
still with them.

`CameraStill:Mounting` is the one setting there that isn't a number. It says how the camera sits in its housing,
`Upright` or `UpsideDown`, in any letter case, and every still is then turned to come out upright. A change takes a
restart, and no caller can ask for it. A number or another word stops the start, as any value nothing can read does. An
empty one would quietly read as `Upright`, so it stops the start too, in words of its own, and so does a null.

`CameraStill:UsualPicturesSearchForFocus` is the service's alone, and it is off as shipped. Off, every photo names its
lens place unless it was asked for otherwise. On, a photo the Eye gives a caller looks for focus instead, inside the
usual settle and the usual times, so it is never later or warmer than a held one. If nothing is found the photo comes all
the same and no second one is taken. The start's own photo, a trial and every photo of a camera that can be kept open
stay held, and the start warns once: that the Eye may notice less, or, beside an open camera, that the setting does
nothing. Only Louis changes it, never while armed or in an event, since a photo that searches may be sharp on the wrong
thing. A null, a blank or a word that is neither true nor false stops the start, naming the key.

The `CameraFeed` section says whether the real camera may be kept open. As shipped `KeepOpen` is off, and then the
camera takes its photos one by one and nothing here changes it. It is read once, so a change takes a restart. On, the
start says in one line that the camera can be kept open, and without `FastPhotos` it is refused beside the real sensors.
The start's proof and each trial then open the camera and close it again. A watch keeps it open, and `FastPhotos`
turns that on, as part 19 tells. With `AlwaysOn` it stays open between watches too. `PicturesPerSecond` is the pace of an open camera from its first
picture to its last. A photo bigger than 2304 by 1296 can't be taken by an open camera, so it stops the start then.

| Setting | Default | What it is |
|---|---|---|
| `CameraFeed:KeepOpen` | `False` | Whether the real camera may be kept open between photos, `True` or `False` |
| `CameraFeed:FastPhotos` | `False` | Whether a program may ask for a watch, a photo every half second, `True` or `False`. It needs `CameraFeed:KeepOpen` on and, with the real camera, `Composition:Presence` at `Real`; else the start is refused |
| `CameraFeed:AlwaysOn` | `False` | Whether the camera stays open also when no sensor noticed anything, for as long as its heat allows, `True` or `False`. Photos are still kept only for a watch. It needs `CameraFeed:FastPhotos` on, else the start is refused |
| `CameraFeed:PicturesPerSecond` | `2` | How many pictures a second an open camera takes, from 2 to 10. The device still closes it when it is too warm |
| `CameraFeed:OpeningDeadline` | `00:00:20` | How long a camera that can be kept open may take to prove itself, at the start and in a trial, longer than 19 seconds: 2 for the first reading of the Pi, 5 of waiting for an older camera program, 7 to open and 5 to end |

Only the camera gets that longer time. Every other driver keeps `Qualification:Deadline`, and a caller's photo keeps
`Camera:CaptureDeadline`. `OpenCameraProofValidator` holds the 19 seconds, and a cold single still with its waits too,
since a camera too warm to open proves itself with one. `OpenCameraStopValidator` holds `OrderlyStop:Deadline` above the
5 seconds an open camera's program may take to end and the 2 of the heat watch.

Among those limits, each of a still's three times must be at least 4 seconds longer than its settle, or than its search
for focus. A shorter one would kill a healthy photo at work, and such a kill may leave the camera stuck.

A real camera brings one check more, `RealCameraDeadlinesValidator`. A still that runs out of time is killed, and the
killed program may take 2 seconds more to be gone, so the service's own deadline must be longer than the two together,
or a working camera would be marked down. `Camera:CaptureDeadline` is held above the longest of `CameraStill:WarmTimeout`,
`CameraStill:ColdTimeout` and `CameraStill:FocusTimeout` plus those 2 seconds, since each of the three can run under it. A
usual photo is a warm one, and one that looks for focus has its own time. The cold one is a trial: after a start that was
too hot, no still has warmed the camera yet when that trial comes. Equal isn't enough. A deadline too short stops the
service before it serves a call, in words that name both settings, and for a capture they name the longest of its three
times.

`Qualification:Deadline` holds the start's own still, which is the cold one. That still may have to wait twice before it
even begins. First the camera's driver gives the watch over its heat 2 seconds at most to end its first round, so the
start knows how warm the Pi is, `HeatLimits.FirstRoundDeadline`. Then, when a camera program is still finishing from
before the service started, the camera waits up to 5 seconds for it to end, as
[the drivers' page](Nagwag.Devices.Drivers.md#24-the-cameras-still-one-child-at-a-time) tells. So this deadline is held
above `CameraStill:ColdTimeout` plus those 2 and 5 seconds and the 2 of the clean-up, and its refusal, in words of its
own, names both waits. Without that, a service started again right after a crash could mark a working camera down as timed
out.

The same check holds the stop's own deadline. Any of the three kinds of still may be the one under way when the stop
comes, so `OrderlyStop:Deadline` must be longer than the longest of `CameraStill:WarmTimeout`, `CameraStill:ColdTimeout`
and `CameraStill:FocusTimeout`, plus those same 2 seconds and 2 more, `HeatLimits.WatchStopDeadline`, since the driver
ends the watch over the camera's heat after its last program and a round of it may be stuck. Shorter than that, a camera
still being cleaned up could be reported as a failed stop. One too short stops the start too, in words that name the
setting. The other parts take nothing from that time, since every part's stop runs beside the others. Neither do the 2
seconds the lights may take to be held dark. A still's time counts from its own start, and none can start once the host
has stopped, so those 2 seconds run beside it.

A pretend camera takes no such time, so it is held to none of the three. The defaults pass them all: 9 seconds
for a capture, under 10, 11 for the stop, under 12, and 16 for the start, under 17.

| Setting | Default | What it is |
|---|---|---|
| `CameraStill:Width` | `2304` | The still's width in pixels, an even number from 2 to 4608 |
| `CameraStill:Height` | `1296` | The still's height in pixels, an even number from 2 to 2592 |
| `CameraStill:Quality` | `93` | The JPEG's quality, from 1 to 100 |
| `CameraStill:JpegCapBytes` | `3145728` | The most a still, with its metadata, may weigh before it is stopped as too big, from 64 KiB to 8 MiB |
| `CameraStill:WarmTimeout` | `00:00:07` | How long a still may take once the camera has given a good one, from 4 seconds more than the settle to 30 seconds |
| `CameraStill:ColdTimeout` | `00:00:07` | How long a still may take until the camera's first good one, within the same range |
| `CameraStill:Settle` | `00:00:01` | How long the exposure settles first, in whole milliseconds, from half a second to 3 seconds |
| `CameraStill:LensDioptres` | `0.33` | Where the lens is held, in dioptres, from 0, which is infinity, to 10; 0.33 is 3 metres, and blank holds it at its own hyperfocal position |
| `CameraStill:UsualPicturesSearchForFocus` | `False` | Whether a caller's photo looks for focus inside its usual time, `True` or `False` |
| `CameraStill:FocusSettle` | `00:00:03` | How long a still that looks for focus may search, in whole milliseconds, from half a second to 3 seconds |
| `CameraStill:FocusTimeout` | `00:00:07` | How long a still that looks for focus may take, from 4 seconds more than its search to 30 seconds |
| `CameraStill:Mounting` | `Upright` | How the camera sits in its housing: `Upright`, or `UpsideDown`, which turns every still half way round |

The `Composition` section chooses, for each driver, whether its part runs on the pretend twin or the real driver. It
holds two such choices today, `Camera`, for the camera, and `Presence`, for the radar and the heat
sensor, and beside them `Head`, which says whether the camera turns at all. They are read through
`CompositionOptions.From` before the service is built, never through the container. The drivers' words are `Pretend` and
`Real`, and the head's `Pretend` and `None`, in any case; a number or another word stops the composition, and the
binder's words name the key, as `Composition:Presence`. A key the section hasn't stops it too, as in any section of the
service's own. A word left blank stops it as well, in words that name the setting; leaving the setting out is how to
ask for `Pretend`.

| Setting | Default | What it is |
|---|---|---|
| `Composition:Camera` | `Pretend` | The driver the camera runs on: `Pretend`, the pretend camera, or `Real`, the real driver over the board's own camera, with the numbers `CameraStill` gives, which starts only with `Composition:Head` at `None` |
| `Composition:Presence` | `Pretend` | The driver the radar and the heat sensor run on: `Pretend`, the pretend presence sensor, or `Real`, the real driver over the lines and the port `PresenceWiring` names |
| `Composition:Head` | `Pretend` | What the camera sits on: `Pretend`, a pretend head that turns, or `None`, an Eye without motors, the only one the real camera can be |

The `Bench` section holds the bench's one switch, `PicturesInWatching`, which lets a caller take a picture while the
camera watches, as part 18 tells. It is read once, as the service is built. `true`, in any case and with spaces around
it or not, or no setting, leaves it on, and `false` turns it off. Anything else, such as `1`, `yes` or a blank, leaves
it off as unreadable, and so does one value, a `null`, or an empty `{}` or `[]` in place of the whole section, in any
file. The service still starts, and its log and its health say so. A key the section hasn't stops the start, naming it,
so a misspelt switch is noticed. The one time it isn't is when one of those stands in place of the whole section too,
or a list or an object with something in it where the word belongs, and then the switch is off anyway.

| Setting | Default | What it is |
|---|---|---|
| `Bench:PicturesInWatching` | `True` | Whether a caller may take a picture in Watching; it opens nothing beside an event flow that isn't the pretend one, or with a real driver that answers for the head |

The `Controller` section holds the nine numbers the camera's controller runs by, read as
`IOptions<ControllerOptions>` and checked as part 16 says. They are reasoned first numbers, which the bench in part 7
measures against real people. `CorroborationWindow` is 10 seconds, `ClearPeriod` 30, `PresenceSamplePeriod` half a
second, `InteractionDistanceMetres` 3.0, `SweepStepDegrees` 5, `SweepDwell` 2 seconds, `RecoveryObserveTime` 3
seconds, `NewVisitAfter` two minutes and `FailedReadsToTell` 3. The table says what each may be. A duration is written as
hours, minutes and seconds, such as `"00:00:10"` for ten seconds or `"00:00:00.500"` for half a second. A bare number is
read as days, so `"30"` is thirty days, not thirty seconds. A setting with a range refuses that, and `SweepDwell`, which
may be up to about 49.7 days, the longest wait the device's clock can make, doesn't.

| Setting | Default | What it is |
|---|---|---|
| `Controller:CorroborationWindow` | `00:00:10` | How long nobody may be sensed before presence is gone, and nobody near before a visitor has left; only ten seconds for now |
| `Controller:NewVisitAfter` | `00:02:00` | How long after somebody was last written down whoever comes is a new visit, where nobody could be said to be gone; from ten seconds to two minutes |
| `Controller:FailedReadsToTell` | `3` | How many reads of the sensors in a row must fail before the health page and the log say so; from 1 to 3 |
| `Controller:ClearPeriod` | `00:00:30` | How long Recovery waits, by time alone, before the camera goes back to Watching; from 5 to 30 seconds |
| `Controller:InteractionDistanceMetres` | `3.0` | How near the radar must see someone for them to be in the zone, within the radar's reach |
| `Controller:PresenceSamplePeriod` | `00:00:00.500` | How often the radar and the heat sensor are read; only half a second for now, and two of them shorter than the 2 seconds a sighting is held |
| `Controller:SweepStepDegrees` | `5` | How far Watching's sweep turns at each step, within the camera's pan range |
| `Controller:SweepDwell` | `00:00:02` | How long the sweep rests at each step |
| `Controller:RecoveryObserveTime` | `00:00:03` | How long Recovery holds its view before the head turns home; from 1 to 3 seconds |

The `Health` section holds two numbers, read as `IOptions<HealthOptions>`: `RefreshPeriod`, how long the device waits
between one check of every part and the next, 30 seconds, and `CheckDeadline`, how long one driver's check may take
before the refresh walks away from it, 5 seconds. Both are written like the controller's durations, and each has its own
range.

| Setting | Default | What it is |
|---|---|---|
| `Health:RefreshPeriod` | `00:00:30` | How often every part is checked again once the service has started; from 5 to 30 seconds |
| `Health:CheckDeadline` | `00:00:05` | How long one driver's health check may take before it fails and leaves its parts unseen; only 5 seconds for now |

The `Presence` section holds one number, `ReadDeadline`, how long one read of the radar and the heat sensor may take
before its caller is let go and both sensors are marked down as `driver_timed_out`, 1 second, read as
`IOptions<PresenceOptions>` and checked the same way.

| Setting | Default | What it is |
|---|---|---|
| `Presence:ReadDeadline` | `00:00:01` | How long one presence read, the tool's or the sampler's, may take; only a second for now |

The `PresenceSensors` section holds seven of the real presence driver's own numbers, read as
`IOptions<PresenceSensorsOptions>`. Its `ToLimits()` puts them into the driver's `PresenceLimits`, and every other limit
stays the driver's own. It is bound strictly and checked as the service starts, under the pretend sensors too, so a
wrong number is found long before the bench.

| Setting | Default | What it is |
|---|---|---|
| `PresenceSensors:LinesPeriod` | `00:00:00.100` | How often both sensors' lines are read; only a tenth of a second for now |
| `PresenceSensors:LinkSilenceBound` | `00:00:06` | How long the radar's link may bring nothing before it is opened afresh; only 6 seconds for now |
| `PresenceSensors:FaultsToLatch` | `3` | How many faults lock the heat sensor out; only 3 for now |
| `PresenceSensors:FaultWindow` | `1.00:00:00` | The time those faults are counted in; only one day for now |
| `PresenceSensors:ReopenFirstDelay` | `00:00:00.500` | The first wait before the radar's lost link is opened again; only half a second for now |
| `PresenceSensors:ReopenMaxDelay` | `00:00:10` | The longest wait between two tries; only 10 seconds for now |
| `PresenceSensors:UnreadableNoteGap` | `00:01:00` | The least time between two log lines that say the same line couldn't be read; from 10 seconds to an hour |

One day is written `1.00:00:00`, the day before a point. .NET reads `24:00:00` as twenty-four days, so the start
refuses it and says `24.00:00:00`.

Six of the seven are held at one value, since in made-up nights other values made the Eye notice less somewhere. Lines
read every 0.05 seconds meet twice as many reads that fail on a poor wire, and each one leaves its sensor out until the
next health check. A silent link dropped sooner spends more of the silence waiting between two tries, so a radar that
speaks again is heard later. A shorter first wait moves every later try, since each wait is twice the last: at 0.3
seconds, a link that was gone for up to 3 seconds often came back later than at 0.5.

More faults, or a shorter window, keep a heat sensor that sticks in use for longer. With the radar working, its false
word hides people who come meanwhile, and opens events for nobody. With the radar out it is the other way round: a
sensor that sticks now and then notices far more people than one that is locked out. A shorter longest wait helped a
radar that works alone, by about 2 events in 100. But beside a heat sensor that sticks it lost about 2 in 1000, and with
a wait of 1 second a port that never opens would write a line a second.

The `PresenceWiring` section says where the real presence sensors are wired: the board's pins for the heat sensor
and for the radar's output line, and the radar's serial port. Its check refuses a pin outside GPIO2 to 27, since 0 and
1 are kept for a HAT's memory chip and the others aren't on the header. It also refuses the same pin for both lines,
and a blank port name, each naming its setting. It is bound strictly, so a misspelt key stops the start,
and it is checked as the service starts whenever a presence sensor is fitted, the pretend one too. The builder reads
it when it makes a real presence driver, which the program fits under `Composition:Presence=Real`.

| Setting | Default | What it is |
|---|---|---|
| `PresenceWiring:HeatSensorPin` | `23` | The board's pin the heat sensor's output is wired to |
| `PresenceWiring:RadarOutPin` | `24` | The board's pin the radar's output line is wired to |
| `PresenceWiring:RadarPortName` | `/dev/serial0` | The serial port the radar is wired to |

The `Retries` section says how often something that failed is tried again, how long the waits between are, and how
long a letting go is waited for. It is read as `IOptions<RetriesOptions>`, bound strictly, and checked as the service
starts whatever parts it has, so a number outside its range stops the start.

The two board waits are used by a camera with the board's event flow, and the flow is the pretend one today. The tries
of failed work are used by a device whose head turns, on pretend motors today. The look at a failed camera is used
with the real camera, the only one that owes trials. The wait for a pin to be let go is used today by the lines of the
real presence sensors alone. It only says how long the program's end waits: letting go starts at once, and no new read
or write is taken from that moment, so a longer wait delays no stop of a part.

| Setting | Default | What it is |
|---|---|---|
| `Retries:BoardFirstWait` | `00:00:01` | The first wait before the lost event flow is opened again; from half a second to a second |
| `Retries:BoardLongestWait` | `00:00:04` | The longest wait between two tries; from 1 to 4 seconds |
| `Retries:WorkTriesAgain` | `3` | How often a state's failed work is tried again before it is held; from 3 to 6 |
| `Retries:CameraLookPeriod` | `00:00:01` | How often a failed camera is looked at, to see whether a trial is due; from a quarter of a second to a second |
| `Retries:LongestPinRelease` | `00:00:02` | The longest the board's pins are waited for as they are let go; from 2 to 5 seconds |

The `Qualification` section holds one number too, `Deadline`, how long the start waits for each driver to prove
itself before it walks away and holds the driver's parts as timed out, 17 seconds, read as
`IOptions<QualificationOptions>` and checked the same way.

| Setting | Default | What it is |
|---|---|---|
| `Qualification:Deadline` | `00:00:17` | How long one driver's qualification may take at the start, from 1 millisecond to about 49.7 days, and with a real camera longer than `CameraStill:ColdTimeout` plus 9 seconds, which is 16 seconds by default |

The `OrderlyStop` section holds the stop's one number, `Deadline`, how long the device's own stop may take once the
host has stopped, 12 seconds, read as `IOptions<OrderlyStopOptions>` and checked the same way.

| Setting | Default | What it is |
|---|---|---|
| `OrderlyStop:Deadline` | `00:00:12` | How long the whole stop may take: the lights held dark, then every part's own stop side by side, then the abandoned attempts. From 1 millisecond to about 49.7 days, and with a real camera longer than its longest still time plus 4 seconds, which is 11 seconds by default |

The `Lights` section holds where the lights keep their protection history, read as `IOptions<LightsOptions>`. It is
empty by default, which names no folder: the lights are then locked out and unavailable, no history is made, and the
camera still starts. A folder named there must hold a history made by installation before the lights can be used.

| Setting | Default | What it is |
|---|---|---|
| `Lights:HistoryFolder` | `""` | The folder of the lights' protection history; empty names none |

The `Connection` section holds the port the service answers on, read as `IOptions<ConnectionOptions>` and bound
strictly. It is read once, so a port written into a settings file while the service runs counts from the next start.

| Setting | Default | What it is |
|---|---|---|
| `Connection:Port` | `5100` | The port, on `127.0.0.1` and `[::1]` alike; from 1024 to 65535 |

Whoever calls the service has to be told of another port. The bench's chat keeps the Eye's whole address in its own
`McpServers:Servers:eye:Address`, and a tunnel to the Pi names the port in its command.

The address isn't a setting, and no setting may name one. It's written in code until the token check comes in N2.4,
by [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), so no `appsettings.json`, no
environment variable and no argument can open it. A setting that tries at start stops the program, naming the key,
and a Kestrel endpoint written into a settings file while the service runs is never read. The names a request may be
addressed to and the origins it may come from are written in code beside it, but for the port in an origin, which is the
one set: the `AllowedHosts` setting is never used, and no setting names an origin.

## Extending it

A new tool for the camera is a new method on `CameraTools`, made into an MCP tool the way `CaptureFrameAsync` is, or on
`HeadTools` when it turns the camera, the way `SetPanAsync` is, so a camera without motors never lists it. Its name
is a new member of the contract's `DeviceTool`. Its words to the caller go in `CameraToolMessage`, in
`Messages/Camera/`, each with a holes record beside it in `Holes/`, as `hosts.md` asks of a program. A tool that uses
the camera asks the device's limits and takes it through `CameraWork` before the hardware, as every camera tool does. A
picture tool also joins `CallPermissions.Pictures`, so the state and the bench's switch let in either both or neither.
Then the pretend device and the real one refuse alike.

A new resource is a new member of the contract's `DeviceResource`, marked with the name it's listed under, and the
resource takes its name from there. It also needs its own rule in `ReadGate.Allows`, saying in which states it may
be read. Until it has one, the read gate answers every read of it as not found and logs why. `FittedParts` puts it in
the server's list through `AddResource`, as it does the pictures and the health; `FittedLights` does the same for
the lights' reading.

A new part is a new `With` method on the builder, taking the part's interface from the contract and handing it to a
new `Fit` on `FittedParts`. Its tools are registered in `FittedParts.Register` only when it's given, as the camera's,
the sensors' and the speaker's are. A limit on what a part does lives in the service's code, checked before the part
is asked, as the pan's range and the speech limits are. A tool that only reads answers a record of the contract, made
with `UseStructuredContent` as the two readings are, never a bare list.

A new thing that changes the camera's state is a new input on the controller's queue, never a call into
`CameraStates`. Work the controller starts, such as a state's entry or its ongoing work, stamps what it queues with
the ticket of its state, so the input counts only there. A new state's work is a class in `Control/Work/`, picked by
`OngoingWork` for its state, that turns the head only through `HeadTurns`.

## Tests

`tests/Nagwag.Devices.Service.Tests` runs them, with `dotnet test tests/Nagwag.Devices.Service.Tests`.
`HeadToolsTests` calls the two moves through a real MCP client and server, joined in memory, with each call let in
under the camera's state now by `Admitting`, a filter that stands in for the gate. Its tests run twice, once for the pan
and once for the tilt, so the two tools can't drift apart. Each run holds the listing with its title, hints and
descriptions, a move that answers both angles, a move that keeps the other axis, the two refusals in their exact words,
each naming its axis, an angle that isn't a whole number refused before the camera is asked, and a cancelled move. It
holds a move under way stopped where it reached when its state ends, with no cancellation from the caller, and the
camera freed for the next. It holds too that a move with no ticket is the device's defect, the gate's fixed failure with
the camera unmoved, and that one let in under a state the camera has since left is refused as stale. It holds that the
head is read only after the take, once, never by a move refused as busy or stale, that a move keeps the other axis it
read as one aim, and that a kept axis outside its range is brought to the range's nearest end. `HeldCamera` is a camera
those tests keep mid-turn, or mid-picture, and it counts every read of where its head stopped. It records every aim it
was asked, in order, and a test can fail the aim under way with any error, the head stopping where the test chose. It
and the other test doubles, `HeldSensor`, `HeldSpeaker`, `ReusingCamera` and `FailingCamera`, a camera whose every turn
fails with an error that isn't a part's fault, sit apart from the tests in `Tools/Fakes/`, with `Admitting`.
`CaptureFrameTests` calls the picture tool the same way. It holds the listing and its hints, the link and the line, that
a device that turns names both angles even when its camera reaches home alone, that the camera is asked for its usual
picture, that reading the link gives the picture the pretend camera showed, and that a
picture is its own when `ReusingCamera` writes every picture into one buffer. It holds the refusal of a picture too
large, a picture refused mid-turn, a pan and a second picture refused mid-picture, and a cancelled picture that frees the
camera. It holds a picture under way stopped at the camera when its state ends, answered as an error with nothing kept.
It holds a picture with no ticket answered with the gate's fixed failure, the camera never asked, and one let in under a
state since left refused with none taken.
With a deaf `HeldCamera`, which answers only once the test lets it go, behind the real gate, it holds a picture answered
after the camera left the state its call was let in under answered "ask again", with no link and nothing kept. It holds
a picture stamped with the state and the generation of the ticket it was let in under, the stamp staying when the camera
moves on afterwards. The deaf camera also plays a photo that is called off and runs on. The next caller hears that the
camera is taking a picture and no second one is asked for. Once the photo has ended they get their own, and the store
never holds the one nobody waits for.

The `Camera/Feed/` tests put the real camera driver over a camera that can be kept open, on the pretend feed and the
pretend single stills, behind the real gate. `OpenCameraPictureTests` holds that a picture asked for while the open
camera closes is answered as busy without waiting, and that the next one is a single still once its program is gone. It
holds that a busy answer marks nothing down, and that an open camera gives the first picture taken late enough after the
call, with no single still. A camera at rest takes one still and opens nothing, and one lost under a caller is the gate's
fixed failure, the next call refused for that part. In Watching the open camera runs on, but a call is refused and the
camera never hears of it. A call let in before is told to ask again, with nothing kept, and once the Eye notices somebody
again the first picture given was taken after the call that asked for it. With no gate, it holds a turn refused while an
open camera gives a picture. `BusyAnswerTests` holds the busy words, and that a call cancelled, or whose state ended, is
answered as that though the camera then says it is busy, or that this was too soon. `TooSoonAnswerTests` asks a slowed
camera every second and hears one second less each time, with nothing marked down and no warning in the log, until the
photo comes at the tenth. It also holds that whoever waited as the open camera turned warm hears ten seconds, and that one
still is taken once those are over.

`FrameStoreTests` holds the store's limits on a clock the test moves: the twenty-first picture pushes out the
first, one that would pass 16 MiB pushes out the oldest until it fits, one larger than the whole is refused, a picture
is found until ten minutes and not at ten, the store holds nothing after ten minutes with nothing else asked, and fifty
pictures kept at once leave twenty. However many pictures with settings of their own come, an ordinary one stays until
none of those is left. It holds too that a picture keeps its own stamp until it goes, and that the store
answers its own part ok.
`FrameIdTests` holds that ids differ, are 22 URL-safe characters and read
back only from that one text, and `FrameAddressTests` that an address reads back only when it rebuilds to itself, with
sixteen refusals. `FrameResourceTests` proves first, with a resource of its own, that the SDK lists the template, under
the name `camera_frame`, and reaches a resource's match and read with the address as sent. Then, on a store whose clock
the test moves, it holds a read of a picture twice, and seven addresses that find no picture, each answered exactly as
the SDK answers an address nothing serves, under the default version and under `2025-11-25`. `SensorToolsTests` calls
the two readings the same way, on the pretend sensors. It holds their listing, titles, hints and object schemas, the
presence tool's schema naming its five parts and its description saying what `leftOut`, `unseen` and `changedDuringRead`
mean and that asking again gives a fresh reading, a presence reading answered as its record with the radar and the heat
apart, nothing left out, unseen or changed, and the same JSON as text, nothing sensed answered as nothing detected, two
hotspots answered in order and none as an empty list, a cancelled call that reaches the sensor's token, a reading caught
by a change of state stopped at the sensor and answered as an error, a reading a deaf sensor answers only after the
state ended answered, behind the real gate, "ask again" with no reading in it, and each reading with no ticket answered
with the gate's fixed failure, the sensor never asked. On pretend sensors that both read someone at 2 metres, it holds
the radar marked down left out and named by its wire names, the heat sensor's half kept; the heat sensor marked down
left out the same way, the radar's kept; and with both marked down, no reading at all and both named in order. With the
health check unable to see the radar while its health is ok, it holds the radar's half empty, nothing left out, and the
radar named in `unseen` as `health_check_failed`, the heat sensor's half kept; a sensor down and unseen at once named in
both; both halves counting again once the check sees them again; and presence sampling failing, or the thermal sensor
unseen, leaving both halves and nothing unseen. Over `FailingPresence`, a radar that goes unseen and is seen again while
it is read gives no reading, is named in `changedDuringRead` by its wire name, and in neither `leftOut` nor `unseen`.
`PresenceEvidenceTests`, in `Presence/`, holds the filter on its own, over a register the pretend sensors answered: both
halves kept when trusted through the read; the radar unseen before and seen again after, unseen and seen again during
the read, and marked down and ok again by its next check during the read, each giving no reading and named changed; the
radar unseen during the read leaving the heat sensor's half; a sensor marked down during the read named both down and
changed; a snapshot given heat sensor first still losing the radar's half alone, each half held to its own sensor by
name; and a down sensor whose reason changes, or presence sampling failing, changing no trust. `ShortHighSampleTests`,
beside it, runs the sampler over the real presence driver and pretend lines, the radar unheard. It holds that a high of
150 ms between two samples is said at the next as someone sensed, by the heat sensor alone; that at a period of 950 ms
one that begins just after a sample is still said at the next; and that a line that fails before the sample marks the
sensor down and leaves nobody sensed. `HeldSensor` is a sensor
those tests keep mid-reading, or, made deaf, one that ignores its token and answers only when the test releases it.
`SpeechToolsTests` calls `audio_speak` the same way, on a clock the test moves. It holds the listing, its hints and its
one input, an utterance that reaches the pretend speaker at 70, and each of the four refusals as `isError` with the
speaker never asked. With `HeldSpeaker`, a speaker that plays on until the test lets it stop, cancelled or not, it holds
a second utterance refused while the first plays, an utterance cut off at 15 seconds and refused again until the speaker
is silent, then rested, then said, a caller's cancellation that reaches the speaker and frees the turn only once it
stops, and an utterance in the rest refused. An utterance with no ticket gets the gate's fixed failure, and one let in
under a state since left is refused, nothing said either way. An utterance under way is stopped at the speaker when its
state ends; behind the real gate it answers its own cut-off words, never "ask again", and a deaf `HeldSpeaker` finishing
after its state ended is answered as said in full, said once. `SpeechLimitsTests` and `SpeechTurnTests`, in `Speech/`,
hold the limits and the turn on their own: 200 characters as a person counts them, each refusal its own text, the rest
counted from silence, and one turn given when many ask at once. With a ticket, they hold a current one taking the turn
with a token joined to the lease, a cancelled call cancelling that token, a ticket from an earlier state refused with
the speaker left free, refused as stale even while speaking, a current ticket while speaking refused as speaking, and
one turn given when fifty ask at once with a ticket. `CameraWorkTests`, in `Camera/`, holds the camera's work the same
way, and one thing more: a turn under way whose state ends stops where it reached, as a cancelled pan does, and frees
the camera for the next job. Its refusals name what is under way: a caller's move by its axis and angle, the
controller's aim by both its angles. It holds the controller's take too: it waits while a caller's job holds the camera
and takes it once freed, takes a free camera at once, ends its wait taking nothing when the state changes or the service
stops, and never misses a free that races it, over two hundred rounds. While the controller reads the scene, a caller's
pan, tilt or picture is refused naming the read, and taken once it frees the camera.

The `Camera/Trials/` tests hold a failed camera's trials. `CameraTrialsTests` runs the runner over the real driver and
the pretend camera hardware, on a fake clock, through `TrialRig`. Looked at every quarter of a second, a failed camera
is still tried only once it has rested. A mended camera is let in again with nobody asking,
a trial waits for the job under way, and outside Fault none is taken. The end of Fault calls one off, while it waits or
while its still is taken, and a stop calls one off and ends clean. A trial that never answers frees the camera at its
deadline and is asked for once. Those that break are told once a streak and the service runs on, and a camera with
nothing to prove runs none. A picture past its deadline keeps the module down after a health check, until the trial
after the rest comes back. A late still that comes back whole proves nothing, and a trial is still owed. A question
that breaks is told once a streak, and the runner looks on.

`WatchLeaseTests`, in `Camera/Watching/`, holds the watch's rule on a clock the test moves: over ten seconds after it
was last renewed, never open without a sign, over after five minutes without one though it is renewed, and heat and the
Eye's state before all of it. It holds that a sensor that doesn't count is neither a sign nor quiet, that looking renews
nothing and asking opens nothing, that after a stop or a refusal an old sign opens nothing, that a watch that ran out
needs a new sign, since when each answer holds, and that a time of day set back makes nothing longer. `WatchSignsTests`
holds what one sensor alone may do: one that says yes for a day has the camera open for one minute of it, one that comes
and goes for fifteen minutes in any hour, and both sensors share that count. It holds too that each rise under one long
yes is a new movement, and that one while the sensor's word didn't count opens the camera only if it still says yes
after. Both work through `WatchScene`.

The `Kept/` tests hold a watch's photos, through `KeptScene`. `KeptPicturesTests` holds what a reader gets: a full queue
drops the oldest and names the first still held, a repeated read gives the same again, and a photo whose strip isn't
drawn, or failed, is never given. `KeptRoomTests` holds the room and the time, that a strip that comes too late changes
nothing, and that nobody holds a gone photo's bytes. `KeptStripsTests` holds what a slow, busy, stuck or mixed-up drawing
costs. `KeptLockTests` holds one call in the middle, on `HeldClock`, and sees every other wait for it. `KeptRacesTests`
lets a camera, a strip worker and several readers run at once, and holds that every reader hears of every number exactly
once, as a photo or as a loss.

The `FastPhotos/` tests hold what puts a watch to work. `FastPhotosTests` runs the whole service with the setting on,
over MCP: a watch has photos until nobody asks any more, a state that allows none closes the camera with no clock
moving, a warm camera gives single photos and is never opened, a service that stops leaves no camera open, somebody who
keeps moving keeps it open by the heat sensor alone, and after one sensor's minute a single photo is taken as on any
day. `StaysOnTests` does the same with `CameraFeed:AlwaysOn` on: with nobody noticed the camera stays open and keeps no
photo, a single photo is the open camera's own, a state that allows no photos leaves it open, and heat closes it.
`AlwaysOnCameraTests` holds its 30 minutes of rest. `WatchedCameraTests` holds the camera's owner, through
`WatchedRig`: a loop that stops, an opening that follows the newest word, a let-go the camera never heard, a second
owner and a camera that gets too warm. `WatchLoopTests` breaks a look in every way at once, and the next one works.
`EyeConditionsTests` holds that a camera whose warmth nobody can tell is never taken for a cool one. `HeldPhotosTests`
holds which photos are kept and which are told as missing, for an opening and for a failure, `StripWorkerTests` the
pause while another photo has the turn and that a caller's photo goes first, and `KeptGroupResourceTests` what one read
gives. `StripWarmUpTests`, in `Frames/Strip/Warming/`, holds when the warm-up ends, and that its made-up picture passes
the real painter. `FastPhotosSettingTests` holds each refusal by its own words, that the real camera passes only with
both settings and its own sensors, and how long a watch's photos stay. `WatchAnswerTests`, in the integration tests'
`Guards/`, has a reader on a real socket who doesn't take the photos: the next one is told to ask again, until the first
leaves or 30 seconds are over. It also has the watch's own line ask where the queue ends, which gives the last number and
no photo.

`PhotoOfAnEndedStateTests`, in `Camera/Endings/`, uses the same rig for a photo whose state ends while its program runs
on for 3 seconds. The Eye's own look at how lit the scene is waits until that program has gone, and starts none of its
own. Until then the camera is busy.

`OnlyTheseMayAskTheCameraTests`, in `Camera/Asking/`, keeps a new way to a photo from being opened unseen. It holds a list
of every type of the service that has something a photo can be had from: the camera, its driver or its hardware, what
takes its trials, the way to hold it open and a hold on it, and the parts that take pictures or look at the light. A type has one when it is made with it, keeps it
or is one itself, and what a lambda keeps counts as the type it is written in. So a new type that takes one fails the test
until somebody has asked whether it could take the photo meant for a movement, and put it in the list. `HolderScan`, in
`Scanning/`, finds them, and `CaughtCases/` holds a type for each way to have one, so the scan is seen to find each. It
can't see a type that asks the container for the camera in the middle of its work.

`TrialInFaultTests` runs the whole service in memory through `TrialScenario`. A picture past its deadline stays down
there too, until a trial comes back. A camera whose first photo failed is tried again and again, and once it works the
device goes from Fault to Watching by itself. With a trial held, a picture
asked for over MCP is refused at the gate, even after a health check. With one held past its call-off, an alert the
board asks for is kept, and the sensors are read before the trial's deadline and after it. A trial that came back leaves
no picture, no event, no cause for an alert and no light asked on, and the runner's constructor takes nothing it could
leave one with. Its camera is `DriverOnAPretendHead`: the real driver takes the pictures and owes the trials, and the head
is the pretend camera's, broken for good, so the device stays in Fault whatever its camera does. `CameraTrialCallerTests`,
in `Nagwag.Rules.Tests`, holds that nothing else in `src/` asks for a trial.

`FailingPhotosTests`, in `Camera/Trials/Returns/`, starts the same service in Watching, as an Eye without motors on the
real driver as it is, with no lights. Somebody stands there all along, the camera fails at every photo, and it works
again at once. In five minutes on the pretend clock it comes back at least five times and makes at most 21 events,
because it rests for 30 seconds before each trial. The test is bounded by time and not by a number of rounds, since ten
rounds make the same events with a rest and without one.

`StoppedCameraInFaultTests`, in `Camera/Cooling/`, starts the whole service beside a Pi that is too hot. The device sits in
Fault for ten minutes less half a second and takes nothing. Then one still comes, told once in the log and kept nowhere,
and the device leaves Fault with nobody asking. `HotStartScenario` builds it, over a pretend camera that can stay open and
a `QuietWatch`, so it takes the looks at the camera's power itself.

`EyeObeysItsHeatTests`, beside it, does this with the Eye as its program puts it together: the real camera's driver over
pretend single stills, no motors, and the watch that really goes round, beside a pretend Pi and a pretend switch of the
camera's power. With both chips cool its photos come as fast as they are asked for. With a Pi that can't be read a
caller waits out the ten seconds after the Eye's own photo and then a minute, and the Eye watches on. At 75 no photo
comes though somebody moves, and they are still noticed. Then it comes back by itself after ten minutes, as it does from a
start beside a hot Pi, and another program at the camera makes those ten minutes begin again. A camera that stays on for a
while after each photo is never a fault. `EyeBesideAPi`, in `Rigs/`, builds it, and `DeviceSteps` moves the clock of a
whole device half a second at a time.

`MovementsTurnTests`, in `Camera/Pace/`, asks that same Eye, slowed, for photos. The radar alone has seen something for
twelve minutes, and a caller is told 55 seconds. Then the motion sensor joins, and they are told 5 and get their photo. It
holds an agent's later looks in one visit, a caller who heard of somebody from the sensors' tool, and a photo the movement
itself cut off. `CallersPaceTests` holds the pace and the signs alone, to the tick, with a camera that never says how warm
it is, and `PacedPicturesTests` which pictures count and that the camera is always free again. A picture the camera
refused before it began anything doesn't count, and one whose program started does, however it ended.

`StopNobodySeesTheEndOfTests` stops that same Eye and then has its switch unread for a round, once too hot and once with
both chips silent. The health says why it stopped with `camera_off_unseen` beside it, a refused photo leaves both reasons
standing, and so does the next check. Both are still said once the switch is read again, until the camera has rested its ten
minutes. An Eye that is only slowed says one reason.

`WarmthOnThePageTests`, in `Telling/`, reads the page of that Eye. One whose camera is broken from the start says so among
its parts, and its stage goes by the heat alone: `normal` beside a cool Pi, `slowed` once the Pi can't be read, `normal`
again after the camera is mended, and never a stop that wasn't one. While the thermometer hangs the page still comes, with
the number of the last round and its age, and asking for it reads no thermometer. And settings with the names of the
limits change none of the six numbers.

`DriverFaultTests`, in `Tools/`,
fails a part the register holds ok while its tool's call is under way, through the whole service that `CameraScenario`
builds. The gate lets the call in, the pretend part throws its fault, and the call fails. It holds that the camera
module failing during a picture is marked down with its reason, the camera goes to Fault and the next picture is refused
naming the module. A thermal sensor failing during a search is marked down the same way, the camera keeps watching, and
the next search is refused naming the sensor. A speaker failing in Alert says nothing and is marked down, and the next
utterance is refused in Fault. A picture the caller cancels while `HeldCamera` takes it leaves the module ok and the
camera in Detection. The tools' own tests build their tools over `LonePartCalls`, in the tests' `Health/Fakes/`, a way
to the drivers over a register nothing else reads, and `SensorToolsTests` over its own register. `LoopbackGuardTests`
checks addresses and settings offline. `NullSettingGuardTests` gives a null to every setting the service's options types
take, one at a time, and holds that the composition stops, naming its whole key, and that the builder refuses it by
itself too. It lays one over what the service's own file fills, and puts a stray key beneath one, and both are refused.
A setting left out, an empty text, a null that a later source fills and a null in .NET's own `Logging` go on, and so
does one in the bench's switches, which are then off. The service's own file passes with its three empty texts, and an
empty group leaves the earlier values standing. `UnknownSettingGuardTests` puts a key nothing takes in every section
but the bench's, in each group and under each single value, finding them through the same options types, and holds that
the composition and the builder refuse it, naming its whole key. It holds that a misspelt key stops the program as it
starts, that a section written in another case is still checked, that a time written as an object and a worked-out
number are refused, and that a setting spelled in any case passes. One value where a group belongs, an environment
variable of a section's name among them, it holds refused in words of its own. `ReloadTests`, in the integration tests
since it binds a real socket, writes a Kestrel endpoint and another port into the settings file while the service runs on
Kestrel, and holds that neither is read or bound. `HostFilterTests` and `OriginGuardTests` send a pan straight to
`/mcp` in memory, through `PanRequest`, with the `Host` and `Origin` each names, to a camera `CameraScenario` has
brought to Detection, where a pan is allowed. They hold that this machine's names and the service's own origins are served, and that every other
`Host` gets 400 and every other `Origin` 403, with the camera unmoved. The start's two
tests sit together in the tests' `Guards/Startup/`, while their classes stay in `Guards/`. `StartupGateTests` hold the
service's start with `HeldStart` after the server serves and before the address check. They hold that every request then
gets 503 and never reaches the camera, that the same pan is served once the check passes and the camera has reached
Detection, and that a service the check refuses still answers 503 after its refusal. They also hold that neither the
gate, its start signal nor the service's container is part of the public API. `StartupSignalTests` holds the signal on
its own: a new one is closed and a wait goes on, opening it ends a wait under way, once open a new wait ends at once and
a second open is harmless, and a waiter that gives up stops waiting. Every hosting and guard test builds a complete
camera through `CompleteCamera`, and only the tests of a missing part leave one out. `DeviceHostBuilderTests` holds
the builder's refusals: a builder given nothing, refused for its camera module, a camera with no speaker, refused naming
it, and one with nothing that senses presence, refused naming the radar or the heat sensor. Beside them, a camera with
no thermal sensor is built. It holds that the register starts with each part as the builder was given it, and that a
camera given no lights lists its seven tools, its pictures' address as its one template and its health as its one
resource. It holds that the ranges are read as an option, each axis under its own keys, that a pan range leaving out 0 is refused
naming the pan's keys beside two ending at 0 that start, that a narrower range is the one the tool keeps, that a head
left outside both narrowed ranges is brought inside by the next pan or tilt and a pan past its range then moves neither
axis, and that a key under `Camera` no setting has, the old `Camera:MinDegrees`, a misspelt `Camera:Tilt:Bogus`, or one
under a worked-out range such as `Camera:Ranges:Tilt:MinDegrees` or `Camera:Pan:Range:MaxDegrees`, stops the start
naming it. `CameraOptionsTests` holds that every property of the two settings records is one a key can set. It holds
that the device's id is read as an option, that the default starts the service, and that seven ids that aren't plain
names are refused by name, beside four plain ones that start. It holds that the area is read as an option, that a camera
with none is refused naming the setting, and that six areas that aren't plain names are refused by name, beside three
plain ones that start. It holds that a camera given no event flow is refused, saying so, and that an interaction
distance past the radar's reach stops the start, naming both, as a sample period of a second does, past the motion
sensor's hold, under the pretend sensor. It holds that the service refreshes its register through
one `HealthRefresher` and offers the register as its one health check, named `register`, and that a refresh period of
nothing stops the start, naming it and the range. Every test's camera watches `front-yard`, which `CompleteCamera` puts
first among the arguments, so a test that sets an area of its own wins, and `CompleteCamera` gives it the pretend event
flow. It puts `--Composition:Camera=Pretend`, `--Composition:Presence=Pretend`, `--Composition:Head=Pretend` and
`--Bench:PicturesInWatching=False` there too, so a test that names a real driver or no head, or turns the switch on,
still wins, while the same settings a shell on the bench left in the environment never do, since the command line
outranks it.
`CameraOptionsValidatorTests` holds that each axis's range is checked on its own against the camera's own reach on
that axis, even beside another part that turns further, registered after the camera, and that each refusal names its
axis and that axis's keys, a tilt's never the pan's. It holds a head that can't turn too: the shipped ranges pass on
it, a range backwards or without home is still refused, and beside a pan that can't turn a tilt that can is still held
to its reach. `CameraOptionsTests` holds that an axis given one key keeps its
default for the other, and the other axis both, and that the ranges in force are the settings kept within the reach,
each axis on its own. `FixedHeadTests`, in `Hosting/Fitting/`, builds the whole service on `CameraWithReach`, a
pretend camera with the reach a test gives, its head unable to pan: it starts on the shipped settings and watches,
and in Detection a pan to 20 is refused with the range 0 to 0, the head never asked, while a tilt still turns it.
`SpeechSettingsTests`, in `Speech/`, checks the four defaults and follows the changed settings to the speaker's
limits and the new character limit to both descriptions the model reads.
`PhotosSettingsTests`, in `Frames/Keeping/`, holds that with no setting the store keeps what it always did, that a
setting left out keeps its default beside one that is set, and that each changed setting reaches the store.
`RangedSettingsTests`, in `Settings/Ranges/`, holds, for every setting with a range, that both ends start and the
nearest value past each is refused naming the key and the range, as is a blank or unreadable value, a null, an empty
object and a key nothing takes. Its list has one line for each setting.
`ConnectionPortTests`, in `Settings/Connection/`, holds that with another port set nothing opens an address: each
argument and environment variable that would is still refused by name, as is any other key beside the port, a foreign
`Host` gets 400 and a page on another port 403.

In `Settings/Changed/`, `ChangedSettingsTests` holds the start's line of settings that aren't at their default: each
kind of setting named by its key with no value, one written at its default in another spelling not named, a misspelt
section starting and missing from the line, and every setting of every options type, changed alone, named alone.
`OwnSettingsTests` holds that every options type stands in `OwnSettings`, or is left out for a reason it names.
`SettingsReadOnceTests` saves a refused stop deadline and a refused number of tries while a service runs. It holds that
the stop ends clean on what it started with, with the camera's driver and the sensor's both asked to stop, that no
argument, variable or line of the file has a settings file followed, and that every source keeps its place over the
others. `PastedKeyTests` puts a made-up key in every setting that is checked, and holds that the refusal names the
setting and that nothing said, a cause underneath included, repeats the key.

`CameraStillOptionsTests`, in `Settings/Stills/`, holds that with no key the camera's driver gets its own numbers, that
every setting that driver has is one a key can set and reaches it as set, that the camera's way of sitting is read in
any letter case, that a blank lens position is none, and that a misspelt key is refused by name.
`UsualPictureFocusTests`, beside it, holds over the whole service that a caller's photo is held as shipped, that with
the search on it looks for focus inside the usual time while the start's own stays held, that a photo that finds no
focus is still given, that a camera that can be kept open is asked for held photos, what the start warns, and that a
setting nobody can read stops it. `CameraFeedOptionsTests`, in `Settings/Feed/`, holds that the open camera is off as
shipped, and what is refused of its settings. `OpenCameraDeadlinesTests`, in `Hosting/Fitting/Checking/`, holds the sums
above its deadline and the stop's, and `KeptOpenCameraTests`, in `Hosting/Fitting/Opening/`, that without the setting
the Eye is put together as before, and that with it the start says so, opens the camera once and closes it, and refuses
the real sensors. `CameraStillOptionsValidatorTests` holds that each setting outside the camera's limits is refused
naming its key, beside the defaults and full resolution, which pass; that a search time left as `null` in a settings
file is read as none and refused; that a service of pretend parts refuses to start on a width too wide, a misspelt key,
or a way of sitting that is a number, another word or blank, naming it, and starts on a good one; and that a still's
setting written under `Camera` stops the start, naming it. `RealCameraDeadlinesTests`, in `Hosting/Fitting/Checking/`,
where the start's checks of the fitted camera are tested, holds a real camera's three deadlines, over the pretend camera
hardware. A still given 8 seconds, warm, cold or looking for focus, which with what may come beside it only equals its
deadline, refuses the start naming both settings, and one of 7.999 starts. Under the capture's 10 that is 2 seconds to
be cleaned up, for each of the three, the cold one also when the start and the stop have the time for it. Under the
qualification's 17 the cold one has 7 seconds more beside it, 2 for the heat watch's first round and 5 for an older
camera program. A start's deadline of 16 seconds with the shipped numbers is refused, its words written out in the test,
and one the shortest step longer starts. A stop's deadline of 11 seconds, which only equals the longest still's 7, the 2
to be cleaned up and the 2 for the heat watch to end, refuses the start naming its setting, its words written out in the
test, and one the shortest step longer starts. One of 11.5 seconds is refused beside a still of 7.5, whichever of the
three kinds that is. A pretend camera is let through with deadlines a real one is refused, and the numbers the program
ships suit a real camera. The start's 17 seconds and the stop's 12 are the same in the settings file as in the code.
`MovementPhotoTests`, beside them, holds that real sensors and a camera that can stay open stop the start, however they
came together: the driver made by the builder or handed in, one given in place of a camera of single stills, a camera
that doesn't say, and sensors nobody knows. Each is refused in the same words, written out in the test, with no photo
taken, no pin read and no port opened. The program's own real camera beside the real sensors passes, which is only
built, never started, and so does a camera that can stay open beside the pretend sensors. The health tests, in
`Health/`, hold the profile and the register on the pretend parts. `DeviceProfileTests` holds each part's policy,
presence as the radar or the heat sensor, a profile leaving out a part refused, what a camera with no speaker or no
presence is missing, and that the profile without motors differs in its head alone. `HealthRegisterTests` holds a new
register waiting with each part as it was given, every part in order, every driver ok making the camera ready and
claiming nothing else, a failed radar beside a working heat sensor leaving it ready, and both presence parts failed, the
speaker degraded or a part marked down before any check losing it. With every part of the camera given and ok, one part
marked down loses it exactly when it is one of the four the camera requires, the camera module, the frame store, the
head's position and the speaker, and leaves it ready for any other part. A part nobody answers for is never marked down,
and an answer for a part not given is left out. Its announcements hold too: a refresh that makes the camera ready says
so once and answers the same revision, a required part marked down says lost with the next revision, and a refresh that
changes nothing, or a radar lost while the heat sensor holds, says nothing. Its versions hold, over `HeldHealthDriver`,
a driver whose every check waits until the test answers it: an ok that arrives after a mark-down can't undo it and says
nothing more, a check begun after a mark-down brings the part back, and of two checks under way at once the later one's
answer stands even when the earlier one answers last. While a check waits on its driver, or a listener is told of a
change, another thread still reads the register at once. It holds held work: a new register holds none, held work is
kept apart from the parts and moves neither the readiness nor its revision, and cleared it is gone. A way of watching
that fails is reported beside the parts' last health, which stays ok, while the device waits, until it sees them again;
each part it can't see stands on its own, so one driver seen again leaves another unseen, and each kind is reported in
its own order with its parts in the inventory's. `SaidReadinessTests`, in `Health/Saying/`, holds what the device says,
in its report and as .NET's health alike. With neither sensor seen, by either way of watching, it waits, and it is ready
again once they are. It waits too with one sensor down and the other unseen, and stays ready with one unseen and the
other fine, or with the camera's module, the head, the speaker or the thermal sensor unseen. A device that lost its
speaker says lost, whatever can't be seen. And while a sensors' check throws, or sampling is marked failing, nothing is
announced, and a refresh still answers ready with the revision it had. `HealthRegisterTests` also asks the register
about one need: it holds presence met while either sensor is ok and unmet with both down, naming each with its own
reason, and a need never met by a speaker only degraded, nor by a part not checked yet, not fitted or not monitored.
`PartDutyTests`, in `Health/Trust/`, sets every part degraded, one after the other, and finds that the camera's module
alone does its job. `SlowedCameraTests`, beside it, puts a degraded camera in the whole service: an ordinary photo comes
through MCP and the camera's health stays as it was, the controller's look at the light is answered, the Eye stays
ready, and somebody who moves opens an event on the first reading, which drives, as when all is well. A camera that is
unavailable loses the Eye and its photo is refused with its reason, a degraded motion sensor doesn't stand in for a
radar that is gone, and a degraded radar isn't believed because the camera is let through. A mark-down answers whether
it changed the part: the first does, the same again doesn't, another reason does, and a part not fitted or not monitored
is never changed. `PartCallsTests` holds that a call that works answers what the driver answered and logs nothing, that
a fault for the call's part marks it down with its code and reaches the caller as the same exception, and that the
mark-down is logged once, the same fault again logging nothing, with the driver's words, a path, a line break and a
forged line among them, on one line `DiagnosticText` cleaned. Words with a lot of chatter before their error keep the
error, and a fault with no words is logged with its code alone. A cancellation or a refused argument marks nothing and
logs nothing, through `RecordingLogger` as the register's own log, since the register logs what it marks down. A fault
for another part marks nothing, logs nothing, and reaches the caller as a `MisnamedPartFaultException` holding the same
fault, its message the line that names both. Asked straight, the register answers `OwnedByCall` for the call's part
twice over, the second time with the part already down, and `NotInCall` for another part, its parts as they were. With a
deadline, `PartCallsTests` holds that a presence read past it marks the radar and the heat sensor down as
`driver_timed_out`, that a read refused while it runs marks them down too, that once it ends a check answering ok brings
them back, that a fault the driver gives after its caller left still marks its part down, and that a call without a
deadline, the lights' inhibit, still runs while a check of the lights is overdue. A camera that owes trials hears of a
missed deadline before its part is marked, and hears nothing of a caller who gave up.

The deadlines have tests of their own, in `Health/TimedOut/`, on a fake clock and over `DriverHold`, a gate a test holds
a driver at, deaf to its token or blocking its thread. `OverdueCallsTests` holds that an answer within the deadline
comes back; that a hung call lets its caller go at the deadline and not a tick before, naming its parts, its token
cancelled; that while it runs past it a call for one of its parts is refused without reaching the driver and a call for
another part runs, while a call still within its deadline fences nothing; that the time of day jumping an hour forward
fences no call within its deadline, and jumping an hour back keeps an overdue call's parts fenced, on `SteppedClock`,
in the tests' `Clocks/`, whose time of day jumps while its steady time and its timers run on; that a caller let go by a
timer a tick early by the steady time, whichever way it waits, leaves the parts fenced behind it, and that a timer that
hasn't fired though the deadline has passed fences them too while the first caller still waits, both on the same clock,
whose steady time can drift from its timers; that once it ends calls reach the driver again; that a driver blocking its
caller's thread still lets the caller go; that the caller's cancellation, asked to let it go `OnCancellation`, ends its
wait at once and the call still fences; that a caller held `WhenTheCallEnds` who cancels passes the cancellation on to
the driver at once, waits on while a driver deaf to it is still in the call and is given its answer, and is let go at
the deadline and not a tick before when the driver ignores the cancellation; that a driver's own timeout and fault come
back as themselves, unfenced; and that an overdue call is logged once at its deadline and once at its end, a late
failure with its words cleaned, never once per refusal. `CallEndingsTests`, in `Health/TimedOut/Endings/`, plays each
way a call can end around its deadline, on `HandFiredClock`, in `Clocks/`, whose timers fire only when a test fires them,
so both orders of the deadline's two timers are played. It holds that a driver that gives up at its deadline has both
lines in either order, whichever way its caller waits; that a caller who cancelled and whose driver gives up leaves none,
and one whose driver runs past the deadline leaves both; that a driver that cancels itself in time, an answer just
before the wait sees the deadline and a driver's own failure there leave none and come back as they are; that a
driver's own failure just after it is logged as a late end; and that a caller held `WhenTheCallEnds` who cancels once
the log has said the call was late, before it has heard anything, is still told it timed out, in either order of the
two timers, its thread held meanwhile by `HeldCallerContext`. `BoundedHealthCheckTests`, over `HangingDriver`, holds
that one
hung check ends the refresh at its deadline with every other driver answered and its parts as they stood and unseen, the
device waiting meanwhile, since those parts are its two sensors, that two hung checks end it at one deadline, not two,
that the abandoned check's late answer changes nothing, and that a driver still overdue isn't asked again until its
check ends. `HungPresenceTests` runs the whole service as built, with a presence sensor that hangs: the presence tool is
answered as failed at its deadline, never "ask again" though its sensors bring Fault, the next call is
refused at the gate naming `driver_timed_out`, and the thermal sensor, the camera and a refresh still answer; a hung
presence check ends its refresh at the check's deadline. `HungCheckRoundsTests`, in `Rounds/`, checks the parts every 5
seconds with a camera whose every check hangs for its whole deadline, `HungCheckCamera`, and holds that no two of those
checks ever run side by side, and that whoever comes after eight of them is noticed and has their picture taken.
`CameraDeadlineTests`, in `Camera/`, puts every caller of the camera together by hand
over `HangingCamera`, a camera whose every call hangs deaf to its token
until the test lets it go, with its health check held to its deadline over the same `OverdueCalls`. It holds that
each caller, the pan, the picture, the scene read, the controller's turn, the qualification and the stop, answers at
its own deadline and not a tick before, marks the parts it asked down as `driver_timed_out` and leaves the camera's
other part as it was, while a presence read answers on time; that a caller of the first four who cancels keeps the
camera busy until the driver's call ends, and past the deadline frees it, the part asked timed out and the next call
for it refused without reaching the camera; and that a hung health check of the camera ends its refresh at the
check's deadline, the camera's parts as they stood and unseen, while a capture asked meanwhile is refused without
reaching the camera and marks the module `driver_timed_out`. `OverdueSampleTests`, in `Control/Presence/`,
holds that the sampler's hung read ends at its deadline with nothing read, both sensors timed out, no detection, and
no later sample reaching the sensors until it ends; that the samples lost this way list sampling as failing, with one
warning, which a good health check doesn't clear and a reading in time does; and that the controller still stops while
a read hangs deaf to its token or blocks its thread. `PresenceOptionsValidatorTests` holds
the read's deadline at a second, and a start with a longer one refused, naming the setting and that second.

`PresenceSensorsSettingsTests`, in `Presence/Driver/`, holds that a start with the lines read every fifth of a second is
refused, naming the setting and the one value it may have, and so is a day written `24:00:00`, saying how it was read.
It holds too that with no setting the driver's limits are its own, and that each of the seven numbers comes out under
its own name.

`PresenceWaitsTests`, in `Presence/`, holds the two defaults to the presence sensor's own contract. That contract,
`PresenceSensorContract` in `tests/Nagwag.Devices.Contract.Testing`, gives any presence sensor one second to answer a
read and five to answer a health check. By default the service waits exactly that long, and the test fails if either
default ever becomes shorter, since a good sensor would then be marked down only for being slow. It reads the defaults
alone, so a wait someone sets shorter in the settings isn't caught.

In `OngoingWorkTests`, a head whose turns throw a fault for the radar fails the
sweep four times and has it held, as the head's turn failing, with no part marked down. In `SamplingFailureTests`, a
presence driver's fault for the speaker is a failed sample: no part goes down, three in a row report sampling failing
for the radar and the heat sensor with one warning, and fifteen seconds of them never end a visit.
`StartupQualificationTests` holds, on a fake clock, that a driver that hangs, never honouring its token, is walked away
from at the deadline and not a millisecond before, its token cancelled and its part held as timed out, with one warning;
that released late it changes no health and its end is logged; that one that still qualifies late is owed its stop, its
part still held; that one driver's hang doesn't delay another's; that one that blocks the thread it is called on holds
up neither another's nor the start, which goes on at the deadline; and that a fault in qualification marks its part
down. It also holds that a proof that breaks leaves out its own parts alone, with one line, though the driver's check
would answer ok; that the start still waits for the others then; that a proof which ends just as its deadline passes is
late; that a driver which throws or hangs as it is called off holds nothing up; and that a stop as a proof breaks ends
the start and marks nothing down. Lights that are late or name their own fault have their inhibit asserted once. One that
throws, or never comes back within 2 seconds, neither breaks nor holds the start, and is told in one error. And a late
camera is told before its module is marked down.
In `LeftOut/`, `LeftOutLightsTests` runs the qualification over the real lights' driver and the pretend lights' hardware.
Lights whose proof ends well just too late, and lights whose first reading fails, stay dark though their output sticks on
after that. `LeftOutSensorsTests` runs the whole service over the real presence driver and pretend lines. A heat sensor
whose first read hangs past the deadline leaves the Eye in Fault, with a reading refused, and once the line answers the
Eye notices the person who stands there.
`LateAndBrokenStartTests` holds the same on the whole service. A camera whose first photo hangs past the deadline is down
while it hangs, with no second photo beside it. The late photo comes back whole and counts for nothing, and one trial
brings the camera back once it has rested. One whose proof broke before its first photo comes back by one trial too, once
it is mended. A presence sensor whose proof broke leaves the Eye in Fault, naming the radar and the heat sensor, and a
reading is refused, never answered as nobody there. The first health check that finds both well brings the Eye back.
`LeftOverProgramTests` holds a whole start with the shipped numbers, the real camera's driver over a pretend program,
while another camera program is still there. One that goes after 3 or 4.9 seconds is waited for, with nothing started
beside it, and then the camera works. One that stays keeps the camera down, named in the camera's note, while the service
runs and its sensors are read. And a still of 6.9 seconds after a wait of 4 still counts. Two more have everything late
at once: the first read of the Pi hangs for its 2 seconds, the older program is waited for until 5 seconds after that, and
the photo hangs until 8.9 seconds after it began. The camera is then down at 15.9 seconds for its photo's own reason,
`no_response`, and never as `driver_timed_out`. The same start with a photo that comes after 6.9 seconds ends with a
camera that works.
`QualifiedStartTests` holds that a started service has qualified its lights, that a start refused at the address check
asserts their inhibit and qualifies nothing, that a controller that fails still has the run inhibit and stop the lights
while the run fails with its failure, and with both when the inhibit fails too, the controller's first; that a clean
stop whose inhibit fails fails the run with `OrderlyStopFailedException`; that a refused start whose inhibit fails, or
never comes back, still throws its refusal, the failure beneath it; that a stop during qualification stops the app and
then inhibits the lights, the caller hearing the cancellation first and the attempt that never ended beside it, that
lights which hang at qualification and at every check still let the camera reach Watching, held as `driver_timed_out`,
and that a deadline the clock can't make is refused. `OrderlyStopTests` holds that lights that qualified are inhibited
first, then stopped, handing nothing back; that an inhibit that fails is logged and handed back, and the lights still
stop; that lights that never qualified are only inhibited, an abandoned attempt that never ends logged once at the bound
and handed back; and that a stop of the lights that hangs is walked away from at the bound, logged and handed back. The
tests in `Hosting/Stopping/SideBySide/` share its `StopRig`, the stop put together by hand on a clock only the test
moves, with `ScriptedStop`, a driver whose stop does what the test says. `HeldDarkFirstTests` holds that no stop begins
before the lights are held dark, and that an inhibit that never comes back is given up on at 2 seconds and not a tick
sooner, every stop then beginning and only that failure told. `SideBySideStopTests` holds that a photo of the real
camera's driver that hangs until 9 seconds takes no time from the sensor's stop or the lights', nor does one that ends
by itself; that such a photo, gone at 9 seconds, still ends in time when the lights never say that they are dark, only
their failure told and the camera not marked down; that a stop that never ends, or blocks its thread, leaves the others
to end before the clock moves, its failure alone told at the deadline; and that the lights' failure is told first,
whichever came first. `StopRigTests` holds that the rig's own waits never need the thread that asked.
`RealLightsStopTests` runs the same stop over the real lights' driver and the pretend lights' hardware, with a history
installed in a fake folder, the lights turned on through the driver the service made. It holds that a controller that
fails with the lights on fails the run with its own failure and leaves them dark, their clean off saved, so a new driver
over the folder qualifies them ok; that a clean stop whose inhibit throws still does the same, the run failing with
`OrderlyStopFailedException`; that one whose inhibit never comes back still leaves them dark; that a stop during a
held qualification leaves the folder byte for byte as found, and the qualification, finishing after the stop's inhibit,
never lights them, an on refused; and that lights whose qualification broke halfway, as their own watch began, never
count as qualified and are held dark from then on: an output that sticks on later gives no light, long before the stop,
and an on is refused. `DriverStopTests` holds the drivers' stop, over `StoppingSensor`, a pretend
presence sensor with work of its own that never qualifies, which counts its stops and can hang without honouring its token or
throw. It holds that a service with such a sensor fitted stops it once and ends clean; that the stop runs though the
start walked away before anything qualified; that it runs too for `HeldSensor`, a sensor like it that must prove itself,
whose own qualification hung past `Qualification:Deadline` and was walked away from, since that attempt may have left
its work running; that a stop that hangs is walked away from at `OrderlyStop:Deadline`, one warning naming `radar,
heat_sensor`, the run failing with `OrderlyStopFailedException`; that a stop that throws is logged naming its parts and
handed back, and the wait for the abandoned attempts still runs after it; and that a service with the pretend presence
sensor ends clean, its stop logging nothing. `RealCameraStopTests` runs the same stop over the real camera's driver,
given as it is over the emulators' `PretendCameraHardware`. It holds that a still in flight is called off and gone
before the run ends clean, the camera module then locked out, and that a still whose child won't go is walked away from
at `OrderlyStop:Deadline`, the run failing with `OrderlyStopFailedException` and the module's health a hardware
fault. One more has the stop put together by hand on a clock only the test moves, with a heat watch that really goes
round: a photo gone after 9 seconds and a last read of the Pi that hangs for 2 more end at 11 seconds, with nothing
failed. `RealPresenceTests` holds the real presence driver as the builder makes it, over the emulators'
`PretendSensorLines` and `PretendRadarPort`, never the board's own lines or port. It holds that asking for the
sensor makes the lines first and the driver after; that the pins and the port the `PresenceWiring` settings name are the
ones taken and opened; that a run's stop closes the
radar's link and leaves the lines held, and disposing the service lets them go once with no read after; that a sensor
given as it is, though it can be let go, is never let go by the service, over `CountedPresence`, a pretend sensor
shaped like the real driver that counts how often it was let go; that a driver the factory made is let go by the
container, once; that a service given a sensor as it is never makes the lines; and that lines whose reads fail with a
radar that sends nothing leave the radar and the heat sensor unavailable for `no_response` and the device in Fault,
the start going on. It also holds that the real driver given with no composition beside a flow that isn't the pretend
one, made by the builder or given as it is, stops the build in the words of `RealPartsWithoutPretendFlow`, naming
`radar, heat_sensor`.
`HeldPartsTests`, in `Health/Parts/`, holds that
a held part reads its reason in the reply and in a failed need, that its driver is never asked, and
that the camera is still ready with its optional lights held; that a check begun before the hold and ending ok
afterwards marks nothing healthy; that neither a later fault nor a second hold replaces the first reason; and
that an answered change logs one line, at a warning when it isn't ok, while the same answer again logs none.
`ProtectionLogTests` holds that each of the lights' causes writes one line of its own, none empty and no two the same,
each at its level, with a note's failure on the same clean line. `CameraLogTests`, in `Camera/`, holds that each thing
the camera's driver finds writes one line at its level, that a failed still is told by its cause, a camera another
process holds among them, or by none when no failure came with it, that an open camera that was lost is told with its
cause, as an error only when its program won't go, that the photo of a camera that has cooled down is told as the
camera's own, that a round of the heat's watch that broke is told with what broke it, that what the camera's program
said, or else the failure underneath, follows on the same clean line, with the error a program ends on kept though a
thousand letters came before it, and that a sensor's time is written in UTC. `AnotherProgramSaidTests`, in
`Camera/Programs/`, holds that another program's name is in the log once, clean and cut short, and never in the health or
in a refused picture's answer.

`HealthRefreshTests` holds a refresh over `FailingHealthDriver`, a driver that answers its parts ok until the test
makes its check throw. A camera whose check throws, its words holding a path and a forged line, keeps both
its parts ok, shows them unseen by `HealthCheck`, and the speaker is still asked, so the camera stays ready.
Two drivers that fail are both unseen, and once the camera answers again only the speaker is. A camera
that fails its very first check still names both its parts, which wait not checked yet, so the camera waits too.
A failure logs one warning, its words on one clean line, however many checks it lasts, and its end one line
of information, while checks that answer as before log nothing. The caller's own cancellation goes back to it and leaves
nothing unseen or logged, while a driver's own cancellation is its failure. And sources with a part twice,
a driver with no part, a part the profile doesn't watch or no driver at all are refused with the words of
`SourcesDontMatch`, beside the camera's own, which are taken. Over `HeldHealthDriver`, whose checks end when the test
answers or fails them, an answer with another driver's part, a part twice beside or in place of the other, one part
alone, or nothing at all is set aside whole: every fitted part stays ok, the camera's two show unseen, and one warning
says what it answered for. An answer that says the head is `not_fitted`, or `not_monitored`, or is unavailable or
degraded for one of the register's own four reasons, beside the camera module down, is set aside whole too, with one
warning naming the part, its condition and its reason; the next answer that holds is taken, the module down and the head
ok, and both are seen again. Of two checks under way at once, an older answer after a newer failure changes nothing, the
parts still not checked yet and unseen, and an older failure after a newer answer changes nothing either, the parts ok,
seen and nothing logged. `MonitoringStateTests`, in `Health/Monitoring/`, holds that a driver's check is its newest
until that driver is asked again, whatever another driver's checks do, and that a mark answers whether it changed
anything, while the faults it hands out are a copy, in kind order with their parts in the inventory's.

`HealthCheckFaultTests` holds a check that throws a part's fault. Of a camera seen ok, the head's fault marks the head
down and seen while the module keeps its ok, unseen, and the log reads the mark-down and the module left unseen. A
module a failed check left unseen stays unseen through the head's fault, and a whole answer after it sees both. The
speaker's fault, its driver's only part, leaves nothing unseen and logs only the mark-down. An older check's head fault
after a newer answer changes nothing. And a fault for the speaker from the camera's check changes no part: after a
failed check the camera's parts stay unseen, after an answer they become unseen, and over three checks one warning names
the speaker. `HealthRegisterBesideTests` holds that a head's fault with a lost position beside a lockout is reported
with both, from a failed call and from a health check that throws it.

`HealthResourceTests`, in `Health/Reporting/`, reads the health through a real client and server joined in memory. The
server lists it at `nagwag://health` under `health`, as JSON. A read answers one JSON text of the state, the readiness,
and every part in the inventory's order by its wire name, an ok camera module with no reason, a thermal
sensor not fitted, `not_fitted`, and microphones not monitored, `no_driver`, among them, and no held work. Held work is
read with its state and its code, `controller_work_failed`. The pretend parts it was made with are read as given, each
by its wire name, an empty list is written as `[]`, never left out, and the readiness and every part read the same
with a list as without one. Each way the picture switch can stand is read by its wire name too. `no_response`,
`bad_readings`, `position_lost`, `overheated` and `hardware_fault` are each read as their own code. No
way of watching fails until one does, and then it is read as `presence_sampling_failed` with its parts, `radar` and
`heat_sensor`. A read over a driver whose check never answers asks it nothing, and reads waiting, the module not checked
yet. And the whole service, through `CameraScenario`, answers its health in Fault: the state, lost, and the camera
module unavailable with the code it was marked down with, `no_response`. Through `CameraScenario` too, a head whose
driver throws `PartFailedException` with words holding a path, a host's name and a forged log line is read as
`position_lost` alone, with none of the words in the text. And a head whose driver fails with a message holding a file's
path, a host's name, line breaks and a forged log line is held, and read as `watching` and `camera_operation_failed`
alone: neither the path, the host, the forged line nor either exception's name is anywhere in the text. A camera whose
health check throws once it watches, `UncheckableCamera`, the pretend camera with a `FailingHealthDriver` for its
health, is read a refresh period later still `watching`, its module `ok`, and `health_check_failed` with only
`camera_module` and `head_position`.

The tests in `Health/Noticed/` read `newestEvent` off the page, through `HealthPage`, a client over a real server in
memory, and `PageEvent`, the field's values as the page wrote them. `NewestEventOnThePageTests` holds, over
`CameraScenario`, that a walk past the radar is there with its id, time and sensor, and a second one with its own. It is
null before the first event and after a restart, and it has those four words alone. `WalksOnThePageTests`, over
`ControllerRig`, holds which sensors are named, the radar first, and that a sensor that is down never is. The event
stays on the page once the camera watches again, and `isDriving` is no there. A walker back within 30 seconds is a new
event, ten minutes in view is one, and an older event taken up again keeps its id, time and sensor. The time is the
reading's own, a sighting from a state already over changes nothing, and the page never says yes once the camera is in a
state no event drives in, though the ledger hasn't heard of it yet. That one is `NewestEvent`'s own doing, with or
without the hold.

`PageUnderChangeTests` holds what the hold is for. Eight readers ask the resource for the page, with no client in
between, while the camera goes through its states as fast as it can for three seconds, over `LedgerDrive`. Each event
the camera verifies there is the newest one and the radar's, and nobody accepts one the motion sensor noticed: it is
lost first, or was noticed in Fault and only waits. So a page in Verification says yes for a radar's event, and the
first one that says anything else ends the race and fails the test. It can't fail while the hold is there. Without it,
it fails on a computer with two cores or more, most often within a second. With one core hardly any change lands in the
middle of a read, so the race finds nothing there.

The tests in `Health/Reporting/Temperatures/` read `warmth` off the page over `WarmthRig`, the health served to a real
client in memory over the pretend thermometer. `EyeWarmthTests` holds that the page has the chip's number, or says that
it can't be read, in each of the nine states. A last number stands at 32 seconds with its own time and not a tick longer,
and a clock that jumps an hour either way changes no age. Both forms are held letter for letter, so a limit or a
temperature of the camera beside them would fail. `CameraWarmthTests` puts the real camera's driver under the same page and
holds four answers letter for letter: all well, slowed by a warm Pi, stopped nineteen minutes ago and still, and slowed
since the Pi can't be read. It reads each page after an earlier one, so an answer that was kept would fail.
`HungThermometerTests` hangs the thermometer under a whole device whose camera watches no heat. A
part that breaks then still takes it to Fault, a photo still comes, and the health comes 2 seconds after it was asked
for. A device told to stop then ends its run and is let go, though the read never comes back. `FittedThermometerTests`,
in `Hosting/Fitting/Warmth/`, builds the camera as its program does, on a computer with no such chip: the thermometer is
the real one, the health says `unreadable`, the camera watches, and the list of pretend parts is the same eight.
`FittedHeatWatchTests`, beside it, runs the program's own composition of the real camera over a test's thermometer and
switch: the watch goes round, every read of the thermometer is one of the device's one reader, and with neither given both
are the kernel's files. `QuietWatch`, in `Camera/Cooling/`, is the watch the other tests here give a driver they make by
hand: the real one, stuck in a round. It has said that its first round is over, so a start waits for nothing. After that
it says nothing and sets nothing on a test's clock. A camera nobody goes round for is slowed after 32 seconds, so
`TrialRig`, which runs longer, has a `CoolPi` from `Rigs/` say every 10 seconds that the Pi is cool. A device a test builds
from its settings or from its parts gets a pretend Pi and a pretend switch from `CompleteCamera.BesideAPretendPi`, or a real
camera's driver would be slowed on any computer that isn't a Pi.

`HealthRefresherTests`, beside the resource's tests, holds the refresher over a counting driver,
`CountingHealthDriver`, on `WatchedClock`, the tests' clock that says when a timer is made on it. Before the signal
opens, no timer is made and no driver asked, however far the clock moves; once it opens, nothing is asked at once or a
tick before the period ends, exactly one refresh comes when it does, and each further period brings one more. A stop
before the signal ends the wait, and a stop while the timer runs ends it, both with no failure, and nothing is asked
after. `RegisterHealthCheckTests` holds waiting read as degraded, ready as healthy and lost as unhealthy, and that
reading the check again and again asks no driver and leaves every part as it was. `HealthOptionsValidatorTests` holds
the two defaults, a refusal of its own for each when both are wrong, and that a check has ended before the next is due
at every period the range allows. `TransitionTableTests`, in `State/`,
holds each of the twenty-six rows with its guard met, entering the state the row names, written out in the test rather
than read from the table. Beside them, each guarded row with its guard unmet finds nothing, a required part not yet
answered in Boot among them, and the same visit heard again there. So do twelve inputs that have no row in their state,
such as a fault cleared in Watching, or `AlertStanding` anywhere but Watching. `CameraStatesTests`, beside it, holds
`CameraStates`. A new one is in Boot at generation 1 with a live lease, and a change moves the state, counts the
next generation and ends the old lease. An input with no row changes nothing, and a row that keeps the state keeps its
generation, its lease and its ticket current. An ended lease, let go, still cancels what it is joined to. A ticket is
current until the state changes, and fifty asking to leave Boot at once make one change. A ticket says its state, and
when that state began, on the clock `CameraStates` is given. Its look goes up on entering Watching or Recovery and no
other state, and by `LookAfresh()`,
in Alert and in Fault alike, which keeps the rest. The `Control/Events/` tests drive `CameraStates` and the ledger
together, through `LedgerDrive`, as the controller does: the ledger follows each row an input takes, and whatever it
answers is fed next, in order. `EventLedgerTests` holds every row of the correlation table: a wake opens an event that
drives, the driving event's outcomes move the camera and are written in order, and a duplicate, a late outcome, an
unknown event and another area change nothing, the last two logged. It holds the causes: a danger goes to Alert from
Watching too, a second adds its cause beside the first, `Finished` releases only its own, and the last cause ended
leaves through Recovery. It holds the clears: one ends only its request, one before its request keeps the late request
out, repeats change nothing, no clear ends a danger, and a ledger made again over the same closed-request store still
ignores the late request, which proves the ledger keeps no marker of its own, not that one survives a restart. It holds
too that the ledger says whether the driving event was accepted. In `Control/Events/Opened/`, `NewestEventTests` holds
what the ledger tells of the newest event: it drives in Detection, Verification, Tracking and Interaction, even once
finished, never in Alert or Fault, and not while an older event has its turn. A wake with no sighting is refused.
`EventOpenedLineTests` holds the one information line for each opened event, its state and sensors, none for a later
turn, and one alone for somebody who stands there a minute. `VisitWhileBusyTests` holds that the ledger calls a visit
new only until its event is opened, one that drives or one that waits. Of two visits, the board's word on the first still
moves the camera. The ticket says the board has confirmed somebody from the first such word the ledger took, of an event
that waits too, and still says so once that event is finished and the state is another. A danger alone is no such word.
A new visit sensed just as the state changes has its event in the next one. A new visit in Verification switches no
light, reads no scene and turns no head. A new visit in Boot is one event that drives nothing there, nor back in Watching,
until the board accepts it and it has its turn, and somebody noticed in Fault who is heard again in Boot has no second
one. `VisitInBootTests` goes through the whole controller, with a health check held open. Somebody who comes and goes in
the Boot after a fault has an event with the time they were sensed, which wakes nothing, and whoever comes next has their
own. Somebody who stays has two, and the second drives. And while the service's first check runs, no sensor is read.

`Control/Events/InFault/` holds what a camera in Fault writes down. `MovementInFaultTests` goes through the whole
controller, over `ControllerRig`: six movements four minutes apart are six events with six ids, each noticed in Fault,
and ten visitors, each fifty seconds after the one before was last seen, are ten, and Fault is never left; a movement
calls off no work that runs under Fault's ticket; somebody who stands there a minute is one event; and a camera that
fails while somebody is there has two. `WaitingEventTests`, over `LedgerDrive`, holds that such an event doesn't drive,
by the ledger's own word and the page's, in Fault, in Boot or back in Watching, until it is accepted and takes its turn.
Of three, only the accepted one does. A danger for one is kept and brings Alert once
the camera is back, and a movement in Watching or Recovery still opens one that drives. `KeptStateTests` takes every row
that keeps the state from the table, but the two for somebody sensed, and holds that the ledger answers no input to it,
opens no event and writes no line, even with an accepted event waiting. `NothingActsInFaultTests` serves the whole
camera in a dark scene, with the lights' real driver over the pretend hardware, so each part would act if the camera let
it. Somebody noticed in Fault, for a failed camera and for a failed speaker, turns no head, lights nothing and says
nothing, and a caller's pan, tilt, speech and light are refused for Fault as before. Its control goes first through the
same scene outside Fault: the head sweeps while the camera watches, the light comes on by itself in Verification, and a
caller's words are heard in Alert. `RoundsThroughFaultTests`, over `ControllerRig`, takes a camera into Fault and back
three times while somebody stands there all along. With no event accepted that is seven events: the first, one in each
Fault and one after each return, and an outcome for the very first is still taken at the end. With the first and the one
from each Fault accepted it is seven too, and after each return the one from that Fault drives. `OpenedEvents` reads the
events back from the log for them.

In `Control/Events/Flow/`, `OnlyATestSendsTests` holds that only a test says anything on the pretend event flow, so
nothing we ship can say yes to an event. No method of the service or of the pretend devices calls
`PretendEventFlow.Send`, asked of the same `CallerScan` the gate's tests use, and no other project of `src` references
either of the two, so they are all that could. The scan is seen catching a send from inside a lambda and one from an
async method, each in a class of its own in `CaughtCases/` that is never run. A send reached only by its name in a
string is out of its reach.

`EventPromotionTests` holds the turns: a wake in Recovery opens a new event, an `Accepted` earns a turn in Recovery or at
once in Watching, an event accepted and confirmed while another drove reaches Tracking, a `NotConfirmed` is fed again in
order, the oldest goes first, a turn is taken once, and a `NotConfirmed` alone, an invalid `Confirmed` or `Finished`
earn none. `AlertCausesTests` holds the focus and the three roles apart, and `AlertThroughFaultTests` the causes across
Fault: a danger in Fault and a request in Boot are kept and restore Alert, a closed request stays out, one of two causes
ended leaves the other to restore Alert, the only cause ended leaves Watching, and an open cause beats an eligible
event. `FlowReaderTests`, beside them, holds the reader over
the pretend flow on `WatchedClock`, which says each time a timer is made, so a test moves the clock only once the reader
waits. A flow held down is tried again exactly one, two, then four seconds after each failure, and four after that, not
a moment before, and with other waits set it doubles from the first to the longest and says both. A dropped connection
is opened again a second later and the reading goes on, an open flow starts the waits again from the first, and what
was sent while it was down reaches the queue once it opens, in its order. An outage is logged once, as a warning naming
the loss, and its end once, at information. A flow that ends, or whose read is cancelled by no stop of ours, stops the reader with `EventFlowEnded`'s words. An open the flow refuses, an input it
can't read and a fault in its code each stop the reader as they are, after one open and with no wait, through
`ScriptedFlow`, a flow the test scripts to fail or end. The service's stop, while the reader waits or while it reads,
ends it with no further try. The `Control/` tests hold the controller. `ControllerOptionsValidatorTests` holds that the
defaults pass and are what they always were; that the sweep's rest at nothing, at half a millisecond and a millisecond
past the longest is refused naming it and the range, a negative one as it was written, while both ends of the clock's
range pass; that each of the two plain numbers at zero is refused naming it; that no two numbers inside their ranges
work against each other, the longest reading gap shorter than the window and the observe time than the clear period; a
sample period of half the motion sensor's hold or more, from 1 second to 4.9, refused for that beside its range, and one
of 999 ms by its range alone; a sweep step wider than the pan's range refused, naming the pan's two keys, beside one as
wide that passes, held to the pan's range alone so a tilt range narrower than the step passes, and an interaction distance
past the radar's reach refused beside one at it that passes; and that a duration written as a bare number, `"30"`, is read as
thirty days. `WaitLimitsTests`, in `Settings/`, holds both ends allowed and every wait outside refused, and the ends
held to the platform: .NET's delay takes the longest wait on the device's clock and refuses a millisecond more, and its
timer takes both ends and refuses a tick shorter or a millisecond longer. `PresenceEdgesTests`, in `Control/Presence/`,
holds the edges on their own: someone sensed said once while they stay and again in a new state, the radar within three
metres in the zone and at 3.5 not, the radar at no distance sensed but saying nothing of the zone, so someone in it is
never said to have left, warmth alone sensed but never in the zone, gone said once a window after the last sighting,
a window counted from the state's start when nobody was seen, a sighting inside it starting it again, and a visitor who
steps back left only after the window. Gone and left said in one state are both said again in the next, for somebody who
comes close there and goes. With no half that counts, nothing is said however long it lasts, and such a
stretch starts the window again. With the radar left out, the heat sensor alone says someone is there and never in the
zone, and feeling nobody for a minute says nobody gone or left; once the radar counts again and sees nobody, gone and
left come a whole window later. Its readings come every half second, the sampler's pace, since a reading of nobody after
a longer gap is no evidence: after a stall it says nothing, and gone and left come a whole window of readings later,
while a sighting after a stall still counts at once. It holds a second visit in the same state too: someone sensed said
again for two movements a minute apart, three minutes apart with either sensor broken, after three minutes nobody could
read, and every three minutes though a reading fails in each minute between; with the radar left out, said again exactly
two minutes after they were last written down and not one reading sooner; said once for someone in view for an hour, and across
one unreadable minute; and over two visits gone said twice, in the zone and left once. `ClockSetBackTests`, in
`Control/Presence/Repeats/`, holds a clock set back. By an hour or by 90 seconds between two visits three minutes apart,
it hides neither; in the quiet after a visit it keeps the quiet so far, so gone and left come one reading late; before a
state's first reading, the window counts from that reading; and somebody who stays in the zone meanwhile is said to be
sensed once more, and nothing else. Near the end of a quiet, or twice in one, it costs one reading each time, and a
first reading after it that nothing counted in starts the window again.

`NewVisitTests`, beside it, holds what makes a new visit. With both sensors read, a sighting ten seconds after the last
is the same visit, and one half a second later, once gone was said, is a new one. Two movements a minute apart are two
visits with the motion sensor broken, and one with the radar broken, which never says gone. With the radar broken, a
movement every minute for ten minutes is said six times, every second minute, and a clock set back between two visits,
by 90 seconds or by an hour, hides neither, nor does one set an hour forward. With the window set to five minutes, two
movements two minutes apart are still two visits.

`VisitNumberTests`, beside them, holds the number each visit gets. It stays the same for somebody in view through three
states, for two movements a minute apart with the radar broken, and after a quiet with five seconds in it that nobody
read. It goes up once gone was said, in a state that began in such a stretch too, or after ten quiet seconds with a new
state begun among them; with the radar broken, for movements three minutes apart, two minutes after somebody was last
written down, and after a clock set back. Somebody said again in Detection isn't written down, so whoever comes 125
seconds after the wake is new, and whoever comes 106 seconds after that one shares its visit; a repeat in Fault is
written down, so the two minutes count from it. They count from a visit written down in Boot too, and the first movement
in the Watching after it is a new visit, which starts them afresh. Five minutes of movements nine seconds apart are one
visit there, and ten seconds apart they are three. Through the sampler, each queued sighting carries the number its own
reading gave.

`SecondSightingTests`, beside them, plays a second visit through the whole controller: with the radar down, the heat
sensor feels someone twice, three minutes apart, in Detection, Verification, Tracking, Interaction and Alert. Both are
on the log. The state and the driving event stay as they were, and the second movement opens an event that waits. With
both sensors well, somebody passes twice a minute apart in Verification and in Alert: sensed and gone are on the log
twice, left once, and the second visit opens an event that waits here too. It also sets the clock back 0.9 seconds in
the quiet after a visitor, and gone is still said in time, and the next visitor has an event of their own.

`LeavingTheDoorTests`, beside them, holds that leaving the door ends a visit once the board has confirmed somebody.
Somebody at the door who steps back to four metres and stays in view has left ten seconds later, and is a new visit at
the next reading, once in a whole minute. While nobody was confirmed they stay one visit, and so does somebody who was
never within three metres. So does somebody at the door when the radar goes out and only the motion sensor feels them. A
clock set back while they stand away from the door makes the ten seconds one reading longer, no more, though a new state
began in them.

`DoorEventsTests`, beside it, plays the door through the whole controller. A visitor is at the door for five seconds,
nobody is there for eight, and then somebody else is in view: they have an event of their own, while an older event is
verified and the board has confirmed only the visitor's, and while the visitor's own event drives. A confirmed visitor
who steps back from the door and stays has one event more, noticed in Recovery, never two.

`RadarOutVisitTests`, in `Control/Presence/SensorOut/`, plays people who pass every three minutes with the radar out,
through `SensorOutDrive`, whose clock waits for each call still at work. With the radar out from the start, three people
are three events. With it broken in Watching after a good visit, that visit and the three after it are four, and broken
in Detection, that visit and the two after it are three. The first event since the radar went out goes on driving. One
person who stays in view through Detection, Verification and Tracking is one event. One who moves for a single reading
every fifty seconds, seven times after waking the camera, is three, and nobody is ever said to be gone. A movement 110
seconds after the wake puts nobody off: whoever comes 15 seconds after it has an event of their own. After three
visits the health page says the camera is ready and its radar unavailable, and that the newest event, the third, doesn't
drive it.

`RadarBackTests`, beside it, holds what happens when a sensor comes back. The second of two visits, accepted while the
first held the camera, has its turn once the radar is back and sees nobody. Two visits meanwhile and one after are three
events. Somebody in view as the radar comes back, who stays three minutes more, is still one visit. And with the motion
sensor out too the camera is in Fault, where somebody who passes is no event, and once that sensor is back the next
person is one.

`HeatSensorOutVisitTests`, beside it, breaks the motion sensor instead, from the start or in Detection. Two visits are
an event each, and the camera is back in Watching after each. `BoardsWordTests` holds that whoever comes next is an event
though the board says no more. While an event that waited is verified, three people are three events more, three minutes
apart with the radar out and one minute apart with both sensors well. And once the board said "finished" or "not
confirmed" of an event it never accepted, the camera stays in Detection and the next person is an event.

`FreshLookTests`, beside them, holds that the camera looks afresh, with the radar out and visitors who come too soon to
be new by time. After a short fault, whoever comes next has an event of their own, while an accepted event drives and in an
alert that never ends. So has whoever comes after the board took back an event it had accepted, and after one cause of
the alert ended while another stays, a request or a danger. Somebody who stays in view is then one event more, not one
at each reading, and "not confirmed" of an event never accepted makes none.

`RandomNightTests`, in `Control/Presence/Nights/`, asks the same of a thousand made-up nights, each made from its number
alone, so every run plays the same ones. People come close together or far apart, sensors and the camera fail and mend,
and in one night in three the clock is set back now and then. An Eye that mends is in Boot for up to five seconds, its
sensors read there too. `NightRun` plays a night through the real edges, table and ledger, with no board to answer.
Whoever comes after ten quiet seconds has an event at that very reading, in Fault and Boot too, a clock set back among
those seconds or not. So has whoever comes two minutes or more after the last event, in any state, with the radar out
too. And whoever stays in view, in one state, has no second event for it. The nights are played twice, the second time
each with its own `NewVisitAfter` and `ClearPeriod`, whole seconds drawn from the settings' ranges, and then the two
minutes are that night's own time.

In `Control/Presence/Settings/`, `NewVisitAfterTests` holds that three minutes is refused, that the default is two, and,
over the whole service with the radar out, that at thirty seconds somebody 31 seconds after the last one written down
has an event of their own, and somebody 29 seconds after has none. `FailedReadsToTellTests`, beside it, holds for 1, 2
and 3 that one failed read fewer says nothing, and that the read it is set to gives one warning and puts presence
sampling on the health page. `StumbleTests` plays the same evening at 1, 2 and 3 over the whole service, with one, two
or three reads in a row that fail as somebody comes, just before, while they stay and as they leave, the radar in and
out: each person has the same event at the same reading, and the camera is in the same states. The one good reading
between two failed ones counts at 1 as at 3. `RecoveryObserveTimeTests` plays an evening at an observe time of one second
and of three, on an Eye with a head and on a fixed one, with people who come during Recovery and after it, and holds the
same events at the same readings. `ReadingGapTests` holds that sensors that take their whole second for every read still
tell two people apart.

`NightsWithABoardTests`, beside it, plays four hundred nights with a board that answers every event: not confirmed after
all, confirmed and then finished, or a danger that ends. Half are such nights as above. The other half are of visitors
who stand at the door and step back, most with somebody else soon behind them. Each night is played twice, by this
camera and by one told of somebody sensed only in Watching and Recovery. At every reading where that one opens an event,
this one does too, so on these nights noting people while it is busy costs it nobody it would have noted without.

`WatchingAndFaultTests`, in `Control/Presence/Nights/MotionAlone/`, plays two hundred made-up hours in which only the
motion sensor works and nothing goes wrong. Each hour is played twice, by a camera that watches and by one that stays in
Fault, and both open their events at the very same readings, with no board and with one that answers every event. In two
hundred more the camera fails every few minutes, mends through Boot and watches. At each event of the one that stays in
Fault it opens one too, or opened one less than two minutes before. An hour with a movement every ten seconds is thirty
events, for the one that watches and for the one in Fault.

`PresenceSamplerTests`, beside the edges' own, drives the whole controller through
`ControllerRig` with the radar marked down while the pretend radar still reads someone. That radar's word wakes
nothing and opens no event, while a warm body the heat sensor feels wakes the camera. A warm body felt keeps Detection
and Interaction, and the heat sensor feeling nobody for a minute ends none of Detection, Tracking and Interaction. Once
the radar answers ok again, its word counts. With a read's deadline of thirty seconds, longer than the setting allows, one
read that hangs fifteen seconds and then says nobody leaves the camera in Detection, and the visit ends only a whole
window of readings later. In Alert, presence finishes no event and releases no cause. A reading held at the sensors while
the camera goes from Watching to Alert is on the log as sensed in Watching, and opens no event. `SamplingFailureTests`, beside it, makes the
readings fail through `FailingPresence`, the pretend sensors whose reading a test can make throw, or hold at its
`DriverHold`. Failed samples wake nothing while the controller runs on, and fifteen seconds of them in Detection, then
nobody, end the visit only a whole window after the readings came back. A streak is logged once as it starts, its words
a path, a line break and a forged line cleaned onto one line, and once as it ends. A driver's own cancellation is a
failed sample too. Three failures in a row report presence sampling failing for the radar and the heat sensor, which
stay ok, and the next reading clears it. A part's own fault marks that part down and costs the sample too. One alone
logs and reports nothing of sampling, and three in a row report it failing, with one warning. A second streak warns
again. `UnseenPresenceTests` makes the sensors' health check fail through `FailingPresence` while their readings go on.
Someone sensed, then the check failing while the sensors read nobody, keeps Detection twenty
seconds on, though the sensors' last health is ok; sensors whose check fails and answers again during each read, reading
nobody, keep it too; and once the check answers again, the visit ends a whole window later. `CameraControllerTests`
drives the controller through `ControllerRig`, which puts it together by hand over the pretend parts and flow, on a
clock the test moves. It holds that nothing is checked before the signal opens, that Boot's check then brings Watching,
and that a controller stopped while it waits ends cleanly. It holds a visit walking the states on their real inputs,
nobody for the window before acceptance ending Detection, an input from a state already left dropped while one from the
state now counts, an input with no row changing nothing and saying so, Boot's own announcement heard once, and a danger
in Fault kept and bringing Alert once the parts are back. A readiness heard after a newer one is dropped, so a lost
behind a newer ready leaves the camera watching, and so is a lost older than Boot's check, still waiting in the queue.
An alert request the board sends while the flow's connection is lost brings Alert once the flow opens again, a second or
so later, on its second open. `ClearPeriodTests`, beside it, holds Recovery's clear period: its end bringing Watching
thirty seconds on, someone sensed again ending it with the state and the camera staying in Detection past its end with
the controller still running, and the service's stop in Recovery ending it with no failure. Over `BrokenClock`, a test
clock that throws its own failure for a timer of one length, a clock that can't make the clear period fails the
controller with that failure, and the failure is seen while the controller waits for its next input, with the clock
standing still. `ControlQueueTests` holds that a write is never refused: one before any reader and one after a reader
stopped both reach the next reader, in order. The `Control/Lights/` tests hold the camera's own lights through the
same rig, given the lights over a real driver by `RigLights`, and `HeldSceneCamera`, a camera whose scene read answers
only when a test lets it. They hold Watching darkening the lights, even after a quick exit from it, Verification
lighting them on a dark scene and changing nothing on a light or unknown one, saying why, lights already on reading no
scene, a caller's *off* during the scene read, or finishing after the change, holding the controller's *on* back, a caller's
*on* landing in Watching still darkened, only ok lights reading the scene, a module failing at the read bringing
Fault, a module marked down while the read still hangs ending Verification with no line of the lights' own, a read
past the capture's deadline marking the module down as `driver_timed_out` with no warning of its own, a hung read
never holding back Watching's *off* and a Verification ended before the dark answer never lighting. Over
`FailingLogger`, in the tests' `Health/Fakes/`, a logger whose every
line throws, a read whose warning can't be written still frees the camera, so the next job takes it. Given a ticket
of their own, whose lease a test holds and never cancels, the lights entered by the test after a change before the
read-back, or during one held by the hardware so the scene
read's take is refused, say Verification ended once and warn of nothing. `ControllerRig` can be given another
camera than the pretend one, such as `HeldCamera` or `FailingCamera`, or another clock, such as `BrokenClock`. The `Control/Work/` tests hold the
controller's own work through it. `WorkRetriesTests` holds the rests on their own at three tries again: 1, 2 and 4
seconds, none from the fourth failure, and a count that isn't a failure refused. `OngoingWorkTests` also holds that
with four tries again the work is held after the fifth failure. `SweepTests` holds the sweep stepping 5 degrees up to 35 and
back, two seconds between turns, a head that can't turn only ever aimed home with no work failing, someone sensed
mid-turn stopping the turn where it reached with no turn after, a required part lost while the head aims on both
axes stopping that aim where it reached with nothing more asked in Fault, the pretend camera's head failing marking the
head down and bringing Fault with no work failure logged, a head that
fails mid-aim going to Fault with no aim asked of its driver after, a caller's pan refused while the controller turns,
naming the pan and the tilt it is turning to, and the controller's next turn waiting for a caller's job. It holds the
start from home too: a head at home makes no aim before its first step, a head left at pan 20 and tilt 10 is aimed home
in one call and then swept at tilt 0, someone sensed during the home aim stops it where it reached with no step after, a
home aim that fails with its stop known is logged once as Watching's work failing and no step follows until the retry's
home aim succeeds, a position lost during the home aim marks the head down and brings Fault with no work failure logged
and nothing more asked, and after Fault and Boot the first move is one aim home. `RecoveryReturnTests` holds the head
back at 0 three seconds into Recovery, a head at pan 20 and tilt -5 going home in one aim, and the head staying where it
was when someone is sensed first. `HeadTurnsTests` holds where a turn's failure comes from: a driver's software failure,
and a cancellation the driver makes of its own, come out as `HeadTurnFailedException` with the driver's own inside; a
part's fault comes out as itself, the head marked down; and a turn the service's stop or its state's end cuts off comes
out as a cancellation. A turn one degree past the range is refused, naming the angle, with the head never asked, while
one to the range's edge goes through. A turn the settings allow is refused the same way on a head that can't turn, the
head never asked. A tilt past a tilt range narrowed in the settings is refused the same way, though
the camera itself could tilt that far, and the camera is left free for the next job. `OngoingWorkTests`, on
`FailingCamera`, holds four tries 3, 4 and 6 seconds apart, then the work held on the register with its state and
`CameraOperationFailed`, logged as an error, the state, readiness and parts unmoved; each failure logged as a warning
with its code and the driver's own word of why; a change during a rest cancelling the retry; held work forgotten at the
next change; a turn that fails as its state ends dropped as stale, neither retried nor held; the sweep's turn home
refused under a ticket of a state already changed, its lease live, neither warned of nor queued; no work in Watching or
Recovery with no sweep and no way home, as on an Eye without motors; and a failure whose
message carries a line break, an escape and a bell logged as one clean line each time it fails, and the held line with
its code alone. It also holds, on `HeldCamera`, that a turn of the controller's own past the aim's deadline marks the
head down as `driver_timed_out` and brings Fault, with no work failure logged. The `Control/Work/Failures/` tests sit
with the classes they test. `WorkFailuresTests` holds the head's turn
failing as a camera operation, and any other failure as the controller's own work, even one of the type a driver throws
with a driver's message, an out-of-range argument, a timeout or a cancellation; and the head's turn told by the driver's
own failure inside it, any other failure as it is. `DiagnosticTextTests`, in `Diagnostics/`, holds the word itself: a
plain message kept behind its type; a line break, an escape and a bell made one space; each of the fifteen separators
and direction controls made a space; white space collapsed and trimmed; a blank message leaving the type alone; an emoji
joined by a zero-width joiner kept whole; a long message cut to 200; an emoji across the bound left out whole, even
where its first two code points would fit; and no message, however long, leaving a control or more than 200 letters. A
driver's own words come out exactly as the same words in a failure's message do, and none or only white space leave
nothing. Long ones keep exactly their last 200 letters, an emoji across the start of those left out whole, and no space
where the cut falls between two words. `CameraStartTests`, in `State/`, drives the
camera as the builder puts it together, through `CameraScenario`, served in memory with the pretend flow on a clock the
test moves and its start held by `HeldStart`. It holds that nothing is checked while the address check is held, that
Boot's check brings Watching once it passes, that nothing is checked or moved when it fails, and that the controller
then ends cleanly. `CameraScenario` also starts a camera in Watching, in Detection or in Alert, the three states a test
reaches with no event of its own, and connects a client, for the tests whose call the gate must let in. The `Gate/`
tests hold the gate. In `Gate/Actions/`, `ToolActionsTests` holds that each tool of one action resolves to it, with its
arguments or none, that the lights' tool resolves `on` and `off`, and that anything else, no argument included, is
refused. `LightsGateTests` holds the lights' *off* let in in every state whatever the lights' health, the *on* only in
Verification, and refused there while the lights aren't ok. `CallPermissionsTests` holds every cell, nine states by
every action, allowed exactly when record 0017's table says so, the lights' *off* let in in all nine states and the *on*
only in Verification, the camera's always-allowed list holding only the *off*, its lease-bound actions every action but
the *off*, and an action put on the always-allowed list let in in every state. It holds that the copy with pictures let
in in Watching differs in exactly one cell and keeps both lists, and that nobody can add an action to `Pictures`.
`PictureSwitchTests` holds how the switch's setting is read: each word, no setting, a null, a list or an object, one
value, a null or an empty object where the whole section belongs, before and after a file that says `true`, a later file
that doesn't name the section, the program's own file, a real motor, another flow, and a key nobody knows.
`PicturesInWatchingTests` holds the switch on the whole service, over MCP: a picture refused with it off and taken with
it on, the four other actions refused both ways, off beside `OpenFlow`, a flow that isn't the pretend one, on with the
real camera, read once, a real motion sensor's sighting stopping a picture under way, somebody sensed stopping one too
while the sweep's next turn waits behind it, a failed picture bringing Fault, and the camera watching again and woken by
somebody sensed once its module answers. `PictureSwitchSaidTests` holds that the whole service says what holds: off, on,
off beside `OpenFlow`, and unreadable by its word, by one value for its whole section, and by a `null` or an empty `{}`
for that section in either of two settings files the program's own builder reads. In each the health, the host's own
warnings and the gate's permissions agree. The warning comes before any driver is qualified. Each way it can stand has
its own warning,
the one for a real motor read from `DeviceHost.WarningOf` alone, since no whole device has a real motor yet.
`ActionNeedsTests` holds that every action but the *off* has its needs, that each action needs exactly its own parts,
written out in the test, and that no need names a part no driver answers for. `AdmittedCallTests` holds that an admitted
call carries the action it was let in for, and that anything else under its key is no action.
`OnlyTheGateJudgesTests` reads the service's compiled code and finds `CallPermissions.Allows` called from the two gates
and from a watch's `EyeConditions` alone, `ToolActions.TryResolve` from `ToolGate` alone, and `WithPicturesInWatching`
from `CallGates` alone, an async method and a lambda charged to their outer type, an expression tree of any of them counted as a use too. It shows
its scan catches one of each, the tree in the tests' `Gate/CaughtCases/` folder, and passes over a tree that reads a
field. A method reached only by its name in a string is beyond what a reading of instructions can see.
`AlwaysAllowedTests` puts the gate in front of a probe tool, in Boot with the thermal sensor not checked yet, and holds
that the tool on the always-allowed list is let in all the same, and refused off it. A name only like the probe's, in
capitals, as its member's name or with spaces around it, is refused as no tool and never reaches it, though the probe is
always allowed. Over this in-memory transport
no `Mcp-Name` header stands in front, so the gate is the first to read the name; over HTTP the SDK refuses a name with
spaces around it before the gate, since the header it mirrors the name into can't keep them. Over a `BrokenActionList`,
an always-allowed list that fails whenever it is asked, the gate's deciding fails, and the call is answered with the
gate's one fixed failure, logged cleaned once, with nothing reached. `ToolGateTests` drives the whole service through
`CameraScenario`. It holds five calls their state doesn't allow refused in the gate's words, naming the tool and the
state, a tilt in Watching among them, and nine that their state allows reaching their tool. It holds a caller's tilt
whose driver loses the head's position answered as failed, leaving the head down with that reason and bringing Fault,
with the next pan refused by the gate for Fault and the head unmoved. It holds a caller's pan refused while the
controller sweeps in Watching, the head left where the sweep turned it, and a name that isn't a tool refused,
`CameraSetPan` and `CAMERA_SET_PAN` too, with a pan's arguments and the head unturned. It holds the
thermal reading refused with its sensor
marked down, naming the part, how it is and why, presence still answered with either sensor down, and refused in Fault
with both down, naming each with its reason. `Gate/Failures/` holds what leaves when a call let in throws, with every
log line kept by `RecordingLogs`, the MCP SDK's too. `ToolFailureTests` puts the gate in front of a probe tool held
until the test lets it go, with a filter outside the gate that sees what the gate gives back. It holds a caller's
cancellation ending in a fresh cancellation on the caller's own token, with no inner exception; a change of state
answered "ask again" with one Information line naming the tool and Boot, and so a cancellation on the call's lease
while that lease still reads as live; the caller winning when both cancel; and a
stray cancellation, a part's failure and any other failure each leaving as the fixed message, logged by code or cleaned.
Before the probe began, a failure asks its caller to check its arguments, with one Information line and no exception,
even when the state changed, while the caller's cancellation still wins and the SDK's own protocol error is thrown on as
it was. `NeverStaleFailureTests` puts the gate in front of a probe whose action is always allowed and bound to no lease,
as the lights' *off* is: a part's failure after the state changed leaves as the fixed failure with one Warning line by
its code and no cut-off line, a stray cancellation after it as a failure, and the caller's own cancellation still wins.
A tool the SDK doesn't know stays its protocol error, and a probe that began and found no ticket is the device's
failure. In each, no line the SDK logged holds the tool's exception, its words or its stack. `ToolFamilyFailureTests`
serves the whole service and fails the camera's motor, its pictures, the presence sensor, a broken radar reading, the
thermal sensor's part and the speaker in turn, holding the same for six of the seven tools of the camera, the sensors and
the speaker, the motor failing a pan and a tilt alike. The seventh, `camera_capture_adjusted`, has it held by
`AdjustedAtTheGateTests`. An angle of 1.5, 1e400, `"NaN"`, `null`, a word holding a secret, or
none, never reaches the camera: its caller is asked to check its arguments, and the SDK logs no error and nothing it
held.

`Gate/Codes/` holds the code beside a refusal, on the whole service. `RefusalCodeTests` holds that a picture and a pan
cut off by an alert carry `state_changed`, the pan having reached the head once, and that a call its state doesn't allow
carries `state_refused`, both letter for letter as they travel. A pan whose head went down has none, though its state
ended too, and neither has any other refusal or a call that worked. A busy camera has its own, `camera_busy`. Speech cut off by its
state has none and is said once, also when `StoppedSpeaker` breaks as it stops and the gate answers for it. `EveryActionTests` asks for
every action in every state, with the bench's picture switch off and on, and holds that each gets exactly the yes or no
the permissions have for it, the code with each no.

`Gate/Failures/PartsDown/` holds a part that goes down while a call runs. `PartDownDuringCallTests` holds a probe
behind the camera's own gate, let in while watching, until its part is down and its state has ended: whether it then
ends in the part's fault, a missed deadline or a bare cancellation, it is the fixed failure, logged once by the part's
code; with another part down it is asked again; and a missed deadline with the state still is logged as
`driver_timed_out`. `OwnFaultDuringCallTests` stages the same on the whole service. A picture and a pan, held at the
camera until their own part's fault has ended Alert, and a presence read that never answers while both its sensors go
down, are each the fixed failure; the read with one sensor down, cut off by an alert, is asked again.

`ReadGateTests` holds the read gate. A
picture, the health and the lights' reading are each readable in all nine states. An address nothing serves gets exactly
the SDK's own answer, with nothing logged by the gate and the SDK's own Error and Warning pinned. A read that fails
leaves as the gate's fixed message with the internal-error code, logged once by the gate, by its part's code or cleaned,
with nothing of what the resource threw in the SDK's lines, and a read its caller cancelled ends as that cancellation
with no line of the gate's. A resource served under a name with no rule is never read: its reader hears the SDK's
not-found and the service logs one warning naming its address, both behind the gate alone and in the whole service
through `CameraScenario`. A resource is known only by its exact name: one served as `Health` or `CameraFrame` is
refused, and one served as `health` is read. And a picture taken in Recovery is read there, read the same back in
Watching, and stamped Recovery with the generation it was taken under. `CameraCompositionTests` builds the service from
`CameraComposition`, as both programs do, and holds that every device tool is served and that the controller opens the
flow it was handed, and that it fits the lights, which, with no history folder named, the camera's first check reads
unavailable for `protection_lockout` while the camera starts and watches. With a history made by installation in a fake
folder, the composed camera, its own lights' line over hardware the test watches, qualifies its lights, which answer ok,
and its pretend hardware is never lit through the start, a refresh and the stop, which leaves it inhibited. In
`Hosting/Composition/`, `CompositionTests` reads the health over MCP, as an agent would: the camera composed as its
program composes it names its eight pretend parts in the enum's order and never `frame_store`, and a device put
together by hand with no composition names none, as `[]`. As it starts, the composed camera logs one Information
line naming the same eight, an empty composition logs that no part is pretend, and a device with no composition logs
neither, each read from the host's own log through `RecordingLogs`. The same tests hold the presence setting: with
none, `CompositionOptions.From` chooses the pretend driver, and with `Pretend` in either case the camera's presence is
the pretend sensor; under `Composition:Presence=Real` it is the real `PresenceSensorDriver` and its health names six
parts pretend; real presence over the board's own lines and port is made and let go without a start; `Garage`, `1`, a
blank word and a misspelt key, for the camera's setting and for presence's, each stop the composition, naming the key;
`Composition__Presence` set to
`Real` in the test's own environment still leaves the camera on the pretend sensor; lines whose reads fail and
a silent radar leave both sensors `no_response` and the device in Fault, still on the real driver; and, with both
sensors healthy and the radar heard seeing nobody through `HeardRadar`, the heat sensor alone takes the watching
camera to Detection, a test that sets no wake rule of its own. Told by its setting to say every ten seconds that a line
couldn't be read, the real driver says so again after ten, so it keeps to the settings and not to numbers of its own.
`RealCameraCompositionTests` holds the camera's setting the same way. With none, the pretend driver is chosen, and
`Composition__Camera` left in the environment never reaches a test's camera. Under `Composition:Camera=Real`, over the
board's own hardware, the real driver is made and let go without a start, and that hardware has the two focus times the
settings give. Every other test there gives
`PretendCameraHardware`: health then names the other six parts pretend, and four when presence is real too; a first
still that fails leaves the module down for `hardware_fault` and the device in Fault, still on the real driver, its head
`not_fitted`; with a good still the Eye is ready and watches on that one still, lists no turning tool, refuses a capture
over MCP for its state and stops cleanly; and on the shipped settings the start's log says once that this Eye has no
motors, and says it in one line alone.
`RealPartsFlowTests` holds the rule that a real part runs only beside the pretend flow. A real camera beside
`FlowReaderTests.ScriptedFlow`, one given that flow only after its composition, and its driver given as it is with no
composition each stop the build in the words of `RealPartsWithoutPretendFlow`, naming `camera_module`.
Real presence is refused the same way naming its two parts, and both together naming all three. A real camera replaced by
the pretend one before the build is let through, and so are pretend parts with the lights' driver beside them.
`DriverPlacementTests`, in `Nagwag.Rules.Tests`, holds what the rule rests on: where a part's driver may live, and that
the lights' hardware is pretend.
`FittedMotorTests`, in `Hosting/Fitting/`, holds when a device counts as having a real motor: with the head's driver, and
with any other of the drivers' project that answers for the head, but not with the real camera, a pretend one, or a real
driver that doesn't answer for the head. It holds too that a device with the real camera and the real presence sensors
has none.
In `Hosting/WithoutMotors/`, `HeadSettingTests` holds the head's setting. With none the Eye is the moving one, and
`Composition__Head` left in the environment never takes a test's head away. With `None`, in either case, the camera is
one that can't turn and the health names seven parts pretend, no head among them. A blank word, `Garage`, `Real` and `1`
each stop the composition, as does the real camera with a pretend head, asked for or left out, in words that say to set
`None`. An Eye set up without motors doesn't start on a camera that turns, nor one set up to turn on a camera without
motors, each saying what to set. `RealCameraEyeTests` runs the Eye on the real camera's driver, over pretend camera
hardware. With the radar or the heat sensor broken it watches, and the other wakes it. Somebody sensed while the bench's
switch lets a picture be taken cuts that picture off: its caller is told to ask again, nothing is kept, and the next
picture works. Once the board accepts the event, an Eye whose lights work looks at the light. The driver can't judge it
and takes no still to say so, and its module stays ok. `FixedEyeTests` runs the pretend Eye without motors as a whole, in
memory, on `FixedEye`, over a camera that keeps every aim it is asked for. With the radar or the heat
sensor broken it is ready and
watches for five quiet minutes, and a picture taken each minute is never refused as busy. Its picture says
that the camera can't turn, and names no angle. It comes back to Watching after an event with no
turn home. Its head reads `not_fitted`. The server holds no turning tool, and a caller's pan and tilt by name, even home,
are refused in each of the nine states, with no aim asked, the camera left free and the health page still
read. One sensor gone still wakes it, both gone is Fault until one is back, and a camera whose picture fails takes
it to Fault, and it watches again once the module answers. The heat sensor alone never says that they left, through ten
quiet minutes. Beside it, an Eye with motors that loses its head still goes to Fault and lists its turning tools.
`BenchPathTests` holds how an agent gets a picture on the bench: under real presence with the radar never heard, a
capture over MCP is refused in Watching for its state, and once the heat sensor senses someone the camera is in
Detection and the same capture answers a `nagwag://` address. Every one of these that starts real presence gives the
pretend lines and port first, through `CompositionTests.RealPresence`. `FittedCompositionTests` holds that a part named twice is
kept once, that the parts come out in the enum's order, and that a part that isn't one of the contract's is refused,
naming the list. `WallsTests`
holds that neither the service nor the pretend devices references `IRecommissions`, that the pretend devices never call
the lights' *on* and that in the service only `LightsTurn` does, read from each compiled assembly's own metadata, a
lambda or a method group charged to its outer type, and a caught case in the test's own file shows each scan finding
one. `LightsTurnTests`, on `LightsRig`, holds a caller's *on* whose state ended, or ends while it waits, never lit, an
*off* waiting its turn and never refused as busy, a successful *off* remembered under the generation current once it
returned, a failed or cancelled one not remembered, and a second *off* in a row written at debug. `LightsToolsTests`
holds the tool's schema, taking `output` as `off` or `on`, its title and four hints, *on* and *off* reaching the tool,
an argument not exactly `on` or `off` refused before the binder or the driver, an *on* refused for the state or for the
lights' health changing neither the lights nor their health, an *on* while the lights' current isn't measured refused
for `bad_readings` with nothing lit, one line for each successful switch and none for a refused or failed one, a call
let in with no action, or with an action that isn't its output, thrown for the gate to log and never reaching the
driver, an *on* with no ticket, behind the real gate with a filter that loses it, answered with the gate's fixed failure
and its line and never reaching the driver, and, with no lights fitted, an *off* never answered as a success.
`LightsResourceTests`, in `Lights/Reporting/`, reads `nagwag://infrared` through a real client and server: the reading
listed with its title and a description, each read the driver's latest trusted pass and never one older than the stale
age, a pass past it and a stopped loop each a failed read that marks the lights down for `no_response`, readable while
latched and in all nine states behind the real gate, a reading far past the limits leading to no decision of the
service's, an unmeasured current read as `measured:false` with a null value and no failure, the whole text pinned with
its time ending in `Z`, and a read that never takes the lights' turn or asks the hardware. `LightsLeaseTests` runs the
whole service: a caller's *on* waiting for the turn is asked again the moment its state ends, and a caller's *off*
failing after its state ended is the lights' failure, never "ask again", the lights held dark by their inhibit and their
health unavailable for `no_response`, the fault the off kept. `DeviceServiceTests` serves the whole service in memory
over HTTP, where a picture is taken and read back at an address with the device's id from its settings, and a controller
that fails stops the whole service, its `StopHost` seen biting: with the builder's line set to `Ignore`, that test
fails. Its run then fails with that same failure, which a test holds too. `ProcessExitTests`, in the service's own
`IntegrationTests`, starts `Nagwag.Devices.Service.FailingHost`, the service's own composition built and run as its
program does, but on a board's flow that fails, as a real process, given `--Composition:Camera=Pretend`,
`--Composition:Presence=Pretend` and `--Composition:Head=Pretend` so no variable a shell left behind changes it, and holds
that it ends with an exit code that isn't zero and names the failure. It starts the service's own program too, and holds
that a setting refused while the device is built, or a port already taken, ends it with code 1 and a line that names
which, never as a crash, and that a made-up key pasted into a setting is nowhere in what it wrote. It carries the
`Integration` category, so the unit tests' run leaves it out, and the check on GitHub runs it in a step of its own, on
Linux. `LogNobodyReadsTests` starts the service's own program and leaves its log unread through 3,000 requests. It holds that each is answered, that
a stop still ends the program, and that the log, once read again, says it dropped lines before it writes the next one.
With somebody reading, it drops none. The same tests hold that a driver that fails to stop ends the program with a code
that isn't zero, through the failing host's `StuckSensor`, and that it does so with its errors full and unread too, only
once the sensor's slow stop has run to its end. That sensor writes to the service's log as it stops, and the full log
doesn't hold it. `FullLogTests`, in the unit tests, holds that no setting changes what a full log does or makes its
queue longer, and that a queue with no room is refused. `FailedLogWriteTests`, beside it, runs the service in memory the
way its program does, over a console whose first write fails and whose next one hangs. It holds that whoever logs then
isn't held, in the output and in the errors. `UnfailingWriterTests` holds the writer that sees to it: no way of writing
to it lets a failure through, and each text goes on in one piece.
`ClosedWindowTests` starts the service's own program too, waits until it lets requests in, sends it `SIGHUP` as a
closing window does, and holds that it ends by itself with exit code 0 and says that it is shutting down. On Windows it is skipped, and says so. Beside them, `KestrelTests` starts the service on Kestrel's
real loopback sockets at port 5100, and at another port set, and holds that it listens on the two loopback addresses
only, and that an address beyond them, a port outside its range or a port already taken stops it, and `ReloadTests`
holds that an address or a port written into the settings file while it runs is never bound. `CallSizeTests` sends an Eye
in an alert the longest text there is, which is said, and a call of exactly the largest size and one a byte larger, which
is answered 413 and said by nobody, also when it doesn't tell its length beforehand. All of these but
`FullLogTests` bind a real socket, so they live in the integration tests too, never in parallel, and a copy of the
service already running on the same machine makes them fail. The `BenchCli/` folder there holds the bench's own tests,
which ask a pretend Eye on that same port through a scripted model, as
[Nagwag.Bench.Cli](Nagwag.Bench.Cli.md#tests) tells. [The tests' README](../../tests/README.md) says what each holds.

Four golden files hold what the model reads from the service, so none of it changes by accident. A golden file is a
copy of a text, committed beside its test, that the test makes again and compares. `ToolMessageSnapshotTests`, in the
tests' `Messages/`, holds every `*ToolMessage` enum's template, each keyed by its enum and member with its holes left
as the source writes them, to `ToolMessageSnapshot.json`. `DeviceListingSnapshotTests`, in `Hosting/`, starts the
camera as its program composes it, lights and all, and holds what a real client lists to `DeviceListingSnapshot.json`.
That is every tool in order with its title, description, schemas and four hints, and every resource and template with
its title, address, MIME type and description. The same camera with the bench's picture switch on lists the very same,
so no caller learns of the switch there. An Eye without motors, its lights fitted too, is held to
`WithoutMotors/FixedEyeListingSnapshot.json`, the same listing less the pan and the tilt. One with fast photos on
is held to `Fitting/Opening/FastPhotosListingSnapshot.json`, the same with the watch beside it. The first file pairs with
`DeviceHostBuilderTests`' camera with no lights, which lists seven tools. A failed match names the first line that
differs. A change made on purpose writes the files again with `LOUIS_UPDATE_GOLDEN=1`, which on CI fails and writes
nothing, as
[Regenerate a golden file](../guides/regenerate-a-golden-file.md) says.

## Limits and plans

It offers eight tools, for one camera, one presence sensor, one thermal sensor, one speaker and the infrared lights, and
only the pretend parts stand behind them, but for the camera, which `Composition:Camera=Real` runs on its real driver,
and the radar and the heat sensor, which `Composition:Presence=Real` runs on theirs. Both run over the board's own
hardware only on the Pi bench; the unit tests run them over the pretend camera hardware, lines and radar port. The real
camera has no motors, so it takes pictures but never turns. That it is ready and watches has been seen in the tests
alone, over pretend camera hardware, and not yet on the board. The bench's picture switch is for the time before
N2.4, by decision record 0017, and the health and the start's log say how it stands. The speech limits are
picked to be safe, not measured on a real speaker, and the 16 MiB for twenty pictures isn't measured on a real camera's
pictures either: part 7 measures both on the real device. It checks no token and speaks no HTTPS, so it keeps to the
loopback address and its port is fixed. Its pictures live in memory only, so a restart loses them, and pictures
kept on disk wait for N2.5's rules on who may keep them and for how long. A reading's record reaches a
client as structured content, but no agent reads it yet, since no code of Nagwag's uses the framework's MCP
client. Its one profile is the camera's, so a device of another kind, such as the wall disc with only
its speaker, can't be built until its own profile is written.
Nothing outside runs the health check yet, since the service has no health endpoint, and nothing reads its held work
yet. Held work stays held until the state changes, and the controller's take isn't first in line, as part 17 tells. A
picture's stamp keeps the state and the generation it was taken under, but not yet which event it belongs to: N2.5 reads
that from the generation. The tests hold a second camera job while one is held mid-turn or mid-picture, but not
two that arrive at almost the same instant. Only the pretend flow stands behind the event flow, so its connection, its
subscription and what it keeps while it is down are the pretend one's: the board's own flow comes with part 4, and the
pretend flow's tests are written against the contract alone, for that flow to pass too. The closed-request store
lives in memory, so a restart forgets which requests were cleared; it becomes durable, tied to the board's epoch,
before any real flow carries alert requests, in N2.2.1.6. Only the pretend head moves today, and it moves at once.
Whether a real head moves each axis straight to its target, never further out than where it started, isn't known yet:
the bringing inside of an axis left outside its range rests on it, and part 7 measures it on the bench. The service
itself doesn't refuse an aim to a head the register holds as down: the head rests in Fault because no
state's work runs there and the gate lets no move in, and a move let in before the head was marked down reaches the
driver, which the mount's contract says refuses every aim until it knows where the head is again. A work given to Fault
would ask a failed head to move, and only its driver would refuse. What comes next is in
[the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), the tools' names, the range, the parts' interfaces and their
readings; [Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), the pretend parts; [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md),
a device's limits; [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md), a picture
returned by reference; [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), the token every
call will carry; [decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md), the camera's own
states and what each lets a caller do; [the building block view](../architecture/05-building-block-view.md), where
it sits among Nagwag's projects.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
