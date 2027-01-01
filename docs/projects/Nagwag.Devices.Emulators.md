# Nagwag.Devices.Emulators

> **Explanation.** How the pretend devices stand in for the hardware, and where to look in them. **Elsewhere:** the
> interface they keep is [Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), and the program that serves them is
> [Nagwag.Devices.Service](Nagwag.Devices.Service.md).

![Nagwag.Devices.Emulators at a glance: a pretend camera that turns and takes pictures from its folder of ten night pictures, a pretend presence sensor, a pretend thermal sensor, a pretend speaker that plays a sound for as long as it lasts, a pretend event flow, the pretend lights' hardware, which fills the drivers' lights port, the pretend radar port, which fills the drivers' radar serial port, the pretend sensor line, which fills the drivers' line port, the pretend camera hardware, which fills the drivers' camera port, the pretend camera kept open, which fills their port for one, the pretend motor, which fills the drivers' pulse and voltage ports, the pretend probe on a motor's case, which fills their temperature port, the pretend switch in the motors' supply, which fills their heartbeat port and the port that senses the motors' power, the pretend device tree, which fills their port for the kernel's list of the board, the pretend thermometer of the Pi's chip, which fills their port for that, and the pretend switch of the camera's power, which fills theirs for that, each keeping the contract](diagrams/Nagwag.Devices.Emulators.svg)

It's a library. It references the contract and the drivers, whose hardware ports it fills, and the device service
references it.

## Purpose

Every device tool in Nagwag has a pretend twin, built first. That's one of Nagwag's three standing rules,
[decision record 0001](../adr/0001-three-standing-rules.md). The pretend twin keeps the same contract as the real
device, with no hardware behind it. So a tool and its tests are proved on a laptop before a board or a motor is
bought. The same tests later run on the real one.

Today the library holds four pretend parts, a camera, a presence sensor, a thermal sensor and a speaker, and a pretend
event flow for the siren's board's word. It also holds pretend hardware, for the drivers' own code to run over: the lights',
the radar's serial port, the two sensors' output lines, the camera's, a motor of the head with its probe, the switch in
the motors' supply, the list the kernel keeps of a board's hardware, and the thermometer in the Pi's chip. A camera that
is kept open has a pretend twin here too, and so has the switch of the camera's power, and neither has a real one yet. The
story below follows one pan of the camera, then a picture it takes, then the three others, each set by a test, the health
each one answers, the flow, the lights' hardware, the radar's serial port with the output lines, the camera's hardware, then
the motor, its probe and the switch, then the kernel's list and the chip's thermometer, then the camera that is kept open,
and last the switch of the camera's power. The table after it is the place to look things up.

## How it works

![One aim of the pretend camera: a token already cancelled gives no aim, a camera without motors refuses every aim, a failed head fails every aim naming itself, an aim past its reach on either axis is refused, and any other aim is faced at once](diagrams/Nagwag.Devices.Emulators-flow.svg)

### 1. A camera with no motor

`PretendCamera` keeps the contract's `ICamera`, a camera that aims on two axes and takes pictures. It starts at
home, pan and tilt both at 0, and keeps the aim it faces in memory as one value. When you aim it, it faces the new
pan and tilt at once, both together: no motor, no travel time, and no moment where a reader sees one axis moved and
not the other. It judges the scene's light as a test sets it in `Scene`, unknown until then, and counts each read it
answers in `SceneReads`. A read whose token is already cancelled gets no answer and isn't counted, and with its
camera module failed a read fails naming the module, as a picture does, while a failed head alone still reads. Asked
whether it may keep its camera module open between photos, `MayKeepItsModuleOpen`, it says no, since it has no module.

