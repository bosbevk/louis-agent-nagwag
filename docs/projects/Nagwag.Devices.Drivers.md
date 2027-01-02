# Nagwag.Devices.Drivers

> **Explanation.** How the drivers library works, and where to look in it. **Elsewhere:** where it sits among
> Nagwag's projects is in [the building block view](../architecture/05-building-block-view.md), and the pretend
> hardware that fills its ports is in [the pretend devices' page](Nagwag.Devices.Emulators.md).

![Nagwag.Devices.Drivers at a glance: the lights' protecting driver over the lights' hardware port with its limits and readings, filled by the pretend lights in Nagwag.Devices.Emulators, and one generic set of contract tests for every hardware that fills it; and beside it the presence sensor's driver, which joins the radar's watch, judging its health from its frames and its line, the radar's reader loop, which reads its serial port into the radar's frame reader and opens a fresh link after a loss, the lines' two loops, which read each sensor's line on its own each period, with the one owner of the board's GPIO pins, each given once and opened at its first use, the board's real serial port to the radar, opened fresh at the radar's 256000 baud for each link, and the heat sensor's watch, which finds its line stuck high; and the camera's driver, which takes no still until one has proved the camera at the start and holds it down after a failed one until a trial still comes back, over the camera's port, which hands back one still's JPEG, with its adapter over Raspberry Pi's still utility, one child for each still, gone before the capture ends, and beside it the camera that is kept open, one program with one reader, which runs over its pretend twin alone today; and the head's driver, which says where the head stands from steady readings, turns it one aim at a time from there, trims a motor that stands beside its aim, holds the head when a turn is cut short, lets go of a motor that has stalled or isn't known to be cool, and of both whenever nobody can say where it stands, turns no more after too many stalls, sends no pulse until the switch in the motors' supply has passed its check and both motors are known to be cool, and writes a note of its start and of each turn, over its one loop, on whose thread alone the motors are told anything and which looks at the motors' power first in each pass and ends each whole one with one edge of the heartbeat, with the reader of both motors' temperatures beside it, and with the adapters over the board's own pulse chips and over the file the kernel keeps for each motor's probe, and over the two wires of the motors' switch; and what the kernel's own list says of the board, which pins SPI holds and whether this is the board a mark names; and how warm the Pi's own chip is, from a reader over the kernel's file for its thermometer, one read for all who ask](diagrams/Nagwag.Devices.Drivers.svg)

Nagwag.Devices.Drivers is a library. It references the contract and `Nagwag.Storage`, and nothing else of Nagwag's.
It takes two packages, `System.Device.Gpio`, .NET's library for a board's GPIO pins, its I2C bus and its pulses, and
`System.IO.Ports`, .NET's library for serial ports, and it is the only project that takes either.

## Purpose

Some of the camera's hardware can hurt itself. Its lights can draw too much current or run too hot, and the code
that stops them must be the code that runs on the farm, not a copy that only the tests see. So a driver here is
written once, against a small port for its hardware, and the pretend hardware and the real board each fill that port.
The tests run the very driver that will ship, on Windows and in CI, long before the real board is on the bench.

The presence radar needs its own care of another kind: what it reports comes as bytes on a serial port, and a
broken frame must never be read as an empty room. So the library also holds the reader of the radar's report frames.
The heat sensor, the PIR beside the radar, can fail by its line sticking high, which would look like someone there
for ever, so the library holds a watch over that line too. And a radar that falls quiet, sends garbage or contradicts
its own output line can't be trusted to say the room is empty, so a second watch judges the radar's health from its
frames and its line. A serial link can drop, too, so a reader loop reads the radar's port, feeds the frame reader and
the watch, and opens a fresh link after a loss. The presence sensor's driver joins them: its own loops read both
lines and the radar's frames all the time, so whoever asks gets an answer from memory at once.

The camera module takes its pictures through a program of Raspberry Pi's, its still utility, which runs as a child
process of ours for each still. A child that hangs, writes without end or stays behind after a capture would hold the
camera from the next one, so the library holds the camera's port and its adapter, which bounds each child and sees it
gone before a capture ends. Above that port sits the camera's driver, which lets a capture in only once a still at the
start has proved the module, and whose stop sees the last child gone before it ends.

Today the library holds the lights' hardware port, its limits and its readings, and the lights' driver,
`InfraredLightsDriver`, with the history it keeps; the radar's frame reader, `RadarFrameReader`; the presence sensor's
limits, `PresenceLimits`, with the heat sensor's watch, `HeatSensorWatch`, and the radar's, `RadarWatch`; the radar's
serial port, `IRadarSerialPort`, with the loop that reads it, `RadarReaderLoop`; and the presence sensor's driver,
`PresenceSensorDriver`, with its lines' port, `ISensorLine`, and what reads them, `LinesLoop`; the board's
real lines on its GPIO pins, `GpioLines`, which fill that port, and which own the pins of the motors' switch too, for its
heartbeat, `GpioHeartbeatLine`, and its sense, `GpioSupplySense`; and the board's real serial port to the radar,
`SerialRadarPort`, which fills the radar's; and the camera's hardware port, `ICameraHardware`, with its one adapter,
`RpicamCameraHardware`, over Raspberry Pi's still utility, and the camera's driver over that port, `CameraDriver`; and
the head's driver, `HeadDriver`, which knows where the head stands and turns it one aim at a time; and what it can read of
the board itself, `SpiChipSelects`, the pins SPI holds, `BenchBoard`, the one board a mark names, and
`PiTemperatureReader`, how warm the Pi's own chip is; and `CameraHeat`, which is told of the camera's heat and knows how
much a warm camera may still do, which every camera obeys, with `HeatWatch`, which the camera's driver starts and which
tells it of that heat every 10 seconds. The story below walks
through the port, then the pretend hardware that fills it and the contract tests every hardware must pass, then the
driver: its history on the disk, how it qualifies at the start, recommissioning, how it answers its health, the marker,
its safety loop and watchdog, the trips for over-current and heat, the exposure record, and its stop. Then come the radar's frame
reader, the heat sensor's watch, the radar's watch, the radar's reader loop, the presence sensor's driver that joins
them, the real lines on the board's pins and the real serial port to the radar, then the camera's port, its adapter
and the camera's driver, then the two adapters the head's driver stands on, the angle chip and a motor's pulse, then the
parts of that driver that only think, then how it starts, turns the head and stops, then how warm its motors are, with the
adapter that reads a real probe, then the heartbeat that keeps the motors' power on, then what the board says of
itself and how warm its chip is, then the camera that can be kept open, `FedCameraHardware`, which runs over pretend
hardware alone and which the device service doesn't make yet, and last how warm the camera may get. The table after them is
the place to look things up.

### Which part each driver runs

Each driver here is written for a part you can hold. This table goes from the driver to that part, as it was bought, and
to the papers that belong to it. Not all of them are here yet: the light, its current sensor and the two probes for the
motors' cases aren't bought, and the motors' switch isn't built. How far each part is, and what stands in for it until then,
is on [the page of the Eye's parts](the-eyes-parts.md).

| Driver | The part, as bought | Its data sheet | Its pins | How to wire it |
|---|---|---|---|---|
| `CameraDriver` | [Raspberry Pi Camera Module 3, standard, 76°][see] | none listed yet | the camera's ribbon, no header pin | [connect the bench camera][cam] |
| `PresenceSensorDriver` | [HC-SR501 PIR][see] | [the motion sensor and the radars][ds-r] | [GPIO23][pins] | [connect the PIR and the radar][pir] |
| `PresenceSensorDriver` | [Hi-Link LD2410C radar][see] | [the motion sensor and the radars][ds-r] | [GPIO24 for its OUT line, GPIO15 for its reports][pins] | [connect the PIR and the radar][pir] |
| `InfraredLightsDriver`, named for the infrared light the Eye no longer has | [the white light in the ball: one 3 W LED, its LDD-700H driver and its KSD-60 heat switch][heat] | none listed yet | [GPIO27, 22 and 26][pins] | no guide yet |
| `InfraredLightsDriver` | [INA219 current sensor for that light][heat] | [the sound board and the bus][ds-b] | [I2C 0x41][i2c] | no guide yet |
| `HeadDriver` | [DFRobot SER0047 servo with angle feedback, two][turn] | [the motors][ds-m] | [GPIO12 turns, GPIO13 nods][pins] | [the motor kit][kit] |
| `HeadDriver` | [ADS1115 angle reader][turn] | [the sound board and the bus][ds-b] | [I2C 0x48][i2c], [the angles on AIN0 and AIN1][ain] | [the motor kit][kit] |
| `HeadDriver` | [the motors' switch, our own circuit][turn] | [the motors' switch][ds-s] | [GPIO8 taps it, GPIO25 reads it back][pins] | [the switch's page][sw] |
| `HeadDriver` | [DS18B20 temperature probe, one on each motor's case][heat] | [the temperature probes][ds-t] | [1-Wire on GPIO4][pins] | [the motor kit, joining the two probes][kit-probes] |

## How it works

### 1. A port as small as the driver needs

`ILightsHardware`, in `InfraredLights/Hardware/`, is everything the lights' driver may ask of the hardware. It can
switch the output on or off with `SwitchAsync` and read it back with `ReadOutputAsync`, so the driver never takes a
switch for its result. It reads the current and the board's temperature with `ReadAsync`. It asserts the emergency
inhibit with `AssertInhibit`. And it states the limits of the LED and the driver that are fitted, as `Limits`.

The port is public in this library and never in the contract. What a caller of the device sees is the contract's
`IInfraredLights`; how the hardware is switched and read stays here, beside the driver that needs it.

### 2. The inhibit is the safety boundary

`AssertInhibit` holds the output dark until the process ends, and there is no call that lets it go. It waits for no
other call and takes no lock held across a call to the hardware or the disk, so it completes even while a read or a
switch is stuck. Once it is asserted, switching on reads back off and nothing is lit. That is what lets the program make
the lights safe when something else has hung. A method in C# is not proof of an independent off switch on a real board,
so part 7's bench proves the same on the real bus, at process death and at power loss. The inhibit promises dark LEDs,
not that no current flows: a leak past the switch still draws current while the output is dark or inhibited, as the
pretend lights' leak does, so a fail-dark enable or a second switch in series is for part 7's bench to prove with a
forced leak.

The driver asks for the inhibit in one place, `InhibitLatch` in `InfraredLights/Protection/`, whoever asks: an off
that can't prove itself, a loss of monitoring, the dark check, or the service. Asking marks the driver inhibited
first, so on is refused for good even when the hardware's inhibit throws. An inhibit the hardware didn't take is
owed: the lights are held as `hardware_fault`, the failure is noted once as inhibit failed, and the latch remembers.
Every pass of the loop asserts an owed inhibit again before it reads, and so does every loss the watchdog calls,
whatever the marker says, so it is asserted each period until it holds, even after the loop has ended. Inside the
loop and the watchdog's timer the latch never throws, since a timer that throws ends the process; the service's own
call still hears what the hardware threw.

### 3. Limits travel with the hardware

`LightsLimits` holds the current limit, the dark current, the most an output that is off may draw, the heat trip and
the clearing temperature below it, how long the board must
stay cool before a trip clears, how many trips in a window of running time lock the lights out, the LED's rated
temperature, how often the driver reads, how long one read may take, how long one switch of the output may take,
and how old the last full read may be before monitoring counts as lost. The hardware states them, so the service
never picks them. Limits that don't hold together
are refused, naming the one at fault: a clearing temperature at or above the trip, a stale age no longer than a
period and a read's deadline, a trip count below one, a current limit at or below zero, a switch's deadline at or below
zero, or a dark current at or below zero or at or above the current limit.

One set of limits is written down already, on the limits type itself: `LightsLimits.Provisional`, reasoned values
that hold until part 7 measures the real LED and its driver. The pretend lights state them, and the driver's tests
read them where they need a number, such as a leak twice the dark current.

### 4. A reading is a number or nothing

`LightsReading` holds the current and the board's temperature, each a `Measurement`. The reading is in the contract's
`Lights/` with `LightsOutput`, and the measurement in its `Measuring/`, since the device service reads them too. A
measurement is a finite
number or not measured at all, never a null and never NaN: `Measurement.Of` refuses a number that isn't finite. One
that wasn't measured is neither above nor below any limit, and asking its value throws, so the driver can't mistake
"no reading" for "cool".

### 5. The pretend lights, and the tests every hardware passes

`PretendLightsHardware`, in the pretend devices' `Lights/`, fills the port with no LEDs behind it. A test warms its
board, makes it draw current, holds or fails a call to stand for hardware that won't answer, and asks whether it is
really lit. It can also be given two faults a real board may have: an output stuck on, as a shorted switch, which
ignores off, reads back on and draws its current until the inhibit darkens it, and a leak, current that flows while
the output is off. Its limits are `LightsLimits.Provisional`, reasoned values until part 7 measures the real parts,
with the LED's rating taken from its data sheet.

The port's own contract tests are one generic NUnit fixture, `LightsHardwareContract`, in the pretend devices'
tests. It runs over a rig, which gives it the port, whether the LEDs are really lit, and a way to hold a call. Today
it runs on the pretend lights, and at part 7 the real board joins as a second rig on the bench.

### 6. A history that survives a restart

The lights' protection must remember a lockout across a power cut, so the driver keeps it on the disk.
`ProtectionHistory`, in `InfraredLights/History/`, holds the generation the last recommissioning gave it, the
write-ahead marker that says the lights may be on, and the lockout that holds, if any. `HistoryStore` saves it whole
through `Nagwag.Storage`'s durable write, as `lights-history.json` in the folder a `HistoryLocation` names. Beside it
sits a second small file, `lights-commit.json`, the `CommitRecord`: the generation the history must hold, and
whether that generation's commit is confirmed on the disk.

Each file is saved sealed, by `SealedFile`: the record's JSON is kept as text beside a SHA-256 of exactly those
bytes. A file that was changed, cut short or isn't one at all reads as no record, never as a different one. The
checksum is an integrity check against corruption, a torn write or a failing card, not a key: someone who can write
to the card can write a new body and its checksum too, and keeping them out is part 7's local access. A choice
in it, a lockout's cause or a trip's kind, is written by its wire name, such as `interrupted_session` or
`over_current`, never by its name in the code. The writer is asked of the
`HistoryLocation` only the first time a save is needed, never when the driver is made, so a
program that names no folder never needs a writer at all.

### 7. Qualifying at the start

Before the lights may be used, the service asks the driver to qualify, through the contract's `IQualifies`. The
driver takes its one turn, switches the output off and reads it back, so it never trusts anything while the LEDs might
be lit. A read-back that isn't off, or hardware that doesn't answer, is a fault of the lights, thrown as the
contract's `PartFailedException`, and the driver asserts the inhibit before it throws, so an output it can't prove dark
is darkened anyway, with no loop yet to watch it. Then it reads its history. A start trusts the history only
when the commit record
is committed and names the history's own generation. With no folder, no history, a history that doesn't check, or a
record that is missing or doesn't check, the lights are locked out, cause history unreadable. A record that is still
pending, or names another generation, is a lockout too, cause recommissioning unconfirmed. A lockout saved in the
history holds as well. A start never makes a history: only installation does.

Qualification ends by checking its caller's token. If the caller gave up before it finished, it throws
`OperationCanceledException` and the driver stays unqualified, however well it went, so a late success counts for
nothing. Its watch starts before it counts as qualified, so a driver without its watchdog never says that it is ok.

### 8. Recommissioning, and installation

A lockout holds until a person has looked at the hardware and recommissions the lights. That is the driver's own
operation, on its own interface, `IRecommissions` in `InfraredLights/Commissioning/`, implemented explicitly, so a
caller holding the lights through the contract can't reach it. `Recommissioning` does the work, under the driver's
turn, so its saves never overlap another save of the lights. It answers a `RecommissioningAnswer` and notes what it
came to. It never lights the LEDs.

Whatever the folder holds, it starts the same way. With no folder named it fails, writing nothing. The output is
proved off, and the hardware is checked safe: a reading in time, its temperature and current measured and neither
above its limit. Hardware that isn't safe is refused, noted as a failed recommissioning, with nothing written.

From a folder that holds nothing of the lights at all, it is then installation, the one way a history is made: the
commit record saved as the first generation, pending, then the first history, then the record again as committed.
The running driver takes the new history up at once, forgetting its lockout as a recommissioning does, and it is
noted as installed. An audit file counts as something, so a folder holding only one is never installed again.

Otherwise the history file, whatever it holds, is kept byte for byte in an audit file named for the generation it
replaces, `lights-history.{generation}.audit.json`. Then a new generation is saved: one past the newest generation
anything in the folder speaks of, an audit's included, so a generation never repeats. It is off, with nothing latched or
locked and no trips; cooling after use is open unless the board reads cool; and the running time and the exposure record
carry on. Then the commit record names it, committed. Only then does the running driver forget every lockout, fault and
failed save, and it may switch the lights on at once, unless something the loop decides still holds: lost monitoring,
the dark check's lost sight and a current not measured each wait for the loop's next trusted pass, at most one sampling
period, since the recommissioning's own reading is no pass of the loop. The inhibit, once asserted, still holds until
the program ends.

The clearing counts only once its commit is durable. Before the history is touched, the commit record is saved as
the new generation, pending; then the new history; then the record again, committed. Each save's folder sync
finishes before the next begins, so a committed record can only be on the disk once the new history is. A start
reads a pending record, or one that names another generation than the history it finds, as a lockout, cause
recommissioning unconfirmed. So a failure at any instant, a power cut included, leaves the lights locked out until
the person recommissions again, unless the committed record was durable.

Recommissioning answers in three words, so the person is never told a wrong thing. A whole commit answers done. Any
failure before the committed record's rename answers failed, clears nothing, and leaves the lockout: a failed audit
makes no history save, and a failed pending record leaves the history as it was. When only the committed record's
folder sync fails, the record on the disk may be pending or committed, and nobody can tell which until it is read.
Then it answers uncertain, notes it, and keeps the running driver locked out; the next start's read of the record is
the outcome, and either way is safe, since committed is on the disk only after the new history was durable and the
hardware check passed. That is also why an older generation's history, put back by hand, can't pass for the current
one, however whole its checksum.

### 9. Its health, from memory

The driver's health check never waits for its turn or for the hardware. It answers what the driver holds, so a driver
busy with a stuck call still answers at once. A lockout is unavailable, `protection_lockout`, and a fault the hardware
reported is unavailable for that reason. After those comes the inhibit: once it is asserted, or once the driver has
stopped, the lights are unavailable as `protection_lockout` too, because every *on* is refused that way from then on and
only a restart lifts it, so health answers what an *on* would. A driver that hasn't qualified is unavailable,
`no_response`, and so are lights whose monitoring is lost or whose dark check has lost sight of them (parts 11 and 12).
Lights whose current wasn't measured while the marker was clear are unavailable `bad_readings` (part 11): a trip, an
ambient hold or `no_response` shows above it, and it shows above an exposure record still owed. A trip holds them as
`over_current` or `overheated`, as an ambient hold and an exposure record still owed do as `overheated` (parts 13 to
15). Otherwise they are ok.

What the driver holds, the history last saved, the lockout, a fault, whether it qualified, whether its monitoring
and the dark check's sight hold, whether the current was measured, whether the inhibit was asserted and whether it
stopped, lives in
`ProtectionState`. It works out the health each time one of them changes, each change made under one small lock,
since the watchdog, the stop and a caller's inhibit change it from outside the driver's turn.

### 10. The marker, saved before the lights go on

The lights must never be lit while the disk says they are off, so the history carries a write-ahead marker, `MayBeOn`.
On takes the turn and refuses, as a `PartFailedException`, a driver that hasn't qualified, is locked out, holds a fault
or has asserted its inhibit. It refuses too, as hardware that doesn't answer, `no_response`, while a switch or a
read-back it walked away from still hangs, before any marker is saved and without keeping a fault, so on simply waits
until the hardware answers again. Otherwise it saves the history with the marker set, checks once more, then checks the
caller's token last of all, so an on given up on never lights, and only then switches the output on. An on refused or
given up after its marker was saved, before any switch, saves the marker cleared again, since nothing was lit, and never
as a switch-off, so cooling after use doesn't open; a clear that fails is a failed save like any other. Left set over
dark lights, the marker would turn the dark check off and blame the weather's heat on the lights. A watchdog tick that
lands during the clear's own save still finds the marker and asserts the inhibit, which fails dark. `OnAdmission`, in
`InfraredLights/`, holds those checks and the clear. Off switches the output off and reads it back, and only once it is
proved dark does it save the history with the marker cleared. An off that can't prove it dark asserts the inhibit, for
good, and keeps the marker.

A start that finds the marker set knows the lights may have been on when the program stopped, perhaps through a
power cut, and so it locks them out, cause an interrupted session, and saves that lockout so it holds at the next
start too. A save the protection needed that fails locks the lights out at once, cause a failed save, and the driver
makes no save after it. So a failed save before on never lights the LEDs, and a failed save after off leaves the
marker set on the disk, which the next start reads as an interrupted session. Every file a save replaces is at least
as strict as the save, so a power cut that brings back the file before an uncertain save still finds the marker.

Whoever needs to see the output for themselves asks `ReadOutputAsync`. It takes the turn, reads the output back the
same bounded way protection does (part 12), and answers off or on. A read-back that fails or doesn't answer in time
throws `no_response`, and keeps no fault, since a look that failed has changed nothing. Inside the turn and before
any call to the hardware it refuses, as `no_response`, a driver that never qualified or has stopped, since the one
has never proved its output and the other has stopped watching it. A locked-out or inhibited driver still answers:
an inhibited output reads off, and a latch never hides what the output does.

The inhibit, `AssertInhibit`, takes no turn: it tells the hardware at once and marks the driver inhibited, for good,
so every later on is refused.

### 11. The safety loop, and the watchdog over it

Protection can't wait for someone to ask for the lights' health, so the driver reads its hardware on its own, in a
safety loop, from qualification until it is let go. `LightsMonitor`, in `InfraredLights/Loop/`, holds it. Qualification
takes the first reading itself, under its turn. Hardware that doesn't answer is a `no_response` fault, and hardware that
never measures the board's temperature is `bad_readings`: either way the driver doesn't qualify. Hardware that measures
the temperature but not the current qualifies, and shows `bad_readings` at once (below). Then `SafetyLoop` runs one pass
every sampling period, on the `TimeProvider` the driver was given, so tests drive it with the fake clock. Each pass
takes the driver's turn and reads the hardware within the read deadline its limits state. A pass that reads the
temperature, and the current too while the lights may be on, is stamped as complete. Each completed pass adds to the
`RunningTime`, the time the loop watched, counting at most one sampling period since the last pass. So a gap the loop
slept through, or a clock set back, never makes a trip's window pass sooner. The running time sits in a folder of its
own, `InfraredLights/Time/`, beside the loop rather than in it, because the trips and the saved history count in it
too. In `Loop/` it would have the protection using the loop while the loop uses the protection's latch, a circle
between sibling folders that `SiblingFoldersTests`, in `tests/Nagwag.Rules.Tests`, refuses.

A loop can stall behind a hung read or a held turn, and a stalled loop can't say so itself. So `LoopWatchdog` watches
it on a timer of its own, every sampling period, taking no turn and waiting for nothing. It calls monitoring lost
when the last stamp is older than the stale age, or when the loop has ended, as a pass that throws ends it. A stamp's
age, and the running time a pass adds, are measured on the clock's steady timestamp, never the wall time, so a clock
set back by a time server or by hand can't keep a stalled loop looking fresh. A pass calls it too, at once, for a
read that fails, a read past its deadline, or a reading that lacks what protection needs. A read walked away from
at its deadline is never joined by another: while it still hangs, each pass starts no new read and counts as lost,
so reads never pile up on hardware that doesn't answer, and once it lets go the next pass reads again.

Lost monitoring is marked in `ProtectionState`, the lights are unavailable for `no_response`, and the loss is noted
once as monitoring lost. If the lights may be on at that moment, the inhibit is asserted at once, without waiting for
whatever blocked the loop, and it holds for good; one the hardware didn't take is owed, and the latch of part 2
asserts it again at each pass and each loss until it holds. The marker stays set until an off is proved by its read-back, so
the next start is an interrupted session unless the driver proved the output dark. If the lights are off, nothing is
saved: on is refused until a pass completes again, and the lights are ok once more.

A reading the driver keeps also decides whether the current is measured, the qualifying reading and each trusted pass
alike, in the same locked change that marks monitoring as holding. With the marker clear, a reading without the
current is enough to protect, since nothing is lit, but an on would light the LEDs with nothing watching their
current. So the lights show `bad_readings` and on is refused that way, from the qualifying reading on, before the
service lets any call in. It is noted once as current unmeasured when it begins, not once a pass, and the next
reading that measures the current clears it. A pass that fails, and a loss the watchdog calls, leave it as it is, and
`no_response` shows above it while monitoring is lost.

On doesn't trust the watchdog to have ticked. Last before it switches, after the marker is saved, it asks for itself
whether the last pass is still fresh and whether monitoring was marked lost, and either refuses it. The watchdog's
mark and on's check are made under one lock, together with the history the marker saves. So a watchdog that fires
before the check makes on refuse, and one that fires after it finds the lights may be on and asserts the inhibit.
Whichever finishes first, the output reads dark.

The monitor keeps the last pass it trusted, its reading with the UTC time its read began, beside the steady stamp
that tells its age. Whoever wants the lights' latest reading asks `ReadLatest`, which answers that pass from memory
as a `LightsSample`: it takes no turn and asks no hardware, so it answers at once even while a call holds the turn.
It answers only while the driver has qualified and not stopped, the loop still runs and the pass is no older than
the stale age; otherwise it throws `no_response`, never an old value. A pass that failed, hung or was walked away from
is never kept, so a reading it answers is always one protection trusted. A lockout, a trip or the inhibit doesn't
stop it answering, since the loop goes on reading the hardware through them.

### 12. Dark when they should be

The marker says whether the lights may be on, and the protections below lean on it: with it clear, a hot board is the
weather and a current goes unwatched. So while it is clear, each pass the loop trusts first goes to `DarkCheck`, in
`InfraredLights/Protection/`, under the same turn. A current the pass measured above the dark current is a fault on its
own, so it is acted on first, before any read-back that might fail. Otherwise the output is read back, within a read's
deadline, to be sure the lights really are dark. Every read-back of the output goes through one place, `LightsSwitch`,
the dark check's, an off's, qualification's, the stop's and a caller's look alike, so they all keep the same bound. A
current above the dark limit, or an output that reads back on, perhaps a switch that failed shorted, is a fault of the
hardware. The inhibit is asserted at once, the lights show `hardware_fault`, the fault is noted once as lit while off,
and, when there is a history, a lockout of that cause is saved, so a person recommissions them before they may go on
again. It counts no trip, and the next pass finds nothing new to do. A read-back that fails or hangs while the lights
are dark loses sight of them: the lights show `no_response` and on is refused until a read-back answers again. The dark
check holds that loss itself, apart from the loop's monitoring, so a pass that reads well doesn't clear it, and it is
noted once as monitoring lost for each run of failing read-backs, not once a pass. One glitch inhibits nothing, since
nothing is lit and the inhibit lasts until the program ends. But read-backs that keep failing for longer than the stale
age, measured on the steady clock from the first failure in a row, assert the inhibit, so a bus that is really gone
fails closed; a read-back that answers starts the count again. A read-back walked away from at its deadline is never
joined by another, and its late answer is never used, since it began before. The next read-back waits for it first, and
starts a fresh one only once it has let go, the wait and the fresh read together within one read's deadline. So
read-backs never pile up on hardware that doesn't answer, and a read-back that runs out of time in the wait answers
nothing, which counts as failed.

With the marker clear and the current not measured, the dark check has only the read-back. A leak past the switch
while the output reads back off isn't seen, so it asserts no inhibit and saves no lockout; the lights still show
`bad_readings`, so on stays refused (part 2 says what the bench proves for that case).

### 13. Over-current

After the dark check, each pass goes to `OverCurrentProtection`, in the same folder, under the same turn.
While the lights may be on, a current above the limit trips them. The output goes dark first, through `LightsSwitch`,
which switches it off and proves it by its read-back, the same way qualification and off do. An output that can't be
proved off is inhibited for good by the switch itself instead, and keeps its marker.

Each switch, off or on, is given the switch's deadline the hardware states, and is handed no cancellation token at all:
a switch that has begun ends only by answering, failing or running out of time, so a caller who gives up never leaves
the output half switched. A switch that fails, the port's own cancellation among the ways, or that hasn't answered by
its deadline, is a fault: the inhibit is asserted first, it fails as `no_response`, and the turn is let go, so a stuck
switch never holds the driver. A caller's cancellation is honoured everywhere it leaves the output known, at the turn,
at on's last check and in the read-back, and is never a fault: an off given up on leaves the lights as they were, the
marker set and the loop watching them as perhaps lit. While it still hangs no second switch starts. An off then skips
its switch, since the inhibit already holds the output dark, and proves it by the read-back; an on is refused.

Then the trip is saved, before anything can clear it. The history keeps each trip as a `TripRecord`, its `TripKind`
and the running time it happened at, and drops the trips that have left the window since, so a restart keeps every
trip still inside it. The save latches the over-current and keeps the marker set. So whichever file a failed save
leaves on the disk, the file before it or the trip's own, the next start finds the marker and locks out. Only once
that save holds, and the output was proved off, does a second save clear the marker. A trip that brings the window's
count of over-currents to the limit's trips to lockout saves that lockout with it. A save that fails is a lockout at
once, cause a failed save, as for every save protection needs.

Every kind of trip goes through `TripRecorder` this way, so over-current and heat can't drift apart.

While the latch holds, the lights are unavailable for `over_current`, and on is refused. A single over-current clears
at the next qualification, with a save that keeps its trip counted, and only if the token of that qualification is
still live. A lockout from repeated over-current holds across every restart, until a person recommissions the lights.

### 14. Heat, and cooling after use

A board that is too hot is held off by `HeatProtection`, beside over-current in the same pass, and also on the first
reading qualification takes. What it does depends on whether the lights may be the cause. They may be while the
marker is set, and while cooling after use is open: off saves it open, through `SwitchedOff`, unless the board already
reads below the clearing temperature, and the first reading below it closes it again with a save. A reading above the
trip temperature then is a counted heat trip, through `TripRecorder`: dark first, the trip and its latch saved, and the
window's last heat trip a lockout. While the latch holds, a hot reading never counts a second trip.

Otherwise the weather made the board hot, and the lights are only held, an ambient hold: on is refused and the
lights show `overheated`, noted once as an ambient hold, but nothing is saved or counted, so repeated holds never reach
a lockout. A latched trip and an ambient hold clear the same way: the board must read below the clearing temperature
for a continuous hold, measured in running time, and any reading above it starts the hold again. Then the hold lets go
in memory, and a latch clears with a save; the LEDs stay off either way.

A program can stop while the board is still cooling, perhaps with a trip whose save the power took. So a start that
finds cooling after use open counts one heat trip, noted as cooling interrupted, whatever its first reading shows, and
saves it with cooling closed. A hot first reading then finds the latch, and never counts a second. The cost is one
count too many when the program stopped during cooling with no trip at all, which only brings a lockout sooner. A save
that fails to close cooling leaves it open on the disk, so the next start counts it the same way.

With the marker clear and cooling closed, a hot board is held as the weather even when a leak the driver can't
measure is what heats it: an ambient hold, with nothing saved and no inhibit, as part 12 says of that leak.

### 15. The exposure record

An LED's life shortens above its rated temperature, so whoever looks after the lights should know how often and how
long that happened, whether the lights were lit or dark. `ExposureWatch` keeps it, on every reading, in the history's
`ExposureRecord`: how many times the board went above the rating, the hottest reading, which only ever rises, and the
running time spent there. An exposure is saved at its first reading above the rating, noted once as an exposure, and
again at its end with all it came to. In between it grows in memory only.

It is never a trip and never a lockout: a board that hot is held by heat in any case, and once it has cooled and held,
the lights are ok with no reason, the record kept. Its saves go through `TrySaveDiagnostic`, which never locks out. A
save that fails is owed instead: the lights are held, unavailable for `overheated`, so nothing lights before the record
is kept, and each pass tries the save again until it holds. A crash after cooling, before the end's save, can lose
one exposure. It is a record for diagnosis, never a latch, so that loss is accepted.

The loop stamps each pass as of when its read began, never when it finished. So the running time a pass adds, and the
age the watchdog checks, are the same however long the read took, and never later than what it read.

### 16. The stop

When the program stops, the service asserts the inhibit first, and then asks the lights for their orderly stop,
`StopAsync`, within its own bound. From the moment it is asked, the driver admits no new *on*, whatever happens next. A
driver that never qualified in this start has nothing to stop and saves nothing. Otherwise the stop waits for the
driver's one turn, so it never runs beside a pass, an *on* or a save. In its turn it ends the safety loop first, and a
pass that was waiting for the turn is cancelled with it, so the loop neither reads nor trips afterwards. Then it proves
the output dark and, when the marker is set, saves the clean off, the same step an *off* takes, which opens cooling
after use unless the board reads cool. A turn that isn't free before the caller's bound runs out ends the stop with
nothing saved, and the marker stays as it was found, so the next start reads a set marker as an interrupted session.

After the stop *on* is refused and `ReadOutputAsync` is refused, but an *off* is still answered, since it can only
darken. After a clean stop the marker is clear and an *off* saves nothing. After a stop that didn't finish, its own
off failing or its turn never free, a later *off* is the one way left to prove the output dark and save the clean off,
so the next start isn't locked out.

When the driver is let go, as the program's container disposes it, the loop is ended the same way, but a pass stuck
in a call that never answers, a switch inside a trip perhaps, is waited for only a read's deadline on the device's
clock. Then it is walked away from, its token cancelled, so the program can always end; the service has asserted the
inhibit by then.

Every operation of the lights, qualifying, *on*, *off*, a look at the output, the stop and recommissioning, runs
through one method, `InTurnAsync`, which waits for the turn, runs the work, lets the turn go and only then sends the
notes. Before the turn, each operation first takes a gate with one place of its own, so at most one operation holds
or waits for the turn beside the safety loop's pass, however many callers there are. When it lets go, the pass is
the only other waiter and comes next, without leaning on the order a semaphore's waiters are served in, which .NET
doesn't promise. Nobody is refused for being busy; this is the Bulkhead pattern. So between two of the loop's stamps
the turn is held by at most one pass and one operation, and the deadlines are chosen so that fits the stale age.

Everything its protection does is sent as a `ProtectionNote`, a `ProtectionCause` with the failure behind it if any,
to the `IProtectionJournal` it was given. The driver logs nothing and holds no message text. It sends its notes only
after its turn is let go and its state is saved, and a journal that throws changes nothing that was done.

### 17. The radar's report frames

The presence radar, Hi-Link's LD2410C, tells the board what it sees over its serial port, in a stream of small
report frames. Each frame is 23 bytes. It opens with the header F4 F3 F2 F1 and two bytes of length, which for the
basic report always says 13. Then come the 13 bytes of data: a data type, 0x02 for the basic report, a head byte of
0xAA, the target state, the moving target's distance in cm and its energy, the still target's distance in cm and its
energy, the distance the radar detects at in cm, a tail byte of 0x55 and a check byte of 0x00. The frame closes with
F8 F7 F6 F5. Each distance is two bytes, low byte first. That layout is section 2.3 of the maker's serial protocol,
V1.07.

`RadarFrameReader`, in `Presence/Radar/Reports/`, turns those bytes into reports. Its one job is to make sure a
report is only ever believed when its frame passes every check, so broken bytes can never be read as "nobody there".
It doesn't care how the bytes arrive. A frame split over two reads waits for its rest, several frames in one read are
each reported in order, and the reader keeps nothing beyond the frame or the header it is still waiting on. Each
report is a `RadarReport`, with its `RadarTargetState` and its distances and energies as the frame gave them.

Every frame that fails a check gives no report and is counted, by its reason, as a `FrameRefusal`. The reader checks
the data type and the length as soon as their bytes are in, so a frame that claims a length the radar never sends is
refused at once, and the reader never waits for bytes that won't come. Once the whole frame is in, it checks the
data's head, its tail, its check byte and the frame's tail, and last that the target state is one the maker defines.
After a refusal the reader doesn't trust the broken frame to say where it ended. It looks for the next header
from just past the broken one's first byte, so a good frame whose header fell inside a frame cut short is still
found. Bytes before any header, such as the end of a frame the reader joined late, are skipped and counted once as
out of sync, however many reads they run over. The bytes skipped after a refusal belong to that refusal and aren't
counted again. `RefusedCount` adds up every refusal, and `CountOf` gives the count for one reason.

The target state says what the radar sees: nobody (0x00), someone moving (0x01), someone still (0x02), or both
(0x03). Three more states, 0x04 to 0x06, belong to the radar's own background-noise detection: measuring, done, and
failed. A report in one of those is still reported, but its `IsOk` is false, because the radar isn't watching the
room while it measures it. A state the maker doesn't define, 0x07 and above, is refused as an unknown target state.

The radar has a second kind of report, engineering mode, which adds each distance gate's energy and has a data type
of 0x01 and a length of 35. Nothing in Nagwag turns engineering mode on, and the reader refuses such a frame as the
wrong data type, while the basic frames around it still come through.

The reader is pure logic. It opens no port and keeps no clock, so it is tested on byte sequences alone.

### 18. The heat sensor's stuck line

The heat sensor is an HC-SR501 PIR with its jumper on single trigger. Set that way, a working one raises its line for
its delay when it feels warmth move, then drops it and stays low for a while before it can trigger again, so its line
can't stay high past its delay. A line that does has stopped telling the truth: a cut wire under the pull-up, or a
board that has failed, reads high, and high means someone is there.

`HeatSensorWatch`, in `Presence/HeatSensor/`, is told each read of the line, high or low, with the time it was read,
and each read that failed. It keeps the time the line last showed that it can still fall. When a high read comes longer
than `StuckHighBound` after that, the watch calls it a fault, and the heat sensor answers unavailable, `bad_readings`.
A high at exactly the bound is not yet a fault.

Only a low that lasts shows that. A loose wire can touch low for a moment now and then, and if every such touch started
the time again, it would say someone is there all night and never be a fault. So a low counts only once the line has
read low without a break for `LastingLow`, 1 second, and two short lows with a high between them don't add up. The first
good read, at the start or after one that failed, is the exception. It starts the time again whatever its level, since
the line may have done anything in the gap.

A fault clears on its own, but only once a health check has shown it and the line has then read low without a break
for `ClearingHold`. A high inside the hold starts it again from the next low. A check that saw the line unreadable
didn't show the fault, so it doesn't count. That way every fault reaches whoever reads the health, however short it
was.

Each fault's start is counted in `FaultWindow`, in `Faults/`, which keeps the faults younger than `FaultWindow`'s span of
time in `PresenceLimits`, and forgets one exactly that old. When `FaultsToLatch` faults fall inside it, the watch latches
at that fault's start, and the heat sensor answers unavailable, `protection_lockout`, for good: no low, check or failed
read clears it. The count lives only in memory, so a restart of the service is what lifts it. A line that can't be read
answers `no_response`, and so does one never read; a failed read is no fault and adds nothing to the count.

A good read counts only for a while. The watch also keeps the time of its last good read, and once that is
`HeatLineStaleAge` old, a tick less still being fine, the heat sensor answers `no_response` too, though the last read
worked. So a read that never comes back leaves the sensor unheard, never ok for ever, and the next good read brings it
back. Only the lockout comes before it: a sensor locked out stays locked out however long its line goes unread. Going
unread this way is not a failed read, so it doesn't start the stuck time or the clearing hold again.

A failed read is still given back, once for each spell. The first read that fails, at the start or after a read that
worked, gives back `HeatSensorLineUnreadable`, and the failed reads after it in the same spell give back nothing, so
three failures in a row are one spell and a good read then a new failure is a second. A latched sensor still gives its
line's spells. The watch counts them too, in `FailedSpells`, so the driver can tell of a spell that was over before
anybody asked, as section 21 says. How many of them reach the log is the driver's loop's to decide, there too.

Every read gives back what it changed, a `PresenceCause`: `HeatSensorStuckHigh`, `HeatSensorRecovered`, or
`HeatSensorLockedOut` for the fault that latches, which is given as the lockout alone. Each change is given once,
however many reads follow it, so the driver can note it to its `IPresenceJournal` as a `PresenceNote` once it has let
the watch go. It holds one lock around each of its methods, none of which waits on anything.

**A short movement is held for a while.** The PIR's line may be high for only a moment. On
[the bench run of 24 December 2026](../../hardware/eye/bench/2026-12-24-camera-pir-radar/README.md) each high lasted
about 0.4 to 1.9 s. The device service doesn't watch the line itself. It asks the driver every half second, so a high
that comes and goes between two of its samples would never be said, even though the driver had read it. So
`Reading(now)` says someone is there while the line was last read high, and for `SightingHold` after its last high read,
not a tick longer. A low read doesn't end the hold, and nor does being asked, since the service's sampler and its
presence tool both ask. Before the first read it says nobody. A read that fails changes neither the last level nor the
hold, but neither counts then, since the sensor's health is `no_response` and the service leaves its half out.

**Each rise of the line is counted.** Somebody who keeps moving gives one short high after another, and the hold may
join them into one long yes. Whoever reads only that answer can't tell the second movement from the first. So the watch
counts the movements on the line itself, in `Movements`, and the driver gives the count with each reading, as
`HeatMovements`. A high is a new movement when a low of at least `LastingLow` came since the last high. That second is
chosen well below what a working sensor does: the shortest low of
[the bench record](../../hardware/eye/bench/2026-12-24-pir-highs-and-lows/README.md) is 2.18 s. A line that bounces has
shorter lows, so it makes no new movement however often it falls. A line that is high from the first read makes none
either, since nobody saw it rise. A read that fails in the middle of a high doesn't split it in two, and one that fails
between a lasting low and a high doesn't hide that high. The count only ever goes up, so a reader that misses a reading
still sees at the next that something moved.

**Only that answer is held.** The stuck time, the clearing hold and the lockout go by the line's own levels. So a
working sensor that sees somebody move for minutes on end, with a lasting low between its highs, is never called stuck,
though the answer may say someone all the while. A line that stays high is, and so is one that only touches low. A line
that keeps low for a second or more between its highs looks just like a working sensor's, whatever is wrong with it, and
the watch can't tell the two apart. A held sighting never makes the sensor heard either. A line that fails, or goes
unread for its stale age, gives `no_response` in the middle of a hold as it would without one. And a sighting that is
held never says that nobody is there, so a visit may end up to the hold later, never sooner.

Its numbers come from the `PresenceLimits` it is given, checked when they are made: `LinesPeriod`, how often the lines
are read, `StuckHighBound`, `LastingLow`, `ClearingHold`, `FaultsToLatch`, `FaultWindow`, `HeatLineStaleAge` and
`SightingHold`. Each is refused at zero, the stuck bound and the stale age unless each is longer than two periods, so a
read late by one period is neither stuck nor silence, and the sighting hold unless it is longer than one, since a
sighting that ended by the next read would hold nothing. The lasting low must be longer than one period, or every touch
of a loose wire would count, and shorter than the stuck bound, or no low could save a working line. The clearing hold
must be longer than the sighting hold, so a sensor whose fault clears never still says what the fault made it see. Its
times are the clock's monotonic timestamps, which a change to the wall clock can't move.

`PresenceLimits.Provisional` reads the lines every 0.1 s, holds a sighting for 2 s, calls a line stuck after 10 s with
no low of 1 s, clears after 30 s, latches on the third fault in 24 hours, and counts the sensor as heard for 2 s after
its last good read, the same age the radar's frames get. A high longer than 0.1 s meets a read, and **a shorter one can
still fall between two and be missed**. The hold must be longer than two of the service's sample periods, and it is four
of them. The service checks that as it starts, and for now takes no other `PresenceSamplePeriod` than half a second.

Seven of these numbers are [settings of the service](Nagwag.Devices.Service.md#configuration), which gives the driver
its limits through `PresenceLimits.Create`. That takes the seven by name and every other from `Provisional`. By itself it
refuses a lines period, a silence bound or a reopen delay longer than the driver's own, so no caller loosens them by
going round the service's check. For the faults that lock the heat sensor out, and the window they are counted in, it
takes the driver's own numbers alone. Locked out too late, a sensor that sticks hides people behind its false word, and
too soon, it is gone until the next start.

The PIR's own times have been measured by a script, not by this driver. In
[a run of 24 December 2026](../../hardware/eye/bench/2026-12-24-pir-highs-and-lows/README.md) it read the line more than
90 times a second, in two recordings of five and four minutes. The line was high 23 times, for 0.66 to 2.23 s, and
sixteen of those highs were about 0.66 s. Between two highs it was low for at least 2.18 s, well over the lasting low.
One person who kept moving for about 18 s gave six short highs, never one long one.

The two earlier figures were coarser: 3 to 5 s, read by eye, and the 0.4 to 1.9 s above, from a script that looked about
every 0.45 s. How the sensor's screws were set isn't recorded for any of these. Reading the lines every 0.1 s has not
run on the Pi in this driver, so its numbers stay provisional until it has.

The watch is pure logic: it reads no line itself and starts no loop, so it is tested on a fake clock alone.

### 19. The radar's health

The LD2410C has two ways of saying someone is there: its report frames on the serial port, which its maker's protocol
sends about ten times a second, and its output line, high while it sees someone. `RadarWatch`, in `Presence/Radar/`,
is told each frame that passed the reader's checks, how many frames the reader refused since it was last told, and
each read of the line, each with the time it happened. From them it answers two questions: is the radar healthy, and
does it say someone is there.

The radar is unavailable for one of five faults, checked in this order. A frame from its own noise detection, newer
than its last good frame, is `hardware_fault`: the radar is busy measuring the empty room, so it isn't watching it, and
the frame passed every check, so it isn't a bad reading. A run of `RefusedRunToFault` refused frames since its last
good one is `bad_readings`. With not one good frame yet, or none younger than `StaleAge`, the radar is `no_response`,
unless a frame was refused within that age after it had sent good ones: then it is talking and nothing it says passes,
which is `bad_readings`. Before its first good frame it is always `no_response`, whatever was refused, since a reader
joining the stream mid-frame refuses the frame it joined. Next, when its line and its fresh frames have said different
things, one someone and the other nobody, for longer than `CrossCheckBound`, it is `bad_readings` too. Last, when every
read of its line has failed for longer than that same bound, the line is lost and the radar is `no_response`. A last
good frame exactly the stale age old has gone stale, a refusal exactly that old has left the span, and a disagreement
or a run of failed reads exactly the bound long is still fine.

A fault, once it appears, holds. The watch keeps it, and the radar answers it, until two things are true: a health
check has shown that fault, and `GoodFramesToRecover` good frames have arrived in a row with no fault showing, each
agreeing with the line. The two may come in either order. When the count is reached first, the next good frame after
the check clears it; so a short fault is always seen by one check, however fast the radar recovers. A check shows the
fault it answers, the one time alone brought before anything else noted it too, and a new fault's reason waits for a
check of its own: one that showed an earlier fault doesn't count for it. A refused frame, a frame at odds with the
line, a lost link or a new fault starts the count again, and a new fault takes the old one's place. The radar starts
as if silent, so it comes up on the same count of good frames it recovers on, but that first silence is never noted as
a fault, so no check need show it. Its line alone never makes it ok: with no good frame, a line high still answers
`no_response`. A frame of the noise detection never counts as a good one. It doesn't keep the radar heard, and it never
reads as nobody, so whoever the last good frame saw still stands while that frame is fresh.

The reader loop below tells the watch when the radar's serial link is lost. The loss is no fault of its own, and it
changes no health: how old the newest good frame is decides whether the radar has gone silent. So a link that
drops and sends good frames again within `StaleAge` never stopped the watching, and one that stays down is silent at the
stale age like any quiet radar, its last frame never read past it. The loss does start the count of good frames again,
since frames from before and after it are not one unbroken run.

Every frame, refusal, read of the line and lost link gives back what it changed, a `PresenceCause`: `RadarSilent`,
`RadarFramesRefused`, `RadarNoiseDetection`, `RadarCrossCheckFailed` or `RadarLineLost` when the fault it shows
changes, `RadarRecovered` when the fault clears, `RadarLinkLost` for each loss, and `RadarLineUnreadable` when a spell
of failed reads of the line begins. Each change is given once, for the driver to note to its `IPresenceJournal` once it
has let the watch go. A fault that time alone brings, such as a silence, is answered by a health check at once, and
given back by the next thing the watch is told.

Someone is there when the radar's last good frame, while younger than the stale age, sees someone moving or still, or
when its line was last read high. The answer is the contract's own `RadarReading`, so the presence sensor's driver
passes it on unchanged. When the frame sees someone, its distance is the frame's detection distance in metres, a
measured number even at 0, which `RadarReport` gives as `DetectionMetres`. When only the line says so and no fresh
frame measured how far, the reading has no distance at all. Nobody there is not detected at 0.

A read of the line that fails is told to the watch with `ObserveOutUnreadable`. One such read is no fault, and changes
no health of its own. It leaves the line unknown: no disagreement starts while the line stays unread, and the line no
longer says someone is there, so only a fresh frame can.

That can't go on for ever, since the radar's word is its frames or its line, and with the line gone a "nobody" rests on
half of it. So a run of failed reads counts from its first, at the start of the service or after a read that worked,
and once it has lasted longer than `CrossCheckBound` the line is lost: `RadarLineLost`, noted once, and the radar is
`no_response`. A health check past the bound says so by the time alone, and any good read ends the run.

A read can also hang and never fail. So the watch is told through `BeginOutRead` as each read begins, and a read that has
been under way for longer than the same `CrossCheckBound` is a lost line too. One that takes long and then comes back
in time loses nothing.

A failed read doesn't end a disagreement already running, nor stop its clock. Its start stays where it was, and once
`CrossCheckBound` has passed since then, the radar is `bad_readings`, whether or not the line has read again. A health
check past the bound says so by the time alone. So a line that fails, now and then or for good, can't hide a
disagreement and leave the radar ok on its frames' word alone. When the line has also failed for longer than the bound,
the disagreement is the fault that shows, since only a line that read can start one and so it began first. While the
frames stay fresh, only a read of the line that agrees with them ends one. Frames that go stale leave nothing fresh to
disagree with, so the radar answers the reason its silence or its refusals give, and that time counts toward no bound:
a frame that comes back after it starts any disagreement again, from its own time, even when the line wasn't read in
between.

That rule has a known limit. Say the line goes high just before the frames see someone, and then can't be read any
more. The frames now match the line's last level, but no read agrees, so the disagreement runs on and the radar turns
`bad_readings` at the bound. The cost is small, since a line that stays unread is lost at its own bound anyway: the
fault comes sooner, by as long as the line disagreed before it failed, and says `bad_readings`, not `no_response`.
Either way the radar's half is unavailable until the line reads again and its count of good frames has followed. It is
never taken for nobody there, and the heat sensor still counts. Comparing the frames with a level that old would let
frames that flip between someone and nobody end and restart a disagreement at every flip.

A fault of the line, at odds or lost, is the exception to the count of good frames: while the line can't be read, no
frame can show the two agree, so good frames don't count toward clearing it. Once a check has shown it, it clears after
`GoodFramesToRecover` good frames in a row that agree with a line that reads, never on a good read alone. A failed read
starts that count again on the read itself, so even a single one that falls between two frames, with the line reading
again before the next, leaves the fault raised until the whole count of good frames has followed it. The first failed
read of a spell, at the start or after a read that worked, gives back `RadarLineUnreadable`, once for the spell, as the
heat sensor's line does.

A frame that sees nobody reads as nobody, not detected at 0, whatever detection distance it carries, since only a frame
that sees someone gives its distance.

Its numbers come from `PresenceLimits`: `StaleAge` and `CrossCheckBound`, each refused unless it is longer than one
`LinesPeriod`, and `RefusedRunToFault` and `GoodFramesToRecover`, each refused below one. The limits also hold the
radar's `NoOneDuration`, how long it keeps reporting someone after they leave, refused below nothing. After a person
leaves, the line and the frames may disagree for up to that long with nothing wrong, so a `CrossCheckBound` at or under
it is refused too. `PresenceLimits.Provisional` calls the radar silent after 2 s, about twenty reports missed, garbled
after 10 refused frames in a row, back after 10 good ones in a row, and at odds with its line after 8 s: the maker's
default no-one duration of 5 s, which it holds until the radar's own setting is read back, and 3 s more. The same 8 s is
how long its line may go unread, so the two faults of the line share one number. Those numbers stand until the bench
measures the radar. Like the heat sensor's, the watch holds one lock around each of its methods, none of which waits on
anything, and it is pure logic: it opens no port, reads no line and starts no loop, so it is tested on a fake clock
alone.

### 20. The radar's reader loop

Something has to read the radar's serial port, hand the frame reader its bytes and the watch what they held, and keep
doing so when the link drops. That is `RadarReaderLoop`, in `Presence/Radar/Loop/`. It reads through a port as small as
it needs, `IRadarSerialPort`, in `Presence/Hardware/`, whose one call, `OpenAsync`, gives a fresh link each time, an
`IRadarConnection`. A link has one call too, `ReadAsync`, which fills a buffer with the bytes that have come and says
how many, none meaning the far end closed it. The loop owns each link it opens: it closes it, by disposing it, and
never reads a link again once it has failed. The pretend radar port in
[Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md) fills the port in the tests, and the board's real serial port
fills it through `SerialRadarPort`, as section 23 tells.

The loop is given one stop token and reads until it is cancelled; no other token reaches it, so nothing but that stop
ends the reading. It opens a link and reads it into a buffer of 256 bytes, room for several 23-byte frames however
the port hands them over. Each link gets a fresh `RadarFrameReader`, so half a frame from a lost link is never joined
to the next one's bytes. After each read the loop gives the watch every report the bytes completed, in order, then the
frames refused since the last read, all stamped with one time from the clock. The refusals go after the frames, so one
in the same read breaks the run of good frames a recovery counts. A frame that passed every check proves the link, so
the next loss waits only the first delay again.

A link is lost when an open throws, a read throws, a read gives none, or the link brings no bytes for
`LinkSilenceBound`. That last one is for a link that is open but dead: a read on it may wait for ever and never throw.
Each link has one silence timer, started when it opens and started again by every read that brings bytes. When it runs
out, the link is closed on a thread of its own, as the stop closes it, which makes the waiting read fail. The loop then
closes the lost link, tells the watch with `ObserveLinkLost`, which gives back `RadarLinkLost` among its changes, and
sends each change to the journal, the loss's note carrying the failure behind it: none for a far-end close, and a
`TimeoutException` for a silence. A journal that throws is ignored, so the reading carries on. Then it waits on the
clock before it opens a fresh link. The wait is `ReopenBackoff`'s, retry with exponential backoff: `ReopenFirstDelay`
after a link that carried frames, then twice the last wait after each loss in a row, up to `ReopenMaxDelay`. The limits
refuse a first delay of nothing, since .NET's own `SerialPort.Close` docs advise waiting after closing a port before
opening it again because it may not close at once, and a longest delay shorter than the first. They refuse a silence
bound no longer than `StaleAge` too, so the radar's health already says `no_response` before a silent link is dropped;
the loss itself still changes no health. `PresenceLimits.Provisional` waits 0.5 s first, inside the stale age, so a
short drop can heal before the radar is called quiet, and at most 10 s, well inside a health refresh of 30 s. It drops
a link silent for 6 s, three stale ages.

The stop cancels the loop's token. A read that honours its token ends at once; and since a read may not, the stop also
closes the open link, on a thread of its own so a close that hangs never holds the stop up, which makes a waiting read
fail. Whoever comes first, the stop, the silence or the loop, closes the link, and it is closed once. Whatever ends a
link once the stop has come, the failure that close gives a read included, is the stop: the loop ends quietly, notes
nothing and tells the watch nothing. A stop during the wait between tries ends it without another open.

### 21. The presence sensor's driver

`PresenceSensorDriver`, in `Presence/`, is the presence sensor the device service sees, through the contract's
`IPresenceSensor`. It is made from the heat sensor's line, the radar's line, the radar's serial port, the limits, a
journal and a clock. Each line comes through a port of one call, `ISensorLine.Read`, in `Presence/Hardware/`, which
says whether the line is high now and throws when it can't be read, so a line that can't be read is never taken for
one that is low. The pretend lines in [Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md) fill it in the tests,
and the board's real pins fill it through `GpioLines`, as section 22 tells. Its radar reaches 5 metres, the farthest
Hi-Link declares the LD2410C senses.

Its start, `QualifyAsync`, starts its loops first and then waits for the first read of both lines, for
`HeatLineStaleAge` at most, which is 2 seconds. It never fails for one part: a radar whose port won't open, or a line
that can't be read or hangs, shows in that part's health, and the other part works on. A start whose caller has given up
still starts the loops and ends as a cancellation, since the health says only what was really read, and the stop ends
them. So sensors that were late at the start come back by themselves once they read well. A second start waits for
nothing, and a start after a stop starts nothing.

There are three loops. `LinesLoop`, in `Presence/`, reads each line on a loop and a thread of its own, so a read that
hangs holds up its own sensor alone, and somebody who walks past the other one is still noticed. Each loop reads its line
at once and then once every `LinesPeriod`, on a periodic timer of the driver's clock, into its part's watch, stamped
with the clock's monotonic time. A read that fails is caught: a heat sensor line that fails leaves the heat sensor
unknown, and a radar line that fails leaves the radar's line unknown, as section 19 says. Neither ends its loop.
The timer is made before the first read, so a slow one doesn't move the periods after it. The third loop is the radar's
reader loop of section 20. All three run on the driver's own stop token, never a caller's, so a caller that gives up never
stops the watching. Nothing reads a line while it holds the driver's lock, so a line that hangs never holds up a reading
or a health check.

Every change a watch gives back is noted once the watch is let go, and no loop ever waits for the journal. The driver
gives all three of them `PresenceNotes`, which only hands each note to a `NoteQueue`, the queue the head's notes go
through too, as section 30 tells. The queue gives the journal one note at a time, whichever loop it came from. So
somebody who walks past is still noticed while the journal hangs, and a journal that throws loses only that one note. The
note that a line couldn't be read, `HeatSensorLineUnreadable` or `RadarLineUnreadable`, carries the failure the read
threw as its `Failure`; every other note from the same read carries none.

A line whose every other read fails starts a new spell five times a second, which would fill the log. So its loop writes
that note at once, and then at most once in `UnreadableNoteGap`, 60 seconds unless the service's setting says otherwise,
for each line by itself: the heat sensor's note never holds back the radar's. At the shortest the setting allows, 10
seconds, that is six lines a minute. Only that note is held to a gap. A stuck line, a lockout, a recovery and every one
of the radar's own faults is written each time. This changes only what is written, since the watches still take in every
spell. A line that starts to fail for good within that gap of its last such note gets no new note from the loop.

A read, `ReadAsync`, answers both halves from memory at once: the radar's `RadarReading` from its watch, at no distance
when only its line says someone is there, and the heat sensor's from its own, a sighting still held included, as section
18 says. A health check, `CheckHealthAsync`,
answers the radar's health and then the heat sensor's, from their watches, at once. Both honour a token already
cancelled and do nothing for it, and the next call answers.

The service learns a part's health from a check every refresh, and also from a part's failure thrown by a call, which
marks the part down at once. So the first read after a part turns from ok to a fault throws that part's failure, a
`PartFailedException` with its reason, once, to whichever read comes first, however many come at once. Every read after
answers both halves again, and the service leaves out the faulted half by its health.

A `PartOnset` for each part keeps where it stands. The first time a read or a health check sees the part ok, its next
fault is one to throw. A check counts too, because the service trusts a part a check showed ok even when no read has run
since, so a part that turns faulty after that check is still thrown at the first read. A part that was faulty from the
start is never thrown, since no read or check saw it ok. Once a fault has been thrown, **only a health check that shows
the part ok lets the next one be thrown**, for both sensors. A read that finds it well again doesn't. A throw takes the
whole read with it, the working sensor's half too, so a heat sensor whose line fails every other read would otherwise
cost the radar one reading after another.

The heat sensor's line can fail one read and work at the next, before anybody asks. That is remembered: the next read
throws `no_response` for it once, though the line reads well again by then. A health check in between, which sees the
sensor ok, doesn't forget it, so it still reaches the service. A check that shows the sensor ok after the throw does put
every failure up to then behind it. A line that failed before the sensor was first seen ok isn't thrown. The radar's
line is judged by the radar's own rule in section 19, where one failed read is no fault.

A read looks at each watch's health without that counting as a health check showing the fault, so a thrown onset never
lets a fault clear before a check has shown it. When both parts turn faulty at once, the radar's is thrown first and the
heat sensor's at the next read.

The stop, `StopAsync`, marks the driver stopped, cancels its stop token and waits for all three loops, which closes the
radar's link as section 20 says. It walks away when the caller's token ends, as a cancellation, even from a link that
hangs on its close or a line that hangs on its read. The other loops have ended by then, and the hung one ends as soon as
its line answers, reading nothing more. A second stop does nothing more. The driver offers this stop through the
contract's `IStops`, so the device service's orderly stop ends its loops whether or not it qualified. Letting the driver
go, `DisposeAsync`, signals the same stop and waits for nothing.

### 22. The real lines, on the board's pins

On the board, each sensor's output line reaches one of the Pi's GPIO pins, and so do the two wires of the motors'
switch. `GpioLines`, in `Gpio/`, is the one owner of all these pins. It reaches them through `System.Device.Gpio`, .NET's
own library for a board's GPIO pins, and its `GpioController`. One `GpioLines` holds one controller, which everything on
its pins shares.

**A pin is given once.** Whoever wants one takes it by its BCM GPIO number, as an input or as an output. Only GPIO2 to 27
can be taken, which `UsablePins` holds, and a pin that is already given is refused, whichever way it was taken the first
time. Pins 0 and 1 are kept for a HAT's memory chip, and the others aren't on the header. Two sensors on one pin would each
read the other's, and a sensor on the heartbeat's pin would read the heartbeat. Taking a pin opens nothing.

A sensor's line comes from `TakeLine(pin)`, as a `GpioSensorLine`, whose `Read` asks the lines for that pin. `GpioLines`
fills a small port of its own for this, `ISensorLines`, in `Presence/Hardware/`: `TakeLine(pin)` and `Dispose()`, so
whatever builds the driver can hold the lines without naming the library. The pretend lines in
[Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md) fill the same port. The motors' two wires take their pins as they
are made, which section 32 tells.

An output is stricter. `TakeOutput(pin)` gives back the only way to set that pin's level, and there is no call that
writes a pin by its number. So nobody can tap a pin that was given to someone else. In `src/` only the heartbeat may
take an output, and only `GpioLines` may have a controller, which `PulseWritersTests` holds.

Nothing is made or opened until a pin is first used. The library picks the board's driver as its controller is made,
and that fails on a machine that isn't the board, so `Create` only says how to make the controller, and the first use
makes it. So the lines can be made on a laptop or in CI without a throw.

**Each pin opens in its own way.** A sensor's pin opens with the chip's own pull-up, so a cut wire reads high, which the
heat sensor's watch and the radar's then find. The wire that says whether the motors have power opens with the pull-down,
so a cut wire there reads as no power. The pull is set on every open, since the chip's pull can't be read back and a run
before may have left any. An output opens low: it is told its level before it is made an output, so it never jumps high.

A read or a write that fails throws, and nothing is ever taken for a value. A controller that can't be made throws and
stays unmade. An open that throws leaves the pin closed. The library opens a pin and then sets its mode, and a pin that
can't take its pull throws there, so a pin counts as open only once both are done, and a pin without its pull is
never read. In each case the next use tries again. The library's own exception passes through as it is, and the
loop of that line, which catches each read, notes it, as section 21 says.

Making the controller and opening a pin run under one lock, so two threads that come at once share one controller. The
read or the write itself runs outside it. **So a read that hangs on one pin never holds up the heartbeat on another.**

Disposing the lines refuses every new read and write from that moment, with an `ObjectDisposedException`, and asks nothing
of the pins for them. A read or a write that is still under way is waited for, since the controller must not go away under
it. Then each output that was opened is set low, since closing a pin leaves it at the level it had. A pin that was never
opened isn't touched. Last, the controller is disposed, even when that write failed, which closes every pin it opened and
disposes its own driver. `Dispose()` waits 2 seconds for all this at most, unless the one who makes the lines gives
another wait, as the device service does with `Retries:LongestPinRelease`; section 27 tells the same of a pulse. After
that the letting go stays in line, and it happens as soon as the call that hung comes back. A second dispose does nothing.

The presence sensor's driver never disposes a line it was given, since a line has no dispose of its own: the
lines are let go by whoever made them. Only this folder, and its mirror in the tests, names the library in code, and
only this project takes the package; `HardwareLibrariesTests`, in `Nagwag.Rules.Tests`, holds both.

### 23. The real serial port, to the radar

On the board, the radar's report frames come in on one of the Pi's serial ports, and `SerialRadarPort`, in
`Presence/Hardware/Serial/`, is what opens it. It reaches the port through `System.IO.Ports`, .NET's own library for
serial ports, and its `SerialPort`. It is made from the port's name, the board's UART device, and refuses a blank one
when it is made rather than at its first open. It holds nothing between opens: each `OpenAsync` makes a new
`SerialPort` at the radar's own wire, which the maker's serial protocol (LD2410C, V1.07) fixes at 256000 baud, eight
data bits, no parity, one stop bit and no flow control, opens it, and hands back a `SerialRadarConnection`, the link
that owns that port. So a port a failure left half-closed is never used again, as the reader loop of section 20
wants.

An open whose caller has already given up opens nothing and ends as a cancellation. An open that fails lets its port
go and hands the library's own exception on as it is, which the reader loop notes as a lost link before it tries
again. The library documents an open refused because access is denied or the port is already open, a setting it
can't take and a port in a bad state; on Linux the runtime turns any failure to open the device into an
`UnauthorizedAccessException`, with the system's own error inside it. Linux's runtime also opens the device for this
process alone, so a second open of the same port fails rather than sharing it. An open can't be stopped once it has
begun, so a stop that came during it closes the port it gave and ends as a cancellation too.

The link reads through the port's own stream, with the read's own token, and closing it disposes the port, once,
however often it is asked, since the reader's stop and its own close after a loss may both ask, on two threads. The
port's dispose flushes and closes its stream, and on Linux that ends the stream's own loop and fails a read still
waiting, which is how the stop of section 20 ends a read that hangs. On Linux the stream never gives a read of none
while its buffer has room: a read waits for bytes instead, so on the board a link is lost by a read that fails, never
by a far end that closed. Only this folder, and its mirror in the tests, names the library in code, and only this
project takes the package, which `HardwareLibrariesTests` holds as it does for the GPIO library.

### 24. The camera's still, one child at a time

The camera module takes its pictures through Raspberry Pi's still utility, and `ICameraHardware`, in
`Camera/Hardware/`, is everything the rest of the drivers may ask of it. Its main call, `CaptureStillAsync`, takes a
still as the contract's `PictureRequest` asks and hands back a `CameraStill`. That holds the JPEG's bytes and the
contract's `PictureReading`, what the camera says of its lens, its framing and its light. When the sensor said, it holds the moment the sensor's
first row was exposed too, in UTC, and whether that moment is proven, which only a camera that is kept open can say. A
request the port can't follow is refused with nothing started, and that is no failure of the module.

Two more calls are there for a camera that can be kept open, which section 35 tells of. `ProveAsync` takes one usual still
that shows whether the camera works, and `StopAsync` closes a camera that was kept open for good, so it opens for nobody
after. The still utility keeps nothing open, so here the first is a usual still like any other and the second does nothing.
Such a camera may also refuse a capture as busy, with the contract's `CameraBusyException`, which is no failure of the
module either.

A capture that fails throws a `CaptureFailedException`. It carries a `CameraCause`, a code for why it failed, with what
the utility said, which is for the device's own log alone, and it knows the health its cause gives the camera module. A
capture that can't start, ends badly, finds the camera held or can't be read gives a hardware fault; one whose program
can't be reaped gives `cannot_close`; a still that is invalid, too big or whose own time can't be right gives bad
readings; one out of time gives no response. A
time that can't be right, `TimeInvalid`, is the open camera's cause alone: the utility's own time never fails a still.

The port answers two questions besides. `HoldsAChild` says whether a program that couldn't be ended may still hold the
camera. `Lost` says why and when a camera that was kept open was lost, and the still utility, which keeps none open, always
says none. Both answer at once and start nothing, so a health check may ask them each time.

`RpicamCameraHardware`, in `Camera/Hardware/Rpicam/`, is the one adapter. For each still it starts one child, the
utility at its fixed path on the board, `/usr/bin/rpicam-still`. The path is never a setting, since a setting could
name any program, and the arguments go to the child one by one as data and never through a shell. They ask for no
preview, the still's size and quality, how far round to turn it, what the lens does, and the still on standard output,
with its metadata after it on the same output as text, one name and value a line
(`--metadata - --metadata-format txt`).

A camera can sit upside down in its housing, so `StillSettings` says how it sits, as a `CameraMounting`: `Upright`, the
default, or `UpsideDown`. Every still is told it, the proof's too, as `--rotation` with 0 or 180, the only two values
the utility takes. So the camera turns the picture itself, and nothing after it has to. It is a fact of the housing, so
no picture's request can ask for it. A value that is neither of the two is refused with an
`ArgumentOutOfRangeException` before any child starts.

What the lens does depends on the picture, and `StillArguments`, in `Camera/Hardware/Rpicam/Arguments/`, turns the
picture's request into words the utility knows. A usual picture settles for a moment and holds the lens at a position, by
default 0.33 dioptres, which is 3 metres; a blank setting holds it at the lens's own hyperfocal one. That settle is never
under half a second, held picture or not, since the lens moves only as the camera starts. A picture sent to a distance is
the same but for one thing: it names its own distance in place of the setting's. A picture that looks for focus names a
mode, a range, a speed and, when one was asked for, the part of the view to focus on. It holds no position, since the
search moves the lens. The search starts with the camera and ends with a settle of its own, 3 seconds, and the still is
taken then, found or not. A search may also be asked to keep the usual time, `KeepsTheUsualTime`: it then ends with the
usual settle and runs under the warm or the cold time, so it is never later or warmer than a held picture. The utility
also knows a search just before the still, `--autofocus-on-capture`, whose wait has no end, so that one is never asked
for.

Every child is told all of its settings, and the adapter remembers no request. So however a picture with a focus of its own
ended, the next usual one is asked for exactly as always.

A picture may also be asked for with a part of the view and a width, with more or less light and with sharper edges, within
the limits [the contract's doc](Nagwag.Devices.Contract.md) tells. The part goes to the utility as `--roi`, the size as
`--width` and `--height`, the light as `--ev` and the sharpness as `--sharpness`. A light or a sharpness that is the usual
one isn't named, so an ordinary picture's command stays exactly what it was. The device service's
`camera_capture_adjusted` is the tool that asks for all of this.

The utility refuses a picture with an odd width or height, and ends with an error, which would look like a broken camera.
So every size the contract gives is a multiple of 16, and `CameraStill:Width` and `CameraStill:Height` have to be even.
It also stretches the part it is given to the size it is given. So `--roi` names the part `WorkOutReading` says is shown,
which has the picture's own shape, never the part as the caller wrote it. The whole view gets a `--roi` too, at a width
its shape doesn't fit. The utility turns each share back into pixels as a small float and drops what is left of a pixel.
So each share is written half a pixel on, or it could show one pixel fewer than the picture has, and the answer would call
the picture enlarged.

A picture never comes lower than 64 pixels. The Pi's image chip makes no side shorter than that. Asked for less, it raises
it to 64 without a word, and the picture would come stretched.

Every picture with a framing of its own also names how the sensor is read, `--mode 4608:2592:10`, which is `SensorMode.Full`:
every pixel it has. Left to itself the utility chooses by the picture's size. It may then join the sensor's pixels in fours,
which leaves a part half its detail each way, or, for 1536 by 864, read only the middle of the view. Reading all of it is
slower, so such a picture may take longer than a usual one. It gets no more time for that: 7 seconds for a search, and the
warm or the cold time for any other. A search that names no window looks at the part asked for, since the utility would look at the
middle of the whole view, which may not be in the picture.

No picture comes larger than a usual one's 2304 by 1296, so all of them keep the settings' one cap on what a still may weigh.

Two things the utility would swallow without a word, so the adapter doesn't let them reach it. It takes a distance past the
lens's reach, so that, like a part, a light or a finish past its limit, is refused with an `ArgumentOutOfRangeException`
before any child starts, and never moved inside. That is the caller's mistake, so the module stays well.
And it reads a number only up to a comma, so every number is written with a dot, whatever language the machine speaks. A
zero with a minus sign is written as a plain 0 too, since an argument that starts with a minus could be taken for an
option.

The adapter's limits are `RpicamLimits`, and no setting reaches them: the heaviest still it will hold, what makes a
still whole, how much of the utility's errors it keeps, how long a killed child may take to go, how long the first photo
waits for a camera program that is still finishing, and the range each working number may be tuned in. `StillSettings`
holds those working numbers, and the adapter refuses settings outside the limits when it is made, naming the one it
refused. `LongestCapture` says how long a capture on a given timeout may take at most, the timeout and then the time a
killed child may take to go, so whoever waits for a still can set a deadline longer than that. `LongestFirstCapture`
says the same of the first one since our program started, which may have that wait before it. Both sets of numbers are
provisional until the bench measures the Camera Module 3.

One of those limits is a floor under each photo's time: 4 seconds more than the exposure's settle, or than the search for
focus. No setting goes under it, since a time too short would kill a healthy photo, and that kill may leave the camera
stuck. The slowest of 14 photos measured on the Eye took 4.1 seconds with a settle of 1, so the rest of it took 3.1. A
usual photo gets at least 5 seconds that way, and one that looks for focus 7, which is the time it has by default. With
the shortest settle, half a second, the floor is 4.5 seconds, though nobody has measured a photo that settles for so
little.

Before every photo, and before the camera is opened, the Eye looks whether a camera program is running already, whoever
started it. If one is, or if it can't look, it starts nothing. Two camera programs at once can leave the camera stuck, and
one can be there without our doing: somebody took a photo by hand, or our own program was killed and its camera program
runs on alone. `CameraPrograms`, in `Camera/Hardware/Rpicam/Running/`, reads the system's list and knows a camera program
by how its name starts, `rpicam-` or `libcamera-`. So a text file or a program that only has such a word somewhere in its
name holds nothing back, and neither does a camera program with a name of another kind, which isn't seen.

`VacancyCheck`, beside it, decides what a look means. The first look since our program started waits up to 5 seconds for
a camera program that is still finishing, and looks again every quarter of a second. Those seconds begin once the first
look is over, so the first and the last are always far enough apart to tell a stuck program from one that is finishing,
however slow the first look of a fresh program is. If a program is still there after that, the Eye starts nothing and the
camera is down. Five seconds is longer than the slowest healthy photo measured on the Eye, 4.1
seconds. Every later look answers at once. A first look that fails counts as "can't tell", and is repeated like one that
finds a program. What the last look says, counts, and every later look is asked once. A program is `held_elsewhere`, and
a look that failed is `start_failed`, with the failure underneath. In both cases nothing is started.

A program can also be stuck: it has let go of its memory, and still it can't end. Nothing gets rid of one but a restart
of the Pi. So each look reads the program's number, when it started, its memory and its threads. `ProgramWatch`, beside
the look, calls it stuck when every look for 5 seconds or more found the same number, the same start and no memory. Then
it is `unreapable` instead, which gives `cannot_close`. One look never says so, and nor does memory or a start that
couldn't be read. A program whose every thread has ended is over, and holds nothing back. The Eye ends no program that
it didn't start itself, a stuck one either.

What was seen goes along as a `SeenProgram`: the name, the number, and the memory in the first look and in the last. The
line it was started with is never read. The name is somebody else's words, so it is for the device's log alone.

The photo's own time begins after the look, so the wait takes nothing from it. A stop or a caller who leaves ends the wait
at once. A look can hang too, and nothing can call it off. Then its caller is let go at the device's own deadline, the
camera stays busy until the look comes back, and nothing is started even if it then finds none.

A capture reads the child's output and its errors apart from the wait for its end, so a full pipe never stalls the
child. Everything on the output, the still and its metadata together, is read up to the still's working cap, and as
soon as more comes the child is killed. The errors are drained to their end by `StderrTail`, in
`Camera/Hardware/Rpicam/Output/`, which keeps only the last part and counts the rest. All of it runs inside the
capture's time, which is longer until the first good still, since that one pays for loading the camera's stack. A still
that looks for focus has a time of its own, 7 seconds, since its search alone may take 3, unless it keeps the usual
time. By default a usual still has
7 seconds too, the first one and those after it alike. A child that runs past its time or its cap is killed and waited
for within the reap bound. Only one capture runs at a time, and a second is refused while it runs.

A photo that is called off isn't cut short. Its program runs on until it ends by itself or its own time limit is over,
and only then is it killed. Whoever called it off gets no picture from the driver, and hears so once the program is
gone. Until then the camera is busy. The reason is the camera itself: a kill while its program is still starting can
leave that program stuck in the kernel, and then only a restart of the Pi frees the camera. By default that takes at
most 9 seconds, the photo's 7 and the 2 a killed child may take to go, counted from when the photo began.

Reading a still can also fail in a way nobody foresaw. The child isn't killed at once then either, since it may still be
starting the camera. It runs on until it ends by itself or its own time is over, and only then is it killed. If even the
wait for its end fails, the rest of its time goes by first. The capture fails once the child is gone, as `ReadFailed`,
with the real failure underneath, so a child is never left running with nobody to end it. Until then the camera is busy,
by default for at most the same 9 seconds. The full 7 are likely, since nobody reads the photo any more and a child that
can't write it out doesn't end. If that child won't go, the cause is unreapable instead, with the same failure underneath.
A start that throws anything at all is a start failure.

So only one thing still ends a child before its time: a still past its cap. The child is writing its photo by then.

A photo that was called off can still go wrong before its program is gone. It may hang, end badly or pass its cap. Then
it is that failure, whenever its caller left, so a camera that is broken is never taken for a caller who gave up. A
whole photo that nobody waits for any more is still given by the port, since it says how warm the camera was. Whoever
takes the stills hands that number to the camera's heat first and only then ends the call as a cancellation, as part 36
tells. The photo has warmed the camera all the same, so the next one gets the warm time.

A child stopped at its time or its cap may have explained itself first, so what it had said by then goes with the
failure. Its errors end a moment after it does, so they are waited for, but only within what the ending left of the
reap bound. Errors that don't end by then are left out, and the failure goes on without them. Its output is waited for in
the same way, and for one line in it alone: how warm the camera was. A program can write its photo and that line and then
hang, and the camera is then as warm as it said. So every failed capture carries that number in `SensorCelsius` when the
child had written it, and none when it hadn't. `StillBytes`, beside `StderrTail`, reads the output, and gives what came
so far when the time runs out.

The killing is `ChildReaper`'s, in `Children/`. It starts the bound, kills the child and waits, and answers
whether the child was seen gone. Anything else, a kill or a wait that throws too, counts as not gone, since nobody saw
it go. Such a child is kept, and every capture fails as unreapable at once until it is gone, so no second child ever
meets the first on the camera. The adapter asks the reaper before each capture, and passes its answer on as the port's
`HoldsAChild`. A kept child that has ended by the time anyone asks is let go. When the system can't say whether it has
ended, it counts as still there, so the camera's health and its stop always get an answer.

A single still can't be asked to end, so it is killed at once when its time or its cap is over. The reaper also knows a
gentler way, for a program that can be asked. It writes `x` and a line end to that program's input, once, and gives it 3
seconds to end by itself. Only then does it kill it, and the 2 seconds to be seen gone count from that kill, so an
ending takes 5 seconds at the worst. An input that is broken, or that never takes the words, counts as asked, since the
program behind it may be healthy. It stays open until the program has gone or is given up on for good. The camera kept
open is the one that can be asked.

What comes back is judged last. A failing exit code is a held camera when the utility's words say it failed to
acquire the camera, and an exit failure otherwise. An exit of zero proves nothing until the still itself is checked.
`StillOutput`, beside `StderrTail`, first finds where the picture ends. A JPEG ends with its own marker, `FF D9`, but
so does the small thumbnail that sits inside its header. A picture cut off after its thumbnail would then still seem
to end well. The header states its own length, so `StillOutput` skips the header by that length and only then looks
for the last end marker. The metadata after the picture is plain ASCII, which never holds the byte `FF`, so it never
hides that marker.

Output with no end marker after its header is no picture, and the cause is an invalid JPEG. That is what a still cut
off inside its header, right after its thumbnail or in its main picture gives, though the utility exited with zero.
Otherwise only the JPEG part is checked: it must be at least the smallest still's length and start and end as a JPEG
does, or the cause is an invalid JPEG too. The check doesn't decode the picture, so bytes lost from the middle of one
that still has its end aren't seen.

`StillMetadata`, in the same folder, reads eight lines of the text after it for a still. `FrameWallClock=` is when the
picture was taken, a whole number of nanoseconds since 1970, read into a time at offset zero. `LensPosition=` is where
the lens was, in dioptres. `AfState=` is what the focus was doing, and `FocusFoM=` is the camera's own score of it, a
whole number. `SensorTemperature=` is how warm the camera's own chip was, in °C. `ExposureTime=` is how long the picture
was exposed, in whole microseconds, and `AnalogueGain=` how many times the sensor raised its signal.

`ScalerCrop=` is the part of the sensor the picture shows, such as `(3034, 1695)/460x259`: left and top, then width and
height, in the sensor's own pixels. `CropReading` turns it into shares of the view and the part's real pixels. The whole view
is printed as `(16, 24)/4608x2592`, since the sensor has a border the view leaves off, so 16 and 24 come off first. A crop
written in any other way, or one that reaches outside the view, isn't known, and never worked out from what was asked. The
text doesn't name the picture's own size, so `StillOutput` reads that from the JPEG, whose frame part states it.

One strict rule holds for all eight: a value counts only when its line is there exactly once and has its line end. The
utility ends every line, so a good picture loses nothing. Without that rule a text cut off in the middle of 12.5 would
read as 1, and a line that comes twice would leave a guess which one is right. After the rule each number is read just as
the utility writes it, digits and at most one dot. A line that is missing, empty, signed, spaced, `nan`, or written with a
comma or an exponent leaves its own value not said, and the others stay. So does one that holds a zero byte: .NET passes over
those at the end of a number, and a 46 whose end was wiped out would read as 4. Text that isn't ASCII isn't the utility's, so
then nothing is said. The still comes back whatever the text says. A distance nearer than a caller may ask for is kept, since a
search is the camera's own. A temperature no such chip can have isn't: only 1 to 127 °C counts, because the camera prints
-20 of a chip that is far too hot. 80 is the most it prints, so 80 means 80 or more.

The focus state means nothing without the question. The utility prints a 0 after every picture whose lens was held, and
would print the same after a search that never began. So the state is read beside the focus the picture was asked for with:

| `AfState` | After a search | After a held lens, or one sent to a distance |
|---|---|---|
| 0, not searching | not said | held |
| 1, still searching | not found | not said |
| 2, in focus | found | not said |
| 3, ended without focus | not found | not said |
| anything else | not said | not said |

It all reads with plain string methods, never a regular expression.

The child itself sits behind `ICameraChild`, and `ProcessCameraChild` is its only real implementation, a thin wrapper
over a process, with an input of ours only for a program that can be asked to end. It starts the child in a session of
its own (`StartDetached`). Ctrl+C and a closed window reach every program in the terminal's own session, and they would
otherwise end the camera's program too, in the middle of the very photo the stop is waiting for.

That session also means nobody ends the program when the service itself dies. A still ends by its own time, but a camera
that is kept open would run on. So a program that can be asked to end is started with `KillOnParentExit` as well, and
[Linux then kills it with the service](https://learn.microsoft.com/dotnet/api/system.diagnostics.processstartinfo.killonparentexit),
also when that one is killed or crashes. A still never is, so it isn't cut off in the middle. A service that hangs but
still lives ends nothing, and no guard of ours covers that yet.

Since the child sits behind that interface, every rule above is tested on a double, among them a child no kill ends and
an output that stays open after its child has gone. Only this folder, and its two mirrors in the tests, writes the
utilities' name, `rpicam-`, in a string, which `GuardedStringsTests`, in `Nagwag.Rules.Tests`, holds.

### 25. The camera's driver, over its port

`CameraDriver`, in `Camera/`, is the camera the rest of the device sees: it keeps the contract's `ICamera`, as the
pretend camera does, and proves itself at the start through `IQualifies`. It is written once over `ICameraHardware`,
so the pretend camera hardware and the still utility on the board run the same driver. What it holds about the module,
whether it qualified or stopped, the stills in flight, the last failure and when it came, and whether the sensor's
time was last seen, lives in `CameraModuleState`, beside it, under one lock, and the driver keeps the flow. Whether a
child is still held and whether an open camera was lost are the port's to know, so the driver asks the port each time,
before it takes that lock.

Nothing is let in before the module has proved itself. Its qualification starts the watch over the camera's heat, which
part 36 tells of. It does so before anything else, even for a caller who has already given up, since no trial comes
without that watch. If that can't start, no photo is taken at all, not this one either. The module is down for
`heat_unread` until the device starts again, and the rest of the device starts as ever. With the watch going the driver
waits for its first round to end, 2 seconds at most, so the photo goes by how warm the Pi is. Beside a Pi that is too hot
it takes none. Otherwise it takes one still through the port's `ProveAsync` and lets it go. A caller who gives up, or a
stop, ends that wait at once, and then no photo is taken.

Only a proof that comes in time lets a capture in: a qualification whose caller gave up first takes no still, and one
called off while its still is taken ends as a cancellation, however good the still was, and with the still utility only
once that still's program is gone. A still that came back before the call-off is the proof, there and then. The driver
keeps it in one step, lets the still go, and only after that notes it for the log. So a log that hangs can't undo a
proof, and it holds up neither a caller nor, for more than a second, a stop. Until the module is proved a capture and a
scene read are refused as the camera module's fault, with no response as the reason, and take no still. A qualification
whose still fails names the module for the reason its cause gives, and the module stays down for that reason, refusing
every capture without a still.

That start isn't the camera's last chance, since nobody restarts an Eye that hangs outside. From the moment a start's
still has ended, however it ended, a camera that hasn't proved itself owes a trial, and it owes one until a still has come
back. So a camera whose first still failed is tried again after 30 seconds, for as long as it is broken, and the first
still that works brings it back. That a camera couldn't be closed is kept as the start is refused, so it comes back though
it was seen off before anybody asked how it is. A camera that was too hot at its start took no still at all, so that is no
failure, and part 36 tells how it comes back. Only a start whose watch couldn't begin stays down until the device starts
again, because nobody would see how warm its trials make it. For that the driver asks whether the watch has gone round
once, so a start that hangs before that lets no trial in either.

A start can also be given up on before its still, late or broken, while it still waits for the watch. Then no still has
ended, but the service tells the driver through `KeepTimeout`, and that is kept as a failure like any other. So the
camera owes a trial all the same, and takes it once the first round has ended, never before.

Once it has qualified, a capture reads the clock, takes one still and reads the clock again, and hands the still back
as the contract's `CameraFrame`, which keeps its own copy of the bytes, with what the port said of the lens for that still.
The picture is stamped with the sensor's own time when the port gave one that falls between those two readings, both ends
counted. Otherwise it is stamped with the reading before, the earliest the exposure could have been. The reading after is
always late, by the encode, the write and the exit, and an early stamp errs the safe way: movement after the picture
counts as a new event, never as one the picture covered. A sensor time that goes missing is noted once, and noted again
only after a good one has come; one outside the call is noted every time, with the time it gave, so a wrong unit or a
clock that jumped shows in the log. A caller who gave up while the still was taken gets no picture, even when the port
gave the still, and nothing is noted of its time.

A still whose time is proven is stamped with that time, and the two readings aren't asked. The board's clock may be
corrected while a caller waits, and then the readings stand on either side of that jump. A proven time was worked out
after it, so it is right though it falls outside them.

Before its port hears anything, the driver holds the request to its own `Limits`, the Eye's own from the contract, a lens
sent no nearer than 10 dioptres. One past them is refused with an `ArgumentOutOfRangeException` naming `request`, and the
module stays well. The still utility is no guard: it took a lens position of 10.1 without a word. So both of ours refuse
it, each by limits of its own. The driver does whatever port it runs over, the pretend one too, which takes any distance.
The adapter does again before it starts the utility, so the utility is never asked for one, whoever calls the adapter.
A module that is down is asked about first, so a picture then fails for the module's own reason, whatever it asked for.

A request within the limits goes to the port as the caller gave it, the very same one. The stills the driver takes for
itself, at its qualification and for a trial, are always asked for as `PictureRequest.Usual`. So what a caller asked of
one picture never reaches any of them.

A failure the port names reaches the caller as the camera module's `PartFailedException`, for the reason its cause
gives, with what the utility said as the detail for the device's own log. Then the module is held down, as a circuit
breaker opens. Its health says that reason, and a capture or a scene read is refused at once for it, starting no still.
That lasts until a still has come back, however long it takes. Time alone never makes the module ok, since a camera
that rested is not a camera that works.

A picture that misses the device's deadline is a failure too. The driver can't see that by itself, since
its token ends just as it does for a caller who left. So the device tells it, through `KeepTimeout`, and the module is
held down as no response. A failure held already keeps its own reason, which says more. The deadline calls the still
off, so one that comes back whole after it proves nothing, and only a trial clears the failure. Told of a call for the
head alone, the driver changes nothing.

A camera that is kept open can be lost while nobody asks for a picture (section 35), and that is a failure too, with no
still to tell of it. The port's `Lost` tells the driver. The very next health check gives the loss's reason, and a capture
or a scene read is refused for it before it reaches the port. So nobody who goes on asking can put the trial off. A failure
the driver holds itself is told first, since a trial that failed after the loss knows the newest reason.

The way back is a trial: one still, taken through the port's `ProveAsync` only to see whether the camera works, whose
picture nobody is given. The driver offers it through the contract's `IProvesAgain`. `IsTrialDue` says whether one may be
taken now, and `TakeTrialAsync` takes it and answers whether its photo came back. It answers no when it took none, since
none was due, another program has the camera or it is too warm. A trial is due `FailureHoldOff` after the camera was last
in use, 30 s on the monotonic clock, provisional until the bench measures it. It is never under 10 s, because the
sensor's kernel driver sets the sensor up afresh only once it has been unused for 5. The rest counts from the end of the
last still, or from when a lost camera's program was gone if that came later, and it is the same after every failure.
While a still is in flight no trial is due.

A trial that comes back clears the failure and is noted as the module proving itself again. After a loss the driver takes
the loss over as its own failure when the trial begins, since the port forgets it at the first good picture. So the module
stays down until the trial itself has come back.

Another program at the camera is no fault of the camera, so its health then says `in_use`, right after `cannot_close` and
before the stop and the heat. Every trial begins with a look at the machine's programs, through the port's
`FindAnotherProgram`. If one is there the trial ends well with no photo, and the next look comes 30 s later. The newest
look decides the reason, so a program that gets stuck turns `in_use` into `cannot_close`. Once a look finds nobody, that
same trial takes its photo. The look comes before the heat is asked, so a program is seen to go even while the heat
allows no photo, and only the photo waits. A list that can't be read starts nothing either, and leaves the reason as it
was.

A start that met another program owes these trials as any other start does that didn't prove the camera. So the camera
comes back without a restart, also when the photo after that program has gone fails first. `AnotherProgramSearch`, in
`Camera/Searching/`, does the looking, and a look counts only when no program of the camera's own ran meanwhile, since
that one is on the same list.

A trial that fails holds the module down for its own reason. One called off leaves the module as it was, and only the
rest starts again. Asked for when none is due, a trial takes no still and ends well. The driver never starts one by
itself, and a health check never takes a still. Whoever holds the driver picks the moment, as
[the device service](Nagwag.Devices.Service.md) does. A capture its caller called off is no failure, so it leaves the
module ok and owes no trial.

A scene read answers `Unknown`, and takes no still for it. No way of judging this camera's frames has been measured, so a
still would only warm the camera, and the driver never guesses a light level. That holds for a busy camera too, since the
read asks nothing of it. A module already known to be down fails the read as it fails a capture, and a read that is the
first to ask after a lost camera notes that loss. But a read can't find out that a camera of single stills broke since
its last photo: the next photo does, and until then the health says ok.

This camera has no motors, so it is a camera of the fixed kind, as
[the contract's doc](Nagwag.Devices.Contract.md) tells. Its reach is home alone on both axes and it always faces home. It
answers for its module and for no head, before qualification and after it. Every aim, even one at home, is refused with a
`NotSupportedException`, which is no part's fault, so the driver never says that something turned. An aim whose caller
already gave up ends as a cancellation. A health check answers from what the driver holds, at once, and never takes a
still.

The stop refuses every still from then on, calls off any still in flight and waits, until the stop's own deadline,
for the child behind it to be gone. That child has as long as any other photo that is called off. A stop that sees
every child gone ends well. It asks the port whether a child is held only once every still has ended, since the last of
them may be the one that leaves a child behind. When it does hold one, or the deadline comes first, the child may still
hold the camera. So the stop fails as a camera module that can't be closed, the module's health says so from then on,
and a note says that the child outlived the stop. A held child fails the stop without waiting for the deadline, and one
that has gone by itself by then leaves nothing to fail.

A stop with no still in flight and no camera kept open has nothing to wait for but its last notes, as told below, and so
has a second stop, which closes nothing more and never fails again. After a stop, a capture and a scene read are refused
as the module locked out by the stop, and the module's health says that too, whatever failure came before it. A trial
under way is called off like any other still, and no trial is due after a stop. The driver offers this stop through the
contract's `IStops`, as the presence sensor's does, so the device service's orderly stop takes it whether or
not the module qualified.

After the stills the stop asks the port to close the camera, and waits for that until the same deadline. It asks even when
the stills used the deadline up, so a camera that was kept open is told to end though the stop itself fails by then. A
closing that can't see its program gone fails the stop as a child left behind does.

The watch over the heat is ended last, however the closing went, since a camera that still runs still warms up. So the
rounds go on while the stop waits, and none begins once it is over. A round that is under way gets 2 seconds to end, and
those come on top of the stop's own deadline, which the watch doesn't look at. The program may end right after the stop,
and what was noted in it, a camera that stays on say, is what a person needs to read. So before a stop ends or fails, it
waits for its journal to have written every note, for a second at most and never past its caller's deadline.

A stop that ran out of time has none left for that. It fails at once, and its own last note, that a child outlived the
stop, may still be unwritten when the program ends. The service then says it in a line of its own: "The stop of the
driver for camera_module didn't finish, so its own work may still be running", with the reason after it.

A capture can also end with its child unreaped and no stop in sight. Its child may still hold the camera, so while the
port says it holds one the module is down for `cannot_close`, however long ago the still failed. The health check
asks the port itself, so it says so the first time anyone asks. A capture and a scene read are refused for the same
reason before they reach the port, so a refusal writes no new note.

A held child counts as the camera in use. So while it is held no trial is due, and each time the driver is asked for
anything, the 30 s start again. That the child is gone is not enough. The camera must be seen switched off after it, as
part 36 tells, and until then every question still starts that rest again. The module stays down for the same reason until
a trial after the rest has come back.

The driver logs nothing itself and holds no message text. It sends what it finds to the `ICameraJournal` it was given,
in `Camera/Notes/`, as a `CameraNote`: the part, a `CameraFinding`, and for a failed still or a lost camera the port's
own failure, for a round of the heat's watch that broke what broke it, for an opening its times, or for a sensor time
outside the call that time. There are eleven findings: an opening, a still that failed, another program at the camera,
an open camera that was lost, a camera that stays on though its program is gone, the one photo of a camera that has
cooled down, the module proved again, a round of the watch that broke, a child that outlived the stop, a sensor time
missing and a sensor time outside the call. Another program is noted once, and once more when it is found to be stuck. A
round that broke, or that couldn't read who is at the camera, is noted once too, until one has ended well. `CameraNotes`
keeps what was told already.

A camera that stays broken is tried every 30 seconds, so a line for each failed still would fill the log. So each cause is
noted once, until a still has come back, and after that the same cause is news again. A cause that wasn't noted yet is
noted at once, whatever came before it, and a camera that can't be closed is one of them. A trial whose look can't read
who is at the camera is noted once too, until a look could. Two failures of one cause are one note, even when the camera's
program said something else each time, and the note keeps what it said first.

**Nothing but the stop, for that one second, ever waits for the journal.** A round of the heat's watch, a photo, a
trial or a health check hands its note over and goes on. `CameraNotes` decides whether it is news and gives it to a
`NoteQueue`, the same queue that takes the head's notes, as section 30 tells: one note at a time, in order, sixteen
waiting at most, and a seventeenth is lost. A trouble whose note was lost that way counts as told and isn't noted again
while it lasts, but the module's health still says it. A journal that throws loses that one note and is handed the next.
Each note goes out after the state's lock is let go. On a failed still the failure is kept first, then noted, then
thrown. No aim writes a note.

A loss is noted once, by the first caller who waited for it, or else by whatever the driver is asked first after it: a health
check, a picture, a look at the light, a trial or the stop. The health check comes round by itself, so a loss is written
down even when nobody wants a picture. A trial notes the loss before it mends anything, so the log never says that a camera
came back without saying first that it was gone. Only `IsTrialDue` notes nothing, since a question whether
something may be done shouldn't write.

Callers who waited when the camera was lost all hear of that one loss, so they add no failed still to it. The driver knows
it by the failure itself, the very same object as in the loss. A trial that then fails has a failure of its own, and that is
noted as a failed still. The last loss noted is kept whole and never cleared. Two losses that ended at the same moment are
still two, and one that the port tells of twice is one.

### 26. The angle chip, one wire at a time

Each of the two motors that will turn the head has a wire of its own that says where it stands, by its voltage. The Pi
can't read a voltage, so a small chip does it: the ADS1115, with four inputs, on the board's I2C bus, two wires that
several parts can share. `Ads1115`, in `Adc/I2c/`, is what talks to it. It reaches the bus through `System.Device.I2c`,
which comes in the same package as the GPIO library. `Ads1115.Create(busId, address)` makes it from two numbers, so
whatever builds it never names the library, and `Input(channel)` gives one of its four inputs as an `IVoltageInput`, a
wire that can be read. An input the chip doesn't have is refused.

One read is one conversation with the chip, in [the maker's own bytes](https://www.ti.com/lit/ds/symlink/ads1115.pdf).
We write its setup: which input, a range of 4.096 V each way, and one conversion before it rests again. One conversion
takes about 1.3 ms at its slowest, so we wait 2 ms, since a sleep counts in whole milliseconds. Then we ask whether it
is done, three times at most. Each answer also carries the setup the chip has now, and we check that its input, its range
and its mode are still the ones we gave. A chip that lost its power for a moment goes back to a setup of its own, and
its answer would then be about another wire. Only then do we read the answer, in steps of 0.000125 V. And then we look at
the setup once more. A chip that lost its power just before it gave its answer has cleared it, and that would read as a
good 0 V, which can be a real angle. We can't refuse 0 V itself, since a grounded wire really reads it, so it is the
setup that tells.

**An answer counts only if the chip was seen to finish the conversion before it.** While the chip converts, a new start
does nothing, and the maker's sheet doesn't say whose wire the answer is of. The old conversion's could then pass for the
next wire's, one motor's angle for the other's. That can happen after a write that failed though the chip took it, after
a look that failed, and after three looks that all found it busy. We can't tell afterwards what the chip is doing, so we
don't guess and we don't trust a wait. The next read converts its own wire twice, sees both end, and uses only the
second answer. The read after that is an ordinary one again. By our sums an ordinary read takes about 4 ms and one after
a failure about 7, which the bench has still to measure.

Whatever the chip can't answer for is a failure, never a number. A bus that fails passes its own `IOException` on. A
chip that is never done, a setup that isn't ours, and the first and the last code, where the chip only says that the
wire is past its range, are an `IOException` too. Everything between those two codes comes back as volts, even volts no
motor gives, because what they mean is for whoever asked. The next read always tries again.

The chip can do one conversion at a time, and several readers will share it. So there is a gate, and one read goes
through it at a time. The conversion runs on a thread of its own, and whoever asked has its own thread back at once,
with a read to wait for. A transfer on the bus can't be stopped halfway, so a bus that hangs keeps the gate shut until
the transfer really ends, even when its caller has long given up. A read still waiting at the gate leaves the queue as
soon as its caller gives up, and never reaches the chip. How long a caller waits isn't the chip's to say:
`BoundedVoltageInput`, wrapped round an input, ends each read at its owner's deadline.

The bus is opened by the first read, not when the chip is made, and one opening serves all four inputs. The library
opens the bus's file as it makes its device, and that fails on a board that can't reach it. So a bus that can't be
opened fails that one read, the next read tries again, and the program that holds the chip never stops for it. Letting
the chip go closes the bus. While a conversion hangs it returns at once and closes nothing, since a conversation is
still going on over that bus, and that bus then stays open until the program ends or the chip is let go again. A read
after that is refused with an `ObjectDisposedException`, and so is one that was still waiting at the gate. Only this
folder, and its mirror in the tests, names the library in code, which `HardwareLibrariesTests` holds.

### 27. A motor's pulse, and the stop that is read back

A motor stands where its pulse tells it to. It gets one 50 times a second, and how long each one lasts, from 500 to
2,500 µs, says the angle. `IPulseOutput`, in `Motors/Hardware/`, is that pulse as a port, with two calls:
`SendPulse(width)` sends this pulse from now on, and `StopPulse()` ends it, after which the motor is limp. No other type
here has a member of either name, so a test can find every call of them by name. `PwmPulseOutput`, in
`Motors/Hardware/Pwm/`, fills it. `PwmPulseOutput.Create(chip, channel)` makes it from two numbers, so whatever builds
it never names the library, and making it touches nothing on the board.

The Pi has a chip of its own for such pulses, and Linux shows it as a folder of small files under `/sys/class/pwm`.
Writing a channel's number to `export` makes the kernel put a folder there for it, with a `period`, a `duty_cycle` and
an `enable` file, as [the kernel's page](https://docs.kernel.org/driver-api/pwm.html) tells. The kernel keeps the pulse
going by itself. **So a pulse outlives the program that started it:** after a kill, `enable` keeps its last value, and
the motor goes on being told to stand where the dead program left it.

That is why the stop is ours and not the library's. `System.Device.Pwm`, from the same package as the GPIO library, has
a stop, but nobody reads it back, and it needs a channel made first. Making a channel writes its period and its duty at
once, so a pulse that is still running would jump. `StopPulse()` makes no channel. It reads `enable`. Off is done. On
means we write 0 and read it again, and anything but off is an `IOException`. With nothing running it succeeds, so a start
can always ask for it first. What it reads is the kernel's last order. The Pi's chip has no way to say what its pin does.

`IPwmEnable` is that one file as a small port, and `SysfsPwmEnable` fills it. It exports the channel only when its folder
isn't there, since the kernel refuses to do it twice and a dead program's is still there. The files become ours to write
a moment after the export, by a rule of the board's, so it looks every 10 ms until all three can be written, and gives up
after a second with a `TimeoutException`. The next call looks again. A chip the board doesn't have fails at once.

The first `SendPulse` makes the library's channel, already at the pulse it was asked for, and then starts it. Just
before that it stops whatever is running and reads it back, by the same steps as `StopPulse()`, so an old pulse can never
jump to a new one, whoever calls first. Later ones set the duty and then start, in that order, so after a stop the motor
never sees its old pulse again. No angle is a default anywhere here: nothing moves until someone asks for a pulse.

Letting it go stops the pulse it set and gives the channel back to the kernel, which takes its folder away. When it never
set one there is no channel to give back, so the folder stays as it is, and the next start finds it. No pulse starts after
that, but a stop still works, because a pulse left on is the one thing nobody else would end. A pulse being
set and a letting go take turns, under one lock.

Letting go is two more writes to the kernel, and either could hang, or wait behind a pulse that hangs. So it runs on a
thread of its own, and `Dispose()` waits for it 2 seconds at most, or one stuck call would keep the program from ever
ending. That wait is `BoundedRelease`, in `Stopping/`, and the board's pins are let go by the same one, whose wait alone
the device service can set longer. When it gives up,
the letting go stays in line, and the pulse stops as soon as the kernel answers. If the program ends first, the pin stays
as the kernel last had it. A letting go that fails in time gives the kernel's own failure.

A call that throws leaves the pulse unknown, and what to do then is the head's driver's to say. Only this folder,
and its mirror in the tests, names the library or writes the kernel's path, which `HardwareLibrariesTests` and
`GuardedStringsTests` hold.

### 28. What the head's driver thinks with

Three parts of the head's driver touch no hardware. Each answers one question from what it is told, so each can be
tested on its own. How the driver uses them is in parts 29 and 30.

The first question is whether the head stands still, and where. `SteadyRun`, in `Motors/Loop/`, is told each pass's
reading, pan and tilt together. The head is steady once its readings have agreed for 0.2 s, at least three of them, with
the lowest and the highest no more than 1 degree apart on either axis. Time alone isn't enough, since two readings a
second apart say nothing of what happened between them. Looking only at the step from one reading to the next isn't
enough either, since a head that creeps takes only small steps. A reading outside the band begins a new run. So does one
that comes more than 0.25 s after the one before it, `LongestEdgeGap`, since nobody saw what the head did in between, and
a head that had settled is then no longer settled. And so does being told to start again, which is for a reading that was
refused or a pulse that changed.

The head has settled at the last reading of the run, taken once, as the run becomes steady. That is where the motors
are now. Later readings inside the band don't move it, or a head resting at 7.5 degrees would flicker between an aim of
7 and one of 8. As an aim it is rounded to whole degrees, a half going away from home.

`SteadyRun` also keeps the clock that says how long the head has not been steady. It starts again whenever the head is
steady, and it is overdue once a whole second has passed. And it remembers the last two readings, even when the run
starts again, for the next question.

The second question is whether a motor may be held where it was last read. The angle chip's bus has no checksum, so one
wrong reading can pass as an angle, and a pulse set from it would swing the head there. `ReadingFit` judges a reading by
the one before it. A motor turns from its last reading towards its pulse, so a good reading lies between those two, give
or take 6 degrees. In a turn two good readings may lie far apart, so being close to the last one isn't what counts. Say
the last reading was 10 degrees and the pulse stands for 30. Then 4, 10 and 25 fit, and 3.9 doesn't.

A reading must also lie in its own axis's reach, or at most 1 degree past it. The turning end meets its post at 40.25
degrees, by [the housing's drawing](../../hardware/eye/housing.md), and a hold there would press on it with too small an
error to count as a stall. That degree is counted from the reach, which never moves, and not from the last reading. A
motor that settles 3 degrees past every pulse would else go 3 degrees further with each hold, and a few in a row would
walk it out to the post.

One thing it can't see. A wrong reading that fits still passes, so the head may turn on to it, but it is never held more
than 1 degree past its reach.

The third question is whether the head may turn at all. `HeadState`, in `Motors/`, holds what the driver knows, under
one short lock: where the head last settled, what each motor's pulse does, when the loop was last through its angle
reads, and every reason against a turn. A pulse is unknown until a call to its motor returns, since a program that died
may have left it running, and unknown again after a call that throws. That failed call is a fault only a new driver
clears, even when a later stop works.

Its health is the first reason in a fixed order. **What only a new start ends comes before what can end by itself**, so
health never sounds milder than it is. A driver that was stopped, or whose motors stalled too often, says
`protection_lockout` first. Then comes a failed call to a motor, or a switch in the motors' supply that failed,
`hardware_fault`. Only then comes what can mend: a lost position, `position_lost`, then a motor that is too warm,
`overheated`, and then a probe that gives no temperature, as `no_response` or `bad_readings`. Last comes a head that has
never settled, as `no_response`: a fault found on the way there says more. Settling again ends a lost position and nothing
else, and a motor that reads cool again ends its own warmth or silent probe and nothing else, so it never ends a lockout.

A health check answers two parts at one moment, the head's position and the motors' supply. The supply is `ok` once the
switch has passed its check at the start, and for as long as the loop still looks. Before that, and when the loop stands
still, it says `no_response`, and a stopped driver says `protection_lockout`. It says `hardware_fault` when the switch fails
its check, no longer closes or opens in its time afterwards, or has a wire that can't be used, which part 32 tells about.
That fault comes first, also once the driver is stopped.

Health gives the first reason, and says a lost position beside it when a worse one would hide it. A refused aim says the
same two. That isn't enough for every question. A motor that already has a pulse may still be held where it stands when the
head is locked out, so for a hold the driver asks `HeadState` something shorter, whether it may hold at all. It may not in
three cases: the head is stopped, its position is lost, or a motor's pulse is unknown.

Whether the position is lost is a question of its own too, `IsPositionLost`, since health may name something worse first. Say
one motor's stalls locked the head out, the other still holds it, and then nobody knows where it stands. Health's first
reason stays `protection_lockout`, and that alone would leave the motor its pulse. So the loop never lets go by health's
first reason. It asks whether the position is lost, whatever else is held. A head that is being stopped says so too, so both
its motors are let go before any other edge. Only its turn's caller hears something else: the stop, once the loop has ended.

A loop that hasn't come through its angle reads for longer than a second counts as a lost position too. By then the switch
in the motors' supply has opened by itself, which part 32 tells about, so the motors have no power. The next read doesn't
end the lost position. Only a steady run does.

### 29. The head's driver knows where the head stands

`HeadDriver`, in `Motors/`, is the mount that carries the camera, the contract's `IAimMount`, over two motors, their two
angle wires and the probe on each motor's case. Everything it does rests on knowing where the head stands, so that comes
first, with how it comes up and goes down with both motors let go, whatever hangs under it. How it turns the head is part
30, how it knows that its motors are cool is part 31, and how it keeps their power on is part 32.

The motors it is written for are two DFRobot SER0047s, small metal servos of the 9 g size. An ordinary servo goes where its
pulse says and tells nobody whether it got there. This one has a fourth wire that says its angle, from 0 to 3.3 V, and the
driver rests on that wire. [The data sheets' page][ds-m] has the maker's numbers, and [the motor kit][kit] how they are
wired. **So far this driver has run on pretend motors only.** No SER0047 has had a pulse from it.

Whoever makes the driver hands it a `MotorPorts` for each motor: its pulse, its angle wire and its probe, kept together.
The pan's parts and the tilt's are of the same types, so handing them over one by one could mix them up unseen, and with
the two probes swapped the driver would watch the wrong motor's heat. The two motors as a whole can still be swapped, so
whoever makes the driver names them, `pan:` and `tilt:`.

One loop does the work, `HeadLoop`, in `Motors/Loop/`, and **a motor is only ever told anything on that loop's
thread.** Only the probes are read beside it, and the notes written beside it, and it waits for neither. Every pulse and
every stop goes through one type there, `HeadPulses`. The loop's first act is to stop both motors, before it reads or asks
anything else, since a dead program may have left a pulse on, and the head would turn to it the moment it had power. It
asks even when nothing seems to run, because only a stop that came back says a pulse is off. Then it makes a pass every
50 ms. A pass first looks whether the motors have their power. Then it reads the pan's angle and the tilt's, each within
80 ms, and goes on when one can't be read. The last thing the loop tells the motors is to stop once more, whatever the
state says, even when something nobody foresaw breaks it.

**An angle only counts while its motor has power.** The wire comes from inside the motor, so with the power gone it says
something that looks like an angle and isn't. A pass's readings count once the switch in the motors' supply has passed its
check, which part 32 tells, and 0.2 s, `SupplySettleTime`, have gone by since the pass that first saw the power began. Until
then they are read and thrown away: they find no lost position, they lose none, and no time to get steady runs. What happens
when the power goes later on is in part 32.

Each pass's two readings then go to `SteadyRun`, and once it says the head is steady, that is the driver's `Aim`. A reading
that can't be had, or that lies past anything the motor can say, starts the run again and loses the position at once. An
angle that no pulse stands for, more than 90 degrees from home on a bare motor, counts as past that too, since a turn
could never start the motor from there.

A head that hasn't been steady for a whole second, `SettleBound`, because its readings wander, loses the position as well.
That second counts from the last pass in which the head was steady, or from the first whose readings count. Until it is over
a head that is only knocked keeps its old aim, and takes the new one once it is steady again. A head that rests past its
reach is known like any other.

While the position is lost, health says `position_lost`, as its reason or beside a worse one, every aim is refused with what
health says, and every pass tells both motors to stop. A turn it ends still fails as `position_lost`, since that is what
ended it. Only a whole steady run ends a lost position, and no pulse is sent to find it. A stop that changes what is known
of a pulse starts the run again, since letting go of a motor can move the head. Stopping a motor that is already off
changes nothing, or a lost head would never be found.

A stop that comes back makes that motor's pulse `Off`. One that throws makes it `Unknown`, and it is a fault that stays
until a new driver starts. The other motor is told to stop all the same. An unknown pulse may still be running, so every
pass tells both motors to stop again, until both have been read back as off. A stop that fails once more changes nothing
that is known, so the head can still be steady under it, and health goes on saying `hardware_fault`. It does so too once the
switch has opened for want of edges and the position is lost with the power, as part 32 tells.

The loop has a real thread of its own, and its code never awaits. That is on purpose. A write to a pulse is a plain call
into the kernel, and nothing can call it off. If one hangs, it holds that thread and no other: not the thread of whoever
stops the head, not the clock's, and not one of the few the rest of the program shares.

`QualifyAsync` starts the loop, and a start goes in one order. Both motors are told to stop. Then the switch in their supply
is checked, and no pulse is sent before it has passed. Then the motors have had their power for 0.2 s and the angles begin
to count. Last, the head must be steady, about 0.2 s for a head at rest, and both motors known to be cool, as part 31
tells. It turns nothing, not even home: the aim is where the head was found. With a switch that is as slow as the limits
allow all of this takes 1.8 s on the tests' clock, and about a second with a quicker one.

If the head isn't steady within `SettleBound` of the first reading that counts, the start fails as `position_lost`. The loop
goes on all the same, so the head can still be found later. A stop that threw, or a switch that failed, in its check or
after it, ends the start at once as `hardware_fault`, and that one stays.

**A start always ends.** An angle's read that hangs from the first pass on could hold it up for ever: no pass is whole
then, so no edge is made and the switch can't be checked. So a start has 7 s, `SampleStaleAge`, counted from before the
first two stops, since those may be slow too. It ends with the first pass that finishes after that, as `position_lost`. Two
things keep their own name there. A head that has stood steady in this start only waits for a probe, so the start ends with
the probe's reason, even when somebody knocks the head at the last moment. And a motor that couldn't be stopped stays a
`hardware_fault`, however late its stop failed. Only a call that nothing can end, such as a motor's stop that never comes
back, holds a start for longer, until its caller gives up. A loop that breaks on something nobody foresaw loses the position
as it goes, so a start under it ends as `position_lost` as well.

**A start is decided once, and never ready for a bad head.** `StartVerdict`, in `Motors/Loop/`, decides it at the end of a
pass, and keeps the reason together with the steady reading of that same pass. The caller hears a moment later, and by then
something may have changed, so `QualifyAsync` asks the head once more. A head that was stopped meanwhile says so,
`protection_lockout`. A start that failed keeps its reason, even if the head has recovered, and says the same when it is
asked again, also when stalls have locked the head out since. And a start that was good still fails when a fault has come
since, with that fault's reason.

A start whose caller gives up is a stop. It ends as a cancellation, both motors are told to stop, and this driver never gets
ready again. It looks at its caller's token once more after its wait, for a caller who left just as the head settled.
However a start ends, it leaves one note, which part 30 tells about with the notes of the turns.

`StopAsync` marks the driver stopped, tells the loop to end, and waits for it until the caller's token ends. An angle's read
that hangs is walked away from at once. A motor's stop that hangs can't be, so the caller leaves with a cancellation when
its time is up, and the loop finishes if the call ever returns. When a motor wasn't read back as off once the loop has
ended, the stop fails as the head's `hardware_fault`, so whoever stops the head hears of it. Both motors have been told by
then, each once. Only after that does the stop wait for the probes. A probe's read that hangs keeps it open until the
caller's token ends, though both motors are off, because a stop that ended well would hide a read nobody has seen the end
of. A second stop says the same and tells neither motor again, and a driver that never started stops well. After a stop
every aim fails as `protection_lockout`, and so does a new start. `DisposeAsync` only signals the stop. It closes neither
the pulses, the angle wires, the probes nor the switch's two wires, since whoever made them lets them go.

`TheLoop_IsTheOnlyWriterOfPulses`, in `PulseWritersTests` of `tests/Nagwag.Rules.Tests`, holds that no other file in
`src/` calls the pulse's port, not even to stop it. A second writer could start a pulse the loop believes is off.

### 30. How the head turns, and how every turn ends

Say the head stands at pan 7 and is asked for 30. `AimAtAsync` asks health first, so a head that is stopped, lost or
faulty refuses the aim with that reason, one past its reach too. Then it asks the reach, 35 degrees either way on each
axis, and an aim past it is an `ArgumentOutOfRangeException`. Only then does the aim wait for its turn. One turn runs at a
time, and a caller that gives up while it waits is let go at once. When several wait, they aren't promised an order. When
its turn comes both questions are asked again, since the turn before it may have ended in a fault.

The loop takes the aim as a `HeadTurn` at the start of its next pass, and **sends nothing until the head is steady.** A
head at rest is steady already, so this usually costs nothing. One wrong reading right then would start a motor at the
wrong angle, though. So such a reading only makes the turn wait, about 0.2 s. If the head doesn't get steady within that
same second, counted from when it last was and not from the aim, the position is lost and the turn fails with it. A caller
who gives up in that wait gets its cancellation once the head is steady, with nothing sent.

Then the pulses go out, all in one pass. A motor with no pulse first gets the one for where it stands, and right after it
the one for its target. So it never jumps from anywhere but its own angle, one that rests past its reach too. A motor that
still holds from the last turn only gets its target. Each angle becomes a pulse by that axis's own calibration. Before
every pulse of a turn, a trim's too, the loop asks once more whether the head may turn, so a fault found a moment ago still
stops it.

A new pulse starts the steady run again, so readings of where the head stood before never count as having arrived. The
turn lands once the head is steady and both axes, rounded to whole degrees, are what was asked. Both motors keep their
pulses then, and hold the head there. `Aim` is always the reading, never the aim that was asked for.

A motor can also stand still just beside its aim. Say it was asked for 30, got its 1,833 µs, and stands at 29.2. It fits a
little badly, so **its pulse is trimmed** by what is missing, to 1,842 µs, and it lands. Each motor gets at most two trims
a turn, `TrimsPerMove`. A trim is worked out in degrees and becomes a pulse by that axis's own calibration, so on an axis
turned through gears, whose pulse falls as its angle rises, it goes the right way by itself. A motor doesn't answer a very
small change, so a trim is never less than 5 µs, about 0.45 of a degree on a bare motor. And a trim is a new pulse like any
other: the steady run starts again, so where the motor stood before it never counts.

Trims have two walls around them. A motor that stands more than 6 degrees from its aim, `StallBandDegrees`, is never
trimmed, however still it is. It may be stuck, and more pulse would swing the head far past its aim the moment it came
free. And all of a turn's trims together never take a pulse more than those 6 degrees from the aim's own.

When a motor has no trim left and still stands beside its aim, it has missed. Something small may be in its way, and the
driver can't tell. A pulse left on would keep it pushing, so that motor is let go, while one that landed keeps its pulse.
Once the head is steady again the call fails as `bad_readings`, and health stays ok. A motor that stands more than 6
degrees from where its pulse asks hasn't arrived and hasn't missed either. That one may be stuck.

**A stuck motor is let go within about half a second.** It draws the most it can and heats within seconds, so `StallWatch`,
in `Motors/Protection/`, looks at both motors in every pass, in a turn and while the head only holds. A motor that stands
more than those 6 degrees from the angle its own pulse asks for, trims included, for half a second without a break, has
stalled, and its pulse stops. That half second is `StallTime`, and a healthy motor is there well before it. One pass back
within the 6 degrees and that stretch begins again. A new pulse begins it again too, since the motor then has something new
to follow. A motor with no pulse can't stall. Nor is one judged while the head is lost, since its last reading may be an
old one, or from when the motors had no power. Both motors are let go in that pass anyway.

**A caller who gives up doesn't wipe that out.** Say a motor is stuck and its caller gives up after 0.4 s. The hold gives
the motor the pulse for where it stands, so it no longer pushes, and by that half second alone nothing would ever be
counted, however often it happens. So `StallWatch` also adds up, for each motor, how long it has pushed from one place, over
as many turns as that takes. A hold in between doesn't clear that time. Only two things do: the motor moves more than a
degree from there, `SteadyBandDegrees`, or a stall is counted. At half a second in all, the motor has stalled.

When a turn is about to be held, because its caller gave up or its time is up, less is enough. A motor that has pushed from
one place for 0.2 s by then, `SteadyTime`, has stalled as well. It is let go instead of held, and all that follows is what
follows any stall in a turn: the other motor is held and the call fails as `over_current`, not as its caller's
cancellation. That catches a jam on one side too, though the head turns away freely between two tries. A healthy motor
begins again from nothing as soon as it moves, so its caller may change its mind often without a stall.

Each pass asks only once whether the caller has given up, and one who does so in the middle of a pass is heard in the next.
So a cancel can't slip in after the motors were looked at, and get a hold nobody judged.

A stall is measured from the pulse and not from the aim for a reason. Say the head was asked for 30 and something stops it at
27.5. That is close enough to trim, so its pulse goes to 32.5 and then to 35, and now the motor pushes for 7.5 degrees it
can't have. From the aim it would look like 2.5 for ever.

When a motor stalls in the middle of a turn, the other one is held where it was just read, by the same rules as every hold
below. The call fails as `over_current` once the head stands still, the limp motor too. If it doesn't within a second,
because the limp one sags on, say, the position is lost and both are let go. Health stays ok after one stall, and the next
aim starts the motor again from where it stands. A turn that still waited for a steady head fails with the stall as well,
and one that was already ending keeps the end it had. With no turn at all the other motor just keeps its pulse.

**The third stall within ten minutes locks the head out.** One stall may be a hand in the way. Three say something is
wrong, and each aim after them would push the same stuck motor for another half second. So `StallWatch` counts every stall
in a `FaultWindow` of its own, the same count the heat sensor's faults get: the pan's and the tilt's together, in a turn or
not, and two motors that stall in one pass as two. A stall that is `StallWindow` old no longer counts. When
`StallsToLockout` of them fall inside that window the head is locked out, before the motor is even told to stop, so a stop
that hangs changes nothing about it.

From then on every aim is refused as `protection_lockout`. Standing steady doesn't end that, and neither does a caller who
gives up. The count and the lockout live in memory, so only a new driver forgets them. The call in whose turn the third
stall came still fails as `over_current`, like the two before it.

The other motor is held as after any stall. Letting it go too would only let the head sag, and it did nothing wrong. When
the stalled motor can't be stopped it is different, at the first stall as much as at the third. Nobody knows then what its
pulse does, so nothing more is sent to either motor, and both are told to stop. The call fails with what health says:
`hardware_fault`, or `protection_lockout` when that stall locked the head out as well.

A turn has 3 seconds to land, `MoveBound`, counted from when the loop took it, the wait for a steady head too. The one
second a head at rest gets doesn't run while a turn moves, since a head on its way isn't steady. No trim starts once the
time is up.

When the 3 seconds are over, or the caller gives up on a turn that moves, **the head is held where it was last read**, all
but a motor that was stuck by then, as told above. Say it was asked for 30 and given up on at 23. Both motors get the
pulse for where they were just read, and keep it. The caller hears of it only once the head stands still there, as its own
cancellation, or as `no_response` when the time was up. Health stays ok, and the next aim starts from there. One second is
allowed for standing still, counted afresh from the hold. After that the position is lost and both motors are let go.

A hold never trusts one odd reading. `ReadingFit` judges both motors before either is sent a pulse, and if one doesn't
fit, neither is held. The position is lost, both are let go, and the call fails as `position_lost`. A head that really
stands more than 1 degree past its reach ends the same way. A motor that has no pulse is neither judged nor held. And a
turn that is already ending is never held again, so a caller who gives up while a hold settles changes nothing.

A pulse that throws, a hold's too, leaves that motor's pulse unknown. Nothing more is sent, both motors are told to stop,
and the call fails as `hardware_fault` once the head is steady. The fault stays until a new driver starts. A pulse that
hangs holds the loop, so the caller has a clock of its own, `LongestCall`: the longest turn and a little more, 4.5 s. It
starts when the call's turn comes, never while it waits behind another. When it is over the position is lost and the call
fails with it, whatever the loop does. If the pulse ever comes back, nothing follows it and both motors are stopped.

A pass that finds the position lost never ends a turn by its reading, even one that stands right on its aim. The turn fails
as `position_lost`. On a head that was stopped by then, it ends with that stop instead.

When the head is stopped in the middle of a turn, an aim that still waits ends as a cancellation at once. The turn itself
ends as one too, but only when the loop has ended, so both motors have been told to stop before its caller hears of it.

Every turn leaves one note behind, a `HeadNote` in `Motors/Notes/`. It says how the turn ended, when, in UTC, the reason its
caller was told, if any, which motor's fault that was, what was asked, and how long it took from when the loop took it. For
each motor it says where it stood still, in volts and in degrees, and how many trims it had. A turn that ended with nobody
knowing where the head stood has no volts and no degrees, since a guess there would read as a fact. `HeadFinding` holds a
code for each way of ending: it landed, its caller gave up, a motor missed, the time was up, a motor stalled, a motor was
too warm, nobody knew how warm a motor was, the position was lost, a fault stopped it, the head was locked out, the head was
stopped, or the loop never answered. Some of these share a reason: a locked out head and a stopped one are both
`protection_lockout`, and a probe that can't be read gives the reasons of a miss or of a turn out of time. So the code is
what tells them apart. An aim that was refused, or given up on while it waited for its turn, was never a turn and leaves no
note.

A note names a motor only when the fault is that motor's alone. Power that goes, a wire of the switch, a lockout, a
standstill, a sample that grew too old and both angles lost in one pass are nobody's in particular. A turn that missed or
ran out of time names none either, and each motor's own part of the note shows where it stood.

The head's start leaves one note as well, with a code of its own. A good one is `start_passed`. Four codes tell what went
wrong with the motors' supply, though all four are the same `hardware_fault` to the caller. The power didn't come, or
didn't come back, `start_power_never_came`. It was still there long after the last edge, `start_power_stayed_on`. It went
too soon after the last edge, `start_power_went_too_soon`. Or one of the switch's two wires threw,
`start_supply_line_failed`. The other four are a head nobody could find in time, a motor that couldn't be stopped, a motor
not known to be cool, and a start that was given up. That last one, `start_given_up`, has no reason when its caller left,
and `protection_lockout` when the head was stopped. A head nobody could find, `start_never_steady`, is one that wandered,
one whose angle's read hung, or one whose loop broke.

**Once the check has seen the switch open, the note also says how long that took**, whether the start then passed or not. It
counts from the last edge to the first of the two passes in a row that found the power gone, so it may read a pass too long
and never too short. A start's note has no aim, no time taken and no trims. A driver has one start, so asking for
it again writes no second note, and neither does asking a driver that was stopped before it ever began.

**A fault found while the head only holds leaves a note too**, though nobody asked for anything. Its code is
`fault_while_holding`, and it has the reason, the motor if it is one motor's, and the time the pass that found it began. It
has no aim, no volts and no degrees. `HeadState` lists every fault the head holds, and not only the first one that health
names, so a motor that gets warm on a head without power is told as well. The list puts a cause before what may follow from
it: a lost position, a lockout, the failed calls and the switch's faults in the order they came, a motor too warm, and a
probe. A stall is held by nobody, since that motor was let go at once, so `HeadPulses` hands it to the loop itself. All the
notes of one pass have the same time.

**The loop looks before every stop that a fault leads to, so a stop that hangs can't hide the fault, and it looks again after
the stops and after the edge.** While the head holds, the fault is noted right there. In a turn it is noted once the turn's
caller has its answer, which takes at most 4.5 s, `LongestCall`, even when the stop never comes back. In a start it is noted
when the start ends or its caller gives up. The later looks are for a stop that fails, since only then does anyone know it
did. A loop that breaks on something nobody foresaw looks once more as its very last act, with both motors already told to
stop, and leaves a lost position with no motor. What broke it comes out of `StopAsync`.

`FaultNotes` keeps each fault from being noted again and again. A fault is told once for each reason and motor, and one that
mends and comes back is no news either, until the next turn is asked for. An aim that is refused is no new turn. While a
start or a turn is under way it only remembers, because that one's own note may still tell the fault. Whoever hands that
note over, the caller's side and never the loop, then has the rest noted after it, each with the time it was found. A fault
the loop finds in that very moment may stand before them. One that had mended by the loop's last look is left out. A first
temperature that hasn't come yet is no fault in its first 7 s, `SampleStaleAge`, though health already says `no_response`.

The notes go to an `IHeadJournal`, which the program behind the driver fills. **Neither the loop nor a caller ever waits for
it.** Everyone hands a note to `HeadNotes`, and its `NoteQueue` writes them one at a time and in order, on a thread it
has only while there are notes to write. So a note may come a moment after its call has ended. Sixteen may wait. When
the journal is so slow that a seventeenth comes, that new one is lost, since the older ones tell how the trouble began.
A journal that throws loses that one note and is handed the next, and when the computer can't start that thread,
nobody hears of it, the notes stay, and the next one tries again.

A journal that never comes back keeps that one thread, and nothing else. The head's stop doesn't know of it, so `StopAsync`
and `DisposeAsync` end as they always do, and the thread never keeps the program from ending. If the journal does come back
after the stop, the notes that waited are still written. If the program ends first they are lost.

### 31. How warm the motors are, and what that forbids

A motor that works hard gets warm. So each has a probe on its case, and the driver turns nothing until it knows that both
motors are cool. A motor that gets too warm later, in a turn or while the head holds, is let go, and so is one whose
warmth nobody can say any more.

`ITemperatureProbe`, in `Motors/Hardware/Temperature/`, is one probe as a port. A read gives a `TemperatureReading`: a
temperature, or a `TemperatureFault` that says why there is none, and never a number that isn't finite, since such a number
is neither warm nor cool. A probe that can't be read is an answer too, never an exception.

`OneWireTemperatureProbe`, in `Motors/Hardware/OneWire/`, fills that port for a real probe, a DS18B20. Such a probe talks
over a single wire that it may share with others, called 1-Wire, and Linux has a driver of its own for it. For each probe
it finds, the kernel keeps a folder under `/sys/bus/w1/devices`, named for the probe's own number, such as
`28-0123456789ab`. In it is a small text file, `w1_slave`. **Reading that file makes the probe measure**, so every read is a
fresh temperature, and it takes as long as the probe does, up to 750 ms at the 12 bits a probe comes with. The answer is
two lines, as [the kernel's page](https://docs.kernel.org/w1/slaves/w1_therm.html) tells:

```
72 01 4b 46 7f ff 0e 10 57 : crc=57 YES
72 01 4b 46 7f ff 0e 10 57 t=23125
```

The first line has the nine bytes the probe sent, and a YES when they fit their own check byte. The second ends with the
temperature in thousandths of a degree, so this motor is at 23.125 °C.

The adapter believes only a file that looks just like that. An empty file is no answer, as told below. Any other without
exactly two whole lines, nine bytes, a YES and a number has failed its check. A last line that doesn't end in a line break
counts as cut short, since half a number would read as cool. Nine zeros are a dead line, although they do pass the check,
because a shorted wire would otherwise read as a cool 0 °C. Nine bytes of ones are a dead line too. By its source, the Pi's
kernel writes neither those nor a NO, and both are refused in case another kernel does. Under -55 °C or over 125 °C is out of
range. And a probe that has just got its power says 85 °C until it has measured. The adapter knows that value by the first,
second and seventh byte alone, since the fifth and the last change with the number of bits the probe measures at. A motor
that really is at 85 °C still reads as 85 °C.

Many probes sold as a DS18B20 are copies, and one kind is dangerous here. When its power fails for a moment it can answer
a cool 25 °C, or its last reading. Its check byte is no help: readings of 25 °C that owners of such copies have posted all
fit theirs. Since the kernel has the probe measure before every read, a false one shows only when the power fails after the
measuring began and is back before the bytes are read, or when the probe can answer but not measure. So the adapter also
asks for two bytes that never change in a genuine probe: the sixth must be `ff` and the eighth `10`. Any other answer is
refused, and health says `bad_readings`. **That doesn't prove a probe is genuine.** Some copies have those two bytes right,
and a few of them can repeat an old reading in the same way. Their id gives them away, and the adapter doesn't judge it.

A probe with no file, one whose file is empty or fails while it is read, and one this program may not read are all missing.
So a wrong permission looks just like a probe that isn't there. **A probe that is fully off says `no_response` from the
start.** By its source, the Pi's kernel gives an empty file when no probe answers, and takes the file away only about 100 s
later. It gives an empty file too when the bytes never fitted their check in five tries, or when the reading was cut short.
The adapter can't tell these apart, so it says only that no answer came.

A probe that is only partly loose may still answer. With just its red wire off, the one that brings its power, it may say
85 °C, since it can talk but may not be able to measure. That is the value from power on, so health says `bad_readings`.
**No real probe has shown either of these yet**, and the bench still has to.

The adapter is made from the probe's id. That id becomes part of a path, so anything but `28-` and twelve lowercase hex digits
is refused right there, and making it touches nothing on the board. It only ever reads. It never sets how many bits a probe
measures at, and it knows no pin and no line, so a probe that moves to another line keeps its id and needs no new code. A
read holds its caller's thread until the kernel answers, and only a token that was cancelled before it began ends it. Only
this folder, and its mirror in the tests, writes the kernel's path, which `GuardedStringsTests` holds.

A probe takes far longer for one reading than the 0.05 s between two passes of the head's loop. So the loop never reads a
probe itself. `TemperatureReader`, in `Motors/Temperature/`, does, on a task of its own. It reads the pan's probe and then
the tilt's, gives each at most 1.5 s, and does so every 2 s. A round that takes longer than that is followed by the next
straight away. Once both probes have answered it keeps the two answers as one `TemperatureSample`. A pass only looks at the
last sample there is, and waits for nothing.

**Bad news doesn't wait for the other probe.** When the pan's answer is too warm or a fault, it goes into the sample that
stands at once, since the tilt's probe may never answer after it. That sample keeps its age, so nothing in it counts for
longer. A cool answer does wait: only a round in which both answered can say that a motor is cool again.

At 45 °C or more on its probe, `TooWarmCelsius`, a motor is too warm, and under it the motor is cool. There is no second
number to wait for. A fault stands against its own motor alone: no answer or a dead line counts as `no_response`, and a
failed check, a copy's fixed bytes, the value a probe holds from power on, or a temperature it can't measure as
`bad_readings`.

A probe that never answers is another matter. Both probes may hang on one wire, so while a read hasn't come back no other is
started, not on the other probe either. No new sample comes then, and the last one grows old. Past 7 s, `SampleStaleAge`,
it says nothing any more, and both motors count as unread. A read that throws, or that answers after its 1.5 s, is treated
the same. A sample's age counts from when its round of reads began, so it is never younger than it says.

Those 7 s leave room for probes that are slow but do answer. Two reads of 1.5 s make a round of 3 s, and the next round
takes as long again, so a sample can be 6 s old before a new one lands. `HeadLimits` refuses a stale age that isn't longer
than that.

**A motor nobody has read counts as unread, never as cool.** So the reader starts with the start's first act, beside the
loop, and the start ends well only once a sample shows both motors cool. That matters most after a crash, when a motor may
still be hot from before. A motor that is too warm ends the start at once, as `overheated`. A probe that gives no
temperature is asked again every 2 s until the stale age is over, since a probe that has just got its power may first give a
wrong value. Then the start ends with that probe's reason. A head that can't be found doesn't wait for the probes.

**A motor that already has a pulse is let go in the first pass that finds it too warm or unread.** The other motor stays, as
after a stall, since letting it go too would only let the head sag. In a turn it is held where it was just read, and the
call fails with the reason once the head stands still. With no turn it just keeps its pulse. When the last sample has grown
too old nobody knows how warm either motor is, so both are let go. None of this is a stall, and none of it is counted
towards the lockout.

Each pass does this in a fixed order. First it lets go of what has stalled, so a motor that stalls and is too warm at once
is still counted. Then it lets go of each motor whose warmth stands against it. Only after that does the turn hear of it, or
its hold would send the warm motor one more pulse. The turn hears one reason: the stall before the heat, and the heat before
a probe that can't be read.

However the start ended, the loop and the reader go on. Once a fresh sample shows both motors cool, health is ok again by
itself and the head may turn, but only for a new aim, which starts a motor from where it is found. While health isn't ok,
every aim is refused with the reason, and a turn that still waited ends with it. The turn's note says whether a motor was
too warm or nobody knew how warm it was.

### 32. The heartbeat, which keeps the motors' power on

Everything so far is code looking after the motors, and code can hang. So the motors' power runs through a switch that
opens by itself when it hears nothing for a while. What it listens for is an edge, one rise of a wire. The driver has to
keep making them, and a driver that is stuck can't.

The switch is a small circuit of our own. Each edge on GPIO8 starts two timers again, the two halves of one chip, a
74HCT4538E. While both run, a transistor, an IRFZ44, lets the motors have their 5 V, and the first timer to run out takes
it away. So one timer that runs too long can't keep the motors on. GPIO25 reads that 5 V back, halved.

By the drawing's sums the 5 V is gone about 0.55 s after the last edge, and after at most 0.89 s from −40 to 85 °C. With
any one resistor, capacitor or diode loose it takes at most 0.94 s, and with one certain link loose 0.96 s. One case isn't
proved: the resistor R2 loose while the Pi loses its power. **The switch isn't built yet, and nothing of it has been
measured,** so all that follows has run only on the pretend switch, and the two real wires only over a fake of the pins.
[The switch's page][sw] has every part, what the switch can't protect against, and the checks it must pass before a motor
is joined.

After a stop, one timer holds the other off until it runs itself. So the power may come at the first edge or only at the
second, about 50 ms later. Both fit in the 0.2 s the driver gives the switch, counted from the first edge.

`IHeartbeatLine`, in `Motors/Hardware/Supply/`, is that wire as a port, with one call, `MakeEdge()`: one call, one rising
edge. The loop makes one as the last thing each whole pass does to the hardware, so about every 50 ms. Only while a start
waits for the switch to open does it make none.

**On the board an edge is one whole tap.** `GpioHeartbeatLine`, in `Gpio/`, fills the port. It sets its pin high, holds it,
sets it low and holds that too, and only then comes back. So the pin always rests low, and the next tap has a rise to
make. Each level is held for at least 10 µs, since two writes straight after each other could be too close for the switch
to see. That is far too short for a sleep, which takes a millisecond or more, so the thread just goes round until a fine
clock says that the time is up. The machine may take the thread away in the middle, and then a level lasts longer. That
does no harm, since the switch counts from the rise.

The first tap of a line sets the pin low and holds it before it rises, since nobody knows yet how long the pin has been low.
**A tap whose write failed doesn't count.** It throws, and the next one begins from a low of its own in the same way, so it
still makes one rise.

Before all this it asks whether the main SPI bus leaves the pin free, which section 33 tells. If that bus holds it, or nobody
can say, every tap is refused and the pin isn't touched. The driver takes that as it takes any edge that can't be made: a
start fails with `start_supply_line_failed` in its note, both motors are told to stop, and no motor gets a pulse.

**Whether the power is really there is a second wire.** `ISupplySense`, beside the heartbeat's port, has one call,
`IsPowerOn()`. The loop asks it once, as the first thing in each pass. It throws when it can't tell, and the driver never
takes that for power. On the board `GpioSupplySense`, in `Gpio/`, fills it. A high pin means power, and the pin is pulled
down, so a cut wire reads as no power.

**A start proves the switch before it sends any pulse.** A switch that is stuck closed would leave a stuck driver's motors
their power. So the start makes it do its whole job once. It makes edges until the sense sees the power. Then it makes none,
and waits for the power to go. Then it makes edges again until the power is back. The switch has 0.2 s to close,
`SupplyCloseTime`, counted from the first edge, and a second to open, `SupplyOpenTime`, counted from the last one. Power
that was there before the first edge proves nothing, since the last program's edges may have left it on, so the check begins
with the first edge of its own. `SupplyProof`, in `Motors/Loop/Supply/`, takes this check one step further at each pass's look.

**One look that sees the power gone isn't enough**, since a look can be wrong, so the next one must see it too. Otherwise one
false look would pass a switch that is stuck closed. Power that is there again in that next look was never cut, and the
waiting goes on. A switch that opens sooner than 0.35 s after its last edge, `ShortestSwitchHold`, fails as well: it might
open between two edges. The time is taken once the look has come back, so a slow look can make it read too long and never
too short. A switch that holds for those 0.35 s is never refused for a slow look. But a pause can hide a switch that opens
too soon, for that one start: a pause in that very look, just before it, or inside the last edge's own call.

By the drawing's sums that 0.35 s could refuse a good switch too, but only near −40 or 85 °C, where the power could go up
to 10 ms sooner. In a room it takes over 0.41 s. A refused start sends the motors no pulse, so that is the safe way to be
wrong.

When the power doesn't come, doesn't go or doesn't come back in its time, when it goes too soon, or when either wire
throws, the check has failed. That is a `hardware_fault` of the head and of the motors' supply, `servo_supply`, until a new
driver starts. The start ends at once and no aim is taken, but the edges go on. An angle never counts under such a driver.
While a motor can't be told to stop, no edge is made at all, so the check never begins with a pulse nobody knows.

**Once the check has passed, power that goes takes the pulses with it.** The loop goes on asking the sense in every pass.
Say somebody pulls the plug while the head holds, turns it ten degrees by hand, and puts the plug back in. A pulse that was
still set would swing the head back at once, with that hand still near it. So the pass that sees the power gone loses the
position and tells both motors to stop, before it even reads an angle, since the power may be back by the time both are
read. A turn under way fails as `position_lost`. When the power returns nothing turns. The head is found where it stands,
once the power has been there for 0.2 s and the readings are steady, and it turns only for a new aim, from there.

**The switch itself is watched as well**, by `SwitchWatch`, beside `SupplyProof`. It goes by two rules, with the same two
times as the start's check. When edges have run for 0.2 s and no pass in that time saw the power, the switch doesn't close.
And when passes have made no edge for a second and the power is still there, it doesn't open, so it couldn't save a stuck
driver's motors. Either is a `hardware_fault` of the head and of `servo_supply` until a new driver starts, also when the
power comes back. A shorter loss is no fault of the switch: that is only a lost position, which mends itself.

The switch may have opened by itself in the meantime, and then it needs its time to close again. So its 0.2 s begins anew
at the first edge after a pass that made none, and after more than 0.25 s without an edge, as when the program stood still.
A pass that sees the power begins it anew too. A look that throws is another matter. It never says that the power is gone.
It is a fault at once, both motors are let go in that pass, and it stays though every later look is good.

A start that still waits for a steady head is watched in the same way. One pass without power only makes it wait a little
longer. When the power is away for too long, the pass that finds that out ends the start as `hardware_fault`, since a new
driver is needed anyway. Its note is `start_power_never_came`, and it still says how long the switch took to open. So a
note with both means that the switch did open, and that the power then didn't come back, or went again before the start was
over.

**The loop looks only once a pass**, so power that goes and returns between two looks isn't seen, and the pulse stays on.

**A pass is whole when nothing in it hangs and both motors' pulses are known.** Both angle reads must have answered within
their 80 ms, neither pulse may be `Unknown`, and the head must not have been told to stop in the meantime. When one of
these doesn't hold, that pass makes no edge. If it goes on like that, the switch opens and takes the power away, and that
is what we want: a read that hangs may mean the whole bus is stuck, and a motor that couldn't be stopped may still be
pushing.

An answer that is no use is still an answer. A wire that says it can't be read, or gives volts no angle has, came back in
time, so that pass makes its edge. It does so only after both motors were told to stop, since the edge is the last thing in
the pass. **So the edge doesn't say that the head is well.** A lost position, a stall, a warm motor and a lockout all
leave the edges going, once the motor in question has been let go. After a stop that failed, every pass tries again, and
the edges come back with the first one that works. The `hardware_fault` stays.

A read past its deadline is walked away from, and while it hangs each later pass waits its 80 ms for nothing. So the edges
come back only once that read has. A probe that hangs holds up no edge, and neither does a journal that hangs, since the
loop waits for neither.

Only the loop makes an edge. If anything else could, the switch would stay closed over a loop that is stuck.
`TheLoop_IsTheOnlyMakerOfEdges` holds that over `src/`, in the same place as the rule on the pulses.

**A program that stood still must not wake up pushing.** Say everything freezes for a while and then carries on. The switch
may have opened in between, but the old pulse is still set, so the next edge would give a motor its power back in the
middle of a turn. That's why the loop knows when it made its last edge. When that is more than 0.25 s ago,
`LongestEdgeGap`, and a motor still has a pulse, the position is lost. Both motors are told to stop, the turn fails as
`position_lost`, and only then comes the edge. A gap of exactly 0.25 s is still fine. Nothing turns again until a new aim.

The loop looks twice in a pass. The first look comes before the pass sends any pulse, or a caller who gave up during the
pause would still be held, and a hold is a pulse too. The second comes just before the edge, for a pause in the middle of
the pass. `SupplyProof` makes the edge and keeps its time, and that time is the one of the second look, from before the
call. The switch counts from the rise, so a pause inside the call has to count as part of the gap. One hole stays, and code
can't close it: a freeze between that look and the rise. The next pass sees it and stops both motors, but until then an old
pulse may have power.

All of this goes by the board's steady clock. A time of day that is put an hour ahead changes nothing.

**An edge that can't be made is a fault too.** When `MakeEdge()` throws, both motors are told to stop in that same pass.
Health then says `hardware_fault` twice, for the head and for the motors' supply, `servo_supply`. The turn under way fails
with it once the head stands still, and its note says `turn_faulted` with where each motor came to stand. The loop goes on
and tries an edge in every pass, but one that works doesn't end the fault. Only a new driver does.

**An edge's call that hangs leaves the motors to the switch.** `MakeEdge()` is a plain call into the kernel, so if it never
comes back, the loop is stuck in it and nobody can tell a motor to stop. Both pulses stay set, but no edge comes, so the
switch opens and the motors lose their power. Nobody else is stuck. Once the loop has read no angles for more than a
second, `SupplyOpenTime`, health says `position_lost` and a new aim is refused. The turn's caller hears the same after
`LongestCall`, 4.5 s, and whoever stops the head leaves when their token ends.

If the call does come back, its own edge may come only then, and an old pulse has power until the next pass. That pass
finds that the loop stood still, and stops both motors before it makes another edge. If the head was stopped in the
meantime, there is no next pass. The loop ends there, once it has told both motors to stop.

A look at the power that hangs does the same. It is asked on the loop's own thread, so nothing goes on without its answer
and no edge comes. Once it returns, both motors are stopped before that pass makes its edge.

### 33. Which pins SPI holds, and which board this is

The heartbeat must come from nobody but the head's loop, or the switch stays closed without it. The board has something
that could make edges by itself. Its SPI bus, a fast link to chips such as a screen, picks the chip it talks to by moving a
pin of its own, a chip select, at the start and end of each transfer. On this Pi those pins are GPIO8 and GPIO7 as it comes,
and GPIO8 is the heartbeat's. A line in the board's settings can turn SPI on or off, or move its pins. So nothing here
assumes which pins it has. It is read from the board.

Linux keeps a list of the board's own hardware, the device tree, and shows it as folders and files under
`/proc/device-tree`. A folder is one piece of hardware, a node, and a file in it is one property, as plain bytes.
`IDeviceTree`, in `Board/Hardware/`, is that list as a port, and `ProcDeviceTree` fills it on the board. A property that
isn't there is no answer, and a node that isn't there makes the read throw. Only its folder, and that folder's mirror in the
tests, writes the kernel's path, which `GuardedStringsTests` holds.

`SpiChipSelects.From(tree)` reads which pins SPI holds, at that moment, and `LeavesFree(pin)` says whether one is free of
it. It reads the bus's `status` as the kernel does: `okay`, `ok` or no status at all is on, and anything else is off. When
SPI is off it holds no pin. When it is on, its property `cs-gpios` lists the pins, twelve bytes for each: whose pin it is,
the pin's number, and whether it is active when low.

**What can't be read leaves no pin free.** There are four ways, each with its own code in `SpiUnread`: the bus isn't in the
list (`no_node`), it is on with no list of pins (`no_pin_list`), that list is empty, isn't in whole twelves or has an entry
that names no pin (`broken_pin_list`), or a read failed (`read_failed`). A missing list of pins is not good news. By its
source, the kernel's own SPI driver then takes GPIO8 and GPIO7. It takes one of the two for an entry that is a single 0 as
well, the kernel's way to say that no pin is named. An empty list does free both pins on the Pi's own kernel, but not on the
main Linux kernel, so it is refused too. `LeavesFree` speaks of the chip selects alone, not of GPIO9 to 11, the bus's own
data and clock.

**A list that names one pin holds two.** The bus can choose a second chip whether the list names a pin for it or not. By its
source, the kernel's driver takes GPIO7 for that one. So with a single pin in the list, GPIO7 counts as held too, whatever
that pin is. With two or more, the list is all there is.

**It reads the main SPI bus alone.** The small Pi has two more SPI buses, both off as it comes. A line in the board's settings
can turn one on and give it GPIO8, and `LeavesFree(8)` would still say yes. The same goes for any other part of the board that
is given the pin, such as a parallel display. No code here sees those. The commands typed before the motors' power goes on do:
they are the first step of [the switch's page][sw].

The same list has the board's serial number at its top, and `BenchBoard` uses it to say whether this board is the one a
mark names. A mark is a serial number somebody wrote down for the one board on the bench, so a copied memory card doesn't
carry the bench to another board. `IsThisBoard(tree)` says yes only when the two are the same, letter for letter. A blank
mark, a number that isn't there or is empty, and a read that fails are all a no, and nothing is thrown. **The number is
private**, so no message, log or exception here holds it, and the record's own text leaves it out.

The heartbeat's line asks `LeavesFree` before every tap. The answer is as old as the reading it was given when it was made,
so SPI that is turned on later goes unseen. And a refusal stops only our own taps, never SPI's. Only the bench runner's
gate uses `BenchBoard`, and it reads the board afresh each time it asks. Nothing in `src/` reads either of them from the
board yet.

### 34. How warm the Pi's own chip is

The Pi's chip has a thermometer inside it. It says how warm the chip is and nothing of the room, and Raspberry Pi's own
page says why the number matters: the chip slows itself down from 80 °C on, and its limit is 85 °C. Say it was 48.3 °C.
Whoever asks gets that number with its age, or no number at all, and never a 0 that would call a hot chip cool.

Linux lists whatever it can measure the warmth of under `/sys/class/thermal`, in a folder for each, a zone. One small file
in a zone has its name, and another its temperature. `SysfsPiThermometer` looks for the zone named `cpu-thermal`, since a
zone's number says nothing of what it measures. The temperature is a whole number of thousandths of a degree on one line, so
`48312` is 48.312 °C. A missing file, an empty one, a word, two lines or an error from the kernel is no temperature. So is a
number without its line end, because it may be cut off, and a part of 48312 would read as a cool chip. Only this folder, and
its mirror in the tests, writes the kernel's path, which `GuardedStringsTests` holds.

It fills a small port, `IPiThermometer`, which gives one bare reading, or none. The pretend twin fills the same port. A read
may hold the very thread that asked for it, longer than its token lasts, so whoever calls it needs a thread to spare and a
deadline.

`PiTemperatureReader` sees to both, so it is what to ask. It stands over either thermometer, and keeps only a number
that is worth something. A number counts from -20 °C on and under 100, but never exactly 0, which an empty reading gives
and the chip itself never does. Any other is a fault of the thermometer's. That range is the contract's
`ThermometerRange`, the same one a reply is held to. A read may take 2 seconds. Past that whoever waits for it is let
go, and what it says later is told to nobody. When a read gives no number, the last good one stands in for it until it
is 32 seconds old, and after that the answer is none. A number is as old as the start of its own read, on the clock that
only runs forward, so its age is never understated. The two times are in `PiTemperatureLimits`. They and the range are
in code, so no setting reaches them.

**One read serves everybody who asks while it is under way.** The read belongs to none of them, so one who gives up ends only
their own waiting. A read that hangs in the kernel can't be called off. No other begins beside it, and once its 2 seconds are
over nobody waits for it again: whoever asks gets the last number, or none, at once. `StartedReads` counts the reads it
began, so a test can see that.

The device service makes this reader, one for each device, and its health says the number, as
[the service's page](Nagwag.Devices.Service.md#12-how-each-part-is-doing-the-health-register) tells. With the real
camera, the watch over its heat asks the same reader every 10 seconds, and a chip that is too warm slows or stops the
camera, as part 36 tells.

*Decided in:* [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md).

### 35. A camera that is kept open

The still utility starts afresh for every picture. A camera can also be started once and left running, giving one
picture after another, and `ICameraFeedPort`, in `Camera/Hardware/Feed/`, is the port for that. It has two parts, as the
radar's serial port has. `OpenAsync` starts the camera and gives an `ICameraFeed`, and the feed's `ReadAsync` gives the
next picture, waiting as long as none comes. Whoever opened a feed owns it and closes it. A feed that failed is thrown
away, and the next try opens a new one.

Each picture is a `FeedPicture`: its JPEG's bytes, when the sensor took it, and how warm the camera's chip said it was, or
nothing when it didn't say. That moment is a timestamp of the
device's own `TimeProvider`, the count that runs from the board's boot, and not a time of day. The board's clock is
corrected now and then, and a picture's age mustn't change when that happens.

A picture too big, broken or without its time, or a program that died, throws the same `CaptureFailedException` a still
does, with its `CameraCause`, at that read and at every read after. A camera that has gone quiet throws nothing: the read
waits, and whoever reads decides how long is too long. Closing a feed ends its program. One that couldn't be ended may
still hold the camera, so the port says so in `HoldsAChild`, as the still's port does, and refuses to open another while it
is held.

`FedCameraHardware`, in `Camera/Feed/`, stands on that port and answers as `ICameraHardware`, the port the camera's driver
already has. So the same `CameraDriver` runs over it, and its health, its rest after a failure, its notes and its stop all
hold. It is given a second port besides, another `ICameraHardware` that takes single stills.

**While the camera is closed it rests, and a picture is then one single still.** That one has whatever settings it was
asked for with, and nothing is opened for it. The still and the camera kept open can't have the module at the same time,
so one lock decides whose turn it is. The turn lasts until the still's program is gone, also when its caller left long
before, or when the still failed.

**A picture never waits for that turn.** When another single still runs, when somebody waits to open the camera, or while
it is being closed, whoever asks hears at once that it is busy, as the contract's `CameraBusyException`. That is no failure
of the module: nothing is noted, the module stays well, and they may ask again. A look at the scene's light that meets a
busy camera answers `Unknown`, as it always does today. An opening or a proof does wait, for one still at most. It is
counted from its call until it ends, so no new still slips in before it, and one that is called off leaves at once.

A program that couldn't be ended stops the other side too. While a still's child is held nothing is opened, and while the
open camera's is held no still begins, and either way the call fails as `Unreapable`. `HoldsAChild` answers for both.

However many ask of the open camera, there is one program and one reader. The reader, `FeedReader`, takes every picture as
it comes, whether or not anyone waits, so no old one is ever lying ready. Each caller gets the first picture taken after
its call. Taken after means at least 120 ms after, the longest exposure the camera picks by itself, since a picture that
came sooner may have been begun before the caller asked. That number is in `FeedLimits`. Callers who wait together are given
the very same picture, which they read and never change, and one who gives up ends only its own wait.

**Asking for a picture never opens the camera.** Only two calls do. `OpenAsync` opens it to stay open, and gives its first
picture. `ProveAsync` is the check at the start and the trial after a failure. It opens the camera when it is closed, and
once it has its picture it closes the camera again and comes back when the program is gone. When somebody keeps the camera
open, or is just opening it, the proof takes the next picture and leaves it open. If the program it opened won't go, the
proof fails, though it had its picture. Both calls go by the camera's heat too, which part 36 tells.

A picture that comes as its caller is leaving goes to nobody, and neither does the picture of a proof whose caller leaves
while the camera is still being closed. Both end as called off, as a single still does, so a trial that missed its deadline
never makes the module ok again.

Whoever asks while the camera is still opening joins, and the opening goes on as long as one who may open it still
waits. When the last of those gives up and nobody keeps the camera open, the program is ended, and that caller hears so once
it is gone. That holds after the first picture too: a proof that had its own leaves the camera open for an opening that
still waits, and when that one leaves, the camera is closed.

Whoever opens or proves while the camera is being closed waits until the old program is gone, and only then opens the next,
so there are never two. When the camera is closed under a proof or an opening that still waits, it opens the camera again by
itself, since nobody called it off.

**After the driver's stop nothing opens.** `CloseAsync` is a close like that one, and the camera may be opened again after
it. The driver's stop asks for `StopAsync` instead, which closes the camera for good. A proof or an opening that still
waited then, and whoever asks the camera for anything later, is refused with an `InvalidOperationException`, and no program
starts for it. The camera keeps that rule itself, since it can be opened without the driver knowing. A stop that gives up at
its deadline leaves the closing to go on, and one that then finds the program stuck is still seen to fail.

A picture's time is worked out as it arrives: the time of day now, less the picture's age by the count that never jumps. So
the still says that its time is proven. A picture from later than now can't be trusted, so it is treated as a broken one,
with the cause `TimeInvalid`. An open camera says nothing of its lens yet, and while it is kept open a picture with settings
of its own is refused as the caller's mistake, since the program took its settings when it started. While only a check or a
trial has it, that same picture hears that the camera is busy, since a single still can give it a moment later.

When an open camera fails, its program is ended first, and only then does everyone waiting hear why. Why and when are kept
as a `CameraLoss`, in `Lost`, and every later picture is refused with that same failure. No single still is taken then, since
one that came back would hide the loss. Only the first good picture of a new opening clears it, so an opening that fails or
is called off changes nothing. A program that won't go makes the loss an `Unreapable` one, whatever it died of, and what the
program said goes with it. A camera that was closed on purpose isn't lost, it rests. A picture that still waited then hears
that the camera is busy, and one asked for later is a single still.

**What a hung camera said last still counts.** The program writes how warm the chip is after each picture. If it writes a
hot number and then hangs, no whole picture ever carries it. So the read or the opening that is called off then ends in a
`FeedCalledOffException` with that number, the `TimedOut` failure takes it along, and the heat judges it as it would any
other. A camera at 60 °C that hangs is too hot, and not only broken.

**A camera that goes quiet has failed too.** While it is open the reader gives it 2 s for each picture, and every picture
starts that time again. When it is over the program is ended and the camera is lost, with the cause `TimedOut`. A camera
that sends too fast is no failure: every picture is read all the same.

The first picture of an opening has a longer limit of its own, 7 s from the moment the program is started. That picture is
the one that opens the camera, so an old one from before the call doesn't count and gives no more time. An opening without
it in time is ended as `TimedOut` too, and only who waited for it hears so. It is no loss, since the camera was never open.

**Nobody waits longer than 4 s for a picture of an open camera.** A camera can go on sending and still give a caller
nothing, when every picture it sends was taken before the call. It isn't quiet, so the 2 s never pass. Whoever has waited 4 s
ends such a camera, a proof as much as a picture. It is then lost as `TimedOut`, and everyone who waits hears so once the
program is gone. A caller who gives up before that says nothing about the camera, which stays open.

A proof or an opening that waits for the camera to open has those 7 s first. When the camera then opens on a picture too
early for it, its 4 s begin at that moment, and at the end of them it ends the camera just the same. Only a picture that
joined an opening may not. It leaves 4 s after its call, as from a busy camera, even when the camera has opened meanwhile,
and the opening goes on to its own 7 s.

Two waits have no number here. An opening or a proof that finds a single still running, or a camera being closed, waits for
that program to go, and how long that may take is for whoever fills those two ports to bound.

All these numbers stand in `FeedLimits`. It refuses a quiet no longer than an exposure, an opening no longer than a quiet,
and a wait no longer than a quiet, so a camera that went silent is always found by its silence first.

Nobody has to ask for a picture to learn of a loss. The driver asks the port for `Lost` at each health check, before each
picture and when a trial may be due, so the module is down from then on, and part 25 tells how a trial brings it back and
who writes the loss down.

**The driver is the one way to hold it open.** `CameraDriver` fills the contract's `IStaysOpen`, and `CameraHolding`, in
`Camera/Holding/`, lets one owner in at a time. An opening through it meets the same questions a photo does: a loss is
noted first, and a module that is down refuses, so a lost camera stays shut until a trial has proved it. Then the heat is
asked whether the camera may be open. The hold it gives is a `HeldCamera`. It is handed every picture as it comes, the
first one too, and a photo that somebody else asks for meanwhile is one of those same pictures. So there is never a second
program.

Every word of that owner names the moment until which it wants the camera. The camera closes by itself at that moment, or
when the owner says nothing for 5 seconds, whichever is first. Should the timer for it come late, on a computer that is too
busy, the next word is checked against that time as well and closes the camera, so no late word gives it more. When it
gets too warm it closes whatever the owner says, and the end says so. When it is lost while nobody asks anything, the
end of the hold notes that loss. After every hold the camera rests for 5 seconds before it is opened again, and single
stills may still be taken then. A letting go waits 7 seconds at most, longer than the 5 the program's end may take, and a program
still there after that makes the module down for `CannotClose`. Over a camera that only takes single stills `CanStayOpen` is no, and an opening is refused.

On the device a watch asks for that, and with `CameraFeed:AlwaysOn` the device itself does between watches. Both settings
are off as shipped, and then a real camera that can stay open is opened by a proof alone and closed again.

**On the board the port is filled by `RpicamFeedPort`,** over Raspberry Pi's video program. It starts one `rpicam-vid`,
which sends one JPEG after another on its output, each with a few lines of text after it that say when the sensor took
it, how warm the chip was and whether the light has settled. It uses the still's own size, quality, lens place and way
of sitting, so a picture looks the same whichever way it was taken. None is started beside another camera program: the
port looks first, with the very look the single stills use, before the opening's 7 s begin.

`FeedOutput` cuts that stream into pictures by walking the JPEG's own parts, so an end marker inside a thumbnail ends
nothing. A picture over `CameraStill:JpegCapBytes` ends the camera as `JpegOversized`, bytes that are no picture as
`JpegInvalid`, and a text that is missing, longer than 64 KiB or without a time as `TimeInvalid`. So does a picture with
the same moment as the one before it, or an older one, so a camera that keeps sending one old picture is found out by
itself. Only one finished picture waits for the reader, and beyond it the program itself has to wait. What the program
says on its errors is always read, and the last 16 KiB kept.

**The program is asked to end.** It gets an "x" on a line of its own and 3 s to go, and is still read meanwhile, since
one that is stuck on a full pipe would never read the asking. Then it is killed and has 2 s more. When the service lets
the port go, a program that still runs is killed at once, and no other can be started. A board with no memory free for
the pictures, `NoCameraMemory`, is tried once more after a second when at least 3 of the 7 s are left after that pause.

**The first pictures may be too dark or too bright.** The camera sets its light while it runs. Until it says that this
has settled, `SettledPictures` marks each picture with `IsLightUnsettled` and judges whom it is for, a `PictureFit`.
Whoever holds the camera open gets each one as it comes, the first too, since what moves in front of it won't wait. A
single photo that somebody asks for waits until the light has settled, as its answer has no word for the mark. A proof,
which only asks whether the camera works, takes any. All of this lasts 2 s at most from the first picture. After that
everybody gets every picture, still marked until the light has settled.

**A nearly black picture goes to nobody but a proof, and the next one is taken.** Nothing decodes the picture for that.
The camera works its `Lux=` out from how bright the picture is, how long it was exposed and its gain, so `StillMetadata`
turns that round: lux times microseconds times gain, measured against the reference picture in the camera's own tuning
file, `imx708.json`. What comes out is about the mean of the picture as a share of white. Below 1 % it is nearly black.
On the bench the black first pictures had 0.14 %, and the good ones 9 and 10 %. A picture that says no brightness isn't
known to be black and goes out. In a place so dark that every picture stays below 1 % the first one given comes after
those 2 s, unless the camera says sooner that its light has settled.

**Each opening is one line in the log.** `OpeningTimes` takes when it began, when its first picture was given and when
its light had settled, and the driver notes them once: as the light settles, or at the end of an opening that never came
so far. A refusal is no opening and has no line.

**One pace serves for settling and for keeping,** since the program can't change it while it runs. `FeedSettings` holds
it, two pictures a second unless set, from two to ten. An open camera is lost after 2 seconds without a picture, and at
one a second a single late picture would come close to that. At ten a second on the bench the light had settled by the
ninth picture, in daylight, and the camera's chip reached 48 °C in little over a minute. At two a second the
first picture came 3.3 s after the program's first line, at four 1.8 s and at ten 0.9 s, since the camera leaves out its
first six. At two the light was said to have settled with the fourth picture given, 1.5 s after the first, and at four
0.75 s after it. The first picture given was by then exposed within 2 % of the settled ones.

The device service makes this camera only when `CameraFeed:KeepOpen` is on, which it isn't as shipped. All of it has run
over pretend hardware and over the tests' own stand-in for the program, and never yet on the Eye. The pretend camera
that is kept open is on [the pretend devices' page](Nagwag.Devices.Emulators.md).

### 36. How warm the camera may get

A camera that is kept open warms up, and so does the Pi that turns its pictures into JPEGs. Two chips are watched for that:
the Pi's own, whose thermometer part 34 tells of, and the one in the camera, which can say how warm it is with each photo.
Say the Pi is at 60 °C and a photo says 48. The Pi is fine, but the camera is too warm, and the worse of the two decides.

**Every camera the driver runs obeys this rule,** the Eye's own, which takes its photos one by one, as well as the one of
part 35, which can stay open. The rule is told the same on both: each photo says how
warm the camera was, and `HeatWatch`, which the driver starts, passes on the Pi's readings and looks at the camera's
power. So the Eye takes one photo in ten seconds when it is too warm, or when nobody can tell, and none at all when it is
too hot. A photo that is already being taken is never cut off for the heat: it is one photo, and it ends by itself.

| | The Pi's chip | The camera's chip |
|---|---|---|
| Too warm, so fewer photos, one at a time | from 70 °C | from 48 °C |
| Too hot, so no photos | from 75 °C | from 50 °C |
| Cool enough again | under 65 °C | under 45 °C |
| A number it can give at all | from -20 °C, and under 100, but never 0 | from 1 °C to 127 |
| How old its last number may get | 32 seconds | any age while it rests |

![The camera is normal and may stay open until a chip is too warm, at 70 °C on the Pi or 48 °C on the camera, or a reading is unknown, and then it takes one photo in ten seconds, until both chips have been cool for two minutes. At 75 °C or 50 °C it takes none, until it has been switched off for ten minutes and its cooling photo reads under 45 °C beside a Pi under 65. When neither chip can be read it takes none either, until the same rest, the Pi under 65 for two minutes and a cooling photo](diagrams/Nagwag.Devices.Drivers-heat.svg)

`HeatLimits`, in `Camera/Heat/`, holds the six limits and every time of the heat that this part speaks of. Both ranges
are the contract's `ThermometerRange`, and the Pi's 32 seconds are those of part 34. All of them are in code, and only
`HeatLimits` can make a set of limits, so no setting reaches them.

`HeatRule` is handed one reading after another, with `JudgePi` and `JudgeCamera`, and answers with a `HeatStage`: `Normal`,
`Warm`, `BothLost` or `Stopped`. It has no clock of its own. Whoever hands it a reading says when that was. It has no lock
either, so it is asked by one at a time, and in the order things happen. Each limit counts from its very number, so 70 is
too warm and 69.999 isn't, and one reading is enough to make it worse.

**The way back is longer than the way in.** Both chips must be under their own lower number, and each for 2 minutes by its
own readings, since a camera that opened again right under 48 would soon close again. One number that isn't cool enough
starts those 2 minutes anew. A stop doesn't end because the chips are cool: the rule stays at `Stopped` until the camera
has taken one photo for itself.

**A camera that was too hot comes back by one photo of its own,** the cooling photo. A camera that is off can't say how
warm it is, so somebody has to ask it once. That is safe only after a good rest. The photo may come when the camera has
been off for 10 minutes since the stop, and the Pi's chip is known to be under 65. Say the Pi reached 75, is back at 60 a
minute later, and the first look finds the camera off then. Ten minutes after that look the photo is due, and not a
moment before. Had the camera been off for an hour when the Pi got too hot, it would still wait 10 minutes from there. A
camera whose power nobody can read never gets that far.

What the photo says decides. Under 45, and with the Pi still cool as it ends, the stop is over. The camera is `Warm` then,
so it takes one photo in ten seconds, and `Normal` comes only once both chips have been cool for 2 minutes. How cool the
camera was before the stop shortens none of that. At 45 or more, with no number, or with one no camera can have, the
camera stays stopped and rests for 10 minutes more. The same goes for a photo that failed, whether or not a look saw the
camera on meanwhile. So a camera that stays warm is asked once in about ten minutes, for as long as that goes on.

Only that photo ends a stop. One that was under way as the stop came may well say 40, and it changes nothing. That goes for
the cooling photo itself as well: when one of the two is read too hot while it is being taken, it ends nothing.

Nobody gets the picture. It is a trial like any other, so the driver takes it through `ProveAsync` and lets it go, and the
one trace is a line in the log. The camera is never opened for it: it takes one single still. Since it is a photo like any
other for the pace, somebody who asks 9 seconds later hears that one second is left. The stop holds for everybody else
until then, so whoever asks for a photo or for how light it is hears that the module is `overheated`.

A camera that was too hot at its start has had no chance to prove itself. Its cooling photo is then its first proof too,
and if that one fails, the next comes after ten more minutes. That photo can also come whole and cool after its caller
left, at a deadline say. It then ends the stop but proves nothing, so the camera owes one more photo, 30 seconds later,
until one has proved it. A start whose photo failed owes one in the same way, and when that camera gets too hot
meanwhile, its next try waits for the ten minutes too. A start that could read neither the Pi nor the camera needs none
of this. Its photo came, only without a number, so the camera is proved, and it comes back like any other that nobody
could read.

**A number that is missing, or that no such chip can have, is never cool.** A camera that says 0, -20 or 250 has said
nothing, so too warm stays too warm. When nothing was too warm, a lost reading takes the stage away: the rule then answers
with none, and nobody may take that for `Normal`. The Pi's reading is lost once its last good one is more than 32 seconds
old, counted from the start of that read, so two reads that fail between good ones lose nothing. When it can be read again
it goes the way back as if it had been too warm, since nobody saw what it did meanwhile, and until then the rule answers with
none. A start whose first read of the Pi fails goes the same way. So none always means that something couldn't be read, and
`Warm` that a number was too warm.

**A photo that comes without a number is a lost reading too.** The next number the camera can have ends that at once.
When nothing was too warm, up to 47 it is `Normal`, and from 48 it is judged by the limits. Resting doesn't end it. A
camera nobody has asked yet is another matter, for it can't say anything before its first photo. Until then the Pi's chip
decides alone.

**A photo nobody gets still says how warm the camera is.** One whose caller left runs on and comes whole, and its number,
or the lack of one, counts as any other's. A photo that failed may have said its number first, and that one counts one way
only: it can slow the camera, stop it, or begin the 2 cool minutes anew, and it never makes anything better. A cool number
from a photo that failed is no news of a camera that works, and a failed photo without a number is no lost reading. It is
counted, though, for what comes next. `JudgeFailedPhoto` holds that.

**A broken camera beside a Pi that can't be read is tried less often.** A broken camera is tried 30 seconds after its last
try has ended. By default a try lasts 9 seconds at most, so the camera is on for less than a quarter of the time. While the
Pi can be read, one that gets too hot stops the camera, as ever. When the Pi can't be read either, and the camera's photos
fail before they say a number, nothing would. So once two such photos in a row have failed, `MostSilentFailures`, the next
try waits until the camera has been seen off for ten minutes. `IsBlindAt` says when that holds, and `HoldsBackATry` of
`CameraHeat` adds the rest. Both numbers stand in code, so no setting reaches them.

Only a photo whose own program had the camera counts, which `HadTheCamera` of the failure says, whoever asked for it and
also when that program then wouldn't end. One that couldn't start, or that met somebody else's program, warmed nothing.
A photo that says a number the camera can have begins the count anew, whether it failed or came whole. A photo that came
without one is a lost reading, and the stricter rule below holds for it.

This never keeps a camera down that could come back. As soon as the Pi can be read again, the next try comes at the usual 30
seconds. When the Pi stays silent it comes after the ten minutes, and if the camera was mended meanwhile it is back,
slowed, for as long as the Pi is silent. One good reading of the Pi gives the usual pace back only while it counts, 32
seconds, and the silent photos before it aren't forgotten. The ten minutes need somebody to see the camera off, as after a
stop. So when the Pi can't be read, and neither can the camera's power, the camera stays down until one of the two can be
read again, and then it goes on by itself.

**When the Pi can't be read either, nobody knows anything of the heat,** and the rule answers `BothLost`: no photo at all. It
answers so too when a photo without a number comes before the Pi was ever read. That doesn't end because one of the two can
be read again.

It ends by a cooling photo as well, but by an easier one, since nobody ever read that the camera was too hot. That photo
comes once the camera has been off for 10 minutes since both were lost, and the Pi has been under 65 for 2 minutes. The Pi
gets those 2 minutes here because nobody saw what it did meanwhile. Say the Pi can be read again after 9 minutes: the photo
then comes after 11.

This time the photo needs no number. When it has none, the camera is slowed and says `heat_unread`, and each photo asks for
the number again. That can go on for good, at one photo in ten seconds, and the camera never stays open. If it was `Warm`
before both were lost, it is `Warm` again, until cool numbers end that. When the photo does have a number, a cool one too,
the camera is `Warm`, never `Normal` at once. At 50 or more it stays stopped, as too hot now. The Pi must still be cool as
the photo ends, or it changes nothing, and the next one comes after ten more minutes. So it goes too when the photo failed.

**Read too hot comes first.** When both were lost during such a stop, or one is read too hot after both were lost, only the
harder way is left. The 10 minutes count from the reading that was too hot, and the photo has to say under 45. A Pi that is
cool never ends that alone. The photo that does end it ends the other too, since both have then given a cool number.

**A camera at rest is never lost, however long it rests.** What it said before the rest says nothing of it now, though, as
it still warms up from the Pi, the day and the sun. So after too warm the first number of its next photo is asked for. If
the camera had rested for at least 2 minutes, that one number under 45 is enough. After a shorter rest it only starts the 2
minutes, and a later number has to be cool too. The cooling photo after a stop is the one that gets no such short way: its
number starts the 2 minutes, however long the camera had rested.

A rest is counted by `CameraRest`, in `Camera/Heat/Power/`, from looks at the camera, handed in with `TakeLook`. It begins
with the first look that finds the camera's program gone and its power off, never with the program's own end, since the power
goes off seconds later. Any look that finds the power on, or can't tell, begins it anew. `WakeCamera` ends it, just before a
program of the camera begins. `RestAt` says how long it has lasted.

Only a rest needs the power off. A camera whose program is gone says nothing new whatever its power, and one that may still be
on can only be warmer. So any look that finds the program gone makes its last number worth nothing, and after too warm the
first number of its next photo is asked for just the same.

The camera's temperature is `SensorCelsius` on a `CameraStill` and on a `FeedPicture`, just as the camera gave it. A photo
without one says so, and never repeats the one before. With the real camera, `StillMetadata` reads it from the text the
utility writes after the picture, as part 24 tells, and leaves out a number that no such chip can have.

The other thing to know is whether the camera has its power at all, since only a camera that is off cools down by itself.
`ICameraPower`, in `Camera/Heat/Hardware/`, is the port for that, and it only looks. `CameraPowerReader`, in
`Camera/Heat/Power/`, is what to ask. It answers `On`, `Off` or `NotKnown` within 2 seconds. A switch that refuses, throws or
hangs is `NotKnown`, never `Off`, because that camera may well be on. While a read is out, one that hangs too, no other begins
beside it, and whoever asks then hears `NotKnown` at once. So of two who ask at the same moment, one hears the switch and the
other `NotKnown`.

On the board, Linux switches the camera's chip by itself: on for a picture, and off a while after the last one.
`SysfsCameraPower`, in `Camera/Heat/Hardware/Power/`, reads which it is and turns nothing. The kernel lists the chips of the
Eye's kind of camera under `/sys/bus/i2c/drivers/imx708`, and the camera's is the one whose name ends in its address,
`-001a`. The word in its file `power/runtime_status` is the answer: `active` is on and `suspended` is off. Any other word is
`NotKnown`, `suspending` too, since that chip may still have its power. So is a file that isn't there, no such chip, or two
of them, since one that is off says nothing of the other.

**Many know something of the heat at the same moment, so one object keeps it all.** That is `CameraHeat`, one for each
camera, and only it asks `HeatRule`. Say a photo's 50 is being handed in while somebody asks what the camera may do. The
question waits its turn, and hears that the camera stops. Each call is one step under one lock, and it takes the time
there, so the rule hears everything in the order it happened. It calls nobody while it holds that lock. So the camera
that stays open may tell it something under a lock of its own, and the two can never wait for each other.

It hears each program of the camera begin, with `BeginProgram` just before the start, and end, with `EndProgram`, once
and however that went. For a photo that is taken by itself, `MeasuredStills` tells it so. That is a thin layer around
whatever takes the still, which also hands in the number the photo came with, whether or not its caller is still there,
and the number a photo that failed had said. Only then does it ask whether the caller has left, and ends their call as a
cancellation, so a photo that came too late proves nothing and clears no failure. A request the camera can't follow never
gets that far. `MeasuredStills` asks the stills' own `Allows` first and refuses it, so the heat hears of no program and a
camera that rests goes on resting. The driver begins no rest between two photos for it either, nor for a picture an open
camera refused. For the
camera that can stay open, `FedCameraState` tells it as its program starts and once that is over, and hands in what each
of its pictures says. Whether a camera can stay open is what `CanStayOpen` says. The driver tells it on to the device, as
`MayKeepItsModuleOpen`, and that answer never changes, however warm the camera is. The driver puts the layer around one
that can't, and one that can does so itself for its single stills. Such a camera names its own heat in `OwnHeat`, and
the driver refuses to be made with any other, so the two never go by different ones.

**What each stage allows stands in one table,** `HeatAllowance`, in `Camera/Heat/Allowing/`. Both the open camera and
the driver ask it, so what the camera does and what its health says can't drift apart.

| The rule says | It may stay open | A single still | Its health |
|---|---|---|---|
| `Normal` | yes | yes | ok |
| `Warm` | no | yes | degraded, `overheated` |
| none, one of the two can't be read, or nobody watches | no | yes | degraded, `heat_unread` |
| `BothLost` | no | no, but for the cooling photo | unavailable, `heat_unread` |
| `Stopped` | no | no, but for the cooling photo | unavailable, `overheated` |

`IsCoolingPhotoDue` says whether that one photo may come now, and `MayProveItself` is what a start or a trial goes by. A
caller's photo goes by `MayTakeStills`, which stays no. `IsTryHeldBack` says that a trial must wait though the table gives
it a still, as for the broken camera beside a silent Pi above. The driver asks once more just before every still, with
`ThrowIfItMayTakeNoStill` of its `CameraStanding`. That is the only question a start meets, and it holds for whoever was let
in just before the Pi was read too hot, or fell silent. It is asked once the driver has written down that a still begins, so
a start that is refused owes its proof all the same, and comes back by its cooling photo. A camera that can stay open asks
again under its own lock as the photo begins, so a trial that had to wait for something takes none when the Pi got warm
meanwhile.

The cooling photo also needs somebody to watch. When the heat watch is stuck or gone, `IsCoolingPhotoDue` says no from the
moment its last round is more than 32 seconds old, however long the camera has rested, and yes again once a round has
ended. The Pi that was cool then may be hot by now, and nobody would see it.

And it needs the camera seen off for its ten minutes. When its switch can't be read, nobody sees that, so such a stop never
ends by itself. The camera says so: `ReadFrom` puts `camera_off_unseen` beside the reason in the health of a camera that may
take no still, and both refusals hand the two on together, `Refusal()` and the driver's `ThrowIfDown`. If one of them left
it out, the part's health would go back and forth between a refused photo and the next health check. Only a stop says it. A
camera that is slowed gets out of that by its photos, and a broken one that waits for its next try keeps its own reason
alone.

Say the camera is open and a picture says 48. The picture is given to nobody. The camera is told to end there and then,
and whoever waited for a picture, or to open it, hears at once that it is held back, as the contract's
`CameraHeldBackException`, however long the program takes to go. Where no still is allowed either they hear that the
module is down. A proof waits on until the program is gone, and then takes one single still if it may. While the program
is still there nothing starts beside it, and the camera itself answers whoever asks for a picture that it is busy, or
that the module is down where no still is allowed. Nothing failed, so no loss is kept, nothing is noted and the 30
seconds of rest before a trial don't begin.

**A slowed camera takes one photo in ten seconds,** whoever asks for it. That is every camera in the table that may take a
single still and may not stay open. The driver holds that pace, in `CameraModuleState`, so it counts a caller's photo, a
trial's and the start's own alike. The ten seconds are `HeatLimits.RestBetweenSlowedPhotos`. They count from the end of the
last photo, good or failed, by the count that never jumps, so a clock set an hour on changes nothing. A photo asked for
sooner is refused before any program starts. Its caller hears a `CameraHeldBackException` that says `TooSoon`, with the
time left, and in whole seconds that is rounded up, so it is never 0. While a photo is still under way nobody can say how
long is left, so a second caller hears that the camera is busy. Asking and counting are one step under one lock, so two
who come at once never both get in.

A refusal is no failure. The health stays as it was, no trial is owed for it, and it begins neither the ten seconds nor
the 30 of rest anew. The camera takes no photo of its own to keep the pace: with nobody asking, it takes none. A look at
the light is no photo, so it is never refused for the pace.

When the heat closes an open camera, that counts as the end of a photo, from the moment it is decided. `FedCameraState`
tells `CameraHeat` that moment, and the driver reads it with everything else in its `CameraStanding`. So whoever waited for
a picture hears `TooSoon` from the driver, with the ten seconds that are left, though the camera under it says
`KeptClosed`. Only who asks the camera itself to open hears that. A camera that was closed for any other reason begins no
ten seconds. A trial comes only once the ten seconds are over as well, or it would be refused.

**An open camera asks about its heat at every picture, and checks itself once a second beside that,** from the moment its
program is started, so it doesn't matter which of the two chips it was. A picture may not come for a while, and the Pi
may get too hot just then, so the heat is asked between the pictures and before the first one too. The
check is a beat of its own beside the reader, `HeatLimits.OpenCameraCheckPeriod`, and never a second read. A camera that
may no longer be open is told to close there and then, exactly as at a picture, and whoever waits hears the same. That is
decided once. The checks and pictures that still come while its program goes don't move that moment, so the ten seconds
count from the first. The last check is over before the program is ended. Should the check itself break, the camera is
closed as one that failed, since a camera nobody checks may not stay open.

Every picture says how warm the camera is, also one that nobody may have: one from before the call as the camera opens,
or one whose time is broken. When a picture that isn't whole, or has no time, ends the camera, the warmth it said is judged
before anything else is decided. So a camera that was too hot closes as too hot and rests its ten minutes, and never
counts as one that only broke and is tried again after 30 seconds. A failure that says no warmth is only a failure.

One picture of an open camera without a number is no lost reading, since the next comes soon after. `PictureWarmth`, in
`Camera/Feed/State/`, keeps the time. When 5 seconds have gone by since the last number, or since the first picture when
none had one, the reading is lost and the camera closes, at that picture or at the next check. A number no camera can have
doesn't begin those seconds anew. A single still has no next picture, and neither has a proof that closes the camera behind
it, so one without a number is lost at once.

A camera that sends no picture at all is another trouble, and has another reason. It is lost after its 2 seconds of quiet,
as part 35 tells, its health says `no_response`, and it owes its trial 30 seconds later. Its silence is never taken for a
missing number, not when the Pi can't be read either, or it would rest for ten minutes as a camera nobody can read.

While it may not be open, an opening is refused the same way and starts nothing, and a proof or a trial takes one single
still, which clears an older loss when it is good. A camera that may take no still owes no trial until its cooling photo
is due, and that one photo then clears a failure as well.

Two things can hold a camera back at once, and its health names one. A camera that can't be closed comes first, then
somebody else's program. Then comes the driver's own stop, and after it a camera that is too hot, since no trial can come
before that is over. Next is how it failed, then a start that never proved it, and that it is only slowed comes last.

**A camera that can't be closed takes no photo at all,** and its health says `cannot_close`. That happens in two ways.
Its program won't end, or its program is gone and the camera is still switched on 10 seconds later. `ClosingWatch`, in
`Camera/Heat/Power/`, keeps all this behind `CameraHeat`, from the same looks that count a rest.

A healthy camera stays on for about 5 seconds after each photo. The sensor's own driver in the kernel sets that, in
[`imx708.c`](https://github.com/raspberrypi/linux/blob/rpi-6.12.y/drivers/media/i2c/imx708.c). It was measured once on
the real Eye, on 27 December 2026: a cool camera, at 35 °C, went off between 4.7 and 5.8 seconds after its program was
last seen, after one photo. A warm camera and the end of an open one haven't been measured yet.

So the 10 seconds count from the end of its last program, and one that takes a photo every 6 seconds never gets there.
When it was seen off since then, they count from the first look that finds it on. Another program at the camera keeps it
on as well, so a round that finds one starts the count afresh, and somebody else's photo is never taken for a camera
that stays on.

A look that can't be read says neither on nor off. It begins nothing and ends nothing. So if the camera's power can never
be read, a camera that once couldn't be closed takes no photo until the service starts again. That is the safe side.

It ends in one way. A look finds the camera off with no program there, the 30 seconds of rest go by, and one trial photo
comes back. That the program went is not enough, and nor is it that the camera went off. That holds for the Eye's own
camera too, and for somebody else's stuck program: once a look finds that one gone, the camera must still be seen off.

Looking at the camera's power takes a while, and a photo can come and go meanwhile. The look would then say that the
camera is off, though it has just been on. So whoever looks says so first, with `BeginLook`, and hands in what it found
with `TakeLook`. When a program began or ended in between, that look counts for nothing, and the next one starts the
rest. Otherwise the rest begins as the look is handed in. A program that couldn't be ended may still hold the camera, so
while the port says that it holds one, no look starts a rest.

**Somebody has to go on asking, photo or no photo.** That is `HeatWatch`, in `Camera/Heat/Watch/`. It goes round once as it
starts and then every 10 seconds. In a round it reads the Pi's chip and looks at the camera's power, side by side, so the
two take 2 seconds at most and not 4. A slow round doesn't put off the next one.

The camera's driver starts it before its first photo and ends it last, as part 25 tells, so nobody else has to think of it.
The driver is made with the watch, and takes the camera's heat from it, so the two can never tell of different ones. The
device service and the bench runner make it over the board's own files. A file that isn't there is a reading that doesn't
come, never a camera without a watch.

The start's photo waits for the first round to end, and for its end, never its beginning, since a round that has only
begun has read nothing. A round is over as soon as both its reads are in, and the wait is over with it. It is bounded at 2
seconds, `HeatLimits.FirstRoundDeadline`, so a read that hangs keeps no camera from its photo. A camera that can stay open
is then opened for its proof when the Pi is cool, and one beside a Pi that is too hot takes no photo at all. If those 2
seconds went by with no round ended and nothing too hot was read, nobody can say that it is cool. Such a camera can't be
opened yet, so it proves itself by one single still instead, and its health says `heat_unread` and only slowed until the
round has ended. A camera of single stills waits the same way and goes by the same table: it takes its photo beside a Pi
that is cool, warm or not read yet, and none beside one that is too hot.

A read that hangs costs only its own answer. Say the Pi's thermometer hangs for an hour. The rounds go on, the looks at the
power too, and the Pi counts as unread once its last number is more than 32 seconds old. Until then that number still lets
the camera go on, but it is no new reading. So the watch hands in a number only once, by when its read began, and counts a
number it has seen before as a read that didn't come. Were an old 64 taken for a reading of this round, it could end the 2
minutes of cooling down, and it would never get too old.

What it finds of the camera's power it doesn't tell `CameraHeat` itself. It hands each look to whoever started it, the
driver, since only that knows whether another program is at the camera. So a program that takes the camera is found within
10 seconds though nobody asks for a photo, and the health says `in_use`. The driver first decides all that a round shows and
only then writes a note of it. If the round breaks, it tells `CameraHeat` that nobody knows, which ends the camera's rest,
notes that once, and the watch goes on.

A round only hands its note over, as section 25 tells. So a journal that hangs, for good even, holds up no round: the
next ones go on looking, and a camera that turns too hot meanwhile is still closed in the round that sees it.

A loop that is stuck looks just like one that has nothing to say. So `CameraHeat` keeps when the last round ended, in
`LastRoundEndedAt`, and never when one began. Once that is more than 32 seconds ago, `HeatLimits.LongestUnwatched`, nobody
is watching any more, and `CameraHeat` answers "not known" where it would have said `Normal`. The same holds before the
first round has ended, since an answer that is missing is never a cool one. So an open camera closes within a second after
those 32, however cool its own pictures say it is, and from then on it takes single stills, slowed, with `heat_unread` in
its health. The Eye's own camera, which never stays open, is slowed at that same moment. What was too warm or stopped stays
so. And a camera can be opened only once a first round has ended.

A second start does nothing. Its stop begins no other round and waits for the one under way, for 2 seconds at most. A look
that comes back once the stop was asked for goes to nobody. A watch that was stopped can't start again, and says so by
throwing.

**A person wants to know it too, in numbers.** Say the Eye takes no photos and somebody asks why. The driver's
`ReadWarmth()`, the contract's `IReportsWarmth`, tells how warm both chips are, what each is held to, what the heat lets
the camera do, and when the last stop began and ended. It asks no thermometer and takes no photo. It says what is known
already. The device's health serves this answer, at `nagwag://health`.

All of it is of one moment. The watch may read the Pi at 75 °C just as somebody asks. Told in two pieces, they could
hear of a cool 60 beside a camera that is stopped. So `CameraHeat` gives the whole answer in one hold of its lock.

`WarmthNotes`, in `Camera/Heat/Telling/`, is what remembers it. `CameraHeat` hands it whatever it hands the rule, and
what the rule then said. It only listens. The rule never asks it, so what a person is told can't change what the camera
may do. The camera's health asks it one thing, whether anybody can see the camera off, and only to say so.

A number is told with its own age for as long as the rule may go by the Pi's last one, 32 seconds, that age included.
After that there is none, and the answer says why. The Pi's chip is `not_read_yet` before its first read has come back,
and `unreadable` ever after. The camera mostly has no number, because its chip says something only with a photo. While a
program of the camera is there, and before anybody has looked at its power, that is `not_read_yet`. When it was seen
switched off it is `resting`, and that takes three things: the last look that could read the switch saw it off, that was
no more than 32 seconds ago, and no program has begun since. Anything else is `unreadable`, so a camera that may be on is
never said to rest. A photo that failed can have said a number first. That one is told as well, since it may be the very
one that stopped the camera. A photo that came without a number takes the old one with it, however young that was, and the
camera's chip is then `unreadable` until a number comes or a look sees the camera off. A failed photo that said nothing
leaves the old one standing.

A stop begins when the heat first allows no photo, too hot or with both chips lost. It ends when it allows one again. When
both were lost and the Pi is then read too hot, with no photo in between, that is one stop. The Pi's last number can also
get too old while nothing is read. Then the stop begins as somebody next asks what the camera may do. Both times are the
Eye's time of day, and only the newest stop is kept, until the service starts again.

`SeesTheCameraOff` says whether anybody can see if the camera is off. It turns to no when its switch wasn't read for more
than 32 seconds. A camera that is on is seen very well, so that is a yes. So is a look that a photo came in between of: it
says nothing of the camera now, but it did read the switch. Before the first look it is a yes too, since nothing says
otherwise yet. When that first look can't read the switch it is a no at once, for there is no earlier one that still counts.
A stop is stricter. When a look that can't read the switch ends a rest the camera had begun, it is a no from then until the
camera has rested its ten minutes again, or the stop ends, since a switch that misses now and then would otherwise keep the
camera stopped with nothing said. The rest and the stage go on as they would.
The `camera_off_unseen` in a stopped camera's health goes by this same answer, so the two never disagree.

A watch that can't start at all will never read anything. The driver says so with `HearThatNobodyWatches`. From then on
both chips are `unreadable`, never on their way, and nobody sees whether the camera is off.

*Decided in:* [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) and
[decision record 0006](../adr/0006-what-nagwag-may-do-alone.md).

## Structure

| File | What it holds |
| --- | --- |
| `InfraredLights/Hardware/ILightsHardware.cs` | The lights' port: `Limits`, `SwitchAsync(output, token)`, `ReadOutputAsync(token)`, `ReadAsync(token)` and `AssertInhibit()`; what it reads and switches are the contract's `LightsReading` and `LightsOutput` |
| `InfraredLights/Hardware/LightsLimits.cs` | The fitted parts' limits, refused when they don't hold together; `Provisional`, the reasoned values the pretend lights state until part 7 |
| `InfraredLights/OnAdmission.cs` | Whether an *on* may switch: the first check, the marker saved, the last checks, and the marker cleared again for an *on* refused or given up before its switch |
| `InfraredLights/InfraredLightsDriver.cs` | The lights, protected: `QualifyAsync`, `TurnOnAsync`, `TurnOffAsync`, `ReadOutputAsync`, `CheckHealthAsync`, `AssertInhibit`, `StopAsync`, and `IRecommissions` explicitly, each operation under the one turn through `InTurnAsync`; `IsQualified`. It is still named for the infrared light the Eye no longer has |
| `InfraredLights/ProtectionState.cs` | What the driver holds, and the health it comes to; `SaveProtecting`, which locks out on a failed save, `TrySaveDiagnostic`, which never does, `LoseMonitoring`, `MarkMonitored`, which also keeps whether the current was measured, the heat and exposure holds, the inhibit and stop marks, the dark check's sight, `ThrowUnlessOnMayGoAhead`, and `ThrowUnlessReadMayGoAhead`, which the two caller reads share |
| `InfraredLights/Loop/LightsMonitor.cs` | The watch over the hardware: `ReadFirstAsync` at qualification, `Resume`, the one rule by which a kept reading decides whether the current was measured, `Start`, each pass, `IsFresh`, `RunningTime`, `LastBoardCelsius`, and `ReadLatest`, the last trusted pass from memory |
| `InfraredLights/Loop/SafetyLoop.cs` | One pass every period on the given clock; `HasEnded` and `IsRunning`; let go, it waits for a pass under way at most its given wait |
| `InfraredLights/Loop/LoopWatchdog.cs` | The stamp, `Stamp` and `IsFresh`, and a timer that calls monitoring lost when it is stale or the loop has ended |
| `InfraredLights/Time/RunningTime.cs` | The time the loop watched; `After(sinceLastPass, period)` and `Holds(earlier, window)` |
| `InfraredLights/HistoryLocation.cs` | The history's `Folder`, empty for none, and its `WriterSource`, asked for only when a save is needed |
| `InfraredLights/Commissioning/IRecommissions.cs` | A person's reset, `RecommissionAsync(token)`, which from an empty folder is installation |
| `InfraredLights/Commissioning/RecommissioningAnswer.cs` | `Done`, `Failed` or `Uncertain` |
| `InfraredLights/Commissioning/Recommissioning.cs` | `RunAsync`, under the driver's turn: the folder named and the hardware checked, then installation, taken up at once, or the audit, the pending record, the new generation and its commit, answering done, failed or uncertain |
| `InfraredLights/History/ProtectionHistory.cs` | `Generation`, `MayBeOn`, the marker, `CoolingOpen`, `Lockout`, `OverCurrentLatched`, `HeatLatched`, `RunningTime`, `Trips` and `Exposure`; `Installed`, the first generation; `MayHaveHeated`, `WithTrip`, which latches the trip's kind, `SwitchedOff` and `CountOf` |
| `InfraredLights/History/Trips/TripRecord.cs` | One trip: its `Kind` and the running time it happened `At` |
| `InfraredLights/History/Trips/TripKind.cs` | `OverCurrent` or `Heat` |
| `InfraredLights/LightsSwitch.cs` | The one bounded read-back, `ReadBackAsync`, and the switch within its deadline: `EstablishOffAsync`, off proved by its read-back, the inhibit asserted when it can't be, `TryEstablishOffAsync`, `SwitchOnAsync` and `ThrowIfHanging`, each remembering a call it walked away from |
| `InfraredLights/Protection/DarkCheck.cs` | While the marker is clear, the current checked against the dark current first, then the output read back through `LightsSwitch`: lit while off is inhibited, a hardware fault and a saved lockout, and read-backs failing past the stale age inhibit too |
| `InfraredLights/Protection/InhibitLatch.cs` | The one way the driver asks for the inhibit: `Assert`, which throws what the hardware threw, `TryAssert`, which never throws and notes a failure once, and `RetryIfOwed`, run by each pass and each loss for an inhibit the hardware didn't take |
| `InfraredLights/Protection/OverCurrentProtection.cs` | The over-current trip, from each pass's reading |
| `InfraredLights/Protection/HeatProtection.cs` | The heat trip, the ambient hold, cooling after use, clearing after the hold, and `CountInterruptedCooling` at the start |
| `InfraredLights/Protection/ExposureWatch.cs` | The exposure record, saved at an exposure's start and end, and owed, holding the lights, while a save fails |
| `InfraredLights/History/ExposureRecord.cs` | `Count`, `PeakCelsius` and `TimeAbove`; `None`, `Begun` and `Continued` |
| `InfraredLights/Protection/TripRecorder.cs` | Every trip the same way: `TripAsync`, dark first then saved, and `Save`, which adds the lockout at the window's last |
| `InfraredLights/History/CommitRecord.cs` | `Generation` and `Committed` |
| `InfraredLights/History/HistoryStore.cs` | `TryReadTrusted`, which answers a history or the lockout's cause, `TryReadHistory`, `Save` for each file, `SaveAudit`, `LastGeneration` and `HasAny`, an audit counted; the names `HistoryName`, `CommitName` and `AuditName(generation)` |
| `InfraredLights/History/SealedFile.cs` | `Seal(record)` and `TryOpen(bytes, out record)`: a record's JSON beside its SHA-256 |
| `InfraredLights/Notes/ProtectionCause.cs` | Why protection acted: the lockouts' causes, the trips, the holds, an exposure, lights lit while off, lost monitoring, a current not measured and recommissioning's answers, each with the wire name the history saves |
| `InfraredLights/Notes/ProtectionNote.cs` | A `Cause` and the `Failure` behind it, if any |
| `InfraredLights/Notes/IProtectionJournal.cs` | `Write(note)`, where the program keeps what protection did |
| `Presence/Radar/Reports/RadarFrameReader.cs` | The radar's bytes in, its checked reports out: `Read(arrived)`, `RefusedCount` and `CountOf(refusal)` |
| `Presence/Radar/Reports/ReportFrameLayout.cs` | Where each byte of the basic report frame sits and what it must hold; `FindStartRefusal`, `FindRefusal`, `ReportOf` and `CountHeaderStartAtEnd` |
| `Presence/Radar/Reports/RadarReport.cs` | One checked report: its `TargetState`, the moving and still distances in cm with their energies, the detection distance in cm, `IsOk`, `SeesSomeone` and `DetectionMetres` |
| `Presence/Radar/Reports/RadarTargetState.cs` | `None`, `Moving`, `Still`, `MovingAndStill`, and the noise detection's `NoiseDetecting`, `NoiseDetectionSucceeded` and `NoiseDetectionFailed` |
| `Presence/Radar/Reports/FrameRefusal.cs` | Why bytes were refused: `OutOfSync`, `WrongDataType`, `WrongLength`, `WrongInnerHead`, `WrongInnerTail`, `WrongCheck`, `WrongTail` or `UnknownTargetState` |
| `Presence/Hardware/PresenceLimits.cs` | The presence sensor's limits, refused when they don't hold together: `LinesPeriod`, `StuckHighBound`, `ClearingHold`, `FaultsToLatch`, `FaultWindow`, `StaleAge`, `RefusedRunToFault`, `GoodFramesToRecover`, `CrossCheckBound`, `NoOneDuration`, `ReopenFirstDelay`, `ReopenMaxDelay`, `HeatLineStaleAge`, `LinkSilenceBound`, `SightingHold`, `LastingLow` and `UnreadableNoteGap`; `Provisional`, the values until the bench times the PIR and measures the radar; `Create`, those with the seven numbers a setting gives, none looser than the driver's own |
| `Presence/Hardware/IRadarSerialPort.cs` | The radar's serial port: `OpenAsync(token)`, a fresh link the caller owns and disposes |
| `Presence/Hardware/IRadarConnection.cs` | One open link, disposed to close it: `ReadAsync(buffer, token)`, the count of bytes read, none when the far end closed it |
| `Presence/Radar/Loop/RadarReaderLoop.cs` | `RunAsync(stopping)`: opens, reads and feeds the frame reader and the watch, closes a link that has gone silent, notes a lost link and opens a fresh one after the backoff's wait, and ends quietly at the stop |
| `Presence/Radar/Loop/ReopenBackoff.cs` | The waits between tries: `TakeDelay()`, doubling from the first to the longest, and `Reset()` |
| `Presence/PresenceSensorDriver.cs` | The presence sensor, watched: `QualifyAsync`, which starts the loops and waits a moment for the first read of both lines, `ReadAsync`, which throws a part's onset once, `CheckHealthAsync`, `StopAsync`, its `IStops`, and `DisposeAsync`; `RadarReachMetres` |
| `Presence/PartOnset.cs` | Whether one part's turn to a fault is still to be thrown: `TakeFor(health, failedSpells)`, the failure for a read to throw, once, and `TakeCheck(health, failedSpells)`, which lets the next be thrown once a health check shows the part ok |
| `Presence/LinesLoop.cs` | `RunAsync(stopping)`, one loop for each line, `FirstReads`, over once each line's first read has come back, and `ReadHeatLine()` and `ReadRadarLine()`: each line read into its watch each period, a line that can't be read or hangs leaving only its part unknown, and each change noted, a line's unreadable note with the read's failure and at most once in the note gap |
| `Presence/Hardware/ISensorLine.cs` | One output line: `Read()`, whether it is high now, throwing when it can't be read |
| `Presence/Hardware/ISensorLines.cs` | The set of lines as a port: `TakeLine(pin)`, one line a pin, and `Dispose()`, which lets every pin go |
| `Gpio/GpioLines.cs` | The one owner of the board's pins, on one shared GPIO controller, filling `ISensorLines`: `Create()` and `Create(longestLettingGo)`, the board's own controller made at the first use, `DefaultLongestRelease`, 2 seconds, `TakeLine(pin)`, a sensor's line with the pull-up, and `Dispose()`, which refuses every new call, waits for those under way at most that long or the wait it was made with, and leaves each opened output low. For this folder's own lines, `TakeInput(pin, pull)`, `Read(pin)`, and `TakeOutput(pin)`, which gives back the only way to set that pin; each pin is given once and opened at its first use |
| `Gpio/LinePull.cs` | Which way an input is pulled while nothing drives it: `Up` or `Down` |
| `Gpio/GpioSensorLine.cs` | One line on the board's pins: `Read()`, its pin read through the lines it shares |
| `Gpio/GpioHeartbeatLine.cs` | The heartbeat's port, `IHeartbeatLine`, on one pin: `MakeEdge()`, one whole tap, high and then low, each held for at least 10 µs, and refused while SPI holds the pin or nobody can say |
| `Gpio/GpioSupplySense.cs` | The supply sense's port, `ISupplySense`, on one pin: `IsPowerOn()`, high for power, pulled down so that a cut wire reads as none |
| `Stopping/BoundedRelease.cs` | A letting go that is waited for only so long: `Run(letGo, longest)`, and `Longest`, 2 seconds. A failure in time is thrown as it is, and one that hangs finishes later on its own |
| `Presence/Hardware/Serial/SerialRadarPort.cs` | The board's serial port to the radar, made from its name, a blank one refused: `OpenAsync(token)`, a new port at 256000 baud, eight data bits, no parity, one stop bit and no flow control, opened for each link |
| `Presence/Hardware/Serial/SerialRadarConnection.cs` | One link that owns its port: `ReadAsync(buffer, token)`, the port's stream read, and `DisposeAsync()`, which disposes the port once |
| `Presence/HeatSensor/HeatSensorWatch.cs` | The heat sensor's line watched: `Observe(high, at)`, which gives back what changed, `ObserveUnreadable()`, which gives back the start of a spell of failed reads, `FailedSpells`, how many there were, `Report(now)`, `HealthAt(now)`, the same health without it counting as shown, both no response once the last good read is stale, and `Reading(now)`, someone while the line was last read high and for the sighting hold after, and `Movements`, how many highs came after a low that lasted |
| `Presence/Radar/RadarWatch.cs` | The radar's health from its frames and its line: `ObserveFrame(report, at)`, `ObserveRefused(count, at)`, `ObserveOut(high, at)`, `ObserveOutUnreadable(at)` and `ObserveLinkLost(at)`, each giving back what changed, `BeginOutRead(at)`, told as a read of the line begins, so one that never ends is a lost line, `Report(now)`, which also shows the fault it answers, `HealthAt(now)`, the same health without it counting as shown, and `Reading(now)`, the contract's `RadarReading`, at no distance when only its line says someone is there |
| `Presence/Notes/PresenceCause.cs` | What a watch found: the heat sensor's `HeatSensorStuckHigh`, `HeatSensorRecovered`, `HeatSensorLockedOut` or `HeatSensorLineUnreadable`, and the radar's `RadarSilent`, `RadarFramesRefused`, `RadarNoiseDetection`, `RadarCrossCheckFailed`, `RadarLineUnreadable`, `RadarLineLost`, `RadarLinkLost` or `RadarRecovered` |
| `Presence/Notes/PresenceNote.cs` | A `Part`, a `Cause` and the `Failure` behind it, if any |
| `Notes/NoteQueue.cs` | The queue every driver's notes but the lights' go through: `Hand(note)`, which never waits, for 16 at most, the newest lost once it is full, written in order by a thread it has only while there are notes, and `AllWritten`, done once none is left |
| `Presence/Notes/IPresenceJournal.cs` | `Write(note)`, where the program keeps what the watch found, one at a time |
| `Presence/Notes/PresenceNotes.cs` | The journal all three loops are given: `Write(note)`, which hands the note to a `NoteQueue` for the program's own journal, and `AllWritten` |
| `Camera/Hardware/ICameraHardware.cs` | The camera's port: `ProveAsync(token)`, one usual still that shows whether the camera works, a camera that can be kept open opened for it and closed again unless something else keeps it open; `Allows(request)`, whether a single still may be asked for like this, yes unless a camera says otherwise; `CaptureStillAsync(request, token)`, one still, as the contract's `PictureRequest` asks, as a `CameraStill`; a request it can't follow is refused, and a camera taken by something else may say it is busy, neither a failure of the module; a sensor time or a lens that is missing or can't be read never fails it; one called off that still came whole is given all the same by a camera with no heat of its own, for whoever tells that heat, and never by one that has told its own; `StopAsync()`, which closes a camera that can be kept open for good and has nothing to do where none is; `HoldsAChild`, whether a program that couldn't be ended may still hold the camera, and `Lost`, why and when a camera kept open was lost, both answered at once; `FindAnotherProgram()`, one look for another program at the camera, which starts nothing; and `CanStayOpen`, whether it can be kept open, and then tells the camera's heat of its programs itself |
| `Camera/Hardware/CameraStill.cs` | One still: its `Jpeg` bytes, read and never changed, `SensorTimeUtc`, when its sensor says the first row was exposed, if it said, `IsTimeProven`, whether that time stands though the clock was corrected during the call, `SensorCelsius`, how warm the camera's chip said it was, if it said, `Reading`, the contract's `PictureReading`, and `IsLightUnsettled`, whether an open camera gave it before its light had settled; `ToFrame(takenAtUtc)`, the contract's `CameraFrame` of it, that mark kept |
| `Camera/Hardware/CameraCause.cs` | Why a capture failed: `StartFailed`, `ExitFailed`, `HeldElsewhere`, `JpegInvalid`, `JpegOversized`, `TimeInvalid`, `TimedOut`, `ReadFailed`, `NoCameraMemory`, a board with no room for an open camera's pictures, or `Unreapable` |
| `Camera/Hardware/CameraLoss.cs` | Why an open camera was lost, its `Failure`, and when, on the device's `TimeProvider` |
| `Camera/Hardware/CaptureFailedException.cs` | A failed capture: its `Cause`, what the program said as `Detail`, the module's health it gives as `Reason`, somebody else's `Program` when one was seen, `SensorCelsius`, how warm the camera had said it was, or none, `IsSomebodyElses`, whether another program was in the way, and `HadTheCamera`, whether its own program ran at the camera |
| `Camera/Hardware/SeenProgram.cs` | Another program a look found, for the log alone: its `Name`, its `Id`, and its memory in the first look and in the last, none where it couldn't be read |
| `Camera/Hardware/Feed/ICameraFeedPort.cs` | The port of a camera kept open: `EnsureVacantAsync(token)`, a look that no other camera program is there, before the opening's time begins; `OpenAsync(token)`, a fresh feed its caller owns; `HoldsAChild`, whether a closed feed's program couldn't be ended, no other opened while it is held |
| `Camera/Hardware/Feed/FeedCalledOffException.cs` | A wait for an open camera's picture that was called off, with how warm the camera said it was since its last whole picture, or none |
| `Camera/Hardware/Feed/Holding/IOpensForAHolder.cs` | A camera opened for one holder, `OpenAsync(holder, token)`, and closed for that one alone, `CloseAsync(holder)`; `FedCameraHardware` fills it |
| `Camera/Hardware/Feed/Holding/IPictureHolder.cs` | Who it is held for: `Take(still)` for every picture, and `HearTheEnd(failure, heat)`, once |
| `Camera/Hardware/Feed/ICameraFeed.cs` | One open camera: `ReadAsync(token)`, the next picture, or the feed's failure at every read from then on; `DisposeAsync()` ends its program |
| `Camera/Hardware/Feed/FeedPicture.cs` | One picture: its `Jpeg` bytes, read and never changed, `SensorTimestamp`, when its sensor took it, on the device's `TimeProvider`, `SensorCelsius`, how warm the camera's chip said it was, if it said, `HasLightSettled`, and `Brightness`, about how bright it is as a share of white, if it said |
| `Camera/Hardware/Feed/FeedLimits.cs` | The open camera's limits, which no setting reaches: `LongestExposure`, how long after a call a picture must be taken to count, none or less refused; `LongestQuiet`, how long an open camera may send nothing, longer than an exposure; `LongestOpening`, how long an opening may take to its first picture, longer than a quiet; `LongestWait`, how long a caller waits for a picture, longer than a quiet; `Provisional`, 120 ms, 2 s, 7 s and 4 s |
| `Camera/Feed/FedCameraHardware.cs` | The camera at rest and kept open, filling `ICameraHardware` over the feed's port and another `ICameraHardware` for its single stills: `OpenAsync(token)`, which opens it to stay open; `ProveAsync`, which opens it when it is closed and closes it again unless somebody keeps it open; `CaptureStillAsync`, one single still at rest, the first usual picture taken after the call while it is open, and a `CameraBusyException` when it is taken, never opening it; `CloseAsync`, after which it may be opened again; `StopAsync`, after which whoever asks is refused; `Lost`, as its state keeps it. It takes its single stills through `MeasuredStills`, a proof's too while the heat allows no opening, and names its `CameraHeat` in `OwnHeat`. It does the waiting, and asks `FedCameraState` for each step |
| `Camera/Feed/State/FedCameraState.cs` | Who has the module now, the last loss and the stop, all under one lock that nobody waits under: `JoinOrOpen` and `JoinOrTakeTheRest`, which let a caller in or say why not, `Stop`, `TakeRunToClose`, `CloseUnlessHeld`, `GiveUp`, `RunOutOfTime`, `CountOpeners`, `EndSingleStill` and `Lost`, why and when the camera was lost, until a new opening's first good picture. Every picture and every program's end pass through it too. It tells `CameraHeat` of each program as it starts and once it is over, asks it before it lets anyone in, and closes the camera, once, at the first picture or check after it may no longer be open. It works out each picture's time as it arrives |
| `Camera/Feed/State/SettledPictures.cs` | `Judge(arrived)`: whom a picture of an opening is for, by its light and for 2 s at most, and marked while the light hasn't settled |
| `Camera/Feed/State/PictureFit.cs` | Whom a picture is for: `NearlyBlack`, nobody but a proof; `Settling`, whoever holds the camera open too; or `Good`, everybody |
| `Camera/Feed/State/ArrivedPicture.cs` | One picture as it arrived, with the still it is and its `Fit`, whom it is for |
| `Camera/Feed/State/CameraEntry.cs` | How a proof or an opening gets in: `Joined`, the run it waits on; `InTheWay`, what must end first; or `SingleStill`, the module for one single still |
| `Camera/Feed/State/PictureWarmth.cs` | `Judge(celsius)`: what one opening's pictures say of the camera's warmth, told to `CameraHeat`, with none counted as lost only after `HeatLimits.LongestWithoutNumber`; and `JudgeNow()`, the same between two pictures, where a camera that sends nothing never counts as one without a number; and `JudgeFailure`, what the failure that ended it said of the warmth, if anything |
| `Camera/Feed/FeedReader.cs` | The one reader: `ReadUntilItEndsAsync(hand, check, closing)` opens the camera, hands over every picture as it comes, makes the check once a second beside that until the program is to end, ends a camera that was quiet too long or whose first picture never came, and gives why the program ended once it is gone |
| `Camera/Feed/FeedRun.cs` | One opening with everyone waiting on it, read and changed only under `FedCameraState`'s lock: `Join`, `Take`, which gives a picture to each caller it counts for and whose purpose its light fits and, as the camera opens, starts the longest wait of a proof or an opening it doesn't count for, `GiveUp`, `RunOutOfTime`, which ends the run for a caller who waited its longest, and keeps that in `Overdue`, or lets a picture that joined an opening leave as from a busy camera, `IsOpen`, `IsHeld`, whether somebody keeps it open or waits to, `IsClosing` and `Ended`; `Holder`, who it is held for and hears each picture and the end; `CloseForHeat(allowed)`, which tells everyone but a proof at once, with `IsClosedForHeat`, and `CallOff`, which its own reader or the check beside it calls after that |
| `Camera/Feed/PictureWait.cs` | One caller's wait: `Counts(picture)`, whether that picture was taken late enough after the call; `Takes(fit)`, whether its light will do for this caller; `FoundOpen`, whether the camera was open when it asked; `IsOverdueAsync(token)`, which waits and answers whether it waited its longest; `BeginLongestWait`, which starts that for a proof or an opening as the camera it joined opens; and `Still`, the still it was given, a failure, or none when the camera was closed on purpose |
| `Camera/Feed/StillTurn.cs` | Whose turn it is while the camera isn't open, read and changed only under the same lock: `BeginStill`, `EndStill` and `StillEnded` for the single still that runs, `CountOpeners` for whoever waits to open it, and `IsFree`, whether a new still may begin |
| `Camera/Feed/WaitPurpose.cs` | What a caller waits for: a `Picture`, a `Proof` or an `Opening` |
| `Camera/Hardware/Rpicam/RpicamCameraHardware.cs` | The adapter: `CaptureStillAsync`, a request past the camera's limits refused with no child started, a still beside another camera program refused too, one child for each still, its metadata asked for after it, bounded, drained and gone before it returns, a capture called off running on to its child's own end or its own time and given all the same when it came whole, the JPEG part alone judged, and a still that failed kept as that failure whenever its caller left, with how warm the camera had said it was; `ProveAsync`, a usual still like any other, and `StopAsync`, which has nothing to close; `HoldsAChild`, as its reaper says; `Settings`, the working numbers it was made with; `Dispose` lets go of a child that couldn't be reaped and refuses every capture after |
| `Camera/Hardware/Rpicam/Arguments/StillArguments.cs` | `For(request)`, what the utility is started with for one picture: turned as the camera sits, and its lens held as the settings say, sent to a distance, or searching for focus within a settle of its own or, when asked to keep the usual time, the usual one; a framing, a light and a sharpness of its own named only when it has them |
| `Camera/Hardware/Rpicam/Arguments/SensorMode.cs` | One way the sensor can be read, `Full` being every pixel it has, `Joined` its pixels taken four by four, for the open camera, and `ToArgument()`, that way as the utility reads it |
| `Camera/Hardware/Rpicam/Arguments/FeedArguments.cs` | `For(settings)`, what the video program is started with: no end of its own, asked to end on its input, one JPEG after another on its output with the text after each, at the settings' pace, and the usual still's look |
| `Camera/Hardware/Rpicam/Arguments/CameraMounting.cs` | How the camera sits in its housing: `Upright` or `UpsideDown`, read in any letter case, never as a number |
| `Camera/Hardware/Rpicam/Children/ChildReaper.cs` | `EndAsync(child)`: a child that can be asked is asked once and given the ask bound to go, and then, or at once when it can't be asked, killed and waited for within the reap bound; true once it is gone, or kept; `EndsByItselfAsync(child, itsTime)`, a wait for its own end or the end of its time; `HoldsAChild`, whether a kept child may still run, letting go of one that has ended, and yes while nobody can tell; `Dispose` lets go of a kept one |
| `Camera/Hardware/Rpicam/RpicamLimits.cs` | The camera's limits, refused when they don't hold together; `FindSettingOutside`, `Allows(request)`, whether a picture keeps within the contract's `PictureLimits` and the lens can be sent where it asks, `IsWholeJpeg`, `AskBound`, 3 s, how long a program asked to end may take, and `ReapBound`, 2 s, how long a killed one may, `LeftoverWait`, how long the first still waits for an older camera program, `LongestEnding` and `LongestFirstOpening`, for the open camera, `LongestCapture`, `LongestFirstCapture`, the same with that wait before it, and `Provisional`, the values until the bench |
| `Camera/Hardware/Rpicam/StillSettings.cs` | A still's working numbers: size, quality, cap, warm and cold timeouts, settle and lens position, and the settle and timeout of a still that looks for focus; and `Mounting`, how the camera sits |
| `Camera/Hardware/Rpicam/FeedSettings.cs` | An open camera's working numbers: the still's own, and `PicturesPerSecond`, 2 unless set, from 2 to 10, for settling and keeping alike; `FindSettingOutside()`, the first it can't take, a photo bigger than 2304 by 1296 among them |
| `Camera/Hardware/Rpicam/Output/StderrTail.cs` | The end of the utility's errors, and how much it said in all, read to the end, or as far as it came when the still's time ran out |
| `Camera/Hardware/Rpicam/Output/StillBytes.cs` | `ReadAsync(output, capBytes, token)`: all the utility writes on its output, to the end or as far as it came when the still's time ran out, and none as soon as it passes the cap |
| `Camera/Hardware/Rpicam/Output/StillCheck.cs` | `Judge(written, asked, exitCode, said)`: the still a child that ended on its own gave, or why it isn't one, a failing exit first, named as a held camera when the utility said so, each failure with how warm the camera was if the child had said it |
| `Camera/Hardware/Rpicam/Output/StillOutput.cs` | `Split(written, asked)`: the output split at the JPEG's last end marker after its header, none when there is no such marker, with what the text after it says and the size the JPEG states |
| `Camera/Hardware/Rpicam/Output/CropReading.cs` | `ReadFrom(printed)`: the crop the utility prints, as the part of the view shown and its real pixels, or none |
| `Camera/Hardware/Rpicam/Output/StillMetadata.cs` | The text after the JPEG: `SensorTimeUtc`; `SensorNanoseconds`, `HasLightSettled` and `Brightness`, for an open camera's picture; `SensorCelsius`, how warm the camera's chip was, from 1 to 127 °C; and `ReadingFor(asked)`, the lens, what came of focus and its score, read beside the focus the picture was asked for with, and the part shown, the exposure and the gain; each value none or not said when its line is missing, bad, there twice or cut off |
| `Camera/Hardware/Rpicam/Children/ICameraChild.cs` | One running camera program: its `Input`, where it is asked to end, none for a single still, its two streams, whether and how it ended, a wait for its end and a kill |
| `Camera/Hardware/Rpicam/Children/ProcessCameraChild.cs` | The child as a real process, started from a fixed path with its arguments as data, in a session of its own; one that can be asked to end has its input open, and is killed when the service dies |
| `Camera/Hardware/Rpicam/Children/CameraProgram.cs` | One of the camera's programs: its path, and whether it can be asked to end; `Start(arguments)` |
| `Camera/Hardware/Rpicam/Feed/RpicamFeedPort.cs` | The open camera's port on the board: `OpenAsync` starts one video program and gives its feed once a picture is there, tried once more for a board with no memory; `EnsureVacantAsync`, the look before it; `HoldsAChild`; `Dispose`, which kills a program that still runs and refuses every opening after |
| `Camera/Hardware/Rpicam/Feed/RpicamFeed.cs` | One opening: it reads the program's output and errors until the end, hands over each picture in order, one waiting at most, says why the program ended, and `DisposeAsync` has it ended, however often it is asked |
| `Camera/Hardware/Rpicam/Feed/FeedOutput.cs` | Cuts the program's stream into pictures with their texts, whatever pieces it comes in, and refuses junk, a picture over the cap and a text without an end |
| `Camera/Hardware/Rpicam/Feed/WrittenPicture.cs` | One picture as the program wrote it; `Read`, the same as a `FeedPicture`, with the sensor's time put on the device's clock |
| `Camera/Hardware/Rpicam/Running/CameraPrograms.cs` | `FindRunning()`: a program on the system's list whose name starts as a camera program's does and that hasn't ended, one that still has memory before one without, or none; `OnTheBoard`, the look for the board's own, `rpicam-` and `libcamera-` |
| `Camera/Hardware/Rpicam/Running/RunningProgram.cs` | A program that runs on this machine: its number, its name, when it started, its memory and its threads; `HasEnded`, no memory and every thread ended; `IsTheSameAs(other)`, the same number and the same start |
| `Camera/Hardware/Rpicam/Running/ProgramWatch.cs` | Whether the program that looks keep finding is stuck: the same one, with no memory in every look for 5 seconds or more |
| `Camera/Hardware/Rpicam/Running/VacancyCheck.cs` | `EnsureVacantAsync`: a still refused while another camera program runs or nobody can tell, the first one only after a wait for it to end; and `Look()`, one look that starts nothing and gives who is there, or none |
| `Camera/Holding/CameraHolding.cs` | Who may hold the camera open: one at a time, never while its heat keeps it closed, and not before its rest after the last hold is over |
| `Camera/Holding/HeldCamera.cs` | One hold, the contract's `IOpenCamera`: its newest ten pictures, its owner's silence timed, its bounded letting go and what ended it |
| `Camera/Holding/OpeningTimes.cs` | The times of one opening, told once: `Take(still)`, each picture given, and `End()` |
| `Camera/Taking/StillTaker.cs` | Every picture the driver asks its port for, a proof, a photo or an opening: `TakeAsync`, the heat asked first and what came of it kept and noted; `KeepFailure`, `NoteTrouble`, `ThrowIfDown` and `Standing` |
| `Camera/CameraDriver.cs` | The camera over its port, with the `HeatWatch` it starts and ends: `CanStayOpen` and `OpenAsync(until, token)`, the contract's `IStaysOpen`, through `CameraHolding`; `QualifyAsync`, the watch's start, its first round waited for and one still, or none when the watch can't start; `Limits`, the contract's `PictureLimits.Provisional`; `MayKeepItsModuleOpen`, its hardware's `CanStayOpen`; `CaptureAsync(request, token)`, a request past them refused, any other handed to the port as it came, with the still's own reading, stamped with the sensor's time when it is proven or within the call, else the reading before; `ReadSceneLightAsync`, `Unknown` with no still, or the module's fault while it is known to be down; `IsTrialDue`, `TakeTrialAsync` and `KeepTimeout(parts)`, the contract's `IProvesAgain`, one still to see whether a module that failed works again or a stopped one has cooled down, with whether it came back, and a missed deadline kept as its failure; `CheckHealthAsync`, the module, down after a failed still, a lost camera or too much heat until a trial comes back and while the port holds a child, and nothing of a head; `AimAtAsync`, which refuses every aim; `StopAsync(token)`, the contract's `IStops`, which calls off a still in flight, waits for it to run to its end, closes a camera kept open, ends the watch last and fails as the module's fault for a program that won't go; `Reach`, home alone, and `Aim`, home; and `ReadWarmth()`, the contract's `IReportsWarmth`, what its heat has to tell a person. It puts `MeasuredStills` around a camera that can't stay open, and for one that can it takes only a watch over that camera's own `CameraHeat`; it obeys the heat of both |
| `Camera/CameraEnding.cs` | `HasEndedAsync(ending, token)`: whether what the driver's stop waits for ended well before the stop's deadline |
| `Camera/MeasuredStills.cs` | Any camera's single stills, filling `ICameraHardware` around another: each still tells `CameraHeat` that its program begins, how warm the camera said it was, for a photo whose caller left or that failed too, and that the program is over; a photo whose caller left is then given to nobody |
| `Camera/PictureStamps.cs` | `StampOf(still, before, after)`: when a picture was taken, by the sensor's time when it is proven or within the call, else as the call began, with the driver's note for a time that is missing or outside the call |
| `Camera/CameraModuleState.cs` | What the driver holds of the module, under one lock: `Health(now)` and `ThrowIfDown(now)`, one rule with the same one or two reasons, told each time the `CameraStanding`, where a camera that can't be closed is then kept as the failure a trial clears; `KeepLook(found)`, another program at the camera, or none any more; the stills in flight, which `TakeTheStop` hands the stop, the failure no still has cleared, which `KeepTimeout`, and `KeepLoss` for a trial, set only when none is held, when the camera was last in use, the qualification, which `KeepStill` gives with the first still that came back, the proof a start still owes, the stop and a child it couldn't see gone; whether a sensor time was last seen; `IsTrialDue(now)`, a proof owed, a failure, a loss or a cooling photo due, with the camera watched and rested for `FailureHoldOff`, 30 s, a trial's still allowed by the heat or another program to look for, and a slowed camera's ten seconds over; `Enter(ended, now)`, which refuses a still that comes too soon for a slowed camera; `Leave(ended, refusal)`, which begins both rests unless no still was taken, where a busy camera begins the 30 seconds alone, and keeps that the camera couldn't be closed; `RefuseAfterAClosing(now)`, what whoever waited hears when the heat closed the camera; and `RefuseUnwatched(detail)`, the refusal of a start whose heat nobody can watch, kept until the device starts again |
| `Camera/Notes/CameraFinding.cs` | What the driver found: `StillFailed`, `ModuleProvedAgain`, `ChildOutlivedStop`, `SensorTimeMissing`, `SensorTimeOutsideCall`, `CameraLost`, `StaysOn`, `AnotherProgram`, `CoolingPhotoTaken`, `RoundBroke` or `Opened` |
| `Camera/CameraStanding.cs` | What stands for the module now, read in one go: `WontClose`, `Lost`, `Allowed`, `ClosedForHeatAt` and `HasBeenWatched`, whether the watch over the heat has gone round once; `ReadFrom(camera, heat)`; and `ThrowIfItMayTakeNoStill()`, asked just before every still |
| `Camera/Notes/CameraNotes.cs` | What the driver writes in its journal, each loss, each camera that stays on and each other program told once: `WriteTrouble(lost, isLeftOn)`, `WriteFailedStill(failed)`, each cause once until `ForgetFailures()`, which a still that came back calls, `WriteLook(found)`, a look that couldn't be taken told once until one could, `WriteRound(hasLooked, found)` and `WriteBrokenRound(broke)`, a round that broke or couldn't look told once until one ends well, and `Write(note)`, which hands it to a `NoteQueue` and never waits; `AllWritten`; and `WriteOutAfterAsync(stop, token)`, the stop with its second's wait for the last notes |
| `Camera/Searching/AnotherProgramSearch.cs` | The look for another program: `Look()`, which a trial begins with; `TakeRound(look, power)`, a round of the watch, which looks only while the sensor is on and no program of its own is there, and which decides all of it before it tells any; and `HearIfItCantClose(failed)` |
| `Camera/Notes/CameraNote.cs` | A `Part`, a `Finding`, the port's `Failure` for a failed still or a lost camera, or what broke a round of the watch, the `SensorTimeUtc` for one outside the call, and the `Opening` of one |
| `Camera/Notes/CameraOpening.cs` | One opening: `BeganAt`, in UTC, and how long until the `FirstPicture` given and until `LightSettled`, each none when it never came |
| `Camera/Notes/ICameraJournal.cs` | `Write(note)`, where the program keeps what the camera's driver found, one at a time |
| `Camera/Heat/CameraHeat.cs` | The one place that knows of the camera's heat, asked by many, each call one step under its lock: `JudgeNow()`, `JudgePi(read)`, `JudgeCamera(celsius)` and `JudgeFailedPhoto(celsius, hadTheCamera)`, which answer with the stage, and with none in place of `Normal` while nobody watches; `BeginProgram()` and `EndProgram()`; `BeginLook()`, `HasBeenIdleSince(look)`, whether no program of the camera's own ran since then, and `TakeLook(look, power, holdsAChild, isSomebodyElses)`; `RestNow()`; `IsCoolingPhotoDue`, whether a stopped camera may take its one photo now, never while nobody watches; `HoldsBackATry`, whether the next try of a broken one must wait, since nothing says how warm the tries make it; and `WontClose` and `IsLeftOn`, whether the camera can't be closed, with `HearOfAHeldProgram()`; `SeesTheCameraOff`, whether anybody can see if it is off, which only tells; `ClosedForHeatAt`, when the heat last closed an open camera, told by `HearOfAClosingForHeat()`; and `LastRoundEndedAt`, when the heat watch last finished a round, or none, told by `HearOfARoundsEnd()`, with `FirstRoundEnded`, done once the first one has; `HearThatNobodyWatches()`, for a watch that can't start; and `ReadWarmth()`, all that a person may be told of the heat, of one moment |
| `Camera/Heat/Telling/WarmthNotes.cs` | What a person may be told, remembered under that lock and read by nothing that decides: `HearThePi`, `HearAPhoto`, `HearAFailedPhoto`, `HearAProgramBegin`, `HearALook`, `HearTheRest`, `HearTheStage` and `HearThatNobodyWatches`, `TellAt(now, stage, isProgramThere)`, the contract's `WarmthReply`, and `SeesTheCameraOffAt(now)`, which the health tells too |
| `Camera/Heat/Watch/HeatWatch.cs` | The loop that keeps an eye on the heat every 10 seconds, started and ended by the camera's driver: `Heat`, the camera's heat it tells; `Start(takeLook)`, which hands each look at the power to whoever started it; `WaitForTheFirstRoundAsync(token)`, at most 2 seconds, which never throws; and `StopAsync()`, at most 2 seconds |
| `Camera/Heat/Power/CameraLook.cs` | A look at the camera's power that is under way: how many beginnings and ends of programs had been heard before it |
| `Camera/Heat/HeatLimits.cs` | How warm the two chips may get, in code: `Highest`, the six limits as `Pi` and `Camera`; `CoolingTime`, the 2 minutes of the way back; `LongestWithoutNumber`, the 5 seconds an open camera's pictures may come without one; `LongestLeftOn`, the 10 seconds it may stay on after its program; `RestBetweenSlowedPhotos`, the 10 seconds a slowed camera rests between two photos; `RestAfterStop`, the 10 minutes a stopped one rests before its cooling photo; `MostSilentFailures`, the 2 photos in a row that may fail without a number beside a Pi that can't be read; `PowerReadDeadline`, 2 seconds; and the heat watch's `WatchPeriod`, 10 seconds from one round to the next, `LongestUnwatched`, the 32 seconds its last finished round counts, `FirstRoundDeadline`, the 2 seconds a start waits for its first round, and `WatchStopDeadline`, the 2 seconds its stop may take; and `OpenCameraCheckPeriod`, the second between two checks of an open camera |
| `Camera/Heat/Allowing/HeatAllowance.cs` | What one stage allows, in one table: `ForStage(stage)`, `ReadFrom(heat)`, which adds whether the cooling photo is due now or the next try must wait, and to a stop's health that nobody can see the camera off, and `NothingWhileItWontClose`, with `MayStayOpen`, `MayTakeStills`, `IsCoolingPhotoDue`, `IsTryHeldBack`, `MayProveItself`, which a start or a trial goes by, `RestBetweenPhotos` and `Health`, and `Refusal()`, what whoever asked for more hears, both reasons when the health has two |
| `Camera/Heat/ChipLimits.cs` | One chip's three limits in °C: `Back`, `Warm` and `Stop` |
| `Camera/Heat/HeatRule.cs` | How much a warm camera may do: `JudgePi(readBeganAt, celsius)` and `JudgeCamera(at, celsius)`, one more reading or none, `JudgeFailedPhoto(at, celsius, hadTheCamera)`, what a photo that failed had said, which never makes things better, and `JudgeAt(now)`, each answering with the `Stage`, which is none while one of the two can't be read, or the Pi's chip isn't trusted again yet, and nothing was too warm; `TakeLook(at, power, isProgramGone)`, `WakeCamera(at)` and `RestAt(now)`, the camera's rest; `IsCoolingPhotoDueAt(now)`, whether a camera that was stopped, read too hot or with both lost, has rested for long enough beside a cool Pi; and `IsBlindAt(now)`, whether the Pi can't be read and too many photos in a row failed without a number |
| `Camera/Heat/CoolSpell.cs` | How long one chip has been cool enough, by its numbers alone: `Take`, `AskAgain`, `End`, `IsCool`, by its last number, and `HasLasted` |
| `Camera/Heat/HeatStage.cs` | `Normal`, `Warm`, `BothLost` or `Stopped`, from the best to the worst |
| `Camera/Heat/Power/CameraRest.cs` | How long the camera has rested, counted from the first look that finds it off: `TakeLook`, `LengthAt(now)` and `End` |
| `Camera/Heat/Power/ClosingWatch.cs` | Whether the camera can't be closed: `HearTheEnd(at)` of a program, `HearOfAHeldProgram()`, `TakeLook(at, power)`, and `WontClose` and `IsLeftOn`, which only a look that finds it off ends |
| `Camera/Heat/Power/CameraPowerReader.cs` | Whether the camera has its power, for whoever asks: `ReadStatusAsync(token)`, at most 2 seconds, never two reads at once |
| `Camera/Heat/Hardware/ICameraPower.cs` | The switch of the camera's power, as a port that only looks: `ReadStatusAsync(token)`, which may hold its caller's thread |
| `Camera/Heat/Hardware/CameraPowerStatus.cs` | `NotKnown`, `On` or `Off` |
| `Camera/Heat/Hardware/Power/SysfsCameraPower.cs` | That port over the folder the Linux kernel lists the camera's chip in, where it finds the one chip by its address |
| `Faults/FaultWindow.cs` | The faults younger than the window, in memory, the heat sensor's or the head's stalls: `Add(at)` and `IsFull` |
| `Adc/IVoltageInput.cs` | One wire's voltage as a port: `ReadVoltsAsync(token)`, which throws when the wire can't be read |
| `Adc/BoundedVoltageInput.cs` | A voltage input with its owner's deadline: each read ends in time, by volts, the input's own failure or a timeout, and while a read it gave up on still hangs it starts no other |
| `Adc/I2c/Ads1115.cs` | The angle chip on the I2C bus, one conversion at a time: `Create(busId, address)`, `Input(channel)`, which gives an `IVoltageInput`, and `Dispose()`, which closes the bus unless a conversion still hangs |
| `Adc/I2c/AdcChannel.cs` | The chip's four inputs, `Ain0` to `Ain3` |
| `Motors/HeadDriver.cs` | The head's driver, over a `MotorPorts` for each motor and the two wires of the switch in their supply: `QualifyAsync`, which starts the loop and the temperature reader, waits until the switch has passed its check and the head is steady with both motors cool, hands over the note of how the start ended, and fails with the first reason against a turn; `CheckHealthAsync` and `Aim`, from memory; `Reach`; `AimAtAsync`, one turn at a time, handed to the loop, waited for at most `LongestCall`, and its note then handed over; `StopAsync(token)`, the contract's `IStops`, which fails when a motor isn't off, and then waits for a probe's read still under way; and `DisposeAsync`, which only signals the stop. So far this driver has run on pretend motors only |
| `Motors/HeadState.cs` | What the head's driver holds: `Aim`, `CheckPosition()`, the first reason against a turn with a lost position beside a worse one, `FirstFault`, the first reason with its motor, `HeldFaults`, every fault it holds, `CheckHealth()`, the head's position and the motors' supply at one moment, `MayHold`, the shorter question of a hold, `LostPosition` and `IsPositionLost`, whatever else is held, a stop too, `IsStopped`, `PulseOf(axis)`, `Warmth` and `Pulses`, copies of what stands against each motor's warmth and of what each pulse does; told by `Settle(aim)`, `LosePosition(atFault)`, with each axis whose angle is to blame, `KeepOff(axis)`, `KeepDriving(axis)`, `KeepFailedCall(axis)`, `KeepFailedSupply()`, `KeepProvenSupply()`, `LockOut()`, `KeepWarmth(warmth)`, `FinishReads()`, once the loop is through both angle reads, and `MarkStopped()` |
| `Motors/PositionLosses.cs` | Every cause for which nobody knows where the head stands, for `HeadState`, which guards it with its own lock: `All`, a loop that stood still among them, and `HasStoodStill`; told by `Keep(atFault)`, `FinishReads()` and `Clear()` |
| `Motors/PulseState.cs` | `Unknown`, `Off` or `Driving` |
| `Motors/PulsePair.cs` | What both motors' pulses do: `StateOf(axis)`, `AreBothOff`, `AreBothKnown`, `IsEitherDriving` and `With(axis, pulse)` |
| `Motors/Loop/HeadLoop.cs` | The one loop on whose thread the motors are told anything: `Run(stopping)`, on a thread of its own, the motors' power looked at first in each period, both angles read and judged, the last temperatures looked at, a motor that has stalled or isn't known to be cool let go, the turn in hand carried one pass further, both motors stopped at its start, at its end, after a standstill, once their power is gone or their supply has a fault, and while the position is lost or a pulse is unknown, one edge of the heartbeat as the last thing each whole pass does to the hardware, and a look for a fault to note before each stop a fault leads to, after the stops, after the edge and as the loop ends; `SupplyCheck`, what the start's check of the switch has found; `Ask(aim, givenUp)`, which gives the turn its next pass takes; `FirstVerdict`, how the start ended, from its `StartVerdict`; `End`, done once it has ended; and, for the tests alone, `PassesEnded`, a count, `IsAtRest`, whether no pass is under way or due, and `TurnInHand`, the end of the turn it has to carry |
| `Motors/Loop/HeadTurn.cs` | One aim from a steady head to its end: `Take()`, which starts its time, `Look()`, once in a pass, whether its caller gave up and its time is up, `IsAboutToHold`, `Carry()`, one pass further, which begins, trims, lands, holds or lets go, `Trip(fault)`, for a motor a protection has just let go, and `Fail(fault)`; `CutShortForTheStop(stopped)` and `TryCutShortUnanswered()`, for a caller the loop gave no end to; `IsMoving`, `HasEnded`, and `End`, which its caller waits for, an `Ending` with the turn's note, and its failure and the fault behind it when it has them |
| `Motors/Loop/HeadPulses.cs` | All that tells a motor anything: `TryTurn(settled, asked)`, `TryTrim(axis, settled, asked)`, `TryHold()`, `FindStalls(isAboutToHold)`, which gives the stall of each motor that has one, locks the head out after a stall too many and stops nothing, `LetGoOfFaulty(stalls)`, which lets go of a motor with one of those stalls, too warm or not to be read for its warmth, and gives every fault that was for, the first one first, `Stop(axis)` and `StopBoth()`; `CanTrim(axis, settled, asked)`, whether a trim could help; and `AreFollowed(settled)`, whether each motor stands about where its pulse asks |
| `Motors/Loop/StartVerdict.cs` | When the head's start is over, and how: `Begin()`, which starts its time, `Look(isJudged)`, after each pass, `End()`, as the loop ends, and `Given`, done with an `Ending` of the fault and the steady reading, both from one pass |
| `Motors/Loop/Angles/AngleReader.cs` | Where both motors stand: `Read(stopping)`, once in a pass, the pan's wire and then the tilt's, each within its deadline, which gives both angles in degrees from home, none for one that can't be read or can't be true, `UnreadAxes`, and whether both wires answered in time |
| `Motors/Loop/Supply/SupplyProof.cs` | The switch in the motors' supply, driven and watched: `TryLook(now)`, once in a pass, which takes the start's check a step further, or watches the switch once that has passed, and says no on a fault; `HasPassed`, whether the switch has passed its check at this start; `IsPowerGone`, whether this pass saw no power after the check had passed; `DoReadingsCount` and `IsFirstToCount`, whether this pass's angles say anything; `HoldsEdgesBack`, while the switch is waited for to open; `TryMakeEdge(now)`, which says no when the line throws; `IsLate(now)`, whether the switch may have opened since the last edge; and `Check`, a `StartCheck` of the first fault found and how long the switch took to open, once two looks in a row saw that |
| `Motors/Loop/Supply/SwitchWatch.cs` | Whether the switch still does as the edges say: `Look(isOn, now, mayHaveStoodStill)`, once in a pass, which gives what is wrong or none, and `KeepEdge(now, mayHaveStoodStill)`, for each edge that was made |
| `Motors/Loop/SteadyRun.cs` | When the head is steady, and where: `Count(reading)`, `StartAgain()` and `Settled`, a `Reading` of both axes with `ToAim()`, `DegreesOf(axis)` and `Of(aim)`; `Before` and `Latest`, the last two readings; and how long it hasn't been steady, `IsOverdue` and `AllowItsWholeTime()` |
| `Motors/Loop/ReadingFit.cs` | Whether a motor may be held at a reading: `Fits(axis, readingDegrees, lastDegrees, pulseDegrees)` |
| `Motors/Protection/StallWatch.cs` | When a motor has stalled, and how often: `HasStalled(axis, degrees, askedDegrees, isAboutToBeHeld)`, asked once in every pass, which adds up how long each motor has pushed from one place and counts the stall it finds; `AreTooMany`, whether enough fall inside the window to lock the head out; and `IsOff(degrees, askedDegrees)`, whether it stands too far from its pulse to be following it |
| `Motors/Temperature/TemperatureReader.cs` | Reads both motors' probes beside the loop: `RunAsync(stopping)`, a round now and then one every period, each read bounded and none beside one that hangs, which ends once the last read has come back; `Judge()`, why each motor may not be used for its warmth now, from memory; and, for the tests alone, `RoundsEnded`, a count, and `IsAtRest`, whether no round is under way or due and no read is still out |
| `Motors/Temperature/TemperatureSample.cs` | What both probes answered in one round, and when that round began; a later answer of the pan's that is too warm or a fault may take the place of its older one |
| `Motors/Temperature/WarmthPair.cs` | What stands against each motor's warmth: `ReasonOf(axis)`, `Faults`, what of that is a fault to note, and `First`, where too warm comes before a probe that can't be read; `Awaited`, while the first temperatures are still due, and `Unread`, once they are too old or too late |
| `Motors/Notes/IHeadJournal.cs` | Where the driver sends how each start and each turn ended, and each fault that no such note tells: `Write(note)`, one at a time |
| `Motors/Notes/HeadNotes.cs` | The one way to the head's journal: `Hand(note)`, which gives it to a `NoteQueue` and never waits |
| `Motors/Notes/FaultNotes.cs` | Which faults were told already: `Look(found, foundUtc)`, which notes what is new while the head holds, `BeginTurn()`, which forgets them, and `EndTurn(told)` and `EndStart(told)`, with the fault that one's own note tells, which note what it left out |
| `Motors/Notes/HeadFault.cs` | One fault of the head: a `Reason`, and the `Axis` of the motor whose fault alone it is, or none |
| `Motors/Notes/HeadNote.cs` | One start or one turn once it has ended, or one fault that no such note tells: its `HeadFinding`, when, in UTC, the `Reason`, the `Axis` of the motor whose fault alone that was, and a `Motor` for each axis with where it stood still, in volts and degrees, and its trims; for a turn the aim asked and how long it took; and for a start `SwitchOpenedAfter`, how long the switch took to open |
| `Motors/Notes/HeadFinding.cs` | How a start or a turn ended, one code for each. A start: passed, the power never came, it stayed on, it went too soon, a wire of the switch failed, never steady, a stop that failed, not known to be cool or given up. A turn: landed, given up, missed, out of time, stalled, a motor too warm, a motor whose warmth nobody knew, position lost, faulted, locked out, stopped or unanswered. And one for a fault found while the head held, or left out by a start's or a turn's own note |
| `Motors/Hardware/HeadLimits.cs` | The head's limits, refused when they don't hold together, when an axis's calibration can't cover its reach, or when the heat limit, which is what the probe on a motor's case reads, is outside 40 to 50 °C; `CalibrationOf(axis)`; `LongestCall`, worked out from the others; `Provisional`, the values until the bench measures the head |
| `Motors/Hardware/MotorCalibration.cs` | One axis's two measured points, its motor's end volts and its home: `PulseAt(degreesFromHome)`, `DegreesAt(pulse)`, `DegreesOf(microseconds)`, how far a change of the pulse turns the head, `VoltsAt(degreesFromHome)`, `TryReadDegrees(volts, out degreesFromHome)`, `CanRead(reach)`, `CanDrive(reach, degreesBeyond)` and `CanDriveAt(degreesFromHome)`; `Provisional`, the maker's sheet for a bare motor |
| `Motors/Hardware/PulseWidth.cs` | A pulse from 500 to 2,500 µs, one outside refused; `IsPossible(microseconds)` |
| `Motors/Hardware/IPulseOutput.cs` | One motor's pulse as a port: `SendPulse(width)`, and `StopPulse()`, which comes back only once the pulse has been read as off |
| `Motors/Hardware/MotorPorts.cs` | One motor's three ports, kept together: its `Pulse`, its `Angle` and its `Probe`. It lets none of them go |
| `Motors/Hardware/Supply/IHeartbeatLine.cs` | The wire that keeps the switch in the motors' supply closed, as a port: `MakeEdge()`, one rising edge |
| `Motors/Hardware/Supply/ISupplySense.cs` | The wire that says whether the motors' power is there, as a port: `IsPowerOn()`, which throws when it can't tell |
| `Motors/Hardware/Temperature/ITemperatureProbe.cs` | The probe on one motor's case as a port: `ReadAsync(token)`, which may hold its caller's thread, and answers with a fault, never an exception, when it can't be read |
| `Motors/Hardware/Temperature/TemperatureReading.cs` | What a probe answered: `Celsius`, always finite, or `Fault` |
| `Motors/Hardware/Temperature/TemperatureFault.cs` | Why there is no temperature: no answer from the probe, its line dead, a check failed, a copy's fixed bytes, the power-on value, or out of range |
| `Motors/Hardware/OneWire/OneWireTemperatureProbe.cs` | The probe's port, `ITemperatureProbe`, over the file the Linux kernel keeps for one DS18B20: made from the probe's id, one that isn't an id refused; `ReadAsync(token)`, which makes the probe measure and holds its caller's thread until the kernel answers |
| `Motors/Hardware/Pwm/PwmPulseOutput.cs` | The pulse's port, `IPulseOutput`, over the library's channel: `Create(chip, channel)`, `SendPulse(width)`, which makes the channel at the first pulse, once any old one has been read as off, `StopPulse()` on the kernel's own switch, and `Dispose()`, which waits at most 2 seconds for the kernel |
| `Motors/Hardware/Pwm/IPwmEnable.cs` | The kernel's switch for one pulse: `IsOn()` and `TurnOff()` |
| `Motors/Hardware/Pwm/SysfsPwmEnable.cs` | That switch as the kernel's file: exports a missing channel once, waits up to a second for its files, and takes only 1 and 0 for an answer |
| `Board/SpiChipSelects.cs` | The pins the main SPI bus picks its chips with, as they were when read: `From(tree)`, which never throws; `LeavesFree(pin)`, never yes when they couldn't be read; and `Unread`, why they couldn't |
| `Board/SpiUnread.cs` | Why nobody can say which pins SPI holds: `no_node`, `no_pin_list`, `broken_pin_list` or `read_failed` |
| `Board/BenchBoard.cs` | The one board a mark names, by its serial number: `IsThisBoard(tree)`, where whatever can't be read is a no |
| `Board/UsablePins.cs` | The pins a part of ours may be wired to, GPIO2 to 27: `Has(pin)` |
| `Board/Hardware/IDeviceTree.cs` | The kernel's list of the board's hardware, as a port: `Top`, `HasNode(node)`, `Read(node, property)`, the bytes as they are, and `ReadText(node, property)`, without the zero byte a text ends with |
| `Board/Hardware/Proc/ProcDeviceTree.cs` | That port over the folder the Linux kernel shows its list in |
| `Board/Heat/PiTemperatureReader.cs` | How warm the Pi's chip is, for whoever asks: `ReadAsync(token)`, at most 2 seconds, one read for all who ask at once, and none for a number that is too old or that no such chip can have; `StartedReads` |
| `Board/Heat/PiTemperature.cs` | One such number: `Celsius`, `ReadBeganAt`, when its read began on the steady clock, and `AgeOn(clock)` |
| `Board/Heat/PiTemperatureLimits.cs` | What is held of it, in code: `ReadDeadline`, 2 seconds, and `LongestAge`, 32 seconds |
| `Board/Heat/Hardware/IPiThermometer.cs` | The thermometer in the Pi's chip, as a port: `ReadCelsiusAsync(token)`, one bare reading or none, which may hold its caller's thread |
| `Board/Heat/Hardware/Sysfs/SysfsPiThermometer.cs` | That port over the folder the Linux kernel lists its thermometers in, where it finds the chip by its name |

## Tests

`Nagwag.Devices.Drivers.Tests` holds `LightsLimitsTests`, that a clearing temperature at the trip, a stale age too
short, a trip count of zero and a current limit of zero are each refused, naming the limit, as are a dark current of
zero and one at the current limit, and a switch's deadline of zero or below. `ReadBackTests` holds the one bounded
read-back and the look at the output: that it answers on and off; that a qualification whose read-back is held inhibits
at the read's deadline; that a look that hangs or fails is `no_response` and keeps no fault; that a trip whose read-back
is held inhibits before the stale age and lets the turn go; that an off while a read-back hangs waits for it and then
reads once afresh, and one whose wait runs past the deadline starts no second read and inhibits; that an on while a
read-back hangs is refused with the marker left clear; that an off given up during its read-back keeps the marker,
inhibits nothing, and leaves it for a later off to clear; that a look before qualification, after a failed
qualification, after the stop, or queued behind the stop is refused and reads nothing; and that a locked-out driver and
an inhibited one still answer off. `SwitchTests` holds the switch: that an off or an on whose switch hangs inhibits at
the switch's deadline and lets the turn go, and a later off proves dark; that a second off while a switch hangs starts
no switch and proves dark; that a switch that fails, on or off, is `no_response` with the inhibit asserted, and after a
failed on an off proves dark and the next start is clean; that an off given up mid-switch still runs to the switch's
deadline, the port never handed a token it could cancel; that a switch that cancels itself is `no_response` for on and
off; that the slowest off that succeeds clears its marker within the stale age; that with an on and an off queued behind
a pass, lights on or off, the next pass reads between the two, which proves the gate; that a repeated on and a repeated
off each save nothing, while one toggle with the board cool saves exactly twice; and that an on given up before its
switch never lights and leaves the marker clear, so a restart with no stop is clean. `FitTests`, in `Loop/`, holds the
stale-age fit on the fake clock: the slowest on after a dark pass, and the slowest look with the lights on, each call at
its deadline, never latch the inhibit or lose monitoring. `LatestReadingTests`, also in `Loop/`, hold `ReadLatest`: a
fresh pass is answered as of when its read began; a pass past the stale age, a stopped driver, an unqualified one and an
ended loop each answer no reading; a read while the turn is held answers at once without the hardware; and a latched
driver and an inhibited one still answer. `StopTests` adds that an off after a clean stop is answered and saves nothing,
that one after a stop that couldn't prove the output dark clears the marker, and that one already given up touches
nothing; and that a bare inhibit and a bare stop each show a lockout, while an inhibit the hardware throws on still
shows a hardware fault. `HeatTests` adds that a heat trip whose off can't be proved stays a lockout after cooling, and
`RecommissioningTests` that a recommissioning after an inhibit still shows one. `DarkTests` adds that sight lost by a
read-back holds until a read-back answers, and that a run of failing read-backs notes monitoring lost once.
`MarkerTests` adds that an on given up whose clear fails still surfaces as given up and locks out, and `MonitoringTests`
that an on refused for a stale pass clears its marker, so the watchdog inhibits nothing. The driver's own tests sit in
folders that mirror its source: `Protection/` for the dark check, over-current, heat and exposure, `Commissioning/` for
recommissioning and its commit, `Loop/` for the loop's parts, `Time/` for the running time, and `Bench/` for what
they share, `BrokenPort` among it,
the pretend lights behind a port whose read throws before it gives back a task, or whose inhibit throws.
`QualificationTests` runs the driver on `LightsBench`, the pretend lights over a history folder on the durable write's
fake, a fake clock and `RecordingJournal`. The fake clock is `BenchClock`, which watches each deadline the driver sets,
so the bench lets a held read go and moves the clock only once the driver has let that read's deadline go. A whole
period is exactly the read's deadline, so a tick sooner could time out a read that did answer. That holds because the
pass runs to its end before the deadline is let go, and nothing in a pass waits on the hardware after its read, so the
bench never ticks while a read-back is held. It holds that an installed history qualifies ok; that a start whose current
isn't measured shows `bad_readings` at once, with no pass yet, an on refused that way, nothing lit and the marker clear,
while a held lockout from the history still shows above it; that a missing history is a full lockout, noted once, with
nothing written; that a corrupt history, a history whose checksum doesn't match, a missing or unreadable commit record
and a pending one are each a lockout, the pending one noted as recommissioning unconfirmed; that the output is proved
off first, and that an output stuck on, or a read-back that fails, fails qualification with the inhibit asserted; that a
qualification whose token is cancelled throws and leaves the driver unqualified; that the health check answers while
qualification holds the turn; and that a journal that throws leaves the lockout and the output dark. `MarkerTests` holds
that on and off switch the lights; that a clean off, saved, means no lockout at the next start; that a start with the
marker set is an interrupted session, through yet another start, written on the disk by its wire name; that a failed
save before on never lights the LEDs; that an off that can't prove the output dark asserts the inhibit; that a failed
save after off keeps the marker set; that a file a power cut brings back after an uncertain save still holds the marker;
and that on is refused after the inhibit, before qualifying and while locked out. `MonitoringTests` holds that, with the
lights on, a read held past its deadline, a read that fails, a temperature no longer measured, a current no longer
measured and a pass older than the stale age each assert the inhibit and leave the lights unavailable with monitoring
lost noted; that with the lights dark and off proved, a current no longer measured keeps monitoring with no inhibit but
shows `bad_readings`, noted once as current unmeasured over several passes, until the current is measured again and the
lights are ok; that a loss while it holds shows `no_response` and leaves it, with no second note; that a loop that
throws, over a port whose read throws at once, ends, and the watchdog asserts the inhibit with the lights on; that an
inhibit throwing in the watchdog's timer is noted once, the lights held unavailable and on refused, and asserted again
at each tick until it holds; that after such a loss a new driver is locked out unless an off was proved; that with the
lights off lost monitoring refuses on, saving nothing, until passes complete again; that a read that hangs is never
joined by another, monitoring lost until it lets go; that a port that never measures the temperature doesn't qualify;
and the race between on and the watchdog at each point, a stale pass before the watchdog's tick, the watchdog before
on's check and the watchdog during on's switch, with nothing left lit. `LoopWatchdogTests` and `SafetyLoopTests`
hold the loop's parts on the fake clock, among them a wall clock stepped back an hour that still finds a stalled loop
stale, and a loop that throws and ends. `RunningTimeTests`, in `Time/`, holds the running time: a pass on time adds the
time since the last, a long gap adds only one period, a clock set back adds nothing, and a day asleep still holds a
trip in its window. `OverCurrentTests` holds that an over-current trips on the loop
alone, with no health check, dark and showing over-current with on refused; that the trip is saved by its kind's wire
name; that one clears at the next qualification; that the window's last trip is a lockout a restart keeps; that a trip
whose save fails, at its rename or at its folder sync, is a lockout at once, and a new driver is too whichever file it
finds; and that a trip that can't prove the output off asserts the inhibit and keeps the marker. `HeatTests`, stepping
the loop pass by pass with the bench's `PassAsync`, holds that heat the lights didn't cause is an ambient hold that
leaves the history untouched and, however often it comes, never locks out; that heat while lit is a counted trip that
clears dark after cooling and its hold; that repeated heat is a lockout a restart keeps; that heat after off is a trip
before the first cool reading and an ambient hold after it; that a restart with cooling open counts one trip, cool or
hot, and clears it after the hold; that a trip lost in the cooling tail is still counted; and that a failed save closing
cooling leaves it open. `DarkTests` holds that an output stuck on after a clean off is found on the next pass,
inhibited, a hardware fault noted once, no trip counted, and saved as a lockout that holds at the next start; that with
no history it is still inhibited; that a leak above the dark current is found the same way and one at it changes
nothing; that a leak that keeps flowing over three passes is noted once and saved once, a second save made to fail so it
would show; that a leak the driver can't measure, with the board past the heat trip, asserts no inhibit and saves no
lockout, the lights held as an ambient hold; that a dark check's lost sight shows above a current not measured; that a
read-back that fails once while dark loses monitoring with no inhibit; that read-backs failing past the stale age assert
the inhibit; that read-backs that recover in time assert none and start the count again; that a current above the dark
limit is inhibited even when the same pass's read-back fails; that a read-back that hangs is never joined by another;
that an inhibit that throws on the dark path is noted once and asserted again by the next pass; and that one still owed
once the loop has ended is asserted by the watchdog, though the marker says the lights are off. `ExposureTests` holds
that readings over the rating save the peak, the count and the running time, uncounted; that the lights are ok with no
reason once cooled, the record kept; that the record survives a new driver and its peak only rises; that a save that
keeps failing keeps the lights held, nothing lit, until one holds; that a reading exactly at the rating records nothing;
and that the reading qualification takes is recorded; and that a current not measured shows above an exposure record
still owed. `RecommissioningTests` holds that a recommissioning clears an interrupted session, an unreadable history,
repeated over-current and repeated heat, now and after a restart, with the LEDs off and the old history whole in its
audit file; that installation on a running driver clears it at once, noted as installed; that installation on hot
hardware, or hardware drawing past its limit, writes nothing; that with no folder named it fails, throwing nothing; that
the running driver may switch on at once; that a current not measured before a recommissioning still shows
`bad_readings` after it, an on refused, until the next pass reads the current; that unsafe hardware is refused with
nothing written; that a failed audit save, at any stage, makes no history save; that a failed new generation leaves the
lockout; that a folder holding only an audit file is a lockout and is never installed again; that an older generation's
history put back is a lockout; and that recommissioning waits for the driver's turn. `CommitTests` fails each of the
commit's saves at every stage of the durable write, with and without a power cut after it, and holds that a failed
pending record leaves the history and the lockout as they were; that a failed new history is a lockout, recommissioning
unconfirmed, whichever file a new driver finds; that a committed record failing before its rename answers failed and
stays locked; that one failing at its folder sync answers uncertain, keeps the lockout, and lets the restart decide,
locked when the record is read back pending and ok, never lit, when committed; and that a cut before any of the saves
leaves a lockout. `StopTests` holds that a stop after *on* leaves the lights dark, the marker cleared and the next start
ok; that once stopped, *on* is refused; that a driver that never qualified saves nothing; and that a stop whose turn
isn't free in time saves nothing and keeps the marker; and that letting the driver go walks away from a pass stuck in a
switch after a read's deadline, and that the pass, when its switch answers at last, only finishes its trip, the lights
dark and the trip saved. The port's contract tests run with the pretend devices' tests, `LightsHardwareContract`: a
hardware just made is dark and reads back off, on then off reads back off, readings are finite or not measured, the
limits are stated, the inhibit asserted twice keeps on dark, and the inhibit completes while a read is held and while a
switch is held, with the LEDs dark once each lets go.

The radar's frame reader has its tests in `Presence/Radar/Reports/`, on byte sequences built by `ReportFrames` from
section 2.3 of the maker's protocol, the maker's own two examples among them. `RadarFrameReaderTests` holds that the
maker's basic example reads as the maker explains it; that a distance is read low byte first, so 600 cm is never 88;
that a frame cut at any point between two reads, or sent one byte at a time, is one report with nothing refused; that
several frames in one read are each reported in order; that bytes before a header are skipped and counted once, and
junk running over several reads with a header split across the last two counts once too; and that each of the seven
target states is reported, the four that watch the room ok and the three of the noise detection not. `FrameRefusalTests`
holds that a frame broken in one place, its length, its data's head, tail or check byte, or the frame's tail, is
refused for that reason alone while the good frame behind it in the same read is reported; that a target state of
0x07, 0x08 or 0xFF is refused; that the maker's engineering-mode example is refused as the wrong data type, counted
once; that a huge length is refused at once, without waiting for its bytes; that a frame cut short is refused and the
frame whose header fell inside it is reported, with nothing counted as out of sync; that a frame not yet whole waits
and refuses nothing; and that the counts add up over a stream.

The heat sensor's watch has its tests in `Presence/HeatSensor/`, on a fake clock, each asserting the whole list of
changes the watch gave. `HeatSensorWatchTests` holds that a pulse with its low gap stays ok; that a line high past the
bound is a fault and one at it is not; that a shown fault clears after the hold and not a tick sooner; that a fault no
check has shown never clears, nor one a failed read hid from the check; that a high inside the hold starts it again;
that each change is given once; that the third fault inside the window latches it as the lockout, which lows, checks
and a failed read don't clear; that faults a whole window apart don't latch; that a line never read or unreadable gives
no response and adds no fault, and a failed read starts the bound again; that each spell of failed reads is noted once,
three in a row giving one note and a good read then a new failure another; that a line not read for the stale age gives
no response, a tick short of it still ok, until a good read, while a sensor locked out stays locked out; that the
changes carry the heat sensor's own names on the wire; that the reading is nobody before any read, someone while the
line was last read high, a failed read after it included, and nobody once it reads low long after; and that the bound,
the hold, the count and the window each come from the limits given, two limits giving two behaviours.
`SightingHoldTests` holds that a sighting lasts from the last high read to the end of its hold, a tick short of it still
there and gone at it; that highs with a lasting low between each are never stuck, though the sighting carries on across
them for three times the stuck bound; that a stuck line that falls is a fault still while its sighting is held, and its
clearing counts from its first low read; and that a line that can't be read, or isn't read for its stale age, gives no
response while a sighting is held. `LastingLowTests`, within the limits the device runs with, holds that a line high for
a minute that touches low for one read every eight seconds is stuck, noted once at its first high read past the bound;
that highs of 1.9 s with lows of 2.3 s are no fault; that a low of exactly a second starts the stuck time again and one
a tick shorter doesn't; that two short lows don't add up; and that the first low after a failed read starts the time
again however short it is. `HeatMovementTests`, within the same limits, holds that the six highs one person gave on the
bench are six movements; that a rise under a held sighting is one; that a low of exactly a second is enough and one a
tick shorter isn't; that a line that bounces for a minute is one movement; that a line high from the start is none; and
that a failed read neither makes a movement nor hides one. `FaultWindowTests`, in `Faults/`, holds that three faults
inside the window fill it, that one exactly a window old no longer counts, and that faults further apart than the window never fill it.

`PresenceLimitsTests`, in `Presence/Hardware/`, holds that a stuck bound or a heat line stale age of two periods or less
is refused while one just over is kept, that a sighting hold of one period or less is refused while one just over is
kept, that a clearing hold at or under the sighting hold is refused while one just over is kept, that a lasting low of
one period or less, or at or over the stuck bound, is refused while one just inside is kept, that a link silence bound
at or under the stale age is refused while one just over is kept, that a stale age or a cross-check bound of one period
or less is refused while one just over is kept, that a cross-check bound at or under the no-one duration is refused
while one a tick over is kept, as is a no-one duration of nothing while one below nothing is refused, that a first
reopen delay of nothing and a longest delay under the first are refused while a longest equal to the first is kept, that
a period, hold, window or note gap of nothing and a count of faults, refused frames or good frames of zero are refused,
each naming its limit, and that the provisional limits hold together, the cross-check bound over the no-one duration and
the reopen delays in order among them. It holds too that limits made from settings with the driver's own numbers are the
driver's own, that the least bit looser is refused, as is another count of faults or another window, and that a wrong
order is refused there as well. The tests of the presence parts take their limits from `SampleLimits`, beside it,
which holds a value for every limit and lets a test change only the ones it is about.

The radar's watch has its tests in `Presence/Radar/`, on a fake clock, each asserting the whole list of changes the
watch gave. `RadarWatchTests` holds that a radar with not one good frame gives no response, whatever its line or a
refusal says; that it comes up on the count of good frames and not one sooner; that with nothing refused it is silent
once its last good frame is the stale age old and not a tick before, and the next thing it is told notes it; that a
refusal within the stale age makes that bad readings, and one exactly that old no longer does; that a run of refused
frames is bad readings and a good frame starts the run again; that a noise detection frame is a hardware fault held
until the count of good frames; that such a frame never reads as nobody and never keeps the radar heard; that a refused
frame or one at odds with the line starts the count again; that each change is given once; that a fault holds through
the count of good
frames until a check has shown it, and the next good frame after the check clears it; that a new reason waits for a
check of its own; that a check that shows the radar quiet before anything else noted it has shown that fault; that a
lost link is noted and starts the count again; that a lost link changes no health, ok while frames come back inside
the stale age and silent at the stale age, not a tick before, when they don't; that while the link is down the last
frame's someone stands until the stale age and not a tick past it; that a refused count below none is refused; and that
the stale age, the refused run, the count to recover and the cross-check bound each come from the limits given, two
limits giving two behaviours. `RadarWatchLineTests` holds what the line adds to the frames: that the line and the
frames disagreeing for the bound is fine and a tick longer is bad readings; that someone is there when the frames or
the line say so, at the frame's distance, even 0, and at no distance when only the line says so; that a line high with
the frames stale is someone at no distance while the radar stays unavailable; that a cross-check fault holds through a
line that can't be read, however many good frames come, and clears only after the count of good frames agreeing with
the line once it reads; that one failed read between two agreeing frames starts that count again, so the fault holds
until the whole count follows it; that a disagreement whose every later read fails is fine at the bound and bad
readings a tick past it, noted once, while a good read that agrees ends it; that failed reads alone start none, but
past the bound lose the line, no response by the time alone and noted once, from the start of the service too, while a
good read inside the bound ends their run; that a failed read past the bound, straight after one that still disagreed,
is bad readings at once, noted once; that either line fault raised while the line can't be read, the disagreement
winning when both bounds have passed, clears only once a check has shown it and the count of good frames has agreed
with a line that reads, never on the good read alone; that a disagreement whose frames go stale gives no response and
is over when they come back, the line itself lost once its own bound passes, and that frames back before the line's
next read start it again from the first of them, the silence still noted; that frames that come to see someone while
the line can't be read don't end it, bad readings past the bound with someone still there; that each spell of failed
reads of the line is noted once; that a read which never ends loses the line past the bound and not a tick before, at the
start and after a good read, while a line that answers each time never is; and that a frame that sees nobody is nobody at
no distance, whatever distance it carries. Both run the radar through `RadarFeed`, its frames and line on a fake clock,
with the limits they share.

The radar's reader loop has its tests in `Presence/Radar/Loop/`, over the pretend radar port, with frames built by
`PretendRadarFrames`, on the lights' bench clock, which keeps each one-shot timer it makes so a test can wait for the
loop's wait to begin before it moves the clock, and a `RecordingPresenceJournal` in `Presence/`. `RadarReaderLoopTests`
holds that reports reach the watch in the order they came, one split across three reads too; that refused frames reach
the watch, so a run of them is bad readings; that a failed read is a lost link, noted with its `IOException`, its link
closed, and a fresh one opened after the first delay and not a tick before, the clock moved one tick short and then the
last tick while the loop runs on its own thread; that a far-end close is a lost link noted with no failure; that the
waits after failed opens double to the longest and go back to the first after a link that carried a frame, every loss
noted; that a link silent for its bound is closed, noted with a `TimeoutException` and opened again, while bytes in
time start the bound again; that the stop ends a waiting read, closes its link and notes nothing; that the stop ends a
read that ignores its token by closing the link, the failure that gives noted as nothing; that a stop during the wait
ends it without another open; and that a journal that throws never ends the reader. `ReopenBackoffTests` holds that the
waits double from the first to the longest, start from the first again after a reset, and come from the limits given, a
first equal to the longest included.

The presence sensor's driver has its tests in `Presence/`, over the pretend lines and the pretend radar port, on the
lights' bench clock. `PresenceSensorDriverTests` holds that before any frame the radar's line alone reads someone at no
distance while the radar answers no response, never ok, and the heat sensor's line is its own half; that good frames
bring the radar up with their distance; that the heat sensor's line stuck high is a fault the driver's own loop finds
and notes; that a part turning faulty is thrown once, at the next read, with its part and reason, and every read after
answers both halves, the working heat sensor's included; that a part a health check showed ok, with no read since,
that then turns faulty is thrown once at the first read; that a radar whose fault was thrown, shown and cleared, and
that only a read has seen ok since, isn't thrown when it goes silent again; that sixteen reads at once after the onset
see one throw; that a read and a check whose caller has given up end as a cancellation and the loops carry on; that a
start with the port failing returns, the radar answering no response and the heat sensor ok; that a start already given
up ends as a cancellation and still begins the watching, which its stop ends; that a start waits 2 seconds and not a tick
longer for a first read that hangs, the other sensor noticing somebody all the same and the hung one back once its line
answers; that a heat sensor read that hangs leaves the sensor at no response once its last good read is stale, its onset
thrown once and the sensor ok again when it is let go; that a journal that hangs on all three loops' notes, from before
the start or later, holds up neither the start nor the noticing, somebody who walks past then being said by both sensors,
the radar with the distance; that the stop ends every loop and closes the link, a read held past its token included; that
the stop walks away at the caller's deadline from a link that hangs on its close, having asked it to close, with
`StuckRadarPort`; and that a stop before the start, given twice, leaves nothing to start. `ShortHighTests` runs the
driver within `PresenceLimits.Provisional`, the limits it has on the device. It holds that a high of 150 ms that begins
and ends inside half a second is said by a read at that half second's end; that its sighting is there 2 s after the start and
gone at 2.25 s; that a line that fails during the hold throws the heat sensor's onset at the next read and leaves it at no
response; and that the stop ends the reads. The same high through the device service's sampler
is in the service's own tests, `ShortHighSampleTests`.

`FailedReadTests` runs the driver within the same limits. It holds that one failed read of the heat sensor's line
between two asks is thrown at the second, and the ask after answers both halves; that a health check in between doesn't
forget it; that a spell thrown at its first failure is over once a check shows the sensor ok; that a line failing every
other read for 25 seconds costs the radar's half one ask; that a new failure after such a check is thrown again; and
that a read that failed before the sensor was ever ok is never thrown.

`HangingLineTests`, in `Presence/Hanging/`, holds what follows when one line hangs, from the start or in the middle of a
run, while somebody walks past the other sensor. A hung PIR leaves the radar noticing them, and a hung radar line leaves
the PIR noticing them, past every bound. The hung sensor gives no response and is ok again once its line answers. A stop
beside either line walks away at its caller's deadline, with the link closed and the other line read no more. These run on
the computer's own clock with short limits, over `HangingBench`. The bench's fake clock runs every loop's tick on the one
thread that moves it, so there a hung line would hold the other one too.

`LinesLoopTests` holds that both lines are read at once and then at the end of each period, not a tick before; that a heat
sensor line
that can't be read leaves the heat sensor at no response while the radar's line is still read; that a radar line read
high against frames of nobody faults the radar past the cross-check bound, though every read after the first fails,
while one that never read is lost past the same bound, the heat sensor ok throughout; that each line's spell of failed
reads is noted once for its own part, carrying the read's `IOException`, and a good read then a new failure noted again
once a minute has passed; that either line failing every other read is noted at once and then once a minute; that one
line's note holds back neither the other line's nor a stuck line's; and that a journal that throws never ends a loop.

The real lines have their tests in `Gpio/`, on the library's own `GpioController` over
`FakeGpioDriver`, a GPIO driver with no board beneath it that notes each pin opened, each mode set, each level written,
each pin closed and its own disposal, holds each pin's level, and fails an open, a read or a write, or holds a read, when a
test asks. `GpioLinesTests` holds the sensors' lines:
that nothing is made or opened before the first read, which then opens the pin with the pull-up and no other mode;
that a pin high reads true and one low reads false; that a pin that can't take the pull-up is refused in the library's
words, twice, and never read; that an open that throws is thrown as it is, and the next read opens the pin again and
reads it; that a controller that can't be made is thrown as it is, and the next read makes it; that a read that
throws is thrown as it is, never a false; that many reads open each pin once, two lines sharing one controller; that
a pin already given is refused as an argument and one outside GPIO2 to 27 as out of range, while a new pin is given, 2
and 27 too; that disposing closes every open pin and disposes the driver once, a second dispose doing nothing more; and that
a read after disposing is refused and asks nothing of the driver. No test makes the board's own controller.

`GpioHeadLinesTests`, beside it, holds the motors' two wires on the same pins. An output is told low before it is made an
output, each input keeps its own pull, and a pin is refused the second time it is taken, as an input or an output. A pin
outside GPIO2 to 27 is refused both ways. An input and an output first used at the same moment share one controller. A read
that hangs delays no tap on another pin, and holds the letting go only for its bound, during which every new tap is refused.
The controller goes once the read has come back, and once only. Each output sets its own pin alone. An output left high is
set low as the pins are let go, one that was never used isn't touched, and a last write that fails still lets the controller
go. After the letting go a tap throws and tells the pin nothing.

It holds the tap itself too, on the machine's own fine clock. No two changes of the pin are closer than 10 µs, over a
hundred taps on one line and over the first tap on each of a hundred new ones. A busy machine can only make a wait longer,
so the least is asked of every wait, and the most, 0.2 ms, only of the middle one of a hundred. A tap writes high and then
low and nothing else, and after one that failed the next begins from a low of its own.

`RefusedHeartbeatTests` holds that every tap is refused while SPI holds the pin or can't be read, whichever pin it is, and
that the pin is then neither opened nor written. It runs the head's own driver on that refusal too: the start fails, its
note says that a line of the switch threw, both motors are told to stop, and no pulse is ever sent.

The real serial port has its tests in `Presence/Hardware/Serial/`. `SerialRadarConnectionTests` reads the link over a
`MemoryStream` and over `HeldStream`, a stream with nothing coming in whose read waits until a test fails it, its
token is cancelled or the stream is disposed, and which counts its disposals. It holds that the bytes come in the
order the stream gives them, however small the buffer; that a stream at its end gives none; that a read the stream
fails throws that same failure; that a waiting read ends when its token is cancelled; that closing disposes the port
once, asked twice; and that closing fails a read still waiting. `SerialRadarPortTests` holds that a blank name is
refused; that an open already given up ends as a cancellation for a port that isn't there, so nothing was opened; and
that a port that isn't there fails to open with one of the failures the library's open documents. No test opens a
real port, so the radar's speed on the board's kernel and the UART's name are proved only on the bench.

The presence sensor's driver also keeps the same contract the pretend presence sensor keeps. The pretend devices' tests
run every check of `PresenceSensorContract`, from `Nagwag.Devices.Contract.Testing`, on this driver in three scenes, an
unheard radar, an empty room and someone there, as [the pretend devices' doc](Nagwag.Devices.Emulators.md) tells.
With someone there they run `PresenceFaultContract` on it too: a sensor that breaks for good costs one read at most,
and the other one still answers. In the empty room they run `PresenceMovementContract`, which holds that two movements
between two reads are both counted, and that one that goes on is counted once.

The camera's adapter is tested twice. `Nagwag.Devices.Drivers.Tests`, in `Camera/Hardware/Rpicam/`, runs every rule of
the adapter on a double of the child, `FakeStillChild`, on a fake clock, with the limits, the arguments and the cold
first capture each in their own file, and the stderr tail and the output's split in `Output/`, where `StillOutputTests`
holds the split at the last end marker, that output without one is no still, every way a time line can be missing or
bad, and that the text never costs the picture. `StillMetadataTests` holds four of the text's values on two real texts,
kept unchanged in `Output/Measured/`: one after a picture that found focus and one after an ordinary one, both from the
utility run by hand on the Eye. It holds each focus state beside each kind of picture, that a bad, missing or doubled
line costs its own value alone, and that a text cut at any byte never gives a wrong one. No real text of a search that
found nothing is among them yet. `StillTemperatureTests` holds the fifth, how warm the camera was: 46 and 33 in those
two texts, found wherever its line stands, and not known when the line is missing, doubled, cut off or says what no such
chip can, while the picture stays good. `StillFramingTests` holds the other three and the JPEG's own size: that the real
text of an ordinary picture gives exactly the whole view, a close-up its 460 real pixels at the right place, and that a
crop, an exposure or a gain that can't be read isn't known while the picture still comes. The adapter's own file holds
that a whole still with a header and a thumbnail comes back whole with its time, and that one cut off inside its header,
right after its thumbnail or in its main picture is refused as invalid, with and without metadata after it. It also
holds that a failure nobody foresaw while a still is read has its child ended and reaped before the camera is freed, and
is unreapable when the child won't go. That failure, and a still past its own time or its cap, stay what they are when
the caller leaves while the child is being ended. A child stopped at its time or its cap carries what it had said, its
errors waited for no longer than the reap bound. And it holds that the port says it holds a child from the reap bound
until that child is seen gone, with no capture asked in between. In `Children/`, `ChildReaperTests` holds that a child
whose kill or whose wait throws is kept until it is seen gone, and that one left after the reaper was let go is let go
at once; a child reaped in time and one that isn't are held by the adapter's own file. `AskedToEndTests` holds a program
that can be asked: asked once, not killed a tick before its 3 seconds, given up on at 5 and not sooner, and treated the
same when its input is broken or nobody can wait for it. A single photo that hangs is still killed at the end of its own
time, at once. `KeptProgramTests` holds that the camera's health and its stop come back while the system can't say
whether a kept program has gone. The cold first capture's file also holds that a still that fails after a good one
leaves the camera warm, its next capture still on the warm timeout. `PhotoRunsToItsEndTests`, in `Endings/`, holds what
becomes of a photo that is called off. Its program isn't killed while it works, and it is given only once that program
is gone. The next caller gets a photo of their own. One that hangs is killed at its own time and not a tick sooner, and
is told as timed out. One that ends badly keeps its cause, and one that no kill ends is unreapable, with no second
program started beside it. A first photo that came whole has warmed the camera, though nobody waited for it. With the
numbers the program ships, a usual photo that comes at 6.9 seconds is taken, and one that hangs is killed at 7.
`UnforeseenFailureTests`, beside it, holds what becomes of a photo whose reading fails in a way nobody foresaw. Its
program isn't killed a tick before its own 7 seconds, when only the wait for its end fails too, and until then the
caller waits and a second photo is refused. A program that ends by itself ends the photo then, and the next one is
taken. `FailedPhotosWarmthTests`, there too, holds that a photo which isn't whole, or whose program wrote it and then
hung, fails with how warm the camera had said it was. `StillBytesTests`, in `Output/`, holds that a reading whose time
runs out gives what came so far. `RpicamLimitsTests` holds the floor under a photo's time as plain numbers, a photo with
the shortest settle among them. The look at other camera programs is tested in `Running/`, on a camera whose looks the
test answers, `LookingCamera`. `LaterLookTests` holds that a photo beside another camera program is refused at once,
with that program's number and name, and starts nothing. A program whose name only sounds like one holds nothing back. A
look that fails refuses its own photo alone, and one that outlasts its caller starts nothing. `FirstLookTests` holds the
wait of the first photo: a failed look is asked again, the last look decides after five seconds, a stuck program is said
to be stuck though the first look was slow, and a stop ends the wait at once with nothing started. `AnotherProgramTests`
holds which program counts as stuck, which as gone, which is told first, and that each is noted once. No test there runs
beside a program that is really stuck, since nothing can make one safely. `StillArgumentsTests`, in `Arguments/`, holds
what each kind of picture asks the utility for: the usual one's and a search's arguments written out one by one, a
close-up's too, a distance over the setting's, and every number with a dot under German settings. A width of its own
names the full mode, a part keeps its shape, and a search looks at the part asked for unless it names a window. For 921
parts it also reads `--roi` back as the utility does, and finds exactly the pixels worked out. It also holds that a held
still, one at a distance and a searching one are each told once how the camera sits, and that a way of sitting that is
neither of the two starts no child. `FocusedCaptureTests` holds that a search has its own two times while the others,
and a search asked to keep the usual time, run under the usual one, that a distance past the reach starts nothing, that
a framing, a light or a finish past its limit starts nothing either and the camera's heat never hears of it, that
nothing of a close-up is left in the next command, and that a picture with a focus of its own leaves the driver's module
well. It also holds that the next usual picture is asked for as always after such a picture came, failed, ran out of
time, was called off, or had a program that couldn't be ended and went later. And it holds that what the camera says of
its lens comes back with the picture, read beside what that picture was asked for with, and that a proof is one usual
still. `CaptureFailedExceptionTests`, in `Camera/Hardware/`, holds the health each cause gives.
`Nagwag.Devices.Drivers.IntegrationTests` runs the real adapter against a real child,
`Nagwag.Devices.Drivers.ScriptedRpicamStill`, a program of the tests' own that plays the utility's scenarios: a still, a
failing exit, a camera another process holds, no output, junk, too much, a hang after an error, a flood of errors, and a
still followed by its metadata, with a good time, a junk one, a thumbnail's end marker inside the JPEG, and more
metadata than a pipe holds, which is read whole under a roomy cap and killed as oversized under a tight one. In one
scenario more, the stand-in waits for the test before it writes its still, and says in a file that it finished. So a
capture is called off before anything was written, and the child still finishes by itself, with nobody ending it, and
its whole still comes. Those tests see the child killed and gone, which a double can't show, and each fails naming its
scenario if a child it started is still running after it. In `Children/`, `AskedToEndTests` asks a real program to end.
The stand-in then reads whole lines, writes back the very line it got and ends by itself, and one that ignores its input
is killed and gone. A photo's program has no input of ours. In `Feed/`, `OpenCameraProgramTests` keeps the camera open
over the stand-in: pictures four times as big as a pipe come whole beside a stream of errors, a program asked to end is
read until it has finished, a deaf one is killed, and one that dies is a loss the camera can be opened after. In
`Running/`, `CameraProgramsTests` holds the real look at the machine's own list. It finds a stand-in the test started,
with its start and its memory, until that one has ended, and two photos right after each other both come. The camera as
the device makes it is refused beside a stand-in with a camera program's name. `OwnSessionTests` holds that the child
leads a session and a group of its own, and that a test still knows it as its own. It reads the session and the group
where only Linux tells them, so it is skipped on Windows and says so. `EndedChildTests` is skipped there too. It leaves
a real program that has ended and that its parent never asks after, as Linux keeps it on its list, and holds that it has
no memory and only ended threads, and that the look finds none.

A test ends only a stand-in it started itself. The number the stand-in wrote down isn't enough, since a system gives a
number out again once its owner has ended. The program must also have the stand-in's name, and have started after the
test began and no later than the number was written. `StandInChildren`, in `Running/`, holds that rule in one place, and
`StandInChildrenTests` holds it to account, with real programs that don't fit left running.

No test has run the real utility yet, so its words for a held camera, its timings, and the order of the still and its
metadata on the pipe are proved only on the bench. The two real texts do show that its metadata names `FrameWallClock`,
and in nanoseconds. `ScriptedRpicamStill` also stands in for Piper, the program that makes speech, in
[the watch pack's tests](Nagwag.Packs.Watch.md#tests).

The camera's driver is tested in `Camera/` over the pretend camera hardware, on a fake clock, through
`CameraBench`, whose journal, `RecordingCameraJournal` in `Camera/Notes/`, keeps every note and can be made to throw or
to hang. A note comes a moment after what it tells of, so whoever reads that journal first waits, up to a bound, until
the driver has none left to write.
`CameraDriverTests` holds that a capture hands the port the very request it was given, and that the start's check and a
trial each take the usual still, whatever was asked for before. It holds that the driver's limits reach exactly as near
as the adapter's own, and that a picture past them fails as the module while the module is down. It holds each cause's
reason and the fixed reach. Every aim is refused, as no part's fault and without a note, and the driver answers for its
module alone, before its qualification and after it.

`LookAtTheLightTests`, in `Camera/Light/`, holds that a scene read takes no still, from a camera that works normally and
from one the heat slows. It breaks a camera after its last photo: the read still answers, the next photo fails, and only
then does a read fail for the same reason. A read that is the first to ask after a lost camera fails for the loss, and
the loss is noted once.

`CameraStampTests` holds the stamp: the sensor's time within the call, the reading before without one, a missing time
noted once and again after a good one, a time before, after or a thousand times off noted every time, and a caller who
gave up as the port gave its still getting no picture and no note. `LateCallOffHardware`, in `Fakes/`, is a port whose
caller leaves in that very moment.

`CameraRecoveryTests` holds that a failed still keeps the module down an hour later, though the camera works again. A
capture and a scene read are refused then, and start no still. A trial is due when the hold-off ends and not a tick
before, after a start whose still failed too, and the hold-off outlasts the sensor's 5 s. A trial that comes back makes
the module ok, is noted once and lets the next capture in. Five that fail in a row each wait the same 30 s, and so does
one called off. A trial nobody owes takes no still. While a still is in flight or a child is held none is owed, and the
rest counts from when the driver last heard of the child. A capture its caller called off starts no hold-off, a failed
still is noted with the port's failure, and a journal that throws changes nothing. A missed deadline takes the module down
as no response, keeps a failure held already, and does nothing for a call of another part.

`CameraQualificationTests` holds what a qualification lets in: one finished in time, and none that failed, was called
off before or during its still, or called off as its still came back; a failed one stays down past the hold-off, until a
trial has come back.
A good one notes nothing, and a failed one only its failed still.

`CameraStopTests` holds the stop: a still in flight reaped within the deadline, a child that won't end held until the
deadline and no longer and noted, a port that says a child couldn't be reaped, a stop after a capture left its child
unreaped failing at once and noted, a stop once that child has gone, or after a later trial came back, ending well, a
stop in the middle of a trial calling it off and owing none after, a second stop, the refusals after a stop, and the
stop outranking the hold-off's end. It also holds that a stop gives a log that hangs one second and no more, also when a
child was left behind and the stop then fails.

The driver also keeps the same contract the pretend camera keeps. The pretend devices' tests run every case of
`CameraContract`, `CameraFaultContract`, `CameraFocusContract`, `CameraFramingContract` and `FixedCameraContract`, from
`Nagwag.Devices.Contract.Testing`, on it through `CameraDriverRig`, as
[the pretend devices' doc](Nagwag.Devices.Emulators.md) tells.

What it is to hold that camera open is tested in `Camera/Opening/`, where both of the pretend camera's contracts for it run on
the driver through `OpeningDriverRig`. `HeldTooWarmTests` writes the heat's numbers out: at 48 °C in the camera or 70 in the
Pi the hold ends and one photo comes in ten seconds, at 50 or 75 none does for ten minutes. `HeldDriverTests` holds
that closing it and opening it again after each 5 seconds of rest is never taken for a failure, that a slow closing is
over before that rest begins, and one program through a minute of asking, a stop, a program that won't go, a closing that hangs, a loss noted once and mended
by a trial alone, and an owner who leaves just as the first picture comes. `LateTimerTests` holds that
the camera closes at its time though the timer for it is late. `HotThenHungTests`, in
`Camera/Hardware/Rpicam/Feed/Hanging/`, holds that a program that says 60 and hangs is told with that number, while it is
open, while it opens, and when it won't end.

The camera that is kept open has its tests in `Camera/Feed/`, over the pretend feed and a clock whose time of day a test
can jump, through `FeedBench`. Its port there is `WatchedFeedPort`, which counts the openings, the programs and the
reads at once, and can hold an opening, a read or a closing, or break an opening or a closing. `OneReaderTests` holds
that a hundred pictures come from one opening and one reader, that five who ask together are given the very same
picture, that a picture counts only a whole 120 ms after the call, and that one who gives up takes nothing from the
others. `OpeningTests` holds how a camera opens. Everyone who asks meanwhile joins, an opening that is called off leaves
no program, one asked for while the camera closes waits for the old program to go, and a loss is kept until a new
opening gives a good picture. `FedPictureTests` holds that a clock that jumps an hour during the call changes neither
the picture nor its time, that a picture with settings of its own is refused with the module still well, but hears
"busy" while only a check has the camera, and that a picture which comes as its caller leaves goes to nobody.
`SettledPicturesTests` and `UnsettledOpeningTests`, in `Settling/`, hold whom the first pictures are for, the black ones
too, and `OpeningTimesTests`, in `Camera/Opening/Times/`, that each opening is noted once with its times.

`Resting/` holds the camera at rest, its single stills through `WatchedStills`, which sees whether one ever ran beside the
open camera. `RestingStillTests` holds that a picture there is one single still with its own settings, that an open camera
and a lost one take none, that a program that won't go keeps the other side from starting, and that the driver's stop waits
for a still's program. `BusyCameraTests` holds that a second picture, one asked for during a closing and one the camera is
closed under all hear "busy" at once, with the module still well, and that a look at the light is then `Unknown`.
`WaitingOpeningTests` holds that an opening waits until a still's program is gone, however the still ended, that no new
picture goes before it, and that one which leaves holds nobody up. Its race runs 200 rounds, a picture and an opening at
once. `HeldContext` keeps a call from going on after its wait, so a test can act in just that moment.

`CalledOffCaptureTests`, in `Camera/Hardware/`, asks the same of everything that fills the camera's port: the pretend
stills, the real adapter over a program the test plays, and this camera at rest and while it opens. A call that is called
off ends once its program is gone, and a failure is told whoever left. The first two then give a whole still all the same,
and this camera, which has told its heat of it already, gives none.

In `Ending/`, `ProofClosingTests` holds when a proof closes the camera. It gives its picture once the program is gone, leaves
open what somebody else keeps open or is opening, and fails when the program won't go. An opening that leaves after the
proof's picture closes the camera, unless another still waits. A trial called off while its program is still ending proves
nothing. `LostCameraTests` holds what a failure leaves behind: each cause, everyone waiting told once the program is gone,
and what a close on purpose means for a proof and an opening. `BrokenEndingTests` makes the ending itself throw, which the
port promises never happens, and nobody is left waiting. `BusyFeedTests` runs a feed whose reads take no notice of a
call-off, and it is closed all the same. `FeedStopTests` is the driver's stop over an open camera, with a program that won't
go, a deadline that comes first and a still that never ends among its cases. An opening that waits as the stop comes, and
whoever asks the camera itself after it, is refused with nothing started. `AbandonedEndingTests` holds that a failure nobody
waits for any more, after a stop that gave up or a caller who left, is still seen, so no task is collected with it unseen.

In `Failing/`, `QuietCameraTests` holds that a quiet camera is lost at its 2 s and not a tick before, that one whose
pictures come just in time stays open, and that one that sends far too fast does too. `LateOpeningTests` holds the first
picture's own 7 s, whether the program never starts, never sends or sends only old pictures, and that such an opening is no
loss. `LossInTheHealthTests` runs the driver over a camera that was lost with nobody asking. The next health check says so
for each cause, whoever asks is refused for it and puts no trial off, and the trial is due 30 s after the program went, an
hour late too. A trial mends the module only once it has come back, a good picture from just before the loss hides nothing,
and after twenty losses and twenty trials there is one program and one reader. `HookedCamera`, in `Camera/Fakes/`, lets a
test act just before or just after a still, and say itself what loss the port tells of.

`LongestWaitTests`, there too, holds the 4 s. An open camera that sends only old pictures is lost at that moment and not a
tick before, whether a picture, a proof or an opening waited. Everyone hears so once the program is gone. A caller who gives
up at 3.9 s leaves the camera open, and one whose time passes while the camera is closed on purpose makes it no loss. A
picture that joined an opening leaves as busy and never ends it. A proof or an opening that joined one, and then gets only
an old picture over and over, ends the camera 4 s after it opened and not a tick before. `OpenCameraTrialTests` holds that a
trial over an open camera takes its next picture and closes nothing, and that one after a loss leaves the camera open when
somebody opened it meanwhile. `NotedLossTests` holds that a loss is noted once, by the first question put to the driver after
it, whichever that is.

A camera on a test's clock can be lost through the test alone, if the clock runs ahead of the reader. So a race, which can't
say which picture its callers wait for, moves the clock through the bench's `SendPicturesUntilAsync`. It moves on only while
an open camera waits for its next picture, and never while a feed is being made. `FeedBenchTests`, in `Bench/`, holds that
the clock stands still for as long as a picture is unread or no camera is there. `CauseInTheWords`, at the top of the
project, puts a failed capture's cause into the words of every test that goes red over one.

`FeedRaceTests`, back in `Camera/Feed/`, makes two threads meet 200 times over: five proofs at once, a call-off and the
first picture, a proof's closing and an opening, the stop and the start's check, and a call and the loss. Where one side
would always come first, the other comes a little later each round, so the rounds pass over the moment they meet.
`FeedLimitsTests`, in `Camera/Hardware/Feed/`, holds the provisional numbers, and that an exposure of no time, a quiet no
longer than an exposure, and an opening or a wait no longer than a quiet are each refused.

What a warm camera goes by has its tests in `Camera/Heat/`. `HeatLimitsTests` writes the six limits out as digits, and the
10 minutes a stopped camera rests. It holds the two times of the heat watch as well, that a start waits 2 seconds for its
first round, that the Pi's 32 seconds are three of its rounds and one read, that a stuck watch counts as gone after the
same 32, and that an open camera checks every second. Which numbers the camera's chip can give is held by the contract's
own tests.
`HeatRuleTests` holds that each limit counts from its very number, that the worse of the two chips decides whichever was
read last, that a number neither chip can have never ends too warm, that one reading that is too hot stops and cool ones
after it don't end that, and that a start goes by the Pi alone until the first photo.

Three more hold the rule over time, with `StagedHeatWatch` in `Rigs/`, which only counts its time, so a night of eight hours
takes none. `HeatRuleReturnTests` holds the way back: 2 minutes for each chip, begun anew by one number that
isn't cool enough, one that came with a failed photo too, never by silence, and an hour around a limit is one change.
`HeatRuleRestTests` holds when a rest begins and ends, and what the first number after a long and a short one is worth.
`HeatRuleLostReadingTests` holds when a reading is lost, the Pi's at a moment past 32 seconds and the camera's
with a photo that has no number, and how each is had back. It also holds that no photo is left once
both are lost, whichever went first, and that this doesn't end by itself.

`CameraReadingsTests` holds what the camera itself says: a photo without a temperature gives none after one that had it, and
the power is on, off, or not known when the switch refuses, throws or hangs past 2 seconds. It runs behind two rigs in
`Rigs/`: the pretend camera with its pretend switch, and the two real readers over a played still program and a folder laid
out as the kernel's. `CameraPowerReaderRaceTests`, in `Camera/Heat/Power/`, lets two ask at the same moment 2,000 times over a
switch that hangs, and there is one read each time. It also has one ask again at once, 100,000 times, and each time there
is a new read. `SysfsCameraPowerTests`, in `Camera/Heat/Hardware/Power/`, holds what each of the kernel's words means, and
that no such chip, or two, is not known.

`Camera/Heat/Watch/` holds the heat watch over the pretend thermometer and the pretend switch, with `WatchBench` as the rig.
`HeatWatchTests` hangs one read of either for an hour, and the rounds go on ending. It also holds up the watch itself, and
the time its last round ended stands still. A photo during a slow look leaves no rest, and the rounds go on when whoever
takes the looks throws. `KeptNumberTests` holds what the Pi's last number is worth while reads fail: the camera opens on it
at once, it ends no cooling down, and it is gone past 32 seconds. `HeatWatchStopTests` holds the second start, the start
after a stop, and a stop while a read or the watch itself hangs. `FirstRoundTests` holds the wait for the first round,
which ends with that round's end and not with its beginning, after 2 seconds at the latest, at once when it is called off,
and takes no time once a round has ended. No test has a clock that can't make the watch its timer, since .NET's
`PeriodicTimer` then brings down the whole test program later on.

`Camera/Heat/Sharing/` holds what happens when many tell and ask at once. `HeatAskedByManyTests` keeps a photo's 50 in
the middle of being handed in, with `HeldClock` from `Clocks/`, and seven others who come meanwhile each wait their
turn. It also hangs a look at the power over a photo that begins, ends or fails, and that look starts no rest.
`ProgramsEndTheRestTests` starts the camera in each of the six ways it can be, after a rest of 5 minutes, and the rest
is over as the hardware is called. `ProgramsEndHeardTests` ends its programs in every way, and each end is heard once. A
program that can't be ended never counts as gone.

`Camera/Heat/Telling/` holds what a person is told, asked of `CameraHeat` itself on the rig `ToldWarmth`.
`CameraWithoutANumberTests` holds that a photo's number stands for 32 seconds with its own age, a failed photo's too, and
what is said after that: `resting` only for a camera seen off since its last program, `unreadable` for one that is on or
whose switch can't be read, and `not_read_yet` before the first look and while a photo is under way. It also holds that a
photo without a number takes the old one with it.
`PiWithoutANumberTests` holds the same for the Pi's chip, whose number goes at the very moment the camera is slowed for it,
and that a watch that can't start leaves both chips `unreadable` with their limits still there. `LastStopTests` holds a
stop's beginning and end, that both lost and then too hot is one stop, begun when the first question found it, and when
nobody can see whether the camera is off, one whose switch only misses now and then too. `OneMomentTests` reads it again
and again while a round takes the Pi from 60 to 75, 2,000 times over, and nobody ever hears one half of the round without the other.

`Camera/Feed/Warmth/` holds what a camera that can stay open does with that heat, with `SteadyPi` from
`Camera/Heat/Rigs/` as the Pi. `ClosedForHeatTests` closes it for each of the four reasons and holds that nothing starts
beside its program, that whoever waited hears why, and that a cool one stays open for an hour.
`PicturesWithoutANumberTests` holds the 5 seconds, `SlowedCameraTests` the single stills of a camera that may not open,
and `HeatInTheHealthTests` which reason its health says, for a camera of single stills beside a silent Pi too: that one is
slowed and says so. `FeedBench` is the rig, and `DrivenCamera`, in `Camera/Feed/Bench/`, says which of the two cameras it
drives: one that can stay open, or one of single stills as the Eye's is.

`Camera/Watching/` holds the watch the driver starts and ends by itself, with `WatchedCamera` as the rig: a camera that can
stay open over pretend thermometers, and no service. `WatchedByItsDriverTests` takes the Pi to 75 with nobody asking, with
somebody waiting for a picture of a silent open camera, and with a single still that heeds no call-off. The camera closes,
or is stopped, in that very round. `LogThatGoesWrongTests` does it while the journal hangs or throws, and holds that another
program is decided on before it is told and that rounds that break, or can't read who is there, are told once until one ends
well. `HeldLogTests`, in `Camera/Notes/`, hangs the log for good over one round's line. The Pi turns too hot in a
later round, and the camera, at rest or open, says so and takes no photo. A photo, a health check and a trial beside
such a log are answered too, and once it goes on it gets every line in order.

`ProofBeforeItsNoteTests` holds up the log as it is told that the camera works again: the deadline that passes meanwhile
undoes nothing of that proof, and a stop still ends. `WatchAtTheStopTests` holds that the rounds go on while a stop
waits for the camera's program, and that none comes after it, whether that program went, wouldn't go or outlasted the
stop, or the stop itself broke. It also holds that the stop's own line is written before the stop ends, and that a log
that hangs for good keeps neither the camera open nor the stop from ending. `WatchAtTheStartTests` holds that a watch
that can't start means no photo at all, and that a start waits for the first round. While that round hangs nothing is
started, and after 2 seconds the proof is one single still with nothing opened. A first round that reads
75 means no photo, and a stop or a caller who gives up ends the wait at once with none taken. A start that hangs before
its watch began takes no photo either, however long that lasts, and once it has ended a trial brings the camera back. One
given up on during the first round takes none before that round has ended, and then comes back by a trial too. So does one
that was called off before it began.

In its folder `Broken/`, `BrokenCameraTests` holds what follows a start whose photo failed, on a camera of single stills.
It is tried every 30 seconds for an hour with one line in the log, comes back once it is mended, and is told again when it
breaks again. A new cause among the tries is told, a camera that can't be closed too, and so is somebody else's program
that comes back. A look that can't be read is told once. A failed photo that said 50 makes the next try wait ten minutes.
The rest of them stand beside a Pi that can't be read: the tries come every ten minutes, a mended camera comes back by the
Pi or by its rest, whichever comes first, and with nobody to see it off it waits for either to be read again. They hold,
too, which failures count and what begins the count anew.

Any other test whose rig tells of the heat itself hands its driver a `QuietWatch`, from `Camera/Fakes/`: the real watch,
stuck in a round until the driver ends it. It has said that its first round is over, so a start waits for nothing, and
after that it says nothing of its own and sets nothing on the test's clock. A camera nobody goes round for is slowed after
32 seconds, so a rig that runs longer has a `SteadyPi` say every 10 seconds that the Pi is cool, as `CameraBench` does.

`Camera/Feed/Checking/` holds the check an open camera makes of itself, with the clock moved a tenth of a second at a time
by `CheckedCamera`. `StuckWatchTests` hangs the watch before and after it has read the Pi, and the camera closes between 32
and 33 seconds after the last whole round. It also holds that a camera nobody has watched yet isn't opened.
`NumbersAndPicturesTests` keeps the two troubles apart: pictures 1.6 s apart without a number close it by the sixth second,
and one that sends nothing fails after 2 s with its trial 30 s later, beside a silent Pi too. `WaitersAsItStopsTests` has
somebody wait for a picture or an opening as the Pi gets too hot, and they hear so within a second with nothing started.
`OpeningIsCheckedTests` does the same before the first picture, holds that a picture nobody may have still says how warm
the camera is, and breaks the check itself. `BusyFeedTests` holds, too, that a closing for heat counts from its decision,
however late the reader hears of it.

`Camera/Pace/` holds the slower pace. What no kind of camera may differ in runs on both of them, and the rest on one that
can stay open. `SlowerPaceTests` holds the ten seconds to the tick whoever took the first photo, with the time of day
jumping an hour each way, counted from a photo's end, one still for three who ask, and no photo at all in eight hours when
nobody asks. It also holds that a picture an open camera refused begins no such rest.
`PaceAfterAClosingTests` holds what whoever waited hears as the heat closes the camera, before its first picture too, and
that visits which warm the Pi slow the camera in the very visit that reaches the limit. `PhotosWithoutANumberTests` slows
it for one photo without a number, also when its caller had left, and not for one that failed or never began.
`WarmthOfALostPhotoTests` holds that a photo at 50 stops the camera though nobody gets it, because its caller left or
because it failed.

`Camera/Cooling/` holds the stop and the way back from it. `StoppedForHeatTests`, `CoolingPhotoTests` and `HotStartTests`
run on both kinds of camera, and `HeatInTheMiddleTests` on one of single stills. `StoppedForHeatTests` holds that
whoever asks is refused, that the ten minutes are ten to the tick with the time of day jumping an hour each way, that only
a Pi under 65 lets the photo come, and that none comes once the driver was stopped. It also hangs the watch with a camera
that is due for its photo: at 32 seconds after the last whole round it may still come, a tick later none does, and one
comes once a round has ended. `HeatInTheMiddleTests` changes the heat while something is under way. The Pi is read too hot
just after a caller or a trial was let in, and no still begins; somebody asks during the cooling photo, and is refused; and
a photo ends after the watch has gone, and the camera is slowed. `CoolingPhotoTests` holds that photo itself: one single
still that opens nothing, what each number it can bring leads to, one that fails, and that the camera is slowed for 2
minutes after it. It also hands in a cool number in three other ways, and none of them ends the stop. `HotStartTests`
starts a camera beside a hot Pi and sees it come back, by the photo after it when its own was called off. One whose first
photo failed comes back by one photo as well, after its rest when it got too hot meanwhile. `ReasonsAtOnceTests` puts two
troubles at the camera at once and reads which one its health names. `StoppedCamera` is the rig: a look at the power every
10 seconds, and somebody who asks each second whether a trial is due.

Its folder `Unread/` holds the stop with both lost. `BothLostStopTests` has when the photo comes, what keeps it away, and
that a number read too hot takes the easier way out away. `AfterBothLostTests` has what follows: slowed and never open for
as long as no number comes, stopped at once by a 50, and `Warm` again if it was that before. It also holds that a camera at
rest, which has no number to give, isn't stopped because the Pi can't be read. `StopNobodySeesTheEndOfTests` starts a camera
that is too hot with its switch unread, and the start is refused with the same two reasons as its health has. A broken
camera whose next try waits keeps one reason, in both. Its folder `Hours/` looks for what only shows
in the long run. `HeatCirclesTests` warms and cools an open camera ten times and stops it five times more, and does so again
with one number in twenty missing, the Pi's or the camera's. Each circle is like the first. `StoppedForHoursTests` keeps
the Pi at 66 for eight hours, and no photo comes.

`Camera/Feed/Closing/` holds the camera that can't be closed. `CameraThatWontCloseTests` leaves its program there for an
hour, and then holds what makes it well again, and what doesn't, also when the start itself was refused for it and it was
seen off before anybody asked. `CameraLeftOnTests` holds the 10 seconds, that a photo every 6 seconds for ten minutes
is never a fault, that a power nobody could read brings none, and that a stop still tells of a camera that stayed on. What
makes a camera well again, and those 10 seconds, are held on both kinds of camera.
`SomebodyElsesProgramTests` holds the trials after another program's visit, after a stuck one's end, while the camera is
too warm and after a start that met one, where failed photos after it are tried until one works, and that somebody else's
photo of a minute begins none of those 10 seconds.

The head's tests start with what its driver stands on, the voltage input, the angle chip, the pulse, the calibration and
the limits. Then come the parts of it that only think, and the driver itself.

`BoundedVoltageInputTests`, in `Adc/`, runs on a fake clock over an input whose reads hang until the test answers them.
A read that never answers ends at its deadline as a timeout, and its input is told to stop. While it still hangs, the
next caller starts no read beside it and ends at a deadline of its own; once it has answered, a caller still waiting
gets a fresh read in what is left of its time. Two callers in the same instant start one read between them. A caller
that gives up gets its own cancellation, never a timeout, and an input's own failure is passed on, or seen to have
happened when its caller has already left.

`Ads1115Tests`, in `Adc/I2c/`, runs the angle chip over `FakeI2cDevice`, the chip's two registers with no bus beneath
them, and holds every byte written against the maker's sheet, for each of the four inputs. A chip that is never done,
another setup read back, a bus that fails and the two codes the chip clips at are each a failure, and readings resume
after a failed bus. The fake goes on with an old conversion whatever it is written meanwhile, so a conversion nobody saw
end would give its wire's volts to the next reader, and the tests hold that it never does. A chip that loses its power
just before it gives its answer is a failure too. Volts no motor gives still come back. Two reads at once take turns. A
conversion that hangs keeps the chip from the next reader, never holds up its caller's thread, and is left alone when
the chip is let go. A bus that can't be opened fails one read and is tried again by the next.

`PwmPulseOutputTests`, in `Motors/Hardware/Pwm/`, runs the pulse over `FakePwmChannel` and `FakePwmEnable`, the library's
channel and the kernel's switch, which write to one log, so the order between them shows. The channel is made only by the
first pulse, at that pulse, and only once an old one has been read as off. A stop with nothing running reads the switch
and does no more, and a stop the switch doesn't show fails. The next pulse sets its length before it starts. Once let go,
no pulse starts, and one being set just then isn't left on. While the kernel hangs, as the channel is made or as it is let
go, letting go comes back at its bound, and once the kernel answers the pulse still ends off. `SysfsPwmEnableTests`
runs the kernel's switch on an ordinary folder laid out as the kernel's is, with the test playing the kernel between two
looks. A missing channel is exported once and waited for, whichever file comes last or can't be written yet, and for a
second at most. One already there isn't exported again, and only 1 and 0 are an answer.

`OneWireTemperatureProbeTests`, in `Motors/Hardware/OneWire/`, runs the probe's adapter on an ordinary folder laid out as the
kernel's is. A good file is its temperature, below zero, at both ends of the range, at a true 0 °C, 25 °C and 85 °C, and
whatever its seventh byte is. Each bad file is refused with its own reason: a file that isn't two whole lines, a NO, no
number, one degree past either end, a dead line although its check passes, a copy's fixed bytes, and the value a probe holds
from power on, at 12 bits and at 10. An empty file is no answer, like a file that isn't there. Each id reads its own file,
and one that isn't an id is refused before any file is asked for. A file that isn't there or fails while it is read never
throws, and a read that was cancelled before it began ends as a cancellation. **The samples are assumed:** their layout is
the kernel's source and their check bytes are worked out. Only one has bytes a real probe sent, a copy's 25 °C, which its
owner posted. We have read none ourselves.

`SpiChipSelectsTests`, in `Board/`, runs over the pretend device tree. It holds that SPI turned off leaves both its pins
free, by any word but `okay` and `ok`, and that SPI turned on holds the pins it lists: both in either order, two others, or
GPIO7, GPIO8 or GPIO0 alone. With one pin alone, GPIO7 is held as well. Each way it can't be read gives its own reason and
leaves no pin free, and so does an entry that names no pin, wherever it stands in the list. `BenchBoardTests`, beside it,
holds that a mark fits only its own board. Another number, half of it, one digit more, the same in capitals and a blank one
are all refused, a number that can't be read fits no mark, and the record's text never shows the mark. Every number in it is
made up. `UsablePinsTests`, beside them, holds that GPIO2 and 27 are usable, and that -1, 0, 1, 28 and 40 aren't.
`ProcDeviceTreeTests`, in `Board/Hardware/Proc/`, runs the adapter on an ordinary folder laid out as the kernel's is: the
bytes come back as they are, an empty property isn't a missing one, a missing node isn't a missing property, and a machine
with no such folder has no nodes. **These samples are assumed too**, from the kernel's source, and none was read from a Pi.

`PiTemperatureReaderTests`, in `Board/Heat/`, runs every one of its cases twice, over the pretend thermometer and over
the kernel's file in a temporary folder, each behind a rig of its own in `Rigs/`. A number counts at -20 °C, at -0.108
and at 99.999, and at -20.001, 0, 100 and 250 it is none. A read that hangs is given up on after 2 seconds, not a tick
sooner, and an answer a tick before that still counts. Two who ask at once share one read, a third who comes past its 2
seconds hears so with the clock standing still, and one who gives up leaves the read to the other. A late answer is
never told, not to the next one either. A read that refuses or throws leaves the last number until it is 32 seconds old,
and a tick later there is none. `SysfsPiThermometerTests`, in `Board/Heat/Hardware/Sysfs/`, holds what a file's text
means: thousandths of a degree, the chip found by its name among other zones and through a link, as the kernel lists
them, and none for each text that isn't one whole number, a file that isn't there or may not be read, and a machine
without the folder. A read given up on before it began asks the kernel for nothing. **These files are assumed as well**,
from the kernel's source and its page.

`MotorCalibrationTests`, in `Motors/Hardware/`, holds which volts are an angle and which mean a loose wire, an axis
turned through gears, whose volts and pulse fall as its angle rises, every angle counted from home, which angles a pulse
can stand for, how many degrees a change of the pulse is, and what is refused.
`HeadLimitsTests` holds each relation between the limits, broken and just kept, a reach past the motor's ends or its
pulses, a heat limit at each of its bounds and one step of the probe outside them, and the provisional numbers.

`SteadyRunTests`, in `Motors/Loop/`, holds that neither enough readings nor enough time makes a head steady alone, that a
refused reading or a gap over 250 ms starts the run again, that an axis that creeps by small steps is never steady, and
that the head settles once, at the run's last reading. The last two readings outlive a run that starts again.
`ReadingFitTests`, beside it, holds at which readings a motor may be held, turning either way, at each end of its reach
and by its own axis's reach. `HeadStateTests`, in `Motors/`, holds the order of the reasons, each alone and in pairs, that a
lost position is known under a lockout, a failed call, a failed supply or a stop too, and said beside each of those until
the head is found, that a loop silent for a tick over a second has lost the head until a pass and a steady run,
and what each kind of call leaves of a motor's pulse. It holds when the supply is ok: not on a new driver, but once it is
proved, and still when no angle was read for exactly a second. A tick later it no longer is, until the loop reads again,
and a stopped driver's isn't either, while a failed supply says so even then. It also asks each of
the nine pairs of pulses whether both are off, whether both are known, and whether either motor has one. And it writes out
the list of all the faults the head can hold at once, in order and each with its motor or none: two motors' failed calls stay
in the order they failed, a lost position keeps each cause that names another motor, and a stopped head, one that hasn't
settled yet and a first temperature still due list nothing. All three run on
the provisional limits, and the two that need the time on a fake clock.

`HeadDriverTests`, in `Motors/`, runs the driver over two `PretendServo`s, the pretend motors of
[the pretend devices' doc](Nagwag.Devices.Emulators.md), on a fake clock. At the start both motors are asked to stop
before either angle is read, and a head whose old pulses were left on doesn't move. A stop that throws, at the start or of
a head that was lost, leaves that motor's pulse unknown and its fault held, and the other motor is stopped all the same.
Each pass reads both angles, one that can't be read too, and a loop that breaks still ends its start and stops both
motors. The head's stop asks both motors once more though both are off already, lets go of a head that holds, and ends in
time with a read hung. With a motor's stop hung it ends with its token instead, and with one that throws it fails. A
stopped head refuses an aim and a start.

`HeadPositionTests`, beside it, holds what the driver knows of where the head stands. The aim is the reading, and nothing
is sent home. An aim past the reach is refused on each side of each axis, with no pulse sent. A wire that can't be read,
one stuck at 3.41 V, one stuck at 3.355 V, which is an angle no pulse stands for, and one that wanders each lose the
position, stop both motors and refuse the next aim. One at 3.3 V, the longest pulse's own angle, doesn't. A start whose
readings wander fails at the bound and not a pass before it, one that settles in the last pass before it comes up, and one
given up on never gets ready. A lost head is found by a whole steady run though it is told to stop in every pass, not by a
wire that flickers, and after a gap of two seconds only by a run that began after it. No pulse is sent to find it, and the
next aim lands.

`HeadTurnTests`, beside them, turns the head, and writes out each pulse a motor must get, since the pretend motors would
follow a wrong one. It holds how a turn begins: one at a time, from a steady head, each motor from where it stands and by
its own axis's calibration, never from one wrong reading. It holds how one lands, on motors that start late or fit a
little badly, and what is let go when a motor is jammed just beside its aim and two trims didn't help. An aim that waited
behind a slow turn still gets its own whole time. And it holds what stops a turn: a pulse that throws or hangs, a motor
that can't be stopped, a head that never gets steady, a head marked as stopped or locked out just before, and the head's
own stop.

`HeadHoldTests` holds what a caller who gives up gets, and a turn past its time. Both motors are held where they were just
read, and the call stays open until the head stands still there, or is lost. One wrong reading never becomes a hold, off
the motor's way or past its own axis's reach, and neither does a true one more than a degree past it. A cancel before the
turn began sends nothing, one during a hold changes nothing, and a hold that can't be sent is a fault.
The three cases in which no hold is sent at all are with the lockout's tests, below.

`HeadTrimTests`, in `Motors/Loop/`, writes out each trimmed pulse: one trim onto the aim, on a bare motor and on a geared
axis whose pulse gets shorter, never less than 5 µs, and never more than 6 degrees from the aim's own over the whole turn.
A motor that drifts away as fast as it is trimmed is let go after two, one that is stuck far away is never trimmed, one
that starts late isn't trimmed twice, and none is trimmed once the time is up. A trim that can't be sent is a fault.

`HeadStallTests`, in `Motors/Protection/`, holds when a motor has stalled, to the pass. It turns one by hand 6.1 degrees
from its pulse, either way, and it is let go after half a second. A small jam that the trims have pushed past the 6
degrees is a stall too. In a turn the other motor is held where it was just read, its pulse written out, and never at a
wrong reading, nor when the stalled motor's own stop throws. The call stays open for as long as either still moves, and the
position is lost once that has taken a second. After a stall the head is well and the next aim lands. A turn that waited
fails with the stall, and one that was ending keeps its own end.

`HeadFalseStallTests`, beside it, holds what is no stall, on a head that a single one would lock out, so a wrong count
shows at once. A motor 5.9 degrees off is none, nor one that comes back for one pass in between, one with no pulse at all,
one that fits 4 degrees off, or a jam close beside the aim, which is a miss. A motor that can't be read in the very pass its
half second is up isn't counted either, and neither is one that is off its pulse after the loop stood still, for 1.1 s, in
which the switch opened, or for 0.55 s, in which it didn't.

`HeadLockoutTests` holds the count. Three stalls lock the head out, the third in the middle of a turn, with the other motor
still held at the angle it was just read at and the next aim refused with nothing sent. A stall counts once, from either
motor, also when the hold after it loses the position: the call then says the lost position, and health the lockout at once.
One that the window has left behind no longer counts. It counts too when that motor, or the other one, is found too warm in
the same pass, and a warm one then gets no pulse to hold it. The lockout is there while the motor's stop still hangs,
outlasts a steady head, callers who give up and a motor that is cool again, is a fault of the head in health, and ends with
a new driver. A motor that still holds a locked-out head is let go in the pass that loses the position, by an angle that
can't be read or by power that is gone. Health and a refused aim then say the lockout with the lost position beside it,
and the lockout alone once the head stands steady again. The file also holds the three cases in which no hold is sent: a
head that is lost, one that is stopped, and one with a motor whose pulse is unknown.

`HeadCancelledPushTests` holds that a caller who gives up doesn't wipe out a push. An aim given up on in the last pass
before its stuck motor would stall counts as a stall, and three of them lock the head out. Pushes of 0.05 s from one place
add up to one in the fourth, and a jam on one side is counted each time though the head turns away in between. A turn whose
time is up is judged the same, at 0.2 s and not a pass before. A healthy head never stalls, not in twenty aims there and
back that are each given up on, nor on motors that start late. A push that can't be read isn't judged, and on a stopped
head the other motor isn't held. A motor held because the other one stalled keeps the time it has pushed itself.
`HeadTurnLookTests`, in `Motors/Loop/`, holds that a caller who gives up in the middle of a pass is heard in the next. It
also holds that a turn refused its pulses for a motor's warmth ends with that reason, sends nothing, and is noted as too
warm or as a warmth nobody knew, never as a miss or as out of time, which share those reasons. And a pass that has just
lost the head ends no turn by its reading, neither one that stands on its aim nor one that ends for a stall already. On a
head that is stopped as well, such a turn ends as the stop.

`TemperatureReaderTests`, in `Motors/Temperature/`, runs the reader alone, over two pretend probes on a fake clock. Both are
read at once and then every period. A motor is too warm at 45 °C exactly and cool at 44.9375, one step of the probe below
it. Each fault stands against its own motor alone. Neither motor is cool before both probes have answered, a round is as old
as its start, no read begins beside one that hangs on either probe, an answer that comes too late is never taken, and a
probe that throws doesn't end the reader. Rounds that are slow but in time never leave the motors unread. A pan that is too
warm counts at once though the tilt's probe hangs or throws, and for no longer than the round it was added to, while a cool
answer counts only once both have come. A first round that hangs is only due until the stale age, and missing from then on,
not a tick before. A stopped reader ends only once its last read has come back.

`WarmthPairTests`, beside it, asks all sixteen pairs of what can stand against the two motors for the one reason the head
gives. A motor that is too warm comes first, whichever it is, then the pan's probe and then the tilt's.

`HeadWarmStartTests`, there too, holds the driver's start and stop to what the reader says. A steady head whose probes
haven't both answered isn't ready, refuses an aim and sends no pulse. A motor at 55 °C ends the start at once, and a cool
sample then makes the head ready with still no pulse until a new aim. A silent probe, and one that stays wrong, end the
start at the stale age and not a pass before, while one that is wrong only at first doesn't end it. A knock in the start's
last pass changes neither probe's reason. But when a cool sample comes in with that same pass, the knocked head fails the
start as lost, and one that stood still comes up. A start that failed says the same when it is asked again, though the head
is well by then or a stall has locked it out since, one that passed fails once a motor is too warm, and a stop that comes
before the caller has heard wins over both. A lost head doesn't wait for a probe, and a read that hangs holds up no turn.
With such a read the head's stop ends with its token, but a motor that can't be stopped is said at once.

`HeadHeatStopTests`, in the same folder, holds what warmth does to a motor that has a pulse, on a head that a single stall
would lock out, so a wrong count shows at once. In a hold, a motor is let go at 45 °C exactly and not at 44.9375, or when
its probe gives a fault, while the other keeps its pulse and the next aim is refused. The pan is let go in the next pass
though the tilt's probe hangs. A probe that falls silent in a hold, by hanging or by throwing, lets both go in the first
pass after the stale age. In a turn the other motor is held where it was just read, its pulse written out, and the call and
its note say why. A motor that is cool again gets no pulse until a new aim, which starts it from where it was found.
`TemperatureReadingTests`, in `Motors/Hardware/Temperature/`, holds that a reading is a finite number or a fault.

`HeartbeatTests`, in `Motors/Loop/`, counts the edges that reach `PretendSupplySwitch`, the pretend switch, against the
loop's own count of its passes. Once started, a healthy head makes one in every pass, each 50 ms after the one before,
though a probe takes 750 ms or never answers and though the journal hangs on the note of a turn or of a stall in a hold.
With that note held the next aim still lands, a motor that gets warm is let go in the pass that finds it, noted later with
that pass's time, and the head's stop ends in time. None comes while a motor's call in that pass is
still in, or in the pass the head's stop comes in. An angle that is refused still gets its edge, once both stops are made.
One that hangs, the pan's or the tilt's, loses the position, lets both motors go and gets none until it has come back. Then
ten faults are each played twice, one for each way the pan gets stopped or can't be held, power that is gone for one pass
among them. When that stop fails, the edges end in that very pass and the pretend switch opens, and health never calls that a
lost position, not in the three passes after the stop works again either. When the stop works at once, health says what is
still held and the edges go on. Last comes an edge that fails in the middle of a turn: both motors are stopped in that pass,
and the head and the supply stay down through ten good edges. When the pan's stop hangs just then, health says so already,
and the turn's caller hears of it once the stop comes back.

`SupplyCheckTests`, in `Motors/Loop/Supply/`, holds the start's check of that switch. A clean start passes in 23 passes with
both motors stopped once each. While it still waits for the switch to open, the supply says `no_response` though the power
is there, and it is ok once the head is up. One with the slowest switch the limits allow passes too, and a switch one tick
slower, to close or to open, fails. So does one that opens after 0.3 s, with that time in its note, while one that holds
for exactly 0.35 s passes. A switch that is stuck closed fails though one look says the power is gone, early, halfway or
just before its time is up, and though two do with a true one between them. A false look like that fails no
good switch, and its note has the time it really took. A look that hangs until the switch has opened fails no good switch
either, and the note's time is then a little long. No pulse is sent before the check has passed, and none at all when
the switch stays closed. A sense that throws never counts as power, though it reads well right after. A pulse left on by a dead
program is stopped, and one that can't be stopped means no edge at all, with the motor at fault and the supply never proved,
`no_response`. The angles set the aim only after the check and the settle time. While the power is gone, steady readings
don't find a lost head. After a hang long enough for the switch to open, every aim is refused and no pulse is written until
the head has stood steady again with power. An angle's read that hangs from the first pass still lets the start end, at least
7 s and at most 7.5 s after it began. It is the same when the read comes back at 6 s, too late for the head to be
steady, and when the first stops take 2 s. A first stop that takes the whole 7 s and then fails is still the motor's fault.

`SupplyProofTests`, beside it, asks `SupplyProof` alone, over two wires that can let time go by inside a look. A look that
still saw the power, and comes back only after the switch's time to open is up, fails no good switch. One that is really
stuck closed is found by the next look.

`SupplyLossTests`, in the same folder, holds what a running head does when its power goes, once in a turn and once in a hold
in which the pan is then turned 10 degrees by hand. Power that one pass finds gone stops both pulses in that pass, before
an angle is read, and loses the position with no fault of the supply. Once it is back neither motor turns or is sent a
pulse for 20 passes, and the next aim starts the pan from where it stands. Power that stays away is no fault one pass
before the 0.2 s are up, is one of the head and of the supply a pass after it, with the head's lost position beside it, and
stays one when
the power is back, until a new driver starts. A look that throws is a fault in its own pass, and still after ten good
ones. A read that hangs and a freeze of 0.8 s in the middle of a turn both let the switch open. When it closes again
0.1 s after the next edge there is no fault, and when it doesn't there is one, but only after its whole time. Three
breaks in the edges give it that time anew: passes that make none, a standstill between two passes, and one inside a
pass. When the pan can't be stopped, power that is still there after a second is a fault of the supply, and a
switch that opens in time is none, while the head says its motor's fault either way. A start whose power is gone
for one pass just after the check still passes. One whose power stays away ends in the fourth pass without it, as a
fault of the head and of the supply, with a note that the power never came and how long the switch took to open. A
head that keeps its power keeps its hold for 100 passes.

`HeadPauseTests`, in `Motors/Protection/`, holds what a standstill does. The clock jumps 0.3 s in the middle of a turn:
between two passes, inside the edge's own call on either side of the edge, or while a motor is sent its pulse. Each time
both motors have been told to stop before the next edge comes, and the turn fails. A caller who gave up during the pause
gets no hold. On a head marked as stopped during the pause, both motors are let go before that pass's edge too, and the turn
ends as the stop. A gap of exactly the longest keeps a hold, and one tick more doesn't. An edge whose call takes 0.1 s lets
the turn land. And a time of day put an hour ahead, on `SteppedClock` from `Clocks/`, disturbs neither a turn nor a hold.

Three more of its tests hold a call on the switch's wires that hangs, two of them the edge's own, in the pass that sends a
turn's first pulses. While it hangs no edge is counted and neither motor is told anything. In the first the clock goes on:
the pretend switch opens, health loses the position after a second, and the turn fails at 4.5 s. Once let go, that call's
edge is the only one before both motors are told to stop. No pulse follows until the next aim, which lands. In the second
the head is stopped meanwhile. The stop leaves with its token, letting the driver go waits for nothing, and once the call is
let go its edge is the last and both motors are off. A call let go at once changes nothing: the turn lands. In the third the
look at the power hangs, in the pass after that one. It goes as in the first, but for the end: the look makes no edge, so
both motors are told to stop before the first one after it.

`HeadNotesTests`, in `Motors/Notes/`, plays every ending of a turn there is a code for and reads its one note, with the
reason it carries, on a board two hours ahead of UTC. It holds that a refused aim and one given up on while it waited leave
none, that a journal that throws at every note changes nothing a caller sees and is handed each next one, and that a turn's
call has ended, and the next aim lands, while a slow journal still holds its note. It lets the stop of a stalled pan hang in
a turn, and finds the stall noted behind the unanswered turn while the stop still hangs. A pulse that hangs with nothing
else wrong leaves the turn's own note alone. A stall just before the head's stop is noted too.

`NoteQueueTests`, in `Notes/`, hands over 20,000 notes, each just as the writer looks for one more and is about to go,
and every one is written. It also refuses the writer its thread, once and until the queue is full: nothing is thrown,
nobody waits, and the next note has all that waited written in order.

`RecordingHeadJournal` keeps the notes, and throws or waits when a test asks. A note comes a moment after what it tells of,
so every test waits for it, up to a bound. `HeadNotesQueueTests`, beside it, hands over twenty more notes while the first is
held: each call returns, and the first and the next sixteen are written.

`HeadHoldNotesTests`, there too, lets twelve things go wrong while the head only holds, from a wire that can't be read to a
probe that never answers. Each is noted once, with its motor and the time of the pass that found it, and what one pass finds
together stands in the order in which one led to the next. A hundred passes later another fault is brought in, and that is
the very next note, so none came in between. A fault that mends and comes back is noted again only after a new turn, and not
for an aim that is refused. What a turn's or a start's own note told isn't told twice, and what it left out still is: the
second motor's stall, the lockout, or a probe beside a motor too warm. Power that goes in a start leaves a lost position to
note, unless the start passes after all. A first temperature that is still due is never noted, and neither is a stall read
from an old angle.

Then it lets the pan's stop hang, and finds the fault it is for noted already: a motor too warm, a stall, one pass without
power, a look at the power that throws, and an edge that does. A stop that fails in a pass whose read hangs is noted with
that pass's own time. A loop that breaks just after an edge, on `BrokenClock`, leaves one lost position, with both motors
told to stop, and the head's stop throws what broke it.

`HeadStartNotesTests`, beside it, does the same for a start. Twelve starts, one good and eleven that go wrong, each leave one
note with the code for how it ended, and each is played once more with a journal that throws, which changes nothing. Dead
angle wires behind a good switch are a head that never got steady, with its supply ok, and behind a switch that never
closes the note names the switch. The opening time is there whenever the switch was seen to open, also when the
power then never comes back, and counts a pause inside the last edge's own call. A head stopped during its start
says that it was stopped. A loop that breaks just after an edge, on `BrokenClock` from `Clocks/`, ends its start as
one that never got steady, with both motors stopped and no edge after it, and health says so already while the last stop
hangs. A switch that failed its check stays a fault, and a head that is up writes no second start note. When the power goes
in a start and the pan's stop hangs, the lost position is noted as soon as the caller gives up, behind the start's own note.

Every test that runs the driver shares `HeadRig`, which holds the motors, their probes, the switch, the driver, its journal
and the clock. Its motors get their power through the switch, so each of these tests goes through the whole start.

That rig moves its clock one pass at a time, and only once the loop has ended the pass before. It asks the loop's own count
for that, `PassesEnded`, since a pass goes on after its reads: it judges a push by the clock, sends its pulses and tells a
motor to stop. A clock that moved in the middle of that would give a slow machine another answer than a fast one. When a
round of temperatures comes due, the rig waits for its end too, by the reader's own count, unless a probe hangs. So no
sample grows old only because the machine was slow. Before each of these passes it also asks both whether they are at rest,
`IsAtRest`, since a test may have moved the clock itself, or let go of a read that is still on its way back.

Two moves don't wait for rest. `MoveTheClock` is for a test that moves the clock itself, since it holds the loop in a call or
lets it stand still. It waits for nothing but a move that is still under way: the fake clock drops a tick when its time
changes while it is giving that one, so two moves always come one after the other. `PassWithAReadHungAsync` is for a pass
whose read of an angle hangs. Only that read's deadline can end such a pass, so the rig moves the clock on in the middle of
it, 10 ms at a time, until it has ended.

`HeadLoopTests`, in `Motors/Loop/`, holds the rig to one pass at a time, with a pulse that hangs. It also holds that no time
goes by while a pass the test began itself is under way, or while a probe's late read is on its way back, and that a second
move waits for the first.

A caller hears how its start or its turn ended a moment after the pass that ended it. The rig waits for that on the loop's
own signs too, and never for a set time. `IsStartDecided` says that the start is decided, and `TurnInHand` is the end of the
turn the loop has to carry. The rig keeps the one that belongs to the call it was given. Once the loop has ended that turn,
the rig lets no pass go by until its caller has heard, even when the turn that waited behind it is in hand already. A wait
looks again at once for its first 20 ms and only then rests between two looks, since most last microseconds and the shortest
rest on Windows is about 15 ms. `HeadLoopTests` holds that too, with twenty turns that each end at the time in their own
note, and with a first caller that hears late on purpose while the turn behind it is already in hand. A last test there
holds the loop each time, and shows that the rig's first real wait for a start and for a turn goes on without its caller's
thread. After that wait the rig is on another thread, where the test sees nothing more, so the rig's other awaits are
checked by a search, by hand, for one without `ConfigureAwait`.

The aim mount's shared checks run on the driver too, the very ones the pretend camera keeps. They are
`AimMountContract`, in `Nagwag.Devices.Contract.Testing`, and the pretend devices' tests run them over a
`HeadDriverRig`. [The pretend devices' doc](Nagwag.Devices.Emulators.md) tells how that rig moves the test's clock.

Run them with `dotnet test tests/Nagwag.Devices.Drivers.Tests`, `dotnet test tests/Nagwag.Devices.Emulators.Tests`
and `dotnet test tests/Nagwag.Devices.Drivers.IntegrationTests`. The integration tests are also a program of their own,
which runs without `dotnet test` and sends no usage reports. [The tests' page](../../tests/README.md) says how to start
it. That program is the bench runner, and
[Run the bench runner on the Pi](../../hardware/eye/guides/run-the-bench-runner.md) says how to start it there.

The presence driver also has tests for the real PIR and radar, in the integration tests' `Presence/Bench/` folder. They
run the contract the pretend sensors keep on the board's own pins and serial port. The camera's driver has them for the
real camera in `Camera/Bench/`, where they run the contract the pretend camera keeps on the board's own still utility.
None of them has ever run on the Pi. The gate in front of them, `BenchGate`, lets them through only on a bench run, on
the board the mark names, and everywhere else they are Ignored. The tests' page says what the gate asks, which scene
each of the sensors' tests needs, and which of the camera's contracts can't run on the bench.

## Limits and plans

The lights' driver qualifies, keeps its history, switches the lights behind its marker and watches them in its loop,
checks they are dark while they should be, trips or holds them on over-current and heat, keeps their exposure record,
is recommissioned with a durable commit and stops in order. Every limit the pretend lights state is provisional until
part 7 picks the LED and its driver at a South African shop and measures them. The presence sensor's driver reads
both lines and the radar's serial port with its three loops, and answers reads and health from its watches. The camera's
driver takes its stills through its adapter over the still utility. It runs over a camera that is kept open too, through
an adapter over the video program that has never run on the Eye, and the 120 ms, 2 s, 7 s and 4 s in `FeedLimits` are
provisional until the bench measures them. Part 35 says what that camera doesn't do yet.

**The real camera's heat has only been tried on pretend chips.** The driver slows and stops the Eye's camera by part 36,
with the slower pace, the stop, the cooling photo and the camera that can't be closed. All of that was run over the pretend
camera, a pretend thermometer and a pretend switch, and never on the Eye. On the open bench stand 17 or 18 photos within a
minute took the real camera to 44 or 45 °C, as
[the bench record](../../hardware/eye/bench/2026-12-27-lens-places-and-camera-openings/README.md) shows. Nobody has measured
how warm it gets in the housing, or how often it would be slowed there. Its start waits up to 2
seconds for the watch's first round, and its stop up to 2 for a round that is stuck. The device service counts both in its
deadlines.

**Nobody says that the watch itself is stuck, and nothing starts it again.** The camera is slowed then, or stays stopped,
and its health says only that its heat can't be read. It stays so until a round ends, or the service starts again.

**A bench case is refused a photo when the camera is warm.** The bench runner's camera has the same driver over the board's
own files, so there too a photo right after another one hears that it comes too soon.

**`SysfsCameraPower` has never run on a Pi.** It has read a camera's power only from files the tests wrote. What it
reads has been looked at on the real Eye by hand, though. The folder `/sys/bus/i2c/drivers/imx708` is there, and one
name in it ends in `-001a`: `10-001a`, a link to where the chip is. Its `power/runtime_status` said `suspended` while no
camera program ran. On 27 December 2026 it was looked at again about a second after a photo, with no camera program
running any more. It then said `active`, and a little later `suspended` again. So `active` lingers after the program has
gone, and the rest counts from the first look that says off. What it says during a photo wasn't looked at.

The head's driver, `HeadDriver`, turns the head, trims a motor that stands beside its aim, holds the head when a turn is
cut short, lets go of a motor that has stalled, is too warm or can't be read for its warmth, and turns no more after three
stalls in ten minutes. That count lives in memory, so **a driver that starts again starts with none**, and a motor that is
stuck for good may stall three more times under it. A motor that is blocked within 6 degrees of its pulse, while its
reading still rounds onto its aim or after a hold, isn't seen as stalled and may go on pushing. Nor is one whose every turn
is given up on in the first pass after its pulse, since one reading off a pulse is no time yet, or one that pushes for less
than 0.2 s each time and turns away in between. A motor that settles a little past each pulse goes past its hold by the same
little, since a hold isn't trimmed.
**No real probe has been read yet.** `OneWireTemperatureProbe` has run only on files the tests wrote, so no real motor's
warmth is known, and the heat stop has run only over pretend probes. While the pan's probe hangs or throws, the tilt's isn't
asked, so a tilt that gets too warm then is let go only at the stale age, with the pan.
**The switch's two real wires have never run on the board.** `GpioHeartbeatLine` and `GpioSupplySense` have run only over a
fake GPIO driver, and nothing in the program makes them. So only the pretend switch has heard an edge or said whether there
is power, and how long a real tap keeps the pin high hasn't been measured. The tests hold how long each level was left
alone in our code, which is not the wire itself. A tap that is cut in two as the pins are let go is set low at the end.
The pin stays high if the program is killed in the middle of a tap, or ends while a read that hangs still holds the
letting go. No edge comes after it, so the switch opens in its own time, and our next first tap sets the pin low first. The
driver looks at the power once a pass, so a loss that begins and ends between two looks goes unseen, and a motor keeps
its pulse through it.

**Nothing in `src/` asks yet which pins SPI holds, or whether this is the bench's board.** Only the bench runner's gate
asks the second, and `ProcDeviceTree` has never run on a Pi.
Where the bus sits in the list and how its pins are written come from the kernel's own source. That this Pi gives its serial
number at the top of the list is assumed.

**`SysfsPiThermometer` has never run on a Pi either.** It has read a temperature only from files the tests wrote, though the
device service asks it for the health of every device. That this Pi names its chip `cpu-thermal` is assumed. A read that
hangs in the kernel keeps one thread for as long as it hangs, and no new number comes until it is back.

In a turn, a fault behind a stop that hangs is written up to 4.5 s after it was found, and in a start only once its caller
gives up, so a program that dies before that loses it. A position lost in a start that is given up at that moment may go
without its note. And if a loop breaks in a hold and a last stop hangs too, that loop leaves no note. Nothing in the
product fills `IHeadJournal`, so the notes are read only by the tests.

A head that sags slower than about 5 degrees a second still counts as steady, since its readings agree within a degree for
the whole 0.2 s. The device service doesn't make the driver, and nothing makes the angle chip, `Ads1115`, a motor's real
pulse, `PwmPulseOutput`, a real probe, `OneWireTemperatureProbe`, or the switch's two real wires. None of them has run on
the board, and the driver has run only over the pretend motors, their pretend probes and the pretend switch. The numbers in
`HeadLimits` are the makers' and arithmetic, provisional until the bench measures the head.

The device service makes the presence sensor's driver and the camera's, but only when it is asked to. By default both
parts are their pretend twins. With `Composition:Presence` set to `Real` it makes `PresenceSensorDriver` over the
board's own lines, `GpioLines`, and its own serial port, `SerialRadarPort`, and with `Composition:Camera` set to `Real`
it makes `CameraDriver` over `RpicamCameraHardware`, but only with `Composition:Head` at `None`, since this camera has no
motors. Both are for the Pi bench alone, by
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md). Each driver sends its notes to a journal of
the service's that writes them on the device's log, `PresenceLog` and `CameraLog`. How that is put together is in
[the device service's page](Nagwag.Devices.Service.md).

[The bench's index](../../hardware/eye/bench/README.md) holds one run of both drivers on the board, by hand, which timed
nothing finely and left many of its cases open, so their numbers are provisional. A script has timed the PIR's line
since, as section 18 says. The presence sensor's numbers stand until this driver has run with them on the Pi and the
bench measures the radar. The radar's no-one duration is among them, and stays the maker's default until it is read back
from the radar. What reading both lines every 0.1 s costs the board's processor isn't measured either.
Every number in the camera adapter's limits and settings, and its driver's hold-off, stands until the bench measures the
Camera Module 3.

What comes next is in [the work log](../work-log.md).

## Related docs

[The building block view](../architecture/05-building-block-view.md), where it sits among Nagwag's projects,
[the pretend devices](Nagwag.Devices.Emulators.md), which fill its ports, and
[the Eye's parts and their drivers](the-eyes-parts.md), which part each driver here runs, as it was bought.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)

[see]: the-eyes-parts.md#seeing-and-sensing
[turn]: the-eyes-parts.md#turning-the-head
[heat]: the-eyes-parts.md#light-and-heat
[pins]: ../../hardware/eye/electronics/pins.md#the-40-pin-header
[i2c]: ../../hardware/eye/electronics/pins.md#the-i2c-bus
[ain]: ../../hardware/eye/electronics/pins.md#the-angle-readers-four-inputs
[cam]: ../../hardware/eye/guides/connect-the-bench-camera.md
[pir]: ../../hardware/eye/electronics/connect-the-pir-and-radar.md
[kit]: ../../hardware/eye/electronics/bench-motor-kit.md
[kit-probes]: ../../hardware/eye/electronics/bench-motor-kit.md#joining-the-two-probes
[sw]: ../../hardware/eye/electronics/motor-switch/README.md
[ds-r]: ../../hardware/eye/electronics/records/datasheets.md#the-motion-sensor-and-the-radars
[ds-b]: ../../hardware/eye/electronics/records/datasheets.md#the-pi-its-sound-board-and-the-bus
[ds-m]: ../../hardware/eye/electronics/records/datasheets.md#the-motors
[ds-s]: ../../hardware/eye/electronics/records/datasheets.md#the-motors-switch
[ds-t]: ../../hardware/eye/electronics/records/datasheets.md#the-temperature-probes-the-thermal-board-and-the-screw-terminals