Martin Fowler calls this a fake in [Mocks Aren't Stubs](https://martinfowler.com/articles/mocksArentStubs.html): a
working object that takes a shortcut. Here the shortcut is an aim in memory instead of a motor. It isn't a
mock, set up with the calls it expects. It really works, so the device service's tool can be run through it.

### 2. It refuses past its own reach

The pretend camera's reach is -35 to 35 degrees on each axis, an `AimReach` it states as `Reach`. Asked for an aim
past it on either axis, it refuses on its own, with an `ArgumentOutOfRangeException` naming `aim`, and neither axis
moves. It doesn't matter what was checked
before it was asked.

That's [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md): a device's limits live in the
device, and a pretend device enforces the same limits as the real one. The device service also reads this reach when
it starts, to make sure its own pan range never reaches past the pan's reach.

An Eye may also be fitted with no motors at all, and `PretendCamera.WithoutMotors()` makes the pretend camera for that
one. Its reach is home alone, 0 on both axes, so its `Reach.IsFixed` is true. It answers for its camera module and for no
head, and a test that sets its head's health is refused, as for any part it doesn't have. It refuses every aim, home too,
with a `NotSupportedException`, and goes on facing home. It takes pictures and judges the scene's light just as the
other one does. The device service makes this one when `Composition:Head` is `None` and the camera is the pretend one,
and the camera that turns when the head is the pretend one.

### 3. A caller that has already given up

`AimAtAsync` takes a cancellation token. If the token is already cancelled when the aim arrives, the camera doesn't
move: it returns a cancelled task and stays where it is. Because it turns at once, there's no move in progress to
stop part of the way. An aim cancelled mid-turn is tested in the device service instead. Its tests use a camera
of their own, which stays mid-turn until the test lets it go.

### 4. A picture from its folder of night pictures

When you ask the pretend camera for a picture, `CaptureAsync` reads a JPEG from its folder and hands it back as the
contract's `CameraFrame`, stamped with the time on its `Clock`. The folder is `PicturesFolder`. Left unset, it's the
camera's own, `Camera/Pictures` beside the program, so a camera made with `new PretendCamera()` needs no settings at
all. A test can give it a folder of its own and a clock that always says the same moment. Both are options with a
default, so the camera needs nothing to exist, by
[the framework's ADR 0040](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md).

The camera lists the folder's `.jpg` files once, the first time it's asked, sorted by name. It takes the first by name
until a test calls `Show` with another. `Show` takes only the exact name of a picture on that list, so a name that
isn't there, or one with a folder in it such as `../a.jpg`, is refused with an `ArgumentException`, and the picture
shown stays as it was. A folder with no picture in it is refused at its first capture, with an
`InvalidOperationException`. A capture whose caller has already given up takes no picture.

A capture is asked for with the contract's `PictureRequest`. The camera keeps the Eye's own `Limits`: a lens sent no
nearer than 10 dioptres, a part at least 0.08 of the view wide and high, a width from 368 to 2304 pixels in steps of
16, a height from 64 to 1296, light from -3 to 3 and sharpness from 0 to 4. Past them it refuses by itself, with an
`ArgumentOutOfRangeException` naming `request`, and its module stays well. A module that a test failed is asked about first. `Requests` keeps what each picture it began was asked for
with, in order, and never one it refused.

The picture is the one shown, whatever the request asks. What the request changes is the reading that comes with it, which
the camera's `PretendLens` gives. While the lens is held it stands at 1 dioptre, a metre away. A search for focus ends at
2 dioptres, half a metre, as found, and a picture at a distance says that distance, held. A test calls `EndSearches` to
make every search from then on end another way, as not found or not said, with the lens where it says or nowhere the camera
can say. No picture has a focus score until a test gives one with `SetFocusScore`.

The rest of the reading comes from the camera's `PretendImageSensor`. It says what part of the view was asked for, how
many of the Eye's 4608 by 2592 pixels that part has and how large the picture is, though the JPEG itself is the same night
picture, never cut or resized. Every picture was exposed 20 ms at a gain of 2 until a test calls `SetLight`, and after
`SayNothingOfFraming` the camera says nothing of the framing. The real camera says what its own program printed
instead, so the part it shows may be a pixel off what was asked.

### 5. Ten night pictures, each with its licence

The camera's own folder holds ten real photographs taken at night, one for each of ten scenes: an empty garden, one
person, a group, a distant person, a dog, a cat, wildlife, a person with a dog, a person with another animal, and a
difficult scene. They're openly licensed, and only under a licence Nagwag may redistribute: public domain, CC0,
CC BY or CC BY-SA, so none forbids commercial use or changes. Each was saved again as the one kind of JPEG the Eye's
camera writes, with both sides a whole number of 16 dots and some bottom rows cropped for it, so that the Eye's strip
can be joined under it.
`pictures.json` beside them holds each picture's scene, the observations expected of it, such as one
person, with a range where a count is honestly
unclear, its lighting and visibility, and where it came from: its title, author, page and licence. `CREDITS.md`
credits each one. They're fixtures for the pretend camera, not a benchmark that proves anything can see people or
animals.

The build copies the pictures and `pictures.json` beside every program and test that takes the pretend camera, the
device service included, so a camera given no folder finds its own wherever it runs.

### 6. Three more parts, set by a test

`PretendPresenceSensor` keeps the contract's `IPresenceSensor`. At first it senses nothing: the radar sees nothing, at
0 metres, and nothing is warm. A test calls `Sense` with a `PresenceReading`, and from then on `ReadAsync` answers
just that reading. Its radar reaches 5 metres, the farthest Hi-Link's own page for the
[HLK-LD2410C](https://www.hlktech.net/index.php?id=1095) says the real one senses, and a reading a test sets further
off is still answered as it was set. A radar that sees no one can't give a distance, so `Sense` refuses a reading
that says no one is there at more than 0 metres, naming the reading as what's wrong; someone at 0 metres, no one at 0
metres, someone at a distance and someone at no distance measured, as the real radar's line alone can say, are all
taken.

It differs from the real one in how a sighting ends. The pretend heat sensor stops saying someone is there the moment a
test sets that nobody is. The real driver goes on saying it for 2 seconds after its sensor's line was last read high, as
part 18 of [the drivers' page](Nagwag.Devices.Drivers.md) tells. So a test on this pretend sensor can't show what those
2 seconds do to a visit. A test that needs them runs the real driver over the pretend lines.

Like the real driver it counts the heat sensor's new movements itself, in the reading's `HeatMovements`, whatever count
the test's own reading has. Each yes after a no is one. It keeps no time, so a no is a rest however short it was. A test
can therefore set no and yes one after the other, and nobody reads the no, but the count has gone up.

`PretendThermalSensor` keeps `IThermalSensor`. At first it finds no hotspots. A test calls `Sense` with a list of
hotspots, and from then on `FindHotspotsAsync` answers those, in the same order. It keeps a read-only copy of the
list, so a test that changes its own list afterwards doesn't change what the sensor answers.

`PretendSpeaker` keeps `ISpeaker`. Words are done at once: `SpeakAsync` is over the moment it's called, which keeps the
contract's promise that it answers only once it's silent. It keeps each utterance it was asked to say, with its volume,
as an `Utterance`, and `Said` gives a test a copy of them all, in order. An utterance whose caller has already given up
isn't kept.

A finished sound is different, because it takes time. `PlayAsync` takes one of the contract's `SpeechSound`s and a
volume, and plays it for as long as it lasts on the speaker's `Clock`, the computer's own unless a test gives it
another. There's nothing to hear. `IsPlaying` says whether a sound is on right now, and once a sound is over `Played`
has it as a `PlayedSound`, with its volume and whether it was heard to its end. A cancellation cuts the sound off right
away. The speaker falls silent and keeps the sound as not whole, and only then does the caller get its
`OperationCanceledException`, so whoever hears back knows it's quiet. A second sound while one plays is refused with an
`InvalidOperationException`, and the first plays on. A sound whose caller has already given up isn't played or kept.
Nor is one at a volume below 0 or above 100: a volume is a percentage, so that is refused with an
`ArgumentOutOfRangeException`. Words aren't checked that way, and `SpeakAsync` still takes any volume.

A real speaker may need a moment to fall silent, and a test can stage that. `Hold` hands it a `HeldSound` for the next
sound. That sound is done when the test calls `Release` and not before, whatever the clock says and also when it was
cancelled meanwhile, and `Reached` tells the test the sound is being held.

`PlayAsync` isn't part of `ISpeaker` yet, so only tests play a sound, and the device service still says words.

`Show`, `Sense`, `Said`, `Played` and `Hold` belong to the pretend classes, not to the contract.
So the device service, which holds only the contract's interfaces, can't reach them. Each pretend part a test can set
while a tool reads it keeps its state behind a plain lock, so a reading is never half old and half new.

### 7. Each part answers its health, ok until a test says otherwise

Every pretend part answers `CheckHealthAsync` for the parts its real twin holds. The camera answers for its camera
module and its head's position, the presence sensor for its radar and its heat sensor apart, the thermal sensor for
itself and the speaker for itself. At first each part answers ok.

A test calls `Answer` with a `PartHealth`, and from then on that part answers it, while the others stay as they were.
So a test can fail the radar and keep the heat sensor ok, the way one of two real sensors can fail alone. A health for
a part the pretend doesn't hold, such as the speaker's given to the camera, is refused with an `ArgumentException`
that names `health`, so a test can't fail a part that isn't there. A check whose caller has already given up answers
nothing.

A failure a test sets also changes what the part does, the way a real driver's fault does. Anything but ok counts, a
degraded part too, but for the camera's module: while it is only degraded it still takes its picture and judges the
scene's light, since a slowed camera works, and its health stays as the test set it. With its head
failed, the camera can't turn: every aim fails with a `PartFailedException` naming
the head and the reason the test gave, and the second one beside it if the test gave that too. An aim past the reach
fails the same, since the head is asked before the reach, and the camera stays where it was. With its camera module
failed, a picture fails the same way, naming the module, while the head still turns; and a failed head alone
still takes a picture. A failed thermal sensor fails a search for hotspots, and a failed speaker fails an
utterance or a sound and keeps nothing of it, each naming itself.

The presence sensor is the one that never fails a reading. A failed radar or heat sensor still reads, and the device
service learns of it from the part's health, never from a fault the reading reports.

Each pretend part keeps its answers in a `PretendHealth` of its own, given the parts it holds in the order it answers
them. It keeps them behind a plain lock, as the readings are kept. `Answer`, like `Sense`, belongs to the pretend
classes, so the device service can't reach it.

### 8. The siren's board's word, sent by a test

The camera hears what the siren's board decided about its events, and its alert requests and clears, on one flow.
Until the board's side is built, `PretendEventFlow` stands in for it. A test calls `Send` with an outcome or a
control, and whoever reads the flow gets each one in the order it was sent, none dropped. A reader opens the flow
first, as the contract asks, and a read before any open, or after the connection was dropped and before the next
open, is refused. A reader with nothing to read waits for the next input, and stops waiting when it cancels.

A test can play a board that goes away, too. `Drop` cuts the connection a reader holds, so its read ends with the
contract's `FlowLostException`. `HoldDown` makes every open from then on lost the same way, and `Restore` lets the
next one connect. What a test sends meanwhile isn't lost: it waits, in its order, for the reader that opens the flow
again. `Attempts` counts every open a reader tried, lost or not. Inside, it's a .NET channel with no limit and one
reader, the camera's, and a connection is a cancellation source that `Drop` cancels. `Send`, `Drop`, `HoldDown` and
`Restore`, like `Sense`, belong to the pretend class, so the device service, which holds only the contract's
`IEventFlow`, can't reach them.

### 9. The lights' hardware, under the real driver

The lights are pretended one level lower than the other parts. Their protection lives in a driver written once in
[Nagwag.Devices.Drivers](Nagwag.Devices.Drivers.md), over a small hardware port, so what is pretended here is only the
hardware: `PretendLightsHardware`, in `Lights/`, fills that port, and the camera's service fits the driver over it. It
starts dark at room temperature, and switches, reads back and reads at once. A test warms its board with `Warm`, sets
the current it draws while lit with `Draw`, stops it measuring the temperature with `StopMeasuringTemperature` or the
current with `StopMeasuringCurrent`, starts measuring the current again with `MeasureCurrentAgain`, and asks `IsLit`,
which is true only while it is switched on and not inhibited. `Hold` makes the next switch, read-back or read wait until
the test lets it go, standing for hardware that hangs. A second hold of a kind before any call has reached the first is
refused, so a test that would lose its first hold fails at that line instead of waiting; once a call has reached it, the
same kind may be held again. `Fail` makes the next one throw, as a bus that didn't answer. `StickOn` stands for a switch
that failed shorted: the output goes on, ignores every off, reads back on and draws its current, until the inhibit
darkens it. `Leak` makes current flow while the output is off. The limits hold a dark current too, 0.05 A, the most an
output that is off may draw. The inhibit is never held or failed: it is a flag that any call sees, and once set, nothing
lights again. Its limits are the drivers' `LightsLimits.Provisional`, reasoned values until part 7 measures the real
LED and driver, with the LED's rating, 85 °C, from its data sheet.

### 10. The radar's serial port, under the real reader

The radar is pretended one level lower too, at the wire. The real LD2410C sends its reports as bytes on a serial port,
and the presence sensor's driver in [Nagwag.Devices.Drivers](Nagwag.Devices.Drivers.md) reads them with a reader loop
that opens the port, reads it and opens it again after a loss. So what is pretended here is the port: the real reader
loop reads it unchanged, and a link that splits frames, fails, closes or ignores its token is proved with no radar
wired.

`PretendRadarPort`, in `Presence/`, fills the drivers' `IRadarSerialPort`. Each open gives a fresh
`PretendRadarConnection`, and a test waits for the one it wants with `OpenedAsync`, counting from one and only the
opens that worked. `FailNextOpen` makes the next open throw an `IOException`, one more for each call, as a port that is
gone, and `Tries` counts every open asked for, the failed ones included. An open whose caller has already given up
opens nothing.

A link reads what a test sends it with `Send`, one send to a read, so a frame sent in three pieces reaches the reader in
three reads; a send longer than the reader's buffer fills it and keeps the rest for the next read. With nothing sent, a
read waits, and `Waiting` is done the first time one has had to. After the bytes already sent, `FailRead` makes every
read throw an `IOException`, as a link that broke, and `Close` makes a read give none, as the far end closing it, which
is how a serial read says so. A waiting read ends with its token as a cancellation, unless a test called
`IgnoreCancellation`: then only closing the link ends it. Closing it, by `DisposeAsync`, fails a read still waiting
with an `ObjectDisposedException`. The real serial port on Linux fails a waiting read too when it is disposed, rather
than cancelling it: the runtime's `SerialStream.Unix.cs` faults it with its file-not-open error, though that source
doesn't show the error's exact type. `IsDisposed` says whether the link was closed, and a second close does nothing
more.

`PretendRadarFrames` builds the bytes a test sends: `Of(report)` gives the basic report frame the real radar sends for a
`RadarReport`, laid out as section 2.3 of Hi-Link's serial protocol V1.07 says, and `Garbled(report)` the same frame
with its check byte wrong, which the driver's reader refuses. So the pretend radar speaks the same wire as the real one.

The presence sensor's two output lines are pretended at the wire as well. The heat sensor and the radar each raise a
line while they sense someone, and the driver reads both through its `ISensorLine` port. `PretendSensorLine`, in
`Presence/`, fills it: it reads low until a test calls `Set` with a level, and from then on reads that level. After
`FailReads`, every read throws an `IOException`, as a pin that can't be read, until a test sets the line again.
After `HoldReads`, a read blocks its thread, as a pin that never answers, until `LetGo`; `HeldReads` counts the reads
waiting there. `Reads` counts every read that ended, the failed ones included, so a test can wait for the driver's loop
to have read it.

The set of lines is pretended too. The drivers' `ISensorLines` hands out the line on each pin, and
`PretendSensorLines`, in `Presence/`, fills it with one `PretendSensorLine` a pin, which a test reaches with
`Line(pin)` whether or not the driver has taken the pin yet. It keeps the board's rules: a pin outside GPIO2 to 27 and
a pin already given are refused, and once the lines are disposed a read throws an `ObjectDisposedException`. `Taken`
names the pins given in order, `Disposals` counts each dispose, and `ReadsAfterDisposal` counts the reads that came too
late, so a test can show that the driver was let go before its lines.

### 11. The camera's hardware, under the real driver

The camera can be pretended one level lower as well, at its port. The camera's driver in
[Nagwag.Devices.Drivers](Nagwag.Devices.Drivers.md) takes its stills through a small port, so `PretendCameraHardware`,
in `Camera/`, fills that port, and the driver runs over it unchanged before the camera is on the bench. Each still it
gives is a copy of the first of the pretend camera's night pictures, by name, which the caller owns. It carries no
sensor time, unless a test sets one with `SetSensorTime` for the stills after it, so a test can stage a time inside
the call, outside it or missing. `SetSensorCelsius` does the same for how warm the camera's chip says it is, any number or
none, 40 °C until a test says otherwise, and a still taken after a none was set carries none. The real driver holds a
failed still's module down until a trial still has come back. The pretend camera of part 1 owes no trial, which is one of
the differences between the two. A still asked with a token already cancelled starts nothing, as the real port's
doesn't, and `StillsStarted` counts the ones that started. `Requests` keeps the request each of those was started
with, in order, so a test can see what the driver asked for. `Fail` makes every still from then on fail with a cause the
real port names, until `Mend` makes them work again. Given a temperature too, such a still fails after the camera had said
how warm it was, as a real one can. This hardware keeps nothing open. So the driver's proof at the start,
`ProveAsync`, is a usual still like any other here, and `StopAsync` has nothing to close.

Each still carries a reading of its lens too, from a `PretendLens` of its own, `Lens`, which a test sets as it does the
pretend camera's in part 4. This port takes any distance a lens is sent to, since it is the driver that refuses one past
the limits, and a check here would hide a driver without one.

A still that fails because its child couldn't be reaped leaves that child held, as the real port keeps one, and
`HoldsAChild` says so from that moment. Until then a cause that was only set holds nothing. While the child is held
every still is refused for it and none is started, so a test can keep the camera busy for as long as it likes. `Mend`
lets the child go too.

`SetAnotherProgram` puts somebody else's program at the camera, in use or stuck, until it is given none.
`FindAnotherProgram` then finds it, and a still meanwhile is refused for it and starts nothing.

`Hold` makes the next still wait until the test ends it, with the still by `Release` or a failure by `Fail`. Called
off while it waits, it ends at once as a cancellation, as a still that was given up before its program began.
`HoldPastItsCallOff` waits for the test whatever its call-off, and that is how the real camera behaves, since a photo
that is called off runs on to its end. Released after its call-off, such a still comes all the same, as the real port
gives it, since it says how warm the camera was, and failed after it, it is that failure. So a test can stage a photo that
runs on, or a child the port says it couldn't reap. A second hold before the first is reached is refused. The pretend
camera itself, in part 1, is still the camera the device service fits unless `Composition:Camera` is set to `Real`,
which fits the real driver over the board's own camera. This pretend hardware is for the tests alone.

### 12. A motor of the head, under the real driver

The pretend camera of part 1 has no motor at all. The real head has two, and each has a wire that says where it stands.
`PretendServo`, in `Head/`, is one of them. It fills both of the drivers' ports for a motor, the pulse that goes in,
`IPulseOutput`, and the volts that come out, `IVoltageInput`. A test makes one for each axis, on that axis's own
calibration and at the angle it rests at. The head's real driver, `HeadDriver`, runs over two of them, in its own tests
and in the camera's shared tests below.

Give it a pulse, and it turns to the angle the pulse stands for as the test's clock moves, at 60 degrees in 0.13 s, the
maker's slowest figure for a motor with nothing on its shaft. It never jumps there, since a driver tested on a motor that
does would never see a turn halfway. With no pulse it stays where it stands, unless a test says it sags. A real
limp motor may, and nobody has measured that yet. How the shaft moves is a part of its own, `PretendShaft`, which a test
reaches only through the motor.

A test can make it go wrong. `Freeze` holds it still whatever its pulse asks. `JamAt` puts something in its way at one
angle: it turns that far and stops, however its pulse is changed. A motor that already has a pulse when it is jammed moves
to that angle at once, even against its own pulse. Freed, it turns on if its pulse is still on and stays where it is if
not, so a test sees whether the driver let it go. `StartLateBy` makes it wait after each new pulse before it turns, and
`LandOffBy` makes it come to rest a little beside its angle. `DriftBy` makes it land that much further off at each new
pulse from then on, so correcting its pulse never quite helps. `TurnByHandTo` turns it to an angle at once, as a hand
would, and keeps it there, pulse or no pulse. `SagWhenLimpBy` makes it turn by itself for as long as it has no pulse, so
many degrees a second.

Its wire can lie too. `Wander` makes every second reading that far off while the motor itself stands still, and
`StickWireAt` makes every reading the same voltage whatever the motor does, one past its own ends too. `MisreadOnceAs`
makes only the next reading wrong, by the angle the test chose. `FailReads` makes the wire unreadable. `FailWrites` makes
every pulse and every stop throw, with the pulse left as it was, and `FailPulses` does so for the pulses alone, so the
motor can still be stopped. `Mend` ends them all.
`HangRead` makes the next read hang, and hands the test a `HungCall`: `Reached` is done once the read is
in, and `LetGo` lets it answer. A read that hangs ignores its caller's token, as a stuck bus would. `HangWrite` does the
same to the next pulse or stop, and that one holds its caller's very thread, as a call stuck in the kernel would. So a
test makes such a call on a thread it can spare. The motor keeps its old pulse until the test lets go.

`Writes` keeps every pulse it was sent, in order, and `Stops` counts the stops, those that failed too. `AnsweredReads`
counts the reads answered by volts or by a refusal. `Degrees` is where the motor really stands and `Pulse` the pulse it
has now, so a test can tell what happened from what the driver believes.

Each real motor also has a probe on its case that says how warm it is. `PretendTemperatureProbe`, beside the motor, fills
the drivers' port for one, `ITemperatureProbe`. It says 25 °C, a cool motor, until a test changes that, and it knows nothing
of the pretend motor, so a motor that turns all night stays cool. `Show` sets another temperature, and `Refuse` makes it
answer with a fault instead of a temperature. `FailReads` makes every read throw, until either of the two. `HangRead` makes
the next read hang and hands the test a `HungCall`. Such a read holds its caller's very thread and ignores its token, as a
wire that is stuck would. `IsHanging` says whether one is held now, and no longer does from the moment the test lets it go,
though the read may still be on its way back. `RunBeforeEachAnswer` runs something of the test's own inside each read, just
before it answers, so a test can keep a read on its way. `StartedReads` and `AnsweredReads` count, so a test can tell that
no read began beside one that hangs.

Both motors get their power through one switch, and `PretendSupplySwitch`, beside them, plays it. It fills the
drivers' port for the wire that keeps that switch closed, `IHeartbeatLine`. Each `MakeEdge` closes it, and it opens by
itself once a set time has gone by without another, which whoever makes it chooses. `IsClosed` says which it is now,
`Edges` counts, and `LongestGap` is the longest time between two edges. `FailTheNextEdge` makes one edge throw, and that one
never came down the wire, so it doesn't count. `RunBeforeEachEdge` and `RunAfterEachEdge` run something of the test's own
inside each edge's call, on either side of the edge. That is how a test lets time go by in there, since the switch only
reads the clock.

The same switch is also the wire that senses the motors' power, the drivers' `ISupplySense`. `IsPowerOn` says whether the
power is there now, and `FailTheNextLook` makes one look throw, as a pin that can't be read does. `MisreadTheNextLook`
makes one say the opposite of what is true, as a loose wire may, while the motors keep the power they really have.
`HangLook` makes the next look hang and hands the test a `HungCall`. Once let go, that look says what is true by then. A
real switch may be slow to close, so whoever makes this one may give it a closing time. The power then comes that long after
the edge that found it open, however many edges follow. `StickOpen` opens it at once and `StickClosed` closes it at once,
and then no edge, or lack of one, changes that until `Mend`. A mended switch goes by its last edge again, one that came
while it was stuck too.

**A pretend motor has power all the time, unless a test puts it behind this switch** with `TakePowerFrom`. From then on it
turns only for as long as the switch gave it power, even when nobody looked at it in the meantime. Without power it is as
limp as a motor with no pulse, so one that sags does so whatever its pulse asks. Its wire then reads 0.02 V. That is near
nothing, but on the maker's provisional numbers it is still a real angle, 89 degrees from home, and a driver must not
believe it. The test can also say how long after the power is back the wire goes on reading that. A wire that is stuck or
unreadable stays so, with power or without.

### 13. The kernel's list of the board

Linux keeps a list of the hardware on a board, its device tree. The drivers' library reads there which pins SPI holds and
which board this is. `PretendDeviceTree`, in `Board/`, plays that list and fills the drivers' port for it, `IDeviceTree`. A
new one has only its top, so it is a board that says nothing of itself. A test puts a property in it with `Put`, as the
bytes the kernel would give, or with `PutText`, which adds the zero byte the kernel ends a text with. A property nobody put
there is no answer, and a read of a node nobody made throws, as on the board. `FailReads` makes every read throw from then on.

### 14. The thermometer in the Pi's chip

The Pi's chip says how warm it is itself. `PretendPiThermometer`, in `Board/` too, plays its thermometer with no Pi and fills
the drivers' port for it, `IPiThermometer`. It says 50 °C until a test shows it another temperature with `Show`. It gives any
number it is shown, one that no Pi can have too, since refusing such a number is the work of the drivers'
`PiTemperatureReader`. `Refuse` makes it give none, as one that can't be read does. `FailReads` makes every read throw, until
it is shown a temperature or refuses. `HangRead` makes the next read hang and hands the test a `HungCall`, the same one the
motor's probe gives. Such a read holds its caller's very thread and ignores its token, as one stuck in the kernel would, and
once let go it says what it was last shown. `StartedReads` and `AnsweredReads` count the reads that came in and those that
were answered, one that threw too.

### 15. A camera that is kept open

A camera can also be opened once and left running, giving one picture after another. The drivers have a small port for
that, `ICameraFeedPort`, and `PretendCameraFeedPort`, in `Camera/`, fills it with no camera behind it. Each open gives a
fresh `PretendCameraFeed`, and `OpenedAsync(number)` lets a test wait for the feed of that open, counting from one and
only the opens that worked. An open whose token is already cancelled starts nothing.

A feed sends a picture every half second, on the clock the test gave the port, so a test moves an hour in a moment. Each
picture is a copy of the first night picture, which the reader owns, and it carries the moment it was taken as a
timestamp of that same clock. Pictures nobody read wait in their order, each with its own moment and not the moment it
was read. On the machine's own clock a timer may come up to a few milliseconds early, and the picture then says now: one
from later than now would be a broken one to whoever reads it. A read that is called off ends only its own wait,
and the next read gets the picture. `PicturesSent` counts every picture sent, read or not, so a test can see whether its clock has run ahead of the reader.

A real camera can't be told to break on time, but this one can. `SendOversized`, `SendBroken`, `SendWithoutTime` and `Die`
each end the feed after the pictures already sent, and every read from then on throws a `CaptureFailedException` with its
own cause, `JpegOversized`, `JpegInvalid`, `TimeInvalid` or `ExitFailed`. If more than one goes wrong, the first cause
stays. `RefuseToEnd` shows only once the feed is closed: the port's `HoldsAChild` then says so, and every later open is
refused as `Unreapable`, with no feed started. `EndAtLast` lets such a program go after all, and then the next one opens.

The other two are no failure of the feed, so they carry no cause. After `GoQuiet` a read just waits, however long, and
whoever reads must decide how long is too long. `SendEvery(pace)` sends as fast as a test likes, and every picture still
comes, in order, with its own moment. `SendTakenAt(timestamp)` sends one picture by hand that says it was taken at whatever
moment the test likes, too early for a caller or even later than now, unless the feed has failed already. Closing the feed
fails a read still waiting with an `ObjectDisposedException`, as the radar's link does.

The drivers' `FedCameraHardware` runs over this twin, with the camera's real driver on top of it, as part 35 of
[their page](Nagwag.Devices.Drivers.md) tells. While it isn't open it takes its single stills from a
`PretendCameraHardware`. The device service opens no feed.

`SetSensorCelsius` makes each picture sent from then on say how warm the camera's chip is, or say nothing of it. A new
feed says 40 °C, cool enough to stay open. A picture that waits to be read keeps the temperature it was sent with.

`HangAfterSaying` makes the feed say one more temperature and then send nothing, as a camera that hangs in the middle of a
picture does. No picture ever carries that number, so a read hears it when it is called off, in the
`FeedCalledOffException` it ends with.

**The pretend camera itself can be held open too.** `PretendCamera` fills the contract's `IStaysOpen`, with its motors
or without. `OpenAsync` gives a hold on it, a `PretendOpening`, which takes the shown picture every half second on
`Clock` and asks the module's health before each one. So a test that shows another picture sees that one next. When a
busy PC ticks late, it sends each picture that was due with the time it was due at, since a real camera keeps its own
beat and the Eye would count the gap as lost photos. One that answers `Overheated` or `HeatUnread` for the module ends
the hold by its heat, and one that makes the module unavailable ends it as lost. It closes by itself at the moment its
owner last named, or after 5 seconds without a word, as the real one does. A photo asked for meanwhile is the next
picture of that hold. `Openings` and `Closings` count, so a test can see that nothing was left open.
`MayKeepItsModuleOpen` still says no, since that asks about a real camera module, and there is none here.

### 16. The switch of the camera's power

A camera cools down by itself only while it has no power, so the drivers ask whether it has any. `PretendCameraPower`, in
`Camera/Heat/`, fills their port for that, `ICameraPower`, with no camera behind it. It is off at first, as a resting
camera's is. `Show` makes it say on, off or not known, and not known is what a switch that can't be read gives. `FailReads`
makes every read throw until it is shown again. `HangRead` makes the next read hang and hands the test a `HungCall`, as the
Pi's thermometer does: the read holds its caller's very thread and ignores its token until the test lets it go.
`StartedReads` counts the reads that came in.

## Structure

This is the place to look things up.

![Nagwag.Devices.Emulators, its types: PretendCamera keeps ICamera, PretendPresenceSensor IPresenceSensor, PretendThermalSensor IThermalSensor, and PretendSpeaker ISpeaker, keeping each Utterance and each PlayedSound and handing out a HeldSound, and each holds a PretendHealth for its parts, PretendLightsHardware fills the drivers' ILightsHardware, and PretendRadarPort fills the drivers' IRadarSerialPort, handing out each PretendRadarConnection, which fills IRadarConnection, PretendSensorLines fills the drivers' ISensorLines, handing out each PretendSensorLine, which fills ISensorLine, PretendCameraHardware fills the drivers' ICameraHardware, handing out each HeldCapture, and both it and PretendCamera hold a PretendLens, and PretendServo fills the drivers' IPulseOutput and IVoltageInput, and PretendTemperatureProbe their ITemperatureProbe, and PretendPiThermometer their IPiThermometer, and PretendCameraPower their ICameraPower, each handing out its HungCalls, and PretendSupplySwitch, from which a PretendServo may take its power, fills their IHeartbeatLine and ISupplySense, and PretendDeviceTree fills their IDeviceTree](diagrams/Nagwag.Devices.Emulators-classes.svg)

| File | What it is |
|---|---|
| `Camera/PretendCamera.cs` | A camera with no hardware: starts at 0, turns at once, reach -35 to 35, no turn for a token already cancelled; `WithoutMotors()`, one that never turns, refuses every aim and has only its camera module; takes the shown picture from `PicturesFolder`, stamped by `Clock`; `Show(fileName)`; its camera module, and its head's position if it has motors, ok until `Answer(health)`; with its head failed a pan fails naming the head, and with its module failed a picture fails naming the module, though not while the module is only degraded; `Limits`, the contract's `PictureLimits.Provisional`, a picture past them refused; `MayKeepItsModuleOpen`, no; `CanStayOpen`, yes, and `OpenAsync(token)`, a hold on it, with `Openings` and `Closings`; `Lens`, a `PretendLens`; `Sensor`, a `PretendImageSensor`; `Requests`, what each picture it began was asked for with; `Scene`, what a scene read answers, and `SceneReads` |
| `Camera/PretendLens.cs` | What a pretend camera says of its lens: held at `HeldAtDioptres`, 1; a search found at 2 dioptres until `EndSearches(result, lensDioptres)`; sent to a distance, held there; no score until `SetFocusScore(score)` |
| `Camera/Sensor/PretendImageSensor.cs` | What a pretend camera says of a picture's framing and light: the framing worked out from what was asked until `SayNothingOfFraming()`; 20 ms and a gain of 2 until `SetLight(light)` |
| `Camera/Pictures/` | Ten night pictures, `night-001.jpg` to `night-010.jpg`, with `pictures.json`, their scenes, expected observations and licences, and `CREDITS.md` |
| `Presence/PretendPresenceSensor.cs` | Nothing sensed at first; a radar reach of 5 metres; `Sense(reading)`, then `ReadAsync` answers it; its radar and heat sensor ok, each until `Answer(health)` |
| `Presence/PretendRadarPort.cs` | The radar's serial port with no radar, filling `IRadarSerialPort`: each `OpenAsync` a fresh link; `OpenedAsync(number)`, `FailNextOpen()` and `Tries` |
| `Presence/PretendRadarConnection.cs` | One pretend link, filling `IRadarConnection`: `Send(bytes)`, one send to a read; `FailRead()` and `Close()` after the bytes sent; `IgnoreCancellation()`; `Waiting` and `IsDisposed`; closing it fails a waiting read |
| `Presence/PretendRadarFrames.cs` | The radar's basic report frame as bytes: `Of(report)` and `Garbled(report)`, its check byte wrong |
| `Presence/PretendSensorLine.cs` | One output line with no sensor, filling the drivers' `ISensorLine`: low at first; `Set(high)`, `FailReads()`, `HoldReads()`, `LetGo()`, `HeldReads` and `Reads` |
| `Presence/PretendSensorLines.cs` | The set of lines with no board, filling the drivers' `ISensorLines`: one `PretendSensorLine` a pin through `Line(pin)`; refuses a pin outside GPIO2 to 27 and a pin already taken; a read after `Dispose` throws; `Taken`, `Disposals` and `ReadsAfterDisposal` |
| `Thermal/PretendThermalSensor.cs` | No hotspots at first; `Sense(hotspots)`, kept as a copy, then `FindHotspotsAsync` answers them; ok until `Answer(health)`, and failed, a search fails naming the sensor |
| `Speech/PretendSpeaker.cs` | Words are done at once, a sound takes as long as it lasts on `Clock`; `Said`, a copy of every utterance with its volume, in order; `PlayAsync(sound, volumePercent, cancellationToken)`, one sound at a time and at a volume of 0 to 100, `IsPlaying`, `Played`, a copy of every sound that is over, and `Hold()`, which holds the next one; ok until `Answer(health)`, and failed, an utterance or a sound fails naming the speaker and isn't kept |
| `Speech/Utterance.cs` | One utterance said, and its volume in percent |
| `Speech/PlayedSound.cs` | One sound played: `Sound`, `VolumePercent`, and `WasWhole`, whether it was heard to its end |
| `Speech/HeldSound.cs` | One held sound: `Reached`, once it is being held, and `Release()`, which lets the speaker fall silent |
| `Health/PretendHealth.cs` | The health a pretend part answers for the parts it holds, each ok until `Answer`; a part it doesn't hold is refused; `FaultOf(part)`, the `PartFailedException` a real driver would throw for a part set anything but ok, with its reason and any second one beside it |
| `Events/PretendEventFlow.cs` | The event flow with no board behind it: `Send(input)`, then, once `OpenAsync` connected, `ReadAllAsync` answers each input in the order sent, until the reader cancels or `Drop()` cuts it as lost; `HoldDown()` makes each open lost until `Restore()`, and `Attempts` counts the opens |
| `Lights/PretendLightsHardware.cs` | The lights' hardware with no LEDs, filling `ILightsHardware`: dark and at 25 °C at first; `Warm(celsius)`, `Draw(amps)`, `StopMeasuringTemperature()`, `StopMeasuringCurrent()` and `MeasureCurrentAgain()`; `StickOn()`, an output stuck on until the inhibit, and `Leak(amps)`, current while off; `IsLit` and `IsInhibited`; `Hold(call)` and `Fail(call)`; `Limits`, the drivers' `LightsLimits.Provisional` |
| `Lights/HeldCall.cs` | One held call: `Reached`, once the call waits at the hold, and `Release()` |
| `Lights/LightsCall.cs` | `Switch`, `ReadOutput` or `Read`, the calls a test may hold or fail |
| `Camera/PretendCameraFeedPort.cs` | The open camera's port with no camera, filling the drivers' `ICameraFeedPort`: each `OpenAsync` a fresh feed on the clock it was given; `OpenedAsync(number)`; `EnsureVacantAsync`, done at once, since nobody else has a pretend camera; `HoldsAChild`, once a feed that refuses to end is closed, each open refused until its program ends at last |
| `Camera/Opening/PretendOpening.cs` | One hold on the pretend camera, the contract's `IOpenCamera`: a picture every half second, the module's health asked before each |
| `Camera/PretendCameraFeed.cs` | One pretend open camera, filling `ICameraFeed`: a picture every half second with its timestamp, or as often as `SendEvery(pace)` says; `SendTakenAt(timestamp)`, one more by hand, taken whenever the test says; `SetSensorCelsius(celsius)`, how warm the chip is in each picture sent from then on, 40 °C by default; `SetLight(hasSettled, brightness)`, how the light stands in each from then on, settled by default; `PicturesSent`, how many it sent, read or not; `GoQuiet()`, `HangAfterSaying(celsius)`, `SendOversized()`, `SendBroken()`, `SendWithoutTime()`, `Die()`, `RefuseToEnd()` and `EndAtLast()`, the broken picture and the one without a time saying how warm the chip is; closing it fails a waiting read |
| `Camera/PretendCameraHardware.cs` | The camera module's hardware with no camera, filling the drivers' `ICameraHardware`: each still a copy of the first night picture by name, with the sensor time `SetSensorTime(at)` gave, none by default, the temperature `SetSensorCelsius(celsius)` gave, 40 °C by default, and the reading its `Lens`, a `PretendLens`, and its `Sensor`, a `PretendImageSensor`, give; `Fail(cause, celsius)`, how warm the camera had said it was left out by default, until `Mend()`; `HoldsAChild`, from a still that failed as unreapable until `Mend()`, each still refused meanwhile; `Hold()`, which a call-off ends at once with no picture, and `HoldPastItsCallOff()`, which only the test ends, as a real photo runs on, and which then gives its picture whether or not it was called off; `StillsStarted`, and `Requests`, what each of them was asked for with |
| `Camera/Heat/PretendCameraPower.cs` | The switch of the camera's power with no camera, filling the drivers' `ICameraPower`: off at first; `Show(status)` and `FailReads()`; `HangRead()`, a `HungCall`; `StartedReads` |
| `Camera/HeldCapture.cs` | One held still: `Reached`, once it waits at the hold, `Release()`, which gives the still, called off or not, and `Fail(cause)` |
| `Head/PretendServo.cs` | One motor of the head and its angle wire, filling the drivers' `IPulseOutput` and `IVoltageInput`: turns to its pulse on the given clock, by the given calibration; `TakePowerFrom(supply, wireWakesAfter)`, from when on it turns only with that switch's power and its wire reads 0.02 V without it; `Freeze()`, `JamAt(degrees)`, `StartLateBy(delay)`, `LandOffBy(degrees)`, `DriftBy(degrees)`, `TurnByHandTo(degrees)`, `SagWhenLimpBy(degreesPerSecond)`, `Wander(degrees)`, `StickWireAt(volts)`, `FailReads()`, `FailWrites()` and `FailPulses()` until `Mend()`; `MisreadOnceAs(degrees)` for one reading; `HangRead()` and `HangWrite()`, each a `HungCall`; `Degrees`, `Pulse`, `Writes`, `Stops` and `AnsweredReads` |
| `Head/PretendShaft.cs` | How that motor's shaft moves: `Turn(pulse)` as far as the clock and its power allow, `TakeAPulse(isNew)`, `TakePowerFrom(supply)`, `Degrees`, `Freeze()`, `JamAt(degrees)`, `StartLateBy(delay)`, `LandOffBy(degrees)`, `DriftBy(degrees)`, `TurnByHandTo(degrees)`, `SagWhenLimpBy(degreesPerSecond)` and `Mend()`; reached only through its motor, which holds the lock |
| `Head/PretendTemperatureProbe.cs` | The probe on one motor's case, filling the drivers' `ITemperatureProbe`: 25 °C at first; `Show(celsius)`, `Refuse(fault)` and `FailReads()`; `HangRead()`, a `HungCall`; `RunBeforeEachAnswer(act)`, inside the read's call; `IsHanging`, `StartedReads` and `AnsweredReads` |
| `Head/PretendSupplySwitch.cs` | The switch in the motors' supply and the wire that senses their power, filling the drivers' `IHeartbeatLine` and `ISupplySense`: closed by an edge, at once or after the closing time it was given, and open again once the given time has gone by without one; `IsClosed`, `Edges` and `LongestGap`; `StickOpen()` and `StickClosed()` until `Mend()`; `FailTheNextLook()`, `MisreadTheNextLook()`, `HangLook()`, `FailTheNextEdge()`, and `RunBeforeEachEdge(act)` and `RunAfterEachEdge(act)`, inside the edge's call |
| `Head/HungCall.cs` | One call that hangs: `Reached`, once it is in, and `LetGo()` |
| `Board/PretendDeviceTree.cs` | The kernel's list of a board's hardware with no board, filling the drivers' `IDeviceTree`: only its top at first; `Put(node, property, value)`, `PutText(node, property, text)` with its zero byte, and `FailReads()` |
| `Board/PretendPiThermometer.cs` | The thermometer in the Pi's chip with no Pi, filling the drivers' `IPiThermometer`: 50 °C at first; `Show(celsius)`, `Refuse()` and `FailReads()`; `HangRead()`, a `HungCall`; `StartedReads` and `AnsweredReads` |

## Configuration

It has no settings and takes no package of its own. It references `Nagwag.Devices.Contract` and
`Nagwag.Devices.Drivers`. The pretend camera's
folder and clock are options set in code, by a test, and nothing reads them from a settings file.

## Extending it

A new pretend device keeps the contract's interface for its kind, and refuses what its real twin would refuse. It's
built before the real device's driver, and its tests are written against the contract, so the same tests can run on
the real one.

## Tests

`tests/Nagwag.Devices.Emulators.Tests` runs them, with `dotnet test tests/Nagwag.Devices.Emulators.Tests`.
`PretendCameraTests` holds what only the pretend camera does, beside the contract it keeps, which the camera's
contract tests below hold. A new one faces home. Aimed at a tilt of -10, it reports -10, the direction and not only the
range. An aim changes both axes as one: a reader, reading while the camera is aimed twenty thousand times between two
aims, never sees the pan of one with the tilt of the other. For pictures, it writes `b.jpg` and then `a.jpg` into a
folder of its own, and holds that a capture answers `a.jpg`, that after `Show("b.jpg")` it answers `b.jpg`, and that
`missing.jpg`, `../a.jpg` and `A.JPG` are refused while `a.jpg` stays shown. It holds that an empty folder is refused,
and that a camera given no settings takes its own `night-001.jpg`. A new camera keeps the Eye's own limits, holds its lens at
1 dioptre and finds focus at 2. With its module failed, a picture past those limits fails naming the module.

`PretendCameraHardwareTests` holds that a still that fails as unreapable, by the cause set or at a hold, leaves a
child held, that every still is refused for it with none started until the test mends it, and that a still that fails
for another cause holds none. What becomes of a still that is called off is held with the real port's, by
`CalledOffCaptureTests` in the drivers' tests. It holds too that the request of each still that started is kept, in order,
and none for a still that was refused or already called off. A proof is one usual still, and a close has nothing to do.

`PretendCameraFeedTests` runs the camera that is kept open on a clock the test moves. It holds that three pictures come
half a second apart, not a millisecond sooner, each whole and with its own timestamp, and that pictures read late keep
their order, their moments and their own bytes. A timer that comes early sends no picture from later than now. It holds
that too big, broken, without its time, dead and refusing to end
each show as their own cause, that a waiting read hears of a fault at once and later reads hear the first one, and that a
picture sent before a fault is still given. A quiet feed keeps a read waiting for an hour, a read called off loses no
picture, and a hundred pictures sent in one second all come. A feed that ended lets the next one open. One that refused to
is held only once it is closed, and no other opens until it ends at last. An open already called off starts nothing. A
picture sent by hand keeps the moment the test gave it, and none comes after a fault. Every picture sent is counted, read or
not.

`PicturesManifestTests` reads `pictures.json` through records of its own, from the copy beside the tests. It holds
that every picture has exactly one entry and every entry its picture, that each entry names its scene, author,
source page and licence, and that every licence is one Nagwag may redistribute, named with the link to its own
terms. Beside the allowed ones, it refuses a non-commercial, a no-derivatives and an unknown licence, and an allowed
name with another licence's link. It holds that each expected observation has a type
and a count inside its range, that the empty garden expects nothing, and that every picture starts FF D8.
`PretendPresenceSensorTests`, `PretendThermalSensorTests` and `PretendSpeakerTests` hold that each starts with
nothing and answers what a test set, in order. The thermal sensor's and the speaker's also hold that each throws for a
caller that has already given up, the presence sensor's being held by its contract's tests below. The thermal sensor's
also holds that a test's list changed afterwards changes nothing, and the speaker's that a cancelled utterance isn't
kept.

`PretendSpeakerSoundTests` plays a sound of two seconds on a clock the test moves. A held sound that is cancelled goes
on playing until the test lets it go, and only then does the call end, with the speaker silent and the sound kept as not
whole. With no hold, one cut off after a second ends right then, with the clock standing still. The sound still plays at
1,999 ms, and at 2,000 it's over and kept whole, with its volume. A sound already cancelled and one on a failed speaker
aren't kept, the second failing with the speaker's name and the reason. A volume of -1 or 101 is refused and nothing is
kept, while 0 and 100 both play, and a call already cancelled is cancelled whatever its volume. And a second sound while
one plays is refused, while the first plays on and ends whole.

For health, `PretendCameraTests` holds that a failure set for the head is answered while the camera module stays ok,
and that the radar's health given to the camera is refused naming `health`. A head set lost beside a lockout refuses an
aim with both reasons. A camera with motors that lost its head still says it can turn and still answers for that head, so
it is never taken for one without. With only its module failed an aim still turns, and with only its head failed a
picture is still taken. `PretendCameraSceneTests` holds the scene's light: a new camera can't judge it, a scene set is
what a read answers and changes the next answer when set again, each read is counted, a read already cancelled isn't
counted, and with only its head failed a read still answers.
`PretendPresenceSensorTests`
holds that a new sensor answers the radar and the heat sensor ok, that the radar failed leaves the heat sensor ok, and
that the speaker's health is refused. It also holds that a reading past the radar's reach is still read as it was set.
The thermal sensor's and the speaker's tests hold that each answers ok, then the failure a test set,
and that once failed each fails its call naming itself and the reason: the thermal sensor though a test had it sense
someone and set it only degraded, and the speaker keeping nothing as said. `DegradedPartTests`, in `Health/`, holds that a
camera whose module is only degraded takes its picture and judges the light, while a degraded head, speaker or thermal
sensor each refuses.

`PresenceSensorContract` is what every presence sensor keeps, written against the contract's `IPresenceSensor` alone, so
the same checks run on the pretend sensor and on the real driver. It lives in `Presence/` of
`tests/Nagwag.Devices.Contract.Testing`, a library that holds no tests. No test project references another, so a project
with a device to check takes the checks from there. The contract is a class of checks with its list of them, `Cases`,
and each check asks for an `IPresenceRig`, which gives it the sensor and says whether the radar's frames reach it.

Here, in `Presence/Contract/`, one generic fixture, `PresenceSensorContractTests`, runs that list on a new rig for
every check, and lets the rig go when the check ends, so a driver's loops stop. The rigs live in `Presence/Rigs/`, and
there are five. `PretendEmptyRoomRig` is the pretend sensor as it is made, and `PretendSomeoneThereRig` the pretend
sensor sensing someone three and a half metres off and warm.

The other three are the drivers' real `PresenceSensorDriver`, each in a `PresenceSensorDriverScene`: the driver over
two pretend lines and the pretend radar port, started as the device service starts it, within the provisional limits
on the real clock. In `PresenceSensorDriverUnheardRadarRig` no frame ever comes, the radar's own line is high and the
heat sensor's is low, so someone is there at no distance. In `PresenceSensorDriverEmptyRoomRig` the radar's frames see
nobody and both lines are low. In `PresenceSensorDriverSomeoneThereRig` the frames measure someone moving a metre and a
half off and both lines are high. Those last two send their frame ten times a second, and the scene is given to the
test only once the radar answers ok.

The same list runs on the real PIR and radar, and `CameraContract` on the real camera, from the bench cases in
`Nagwag.Devices.Drivers.IntegrationTests`. None has run on the Pi yet, and off the bench's own board their gate keeps them
Ignored.

Whatever is in front of the sensor, the contract holds that a read answers within a second, its `ReadDeadline`, with
both the radar's and the heat sensor's reading. It holds that a radar's distance is only what its frames measured:
exactly 0 metres when nobody is there, a number when its frames see someone, and none at all when only its line does. A
read whose caller has already given up reads nothing and ends as a cancellation, and the next read still answers in
time. A health check answers within five seconds, its `CheckDeadline`, for the radar and then the heat sensor, each
once, whatever each one's condition; one whose caller has already given up checks nothing and ends as a cancellation,
and the next check still answers. And the radar's reach is 5 metres, the farthest Hi-Link declares the LD2410C senses,
which the pretend radar and the real one both are.

Those two waits are the contract's own, the same for every presence sensor, pretend or real. The device service waits
just as long by default, and a test of its own keeps it from waiting any less, as
[its doc](Nagwag.Devices.Service.md) tells.

A presence sensor has a second list, `PresenceFaultContract`, for the day one of its two sensors breaks for good. Its
rig is an `IPresenceFaultRig`, which is an `IPresenceRig` that can also break a sensor, and both rigs with someone
there are of that kind. The pretend one has the broken sensor answer that it can't be reached. The driver's one stops
the radar's frames, or makes the heat sensor's line unreadable. Once both sensors have answered ok, one breaks, and the
sensors are read every 50 ms for 3 s with no health check in between. At most one read may fail, naming the broken
sensor. Every other read still senses someone by the good one, and the health check at the end shows the broken one is
not ok. A driver that threw at every read would lose the good sensor's half too, which is what this rules out.
`PresenceFaultContractTests`, beside the first fixture, runs the list on both rigs. It has no bench case, since nobody
can break a real sensor on cue.

A third list, `PresenceMovementContract`, is about the count of the heat sensor's new movements. Its rig is an
`IPresenceMovementRig`, which can make the heat sensor feel somebody and let it rest, and both rigs of an empty room are
of that kind. Two movements with a rest between them count as two, though nobody read the sensor in the rest, and one
that goes on counts once. The pretend sensor takes every no as a rest. The driver's line has to be low for a real second
first. `PresenceMovementContractTests` runs the list on both, and it has no bench case either.

The camera has a contract of its own, written against the contract's `ICamera` and `IAimMount` alone, and its checks
live in the same library. It is split into six, `CameraContract`, `CameraFaultContract`, `CameraFocusContract`,
`CameraFramingContract`, `AimMountContract` and `FixedCameraContract`, because not every camera can do everything. Each is a class of checks in
`Camera/Contract/`, with its list of them, `Cases`, and each asks for a rig in the role it needs.

The roles are interfaces in the library's `Camera/Rigs/`. An `ICameraRig` gives the camera, the clock it stamps its
pictures with, the light of the scene in front of it, and the `Parts` the camera answers for, which are `ICamera.Parts`
unless the rig says otherwise. An `ICameraFaultRig` can also make the camera module stop giving frames. An
`ICameraFocusRig` can say what comes of each picture's focus and its score, and sees what each picture that was begun
was asked for with. No real lens can be told to find nothing, so the camera on the bench never plays it. An
`ICameraFramingRig` is a focus rig that can also say what the camera tells of a picture's light, or make it say nothing of
the framing. An `IAimMountRig` gives a mount with a head that turns and says where that head rests, and it can make the head fail or lose
where it is.

Here, in `Camera/Contract/`, one generic fixture for each contract runs its list on a new rig for every check. A rig is
listed only on the fixtures it can serve, so no case is ever skipped. `ContractCasesTests` holds that each list, the
presence sensor's too, has every check of its contract once, under the check's own name, since a check left out would
compile and never run. There are four rigs, in `Camera/Rigs/`.

`PretendCameraRig` is the pretend camera with its own night pictures, in a lit scene, on a clock fixed at 22:15 UTC on
6 December 2026. It plays every role, failing its module as not answering, its head as a hardware fault and its position
as lost, each through the health a test sets. `FixedPretendCameraRig` is the pretend camera made without motors, in a lit
scene, on the real clock. It names `ICamera.FixedParts` as its parts, and it is a camera rig, a fault rig, a focus rig
and a framing rig, so those contracts run on it whole. It is never an aim rig. `CameraDriverRig` is the real camera driver from
[Nagwag.Devices.Drivers](Nagwag.Devices.Drivers.md) over `PretendCameraHardware`, qualified as the device service
qualifies it, on a clock fixed at 21:00 UTC on 22 December 2026, with a journal nobody reads, since the contract asks
nothing of what the driver notes. It judges no scene, so its scene is `Unknown`, and it fails its module as a port
that stopped answering in time. It has no motors, so it names `ICamera.FixedParts` too, and is a camera rig, a fault rig,
a focus rig and a framing rig, but never an aim rig. Only the clock's time of day is fixed, and its monotonic clock runs in real time.
The fault contract doesn't lean on that time, since a failed still keeps the module down until a trial comes back, and
nothing there takes one.

The last, `HeadDriverRig`, is the head's real driver over two `PretendServo`s, two pretend probes that stay cool and the
pretend switch, which gives both motors their power and which no test asks here. It runs within the provisional limits,
qualified before a test gets it, so the driver has proved the switch by then, with a
journal nobody reads. It takes no pictures, so it is an aim rig alone. Its head rests at pan 7 and tilt -4, so a
driver that
only ever says home, or one with its two motors swapped, is caught. Each motor lands 0.3 degrees beside its pulse's angle,
which is too little to change a whole degree. It fails its head by making every pulse and every stop throw, and loses its
position by making both angle wires unreadable. When a test lets it go, it mends both motors, stops the driver and waits for
its loop to end. Its motors take time to turn, so its clock has to move, and how it does is told below.

`CameraContract` holds, for every camera, that a capture answers within ten seconds, the device's own deadline for a
picture by default, with a whole JPEG, from its FF D8 marker to its FF D9, stamped in UTC at a moment of the camera's
clock between asking and answering. A capture whose caller has already given up ends as a cancellation, and the next
capture still answers. A scene read answers the rig's scene, and one already cancelled ends as a cancellation. A
health check answers within five seconds for exactly the parts its rig names, each once and in that order. It
never says a part is not fitted or not monitored, nor gives a reason only the device's health register may give, and a
new camera's module is ok. A check already cancelled ends as a cancellation. `CameraFaultContract` holds that, with its
module failed, a capture fails naming the module, for the reason its health gives, which isn't ok, and that a scene read
after that capture fails the same way. The capture comes first, since a camera that takes no picture for a scene read
can't know of the failure before it.

`CameraFocusContract` holds that a picture with the lens held, one that searched, one at a distance and a held one again
each come back with their own reading, so nothing of one picture is left in the next, and each with the focus score the
camera had, or none. A search that found nothing, or of which the camera says nothing, comes back as that, with a whole
JPEG and the module ok. A lens is sent to both ends of the camera's reach. Past either end by 0.1, or to a distance that
isn't finite, the camera itself refuses, naming `request`: nothing is begun, the module stays ok and the next picture
comes. Two searches that differ in range, speed and window each reach the hardware as they were asked.

`CameraFramingContract` holds that a part comes back with its real pixels and as wide as them, that the whole view and a
large part come no wider than 2304 and a tall one no higher than 1296, that a width asked for is kept and the
height follows the part's shape. Whatever the part, both sides are multiples of 16, so the pretend camera never gives a
size the real one's program refuses, and the reading says the few pixels more that are shown for it. A darker, sharper picture reaches the hardware as asked and says how it was exposed. The next usual picture after a close-up is as
it was before, and a camera that says nothing of the framing or the light still gives a whole picture. Each setting is
taken at both of its ends, and just past them, or as no finite number, the camera refuses it, naming `request`, with
nothing begun.

`AimMountContract` runs on the pretend camera and on the head's real driver, and takes every angle from the mount's own
reach, or from its rig. It holds that a new mount faces where its head rests, which for the pretend camera is home, that
it can move on both axes and answers its head ok, and that aimed at each corner of its reach and at a point inside it,
the mount faces each exactly. One degree past each of its four ends, or far past one, it refuses naming `aim`, and neither
axis moves. An aim already cancelled moves neither axis either. With its head failed, an aim inside the reach and one past
it each fail naming the head, for the reason its health gives, and neither axis moves. A head that lost its position fails
every aim as `PositionLost`, at home, inside the reach and past it, moves neither axis, and goes on answering
`PositionLost`. An aim that hasn't ended after 15 s of real time fails its test, and so does a rig that isn't ready by then,
so a mount that never answers is named and doesn't hang the run.

`FixedCameraContract` is for a camera without motors, and runs on `FixedPretendCameraRig` and `CameraDriverRig`, so the
pretend one and the real camera's driver keep the same words. Such a camera says
its reach is fixed and answers for its camera module and nothing else, still ok after it was asked to turn. An aim any
other camera could reach and one far past every reach are refused in the same way, with a `NotSupportedException`,
and it still faces home. An aim at home is refused too. An aim already cancelled ends as a cancellation, not as a refusal.

`CameraOpeningContract` and `HoldEndingContract`, in `Camera/Opening/`, hold what every camera keeps that can be held open.
They run on the pretend camera, with its motors and without, through `OpeningPretendCameraRig`, and in the drivers' tests on
the real driver, through `OpeningDriverRig`. The first holds that the pictures come half a second apart with their own
times, that an opening called off leaves nothing open, that a second owner is refused, that a photo asked for meanwhile
comes from the open camera, that a photo with settings of its own is refused, that a slow reader misses the oldest, and
that a failed or too warm camera isn't opened. The second holds each way a hold ends, that an owner's silence ends it and
its word keeps it, the 5 seconds of rest, and that a late letting go never closes a later hold.
`HeldPretendCameraTests` holds the pretend camera's own: another picture shown, its head turned, and a picture it can't
read.

`PretendSensorLineTests`, in `Presence/`, holds that a held read blocks its thread until it is let go and then answers
the line's level, and that reads after that pass at once.

`PretendSensorLinesTests`, in `Presence/`, holds that a taken line reads what the test set on its pin, that a pin
taken twice and one outside GPIO2 to 27 are refused while a free pin is not, 2 and 27 too, that `Taken` keeps the order
and leaves a refused pin out, that a read after disposal throws and is counted, and that each dispose is counted.

`PretendRadarFramesTests`, in `Presence/`, reads the pretend radar's frames back with the drivers' own
`RadarFrameReader`. It holds that two reports built into frames are read back whole and in order with nothing refused,
that the maker's own example of a basic report is, byte for byte, the frame its report builds, and that a garbled frame
gives no report and is refused once, for its check byte. The pretend port and link are proved by the drivers' tests of
the radar's reader loop, which run over them.

`PretendEventFlowTests`, in `Events/`, holds that an outcome and a control sent one after the other are read in that
order, each as it was sent, that a reader waits for an input not yet sent and gets it once it is, and that a reader
that cancels stops waiting as its own cancellation, never as a loss. A read before the flow is open is refused. An
open while the flow is held down is lost, and the first after it is restored opens it, two attempts in all. A drop
ends the read under way as lost, a read after it is refused until the flow is opened again, and the two inputs sent
meanwhile are read after that, in their order.

`LightsHardwareContract`, in `Lights/`, is the lights' hardware port's contract, one generic fixture over a rig that
gives it the port, whether the LEDs are really lit, and a way to hold a call. `PretendLightsRig` is the rig today, and
part 7's real board is the second. It holds that a hardware just made is dark and reads back off, that on and then off
reads back off, that readings are finite or not measured, that the limits are stated with a clearing temperature below
the trip, that the inhibit asserted twice keeps on dark, and that the inhibit completes while a read is held and while a
switch is held, the LEDs dark once each lets go. `PretendLightsTests`, beside it, holds the two faults only the pretend
lights can be given: an output stuck on ignores off, reads back on and draws, until the inhibit darkens it, and a leak
draws while the output is off and reads back off. It also holds the two readings a test can stop: once the current isn't
measured no read gives it, off, lit or leaking, while the board is still read; and once the board isn't measured no read
gives it, off or lit, while the current is still read; and once the current is measured again, a read gives it again.
And it holds that the pretend lights state `LightsLimits.Provisional`'s twelve values, each written out in the test.

`PretendServoTests`, in `Head/`, moves a fake clock and holds that the pretend motor turns as time passes and never at
once, that it stays put with no pulse, and that its wire gives the volts of its own axis's calibration, written out in
the test, on an axis whose volts and pulse fall as its angle rises too. Each way it can go wrong has a test of its own,
and so has each of the three things it counts. All but the two hung calls, which their tests let go, are mended there
too.

`PretendTemperatureProbeTests`, beside it, holds that the pretend probe is cool at first and says what the test shows, that
it answers with the fault a test gave it, that its reads throw until it is shown a temperature again, and that a read that
hangs holds its caller's thread past its token until the test lets it go. One that was let go hangs no more, though it
hasn't answered yet. `PretendSupplySwitchTests` holds that a new switch is open, that an edge keeps it closed for its whole
time and not a moment longer, and that it counts its edges and keeps the longest gap between two. An edge that fails
neither counts nor keeps it closed, and what a test runs inside an edge's call runs on the side of the edge it asked for.
The sense sees the power exactly while the switch is closed, and a look that fails throws. A misread one says the opposite,
and the next is right again. One that hangs keeps its caller until the test lets it go, while the switch still answers
anything else. A slow switch closes its whole time after the edge that found it open, the second time too. Stuck open or
stuck closed, it goes by its edges again only once it is mended. A motor behind it turns for as long as it had power and no
longer, sags without it, and its wire reads near 0 V until its own time after each closing, unless the wire is broken
anyway.

`PretendDeviceTreeTests`, in `Board/`, holds that a new pretend tree has only its top, that a property comes back as it was
put, a text with its zero byte, that one never put is none, and that a read of a missing node throws, as does every read
once a test says so. `PretendPiThermometerTests`, beside it, holds that the pretend thermometer first gives a temperature a Pi
can have and then the one a test shows it, that it gives none when it refuses, that its reads throw until it is shown a
temperature again, and that a read that hangs holds its caller's thread past its token until the test lets it go.

`PretendCameraPowerTests`, in `Camera/Heat/`, holds the same of the pretend switch of the camera's power, which is off until
it is shown otherwise. `PretendFeedHeatTests`, beside it, holds that each picture of the open camera keeps the temperature it
was sent with, none among them, however late it is read.

A head with a motor takes time to turn, and the shared tests know no clock. So `Clocks/` holds something that moves it for
them. `ClockPump` runs a call and moves the test's clock on one pass of the driver's loop at a time, each only once the
loop has read again. A call that has ended moves it no further. `PumpedMount` wraps a mount so that every aim goes through
the pump. A call that takes longer than the time it was given fails by its name, after a last wait in real time, since a
call that has ended may be slow to say so. `ClockPumpTests` holds this over `ScriptedMount`, a mount with no head that does
what each test says: it lands in its third pass, never lands, refuses at once, is held up in a pass, lands late, or stops
reading. It also holds that the pump never needs its caller's own thread, which a test may be blocking.

`HeadDriverRig` is what uses it. The driver's start goes through the pump, and so does every aim the shared tests ask for.
Each gets the longest the driver's own limits let it take, and two passes more: 7.1 s for the start, which may wait that
long for a probe, and 4.6 s for an aim, on the test's clock. When a round of temperatures is due, the rig holds the clock
until both probes have answered too, so a slow machine never makes a temperature look old. That costs little real time, and
the shared aim tests on the head take a second or two together.
`HeadDriverRigTests`, in `Head/`, holds that a new rig's head is ready with nobody moving its clock, and that the clock
has moved by at least the time the motors' power must be there before an angle counts, and the time a head must stand
steady.

## Limits and plans

Almost everything here happens at once: the camera turns at once and the speaker's words are done at once. Only the
pretend motor takes time to turn, on its test's clock, and the pretend speaker takes time to play a sound, on its own.
What waits is a pretend radar link's read, until a test sends it bytes, fails it, closes it or the reader gives up, a
read of the pretend open camera, until its next picture is due on the test's clock, and whatever a test holds on
purpose. The device service serves the tools of all four parts, and nothing in the product reads `pictures.json`. The
pretend radar port, the pretend lines, the pretend camera hardware, the pretend motor, its probe and the switch are used
by tests alone. The real drivers in [Nagwag.Devices.Drivers](Nagwag.Devices.Drivers.md) run over all six there, and when
the device service fits one of those drivers in the product, it runs over the board's own hardware. It doesn't fit the
head's yet. The pretend open camera is used by tests alone too. The camera's driver runs over it there, and no real one
fills that port yet. The pretend switch of the camera's power is used by tests alone as well, and no real one fills its port
yet either. So is the pretend device tree, and no driver reads that list yet. So is the pretend thermometer of
the Pi's chip: a composed device has the real one, even on a computer with no such chip, and says there that it can't be
read. What comes next is in [the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), the interface it keeps;
[Nagwag.Devices.Service](Nagwag.Devices.Service.md), the program that serves it;
[decision record 0001](../adr/0001-three-standing-rules.md), the pretend twin built first;
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md), a device's limits.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
