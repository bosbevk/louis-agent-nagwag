# Nagwag.Devices.Contract

> **Explanation.** What every device, the device service and the tests agree on, and where to look in it.
> **Elsewhere:** how a tool is served is [Nagwag.Devices.Service](Nagwag.Devices.Service.md), and what
> keeps this contract is the pretend devices, [Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), and the real
> drivers, [Nagwag.Devices.Drivers](Nagwag.Devices.Drivers.md).

![Nagwag.Devices.Contract at a glance: nine tools' names, a camera on a two-axis mount that takes pictures and judges the scene's light, a presence sensor, a thermal sensor, a speaker and the one kind of finished sound, the infrared lights with their readings, each part's health, the camera's nine states and the siren's board's event flow, on the framework's wire names, every time written in UTC with a Z](diagrams/Nagwag.Devices.Contract.svg)

It's a contracts library. It holds no behaviour of a device, only what the devices and their callers share, and it
references nothing of Nagwag's. So a device, the brain and a test can each take it alone.

## Purpose

When two programs talk about a device, they have to agree on the words. What is each tool called? How far may the
camera turn? What does a picture, a reading or a warm spot look like? This library answers those questions once, in
C#, so nobody answers them twice and gets them different.

Today it holds what nine tools need, and how every part of the camera says how it is doing. The story below starts
with the tools' names, then the range each axis of a mount keeps and the mount itself, then the camera, which sits on
one and takes pictures, then the radar and heat sensor, the thermal sensor, the speaker and the infrared lights with
the time every value carries, each part's health, the camera's nine states, then what the siren's board tells the
camera about its events, and last what is told of a watch and its photos. The table after it is the place to look
things up.

## How it works

### 1. A tool's name, written once

A tool travels between programs by its name, as text. If the device spelled it one way and the brain another, the
call would miss. So each tool is a member of the enum `DeviceTool`, marked with the name it travels by.
`CameraSetPan` travels as `camera_set_pan`, `CameraSetTilt` as `camera_set_tilt`, `CameraCaptureFrame` as
`camera_capture_frame`, `CameraCaptureAdjusted` as `camera_capture_adjusted`, `MotionGetPresence` as
`motion_get_presence`, `ThermalGetHotspots` as `thermal_get_hotspots`, `AudioSpeak` as `audio_speak` and
`InfraredSetIllumination` as `infrared_set_illumination`.

The mark is the framework's `[WireName]`, from its `LouisAgent.Choices` package. Code reads the name from the enum,
never from a string of its own. So the device service, the brain and the tests all take it from here. That a name
used more than once is an enum is [the framework's ADR 0043](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md).

A tool's name must also suit every place it travels. MCP and each model provider set their own rules for a name. The
tests hold every member of `DeviceTool` to the strictest of them, the framework's rule: 1 to 64 letters, digits,
underscores or hyphens. So a tool added later is checked the moment it's named.

A resource a device serves for reading travels by its name too, and its names sit beside the tools', in the enum
`DeviceResource`, marked the same way. A camera's picture, `CameraFrame`, is listed as `camera_frame`, and a device's
health, `Health`, as `health`, and the infrared lights' latest reading, `Infrared`, as `infrared`. The device registers
the resource under that name, and its read gate knows the
resource by it, so the two can't drift apart. The tests hold every resource's name to the same rule as a tool's.

A tool that says no says it in words, for a person or a model to read. A program shouldn't have to read those words to
know what to do next, since a changed sentence would then change what it does. So a refusal can carry a code too, a
member of the enum `ToolRefusal`. Today there are four. `StateRefused` travels as `state_refused`: the state the device is
in doesn't allow the call, nothing was asked of any part, and the same call works only once the device is in another
state. `StateChanged` travels as `state_changed`: the device's state changed after it let the call in, and that alone
ended the call, so the same call may work now. `TooSoon` travels as `too_soon`: the camera takes fewer pictures for now,
and the next one comes after the seconds left. `CameraBusy` travels as `camera_busy`: the camera does another job, starts
or closes, and nobody knows for how long.

The code travels as a `RefusalNote` in the answer's own `_meta`, the field MCP has for metadata, beside the words and not
among them: `{"nagwag/refusal":{"code":"state_changed"}}`. A wait stands beside the code, never in it:
`{"nagwag/refusal":{"code":"too_soon"},"nagwag/seconds-left":7}`. `RefusalNote.MetaOf(why, secondsLeft)` writes both, and
`RefusalNote.FindIn(meta)` and `RefusalNote.FindSecondsIn(meta)` read them back, so both sides share one form. Only a whole
number from 1 to 60 is a wait, and anything else there is none. What is read comes from outside, so only the
exact form counts. A code nobody knows, one in capitals, a name too many or a note of another shape is no code, and
reading it never fails. A refusal without a code tells a program only that the answer was no.

### 2. A range of angles that answers for itself

A mount turns each of its axes only so far either way. `AngleRange` is that range for one axis, in whole degrees
from the axis's home angle. It holds `MinDegrees` and `MaxDegrees`, the lowest and the highest, and you ask it
`Allows(degrees)` before a mount is told to face an angle. Both ends count as allowed. You can also ask it
`Nearest(degrees)`: an angle inside the range is its own answer, and one past an end gets that end back.

A range whose lowest angle is above its highest can't be made: the constructor refuses it, naming `MinDegrees`. A
range of one angle, the same at both ends, can. It says so itself, as `IsFixed`: an axis with such a range can't turn
at all, as a head with no motor can't.

Three more values sit beside it, for a head that moves on two axes. `AimAngles` is where a head faces, a pan and a
tilt together. A pan's 0 is straight ahead and negative is left. A tilt's 0 is the installed home viewing angle,
which isn't necessarily level, and negative is down. Its `Home` is both at 0. `AimReach` is a pan range and a tilt
range, each checked on its own ends with no symmetry assumed. It allows an aim only when both axes are inside, and
`For(axis)` answers one axis's range. It says of itself, as `IsFixed`, whether neither axis can turn at all. That is how
you tell a camera without motors, as part 4 says. `AimAxis` names one of the two axes, `Pan` or `Tilt`, each with the
name it travels by, `pan` and `tilt`. The mount below is aimed with them.

`AllowedRange` in `Ranges/` is the same idea for a setting. It holds `Least` and `Most`, of any kind of value that
can be put in order, such as a time or a number of bytes, and `Allows(value)` says whether a value lies between them,
both ends counted. A number that isn't one, which .NET calls NaN, is never allowed. It says of itself, as
`IsOneValue`, whether both ends are the same, so a refusal can say that one value is all there is. The device service
holds the ranges of its own settings in it, those of the pictures it keeps and of its controller's numbers.

The values are records because they're values, and the question is asked of them rather than worked out by each
caller. Those are [the framework's ADR 0040](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md)
and [the framework's ADR 0123](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md).

### 3. A mount that aims on two axes, shared by whatever turns

`IAimMount` is what a mount that turns on two axes offers: the pretend camera, and the driver of the real head, which
has run only over pretend motors so far. It lives in `Aim/`, apart from the camera, because turning is a physical
capability, not a camera's identity. A camera has such a mount, and so may another device, without pretending to be a
camera. It turns left and right, the pan, and down and up, the tilt, and it is always aimed at both together, so it is
never told half a move.

It tells you `Aim`, where it last stopped, as an `AimAngles`. Its driver keeps that in memory, so reading it never
asks the hardware and answers at once, even while a move is under way. A pan's 0 is the straight ahead the mount was
calibrated to and a tilt's 0 its installed home viewing angle, the same on every mount, so an aim means the same
direction whichever mount answers it. Negative is left on the pan and down on the tilt. It tells you `Reach`, how far
it can move on each axis at all, as an `AimReach`. And `AimAtAsync` moves both axes to an aim in one call.

`AimAtAsync` takes a cancellation token, and you await it. A real mount takes time to move, so the caller waits.
However the aim ends, turned, refused, cancelled or failed, it ends only once the motor has stopped and `Aim` says
where it stopped. That matters because the device service lets the next job in as soon as this one ends: a driver
that reported a cancellation while its motor still moved would let two moves overlap. A driver that can't say where
the head stopped throws the head's `PartFailedException` with the reason `PositionLost`. Until it knows again, its
health and every refusal say so, as the reason or beside a worse one. It refuses every aim with what its health says,
whoever asks, and neither axis moves, so a move the device service let in before it marked the head down can't turn a
head nobody can place. The same tests hold it on the pretend camera and on the real head's driver over
pretend motors, and part 7 runs them on the real head. A mount refuses to move past its own reach on either axis itself,
whoever asks, and then neither axis moves. The device service asks its own ranges from the settings, one for each axis,
before it asks the camera. When it starts, it checks each against the mount's reach on that axis, so it never widens
what the camera can do. That a device's limits live in the device is
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md).

### 4. A camera that takes pictures, and a picture that is its own

`ICamera` is a camera that takes pictures, on a two-axis mount or, as told further down, without motors. It extends
`IAimMount`, so one camera object does both, and adds `CaptureAsync`, which takes one picture while the caller waits. A
capture completes only once the picture is taken, the way an aim completes only once the motor has stopped.
`ReadSceneLightAsync` judges how lit the scene is from one frame, while the caller waits, and answers a `SceneLight`:
dark, light, or unknown. A frame it can't judge answers unknown, never an exception. A camera that can't judge light at
all takes no picture for it and answers unknown too, so asking it never warms it, and never finds out that it broke.
One already known to be down fails, as a capture does.

A camera may be busy when somebody asks, with another picture, or because it is just starting or closing. Then it takes
none, and the caller hears a `CameraBusyException` and may ask again in a few seconds. That says nothing against the
camera, so it names no part and nothing is marked down for it. A scene read that meets a busy camera answers unknown.

A camera may also be held back because it is too warm. It works, and only won't do this one thing now. Then the caller
hears a `CameraHeldBackException`, in `Camera/HeldBack/`, which is no failure of a part either. The same holds while
nobody can tell how warm it is. Its `Why` is a `HeldBackWhy`, and there are two. Somebody who asked to open the camera
hears `KeptClosed`, and nobody can say for how long. Somebody who asked for a picture hears `TooSoon`: the camera takes
fewer of them for now, and the last one was too short a time ago. That one carries the time left in `Left`, and in
`SecondsLeft` the same in whole seconds, rounded up, so whoever waits that long never comes too early. A `TooSoon` with
no time left can't be made. A camera that may take no photo at all isn't held back but down, and then the caller hears a
`PartFailedException` with its reason.

Whoever asks for a picture hands over a `PictureRequest`, in `Camera/Pictures/`. It says what that one picture is asked
for with, so nothing it asks carries over to the next. It can ask four things: where the picture is to be sharp, what
part of the view it shows and how wide it comes, how much lighter or darker it is, and how sharply its edges are drawn.
A request that says nothing of them is the camera's usual picture, `PictureRequest.Usual`. A scene read takes no request.
Only the pretend camera and the driver over pretend hardware follow all four so far. The real camera takes the focus
alone, and refuses the other three rather than give a picture without them.

Where a picture is to be sharp is a `PictureFocus`, and there are three ways to say it. `Held` leaves the lens where the
camera always holds it, and that is the usual one. `Automatic` lets the camera look for focus by itself, over a
`FocusRange` and at a `FocusSpeed`. It may name a `Window`, the part of the view to focus on, and it may set
`KeepsTheUsualTime`, so the search has to fit in an ordinary picture's time. `AtDistance` sends the lens
to one place, in dioptres. A dioptre is one divided by the metres, so 0 is far away, 2 is half a metre and 10 is 10 cm.
The three are a closed set, so a search that is also given a distance can't be written down.

The window is a `ViewArea`, four shares from 0 to 1 of all the camera sees: its left and top edges, its width and its
height. It lies wholly inside the view, and may touch its edges. Each side is at least a hundredth of the view, since a
thinner one could round to nothing, which a camera may take as its whole view. An area that breaks either rule, or that
holds a number that isn't finite, can't be made, and the refusal names the number that's wrong.

The other three live in `Settings/`. A `PictureFraming` names a part of the view, a `ViewArea`, and a width in pixels,
and either may be left out. With no part it's the whole view. With no width it comes as wide as the part really is on
the sensor, but never wider than 2304 nor higher than 1296. So a tall part comes narrower: a quarter of the view's width
and all of its height has 1152 by 2592 pixels, and comes 576 by 1296. And a small part comes back small and sharp, not
enlarged and soft. A caller may still ask for more, and the height always follows from the part's shape.

Both sides of every picture are multiples of 16, `PictureLimits.BlockSide`. A JPEG is made of blocks that large, and a
strip can be joined under one without opening it only when its blocks are whole. The Eye's still utility also refuses an
odd side, and the camera would then count as broken. A part's own shape seldom fits such a size, and pressing it in would
make a person thinner or broader. So the part shown changes a little instead, about the same middle, and the reading says
which part it was. A part 0.12 of the view each way has 553 by 311 of the sensor's pixels. It comes 560 by 320, and shows
just that many pixels. Everything asked for is in the picture, with at most 15 of its rows or columns more, which counts
most in the lowest pictures. Only a part that fills the view at a named width may have no room to grow. It then loses at
most 4 in 100 of one side: the whole view at 800 comes 448 high and leaves out 12 of the sensor's 2592 rows. The part has
the picture's shape to half a pixel of the sensor on each side. `SensorPart` does that fitting.

A `PictureLight` holds `Ev`, in
exposure steps, where one step is half or double the light and 0 is as the camera judges. A `PictureFinish` holds
`Sharpness`, where 0 is none and 1 is usual.

What may be asked for is the camera's to say. `ICamera.Limits` answers its `PictureLimits`, and `Allows` tells whether a
whole request keeps within them. The lens may go from 0 to the nearest place in its `LensReach`, which for the Eye is 10
dioptres, in `PictureLimits.Provisional`, until the bench has measured it. A part is at least 0.08 of the view wide and
high. A width is from 368 to 2304 pixels, the whole view's too: the sensor's full 4608 waits for a trial of the Pi's
memory on the real Eye. It is a multiple of 16, and any other is refused, never rounded. A width that would make the picture higher than 1296 is refused as well. For a very tall
part even 368 is too wide, so it can't be asked for at any width: with none named it comes narrower than 368, and 192 is
the narrowest there is. A width that would make the picture lower than 64 is refused too, since the Pi's image chip makes
no side shorter and would stretch it: a part as wide as the view and 0.08 high needs a width of 1072. With no width named,
no picture is lower than 112. `Ev` is from -3 to 3, and `Sharpness` from 0 to 4. A number outside any of these, or one that isn't finite, is refused and never moved inside. A camera refuses it by itself, whatever was checked before it was asked,
as [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) has it. That refusal names the request and
comes before anything is begun, so no photo was taken. `PictureRequest.IsRefusedBy` tells it from any other failure.

A camera also says whether it may keep a real camera module open between photos, in `MayKeepItsModuleOpen`. The answer
never changes while the camera lives. It has a default on the interface, and that is yes: a camera that doesn't say counts
as one that may. The device service refuses a start with such a camera beside the real sensors, as
[its page](Nagwag.Devices.Service.md#1-starting-on-loopback-and-shut-until-its-checked) tells.

A camera that can stay open can also be held open, so that one picture comes after another without a new start each time.
That is `IStaysOpen`, in `Camera/Open/`, and it is meant for one owner inside the Eye's own service, never for a caller.
The owner asks `CanStayOpen` first and then `OpenAsync`, which comes back once the first picture is there. What it gets is
an `IOpenCamera`, one hold, and everything else is asked of that. So an owner that lets go of an old hold much too late
never closes the camera somebody holds by then.

The owner reads the pictures from `ReadPicturesAsync`, each with the moment it was really taken. At most ten wait, and
then the oldest goes. It has to say `HoldOn` again and again, each time with the moment until which it wants the camera, a
`SteadyMoment` on the steady clock. The camera closes by itself at that moment, or after 5 seconds without a word,
whichever is first. So an owner that got stuck, or whose letting go was lost, can't keep the camera on, and a word that
comes after the moment brings nothing back. An opening is given a moment too, and is called off at it. `LetGoAsync`
closes it, and comes back once the camera's program is gone, or fails as the camera module after 7 seconds.

A hold always ends with a reason. `Ended` gives an `OpenCameraEnd`: its owner asked or the device's state did, its owner
fell silent, it got too warm, the camera was lost, or it was stopped. For the heat and a loss it carries the module's
reason too. After any of them the camera isn't opened again for 5 seconds, and whoever asks hears `TooSoon` with the time
left. They count from when its program was gone. Louis chose 5 on 1 January 2027, so that somebody who comes soon after
the last one gets photos every half second. After a failure the driver rests longer, by a rule of its own. Single photos may still be taken in that time. These four numbers are in `OpenCameraLimits`, in code, where no
setting reaches them.

Which parts a camera answers for in its health is said once, on the interface itself, as it is for the presence
sensor: `ICamera.Parts` is the camera module and the head's position, in that order, as a list no reader can change.
The service's fitting and the camera's shared tests ask it rather than writing the pair out.

Some cameras have no motors, and that is a kind of camera, never a fault. Such a camera says so by its reach, whose
`IsFixed` is true, and it always faces home. It has no head, so it answers for `ICamera.FixedParts`, the camera module
alone. Ask it to aim and it refuses with a `NotSupportedException`, whatever the aim, home too: an answer that it is
there already would sound like a head that turned. The refusal is never a `PartFailedException`, since that says a part
is broken, and a part that isn't there can't break. .NET's streams tell you what they can do in the same way, with
[a property you ask first](https://learn.microsoft.com/dotnet/api/system.io.stream.canseek).

The kind comes from the reach, which a camera has from its start, and never from how its head is doing. So a camera with
motors that loses its head still says that it turns, and its lost head is still a fault. The real camera's driver is a
camera without motors, and the pretend camera can be made as one too. Both keep this same contract.

The picture comes back as a `CameraFrame`: the JPEG's bytes, `TakenAtUtc`, the moment it was taken, and its `Reading`. A
real driver may write its next picture into the same buffer it used for the last. So the frame copies the bytes into an
array of its own when it's built, and hands them out only as read-only memory, `Jpeg`. The driver may reuse its
buffer the moment `CaptureAsync` returns, and the picture kept is still the one that was taken. A frame of no bytes
can't be made: the constructor refuses it, naming `Jpeg`.

The reading is a `PictureReading`, in `Reported/`: what the camera says of how it took that one picture. It holds where
the lens was sent, in dioptres, what came of focus, and the camera's own focus score. A camera that says nothing of the
lens or the score leaves them out. The lens may read nearer than a caller may ask for, since a search is the camera's own.
A lens distance that is negative or isn't finite is refused, and so is a negative score.

The reading says two more things. Its `FramingReading` holds the part really shown, how many of the sensor's pixels that
part has, and the picture's size, so a caller, the AI too, can tell real detail from a stretched picture. Its
`LightReading` holds how long the picture was exposed and the gain, which is how much the sensor's signal was raised. A
negative time, and a gain that is negative or isn't finite, are refused. A camera that doesn't say any of this leaves it
empty, and nothing is worked out from what was asked. The real camera says it of each single still, and one that is kept
open says none of it.

The bytes never travel in a tool's answer, only a link to them. So what a program wants to know of the picture travels
beside that link, as a `FrameReply`: when it was taken, where the camera faced, whether it had settings of its own, the
reading, and a `StripReply`, what became of the strip with the Eye's name and the time under the photo. A strip that was
put on makes the picture higher than the photo, so the reply says how many rows are the strip's and how many the photo's.
When it couldn't be put on, both are 0 and the whole picture is the photo. Rows that don't fit what is said can't be made
or read.

The rows come from outside, so a program that wants to lean on them asks `IsUnderThePhoto()` first. It says yes only to
a strip that was put on, has 128 rows at most, has fewer rows than the photo above it, and makes, with the photo, no more
rows than a JPEG can hold.

What came of focus is a `FocusResult`. `Held` says that the lens was held at one place, its usual one or a distance it
was sent to. `Found` says that the camera found focus, and `NotFound` that it looked and found none in time, so the
picture may not be sharp. `NotSaid` says that it told nothing that can be read. Found is the camera's own word and no
proof that the picture is sharp: a thing nearer or farther than the range it searched can read as found too. The score is
no proof either. A higher one is sharper only between pictures of the same scene and framing.

### 5. Two readings that say whether someone is there

`IPresenceSensor` reads a radar and a heat sensor together, with `ReadAsync`. Which two parts those are is said once,
on the interface itself: `IPresenceSensor.Parts` is the radar and the heat sensor, in that order, as a list no
reader can change, and the service, the pretend sensor and a real driver all ask it rather than writing the pair
out. It answers a `PresenceReading` that
holds the two side by side: a `RadarReading`, whether the radar saw something and how far away it is in metres, and
a `HeatReading`, whether the heat sensor felt a body's warmth. They stay two readings, never one verdict, so a later
check can see which of them agreed. A radar's distance is a finite number and never negative: the constructor
refuses one that isn't a number or is endless, then a negative one, naming `Metres` each time, and 0 means right at
the sensor. A reading is written into a tool's JSON answer, and .NET's JSON writer refuses a number that isn't
finite, so no such reading is ever made.

Beside the two stands `HeatMovements`, how many new movements the heat sensor has felt since it was started. Somebody can
rest and move again between two readings, and then both say yes. The count tells them apart. It stays inside the device:
the presence tool's answer, `PresenceReply`, doesn't have it.

A radar can also sense someone without knowing how far off they are. The real radar has an output line that goes
high when it senses someone, beside the frames that carry the distance, and when only the line says so, nothing
measured a distance. That reading has `Detected` true and `Metres` empty, written as `null` in the JSON. It is never
written as 0, since 0 is a distance: right at the sensor. Only someone sensed may lack a distance, so the
constructor refuses nobody with no distance, naming `Metres`; nobody there is always at 0 metres.

A caller over MCP gets a `PresenceReply` instead. It holds the same two readings, but each is empty when its sensor
isn't working, and `LeftOut` holds each sensor left out as a `PartHealth`: which part, how it is and why. A failed
sensor's "nobody there" looks just like a working one's, so the reply never carries it. A sensor whose health check
can't see it now gives no reading either, even with its last health ok, and `Unseen` names it, as the same
`MonitoringFault` a health reply carries: the way of watching that failed, here the health check, and the parts it
can't see. Both lists say how each sensor stands once the reading is done. A sensor's trust can also change while it
is read, and then its half is empty this time even if it is ok and seen again by the end: `ChangedDuringRead` names
it, a list of the radar or the heat sensor whose trust version moved between the device's check just before the
read and its check just after. It says the version changed between those two checks, not when the sensor took its
sample, and it is no hardware failure: asking again gives a fresh reading. Health, sight and a change during the read
are different things, so one sensor can be in more than one list. Which sensors are working, which their check can
see and whose trust changed is the device service's to say, from its health register.

One of the two sensors can break while the other works. `ReadAsync` throws the broken one's fault once at most, as it
begins, and after that both still answer, so one that is down doesn't cost the other's reading. The real driver throws
it that once, and the pretend sensor never does. A shared check holds them to it, as
[the pretend devices' doc](Nagwag.Devices.Emulators.md) tells.

The sensor also says how far its radar can sense at all, `RadarReachMetres`, as its maker declares it, the way a pan
mount states its own `Reach`. It's a maximum, never a promise that everyone that far off is seen. So no setting may
ask the radar to judge further than that, and the device service refuses an interaction distance past it. A reading
further off than the reach is still a reading: the contract keeps it as data and refuses nothing.

### 6. Warm places on a grid

`IThermalSensor` finds warm places with `FindHotspotsAsync`, and answers a list of `Hotspot`s, empty when nothing is
warm. The sensor sees a grid of cells, 32 across and 24 down, and `ThermalGrid` names those two numbers, so no check
writes them bare. A hotspot says the first column and row it covers, its width and height in cells, and its warmest
temperature in degrees Celsius. It lies wholly on the grid, or it can't be made: one that starts at a negative
place, covers less than a cell, or reaches past the last column or row is refused, naming the value that's wrong.
Its peak must be a finite number too, any temperature but one that isn't a number or is endless, for the same reason
as the radar's distance.

When a tool answers the hotspots, it answers a `ThermalReading`: a record that holds the list, in the order the
sensor found them. A tool's structured answer over MCP is always a JSON object, never a bare list, so the list sits
inside one, and a caller reads `hotspots` from it.

### 7. A speaker that answers once it is silent, and lights that guard themselves

`ISpeaker` says an utterance aloud with `SpeakAsync`, given the text and a volume in percent. It completes normally
only once all of it was said. When a cancellation cuts it short, it stops the sound, waits until the speaker is
silent, and only then throws `OperationCanceledException`, the way `AimAtAsync` ends only once the motor has stopped.
So whoever waits on it knows the speaker is really quiet when it returns, and can tell an utterance said in full from
one cut off: a driver that went quiet and then returned normally would make a cut-off look whole. How much may be said,
and how often, isn't the speaker's to hold: the contract holds no speech limits, and the device service is where
they go, by [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md).

Beside it sits `SpeechSound`, one finished sound a speaker can play. It's always a whole WAV, a sound file with a short
header in front of its samples, of 16-bit mono at 22,050 samples a second. There is no other kind, so whoever holds one
never has to check its format. You get one in three ways. `FromSamples` takes bare samples and writes the WAV's 44-byte
header for them, and refuses none at all, or a last sample cut in half, with an `ArgumentOutOfRangeException`.
`TryFromSamples` does the same for samples from outside, and answers no in place of that error. `TryRead` takes a WAV
from outside and answers no to anything else: another rate, stereo, 8-bit, no sample at all, or a header that promises
more or fewer bytes than follow it. It works out the one header that is right for that many bytes and compares all 44,
so a good WAV with anything extra in its header is refused too. Each way the sound keeps a copy of its own, and
`Duration` says how long it plays, worked out from its samples: 44,100 bytes of them are one second.

`IsCutShort` answers something else: whether these bytes are the start of a WAV whose end is missing. They are when there
are fewer of them than a header has, or fewer than the header's own size promises. Bytes that don't start as a WAV does,
such as a web page, aren't cut short: they were never a sound. Azure's voice in the watch pack asks it, to tell a sound
that broke off from a bad one.

`FindPromisedBytes` needs only the start of a sound. When the first 44 bytes are the one header that is right for the
number of samples it gives, it answers how many bytes the whole sound has, the header with them. Otherwise it gives
none: for fewer bytes than a header has, for no samples or half a one, for another format and for anything that is no
WAV. `TryRead` asks the same thing, and takes a WAV only when that is exactly how many bytes it was given. Azure's voice
asks it too, to tell a sound that is too long from an answer that is no sound at all.

How long a sound may be isn't the type's to say. That's a limit, and it belongs to the device that plays it. In
[Nagwag.Packs.Watch](Nagwag.Packs.Watch.md) the pretend voice, Azure's and Piper's each make one. Only the pretend
speaker plays one: `ISpeaker` still takes text.

The camera's 940 nm lights are different: they can overheat or draw too much current and hurt themselves, so their
limits live in the driver that switches them, by the same record. `IInfraredLights`, in `Lights/`, switches them on with
`TurnOnAsync`, which throws with nothing lit when the driver's protection refuses, and off with `TurnOffAsync`, which
proves the output dark before it writes down that the lights are off, and is answered after the stop too.
`ReadOutputAsync` reads the output back and answers off or on, throwing when the hardware doesn't answer in time, and
refusing before the driver qualified and after its stop. `ReadLatest` answers the lights' latest trusted reading as a
`LightsSample`, from memory and at once, and throws rather than give one older than the stale age. `AssertInhibit` holds
them dark at once and until the program ends, waiting for no other call, so a stop or a refused start can make them safe
even when something else is stuck. `StopAsync` is their orderly stop. A driver like this one first proves itself once at
the start, through `IQualifies` in `Qualification/`: a qualification whose token is cancelled before its proof has come
leaves the driver unqualified, so a late success counts for nothing. One whose health rests on what it really reads, as
the presence sensor's does, begins its watching all the same, and its stop ends it. The contract holds neither the
hardware's switching nor its limits; they stay with the driver.

A driver's part can also fail or get too hot, at that start or after a good one. One that then stays down until
it has shown it works again says so through `IProvesAgain`, in the same folder. `IsTrialDue` answers at once whether a
trial may be taken now, and starts nothing. It has to be asked regularly, whatever the device's state. A part still held
counts as in use only when this is asked, and its rest then starts again. `TakeTrialAsync` takes one trial and answers
whether it came back. One that comes back lets the part work again, and one that fails throws as the part's fault.
It answers no when it took none, since none was due or something stands in the way.

The driver knows when a trial may come, and whoever asks for it picks a moment when it disturbs nobody. That is a
circuit breaker's half-open try: a part is never let back in because time went by, only because one bounded try came
back. The real camera's driver is the one that owes trials.

A breaker counts a timeout as a failure too, and only the device knows of one. Its deadline ends a call's token, and to
the driver that looks just like a caller who gave up. So the device says it with `KeepTimeout`, naming the call's parts.
It answers at once, starts nothing and never throws.

Some drivers have work of their own the stop must end, such as the real presence sensor's loops, which watch its radar
and its heat sensor the whole time, or a still the real camera has in flight. Such a driver says so through `IStops`, in
`Stopping/`, and its one method, `StopAsync`, ends that work. It fails when it couldn't leave its hardware stopped, so
whoever stops the device hears of it, and it walks away when its token ends, even from hardware that hangs. A second stop
does no new work. The device service stops every driver that says so when the device stops, whether or not the driver
proved itself at the start.

The lights' values do live here, beside their interface, since the device service reads them too. `LightsOutput` is
`Off` or `On`, travelling as `off` and `on`. `LightsReading` holds the current and the board's temperature, each a
`Measurement`: a finite number or not measured at all, never a null and never NaN, so `Measurement.Of` refuses a
number that isn't finite, and asking an unmeasured one for its value throws, so nobody mistakes "no reading" for
"cool". `LightsSample` is a reading with the UTC moment it was read, so whoever holds it can tell how old it is.

A `Measurement` can't go on the wire as it is: a missing number would read as zero. So `MeasurementReply` says in so
many words whether the reading was taken, and carries the number only when it was: a number without the flag, the flag
without a number and a number that isn't finite are all refused, and `MeasurementReply.Of` asks the measurement whether
it was taken before it asks its number. The two are in `Measuring/`, a folder of their own, since the device's health
sends its temperatures the same way. `LightsReply`, in `Lights/Reporting/`, is two of them and the time, made from a
sample with `LightsReply.Of`.

A time travels as UTC with a `Z` at its end, never `+00:00`, and only a time written that way is read back. That is
the work of `UtcTimeConverter`, in `Time/`, which every time in the contract carries on its property: the sample's,
the reply's and the camera frame's. On reading, it refuses a time with any other offset, or with none, which .NET
would otherwise have taken as the reader's local time. `TimesAreWrittenZTests` fails on any time in the contract
that doesn't carry it, and on any `DateTime`, since a time here is always a `DateTimeOffset`.

### 8. Every part says how it is doing

Only a part's own driver can tell whether the part works. So every part's interface, `IAimMount` and with it
`ICamera`, `IPresenceSensor`, `IThermalSensor`, `ISpeaker` and `IInfraredLights`, takes on `IReportsHealth`, and its
`CheckHealthAsync` answers one `PartHealth` for each part the driver holds. A camera answers for its camera module and
its head's position, and the presence sensor for its radar and its heat sensor apart, so one of them can fail while
the other holds. A check only asks: it never takes a picture or turns the head to find out. A mount's head is ok only
once it knows where its calibrated 0 is.

![Each part's health: IAimMount, IPresenceSensor, IThermalSensor, ISpeaker and IInfraredLights inherit IReportsHealth, which answers PartHealth records holding a DevicePart, a PartCondition, a PartReason code and, beside it, a second one it would hide, and PartFailedException names a DevicePart and the same two codes; HealthReply holds the device's Readiness, every PartHealth, any HeldWork, which holds a WorkFailure code, and a MonitoringFault for each failing way of watching, which holds a MonitoringKind and the DevicePart it can't see, and a WarmthReply, which holds a TemperatureReply for each Thermometer, with the LimitsReply of its chip, and a CameraHeatReply, which holds the last CameraStop](diagrams/Nagwag.Devices.Contract-health.svg)

A `PartHealth` names the part, its condition and why. The part is a `DevicePart`, and the parts are the camera's
whole hardware, whether or not a driver answers for each yet: the camera module, the frame store, the head's position,
the head's servo supply, the core supply of the board, the camera module and the controller, the radar, the heat
sensor, the thermal sensor, the sonar, the 940 nm lights, the microphones with their mute, the speaker with its
amplifier, and the link to the siren's board. So the device's health always describes the whole camera.

The condition is a `PartCondition`: ok, degraded, unavailable, not fitted, or not monitored. Not monitored is a part
the camera has but no driver answers for yet, so nothing has looked: it is never read as a fault, and never as ok.

A part that isn't ok always says why, as a `PartReason`, a code the device owns, never a driver's own words. There
are sixteen, and each has one owner, written out reason by reason in `PartReasonOwnership`, in `Health/Reasons/`. The
register's own are not checked yet, not fitted, not monitored and no driver, which the device's setup and its own
checks say, and driver timed out, when a driver didn't answer within the deadline the device service set. A
driver's are no response, when the hardware didn't answer its driver, bad readings, position lost, overheated,
heat unread, when nobody can tell how warm the part is, cannot close, when it can't be switched off, which today only
the camera says, camera off unseen, when nobody can see whether a stopped camera is off, in use, when another program
than the device's own is using it, which like camera off unseen only the camera says today, hardware fault for any
other fault the hardware reports, over current, a trip on too much current, and protection
lockout, which holds a part off after repeated trips, repeated faults or lost evidence until a person recommissions it
or, where the part has no recommissioning yet, the device restarts, or after an inhibit or a stop, which only a restart
lifts. A reason added to the sixteen has no owner until it is written in there. A health that isn't ok with no reason
can't be made, nor one that is ok with a reason, nor one whose reason is a number that isn't one of the sixteen: the
constructor refuses each, naming `reason`. It refuses a part or a condition that is a number that isn't one of them as
well, naming `part` or `condition`, so a health never holds what has no name to travel by. Every part, every condition
and every reason travels by a name of its own, marked with `[WireName]`, such as `head_position`, `not_monitored` and
`no_response`.

One reason can hide another. Say the head's motors are locked out, and then nobody knows where the head stands either.
The worst is said first, so the reason stays `protection_lockout`, and a health may give a second one beside it, in
`Beside`: here `position_lost`. So whoever reads the health hears both. Most of the time there is none.

The camera has one too. When it got too hot it takes no photo until it has been seen switched off for ten minutes. If
nobody can read its switch, nobody ever sees that, and the stop won't end by itself. So its health keeps `overheated`, or
`heat_unread`, and says `camera_off_unseen` beside it. The camera's driver never gives that one first.

`PartReasonOwnership.MayStandBeside` holds what may stand there. There must be a first reason, the second must say
something else, and it must be a driver's own to give. The constructor refuses any other, naming `beside`.

When a driver's call meets a hardware fault, the driver throws `PartFailedException`, naming the part, why as a
`PartReason`, and, if it likes, its own words as a detail, such as "no frame for two seconds". The reason becomes
the part's health, and a driver speaks only of its own hardware, so a reason that isn't one of a driver's eleven is
refused, one of the register's five as much as a number that is no reason, naming `reason`. It may give a second
reason beside the first, by the same rule as a health, and `PartHealth.Of` makes the part's health of both. The part
is named in the device's log, so a number that isn't one of the parts is refused too, naming `part`. A health can
still hold any of the sixteen as its first reason, since the register gives its own five. The detail goes only to the
device's own log: it never enters the exception's message, the part's health or anything the device sends. It
throws it for nothing else, so whoever reads it can mark that part down at once and never take a cancellation or a
refused argument for a fault.

How the whole device is doing travels as one record, `HealthReply`, in `Health/Reporting/`. It holds the camera's
operating state, its readiness, every part's `PartHealth` and the work its controller stopped trying, if any. The
readiness is a `Readiness`: waiting, while something needed hasn't answered yet or can't be seen now; ready, once every
needed part has answered that it does its job, and a sensor that can notice somebody can be seen; or lost, once a needed
part has answered that it doesn't. A part that is ok does its job, and so does a camera module that is only degraded, so
a ready device may list a degraded camera among its parts. Each travels by its own name, `waiting`, `ready` or
`lost`. The held work is a `HeldWork`, the state the work belonged to and a `WorkFailure`, the code of where it failed;
it is software, no part's fault, so it never moves the readiness. There
are two codes, one for each place the work can fail. `camera_operation_failed` means the head's driver failed a turn
without naming a part, and `controller_work_failed` means the controller's own work failed anywhere else.
The state already says which work it
was, so the code says only where. The code is the device's own, never an exception's text: a message can name a file's
path or the device's host, and this record leaves the device for the brain, the siren's board and the app. The text
stays in the device's own log. The record also says which of the device's parts are pretend, in `PretendParts`, each
by its wire name in the order `DevicePart` names them. A device with no pretend part says so with an empty list,
never by leaving the list out, so whoever reads it never has to guess whether the device's answers came from real
hardware. The list says only what the device was told when it was put together: in the device service that is the
composition every program builds through, so a composed device's empty list says nothing is pretend, while a device a
test puts together by hand is told of no pretend part and names none, even over pretend parts. Then the record says how
the bench's picture switch stands, in `PicturesInWatching`, a `SwitchState`. It says what holds on the device and not
what its settings ask for, so `on` means a caller may take a picture while the camera watches, and each other word means
it may not. `off_unreadable` covers two cases: the setting's own word is neither true nor false, or a value, a null or
an empty object stands where the whole section of its settings belongs.

Next comes `NewestEvent`, a `NoticedEvent`, null before the first event the camera opens. The page also names the
newest event the Eye opened, and `isDriving` says whether that event is the one moving the Eye at the moment you read
it. A no doesn't mean that nobody is there, that the area is quiet or that the event is over. A yes doesn't mean that
somebody is still there: with the radar out, a quiet motion sensor can't say that they left, so the page can go on
saying yes for hours in an empty yard.

A `NoticedEvent` carries the event's `EventId`, `NoticedAtUtc`, when it was noticed, `NoticedBy`, the parts that noticed
it, and `IsDriving`. An event can drive the camera in four states only: Detection, Verification, Tracking and
Interaction. `DrivingStates.Includes` says so. The device service answers this record when its health is read, and the
same shape is the one a device's health takes wherever it goes.

The last field is `Warmth`, a `WarmthReply`, in `Health/Reporting/Temperatures/`: how warm the Eye is. Say the chip in
its small computer was 58.532 °C six seconds before you got the page. Then the page has that number just as it was read,
`readAtUtc`, when it was read, and `answeredAtUtc`, when the Eye answered. Take the one from the other and you have the
number's age, whatever your own clock says.

An Eye that can't read a chip doesn't leave it out, and never says 0. It says that nothing was measured, with no number
and no time, and gives the reason in `missing`. There are three. `unreadable` means that it should have a number and
hasn't. `resting` is the camera's alone: it was seen switched off, and its chip says nothing then. And `not_read_yet`
means that a number may still be on its way. So each `TemperatureReply` is a number with its time, or a reason with
neither, and one that is anything in between can't be made. A `WarmthReply` can't be made without a word on the Pi's chip,
with one thermometer twice, or with a number read after the answer. The Pi's chip travels as `pi_chip`, and the one in
the camera as `camera_chip`.

A number can also be one that no such chip gives, say 250 °C. That is a fault, never a reading. `ThermometerRange` says
which numbers each thermometer can give: the Pi's chip from -20 °C on, and under 100, and the camera's from 1 °C to 127,
both included. The Pi's board is made for the cold down to -20, so on a freezing night its number still counts. Exactly 0
never does: an empty reading gives that, and no real one from the Pi's chip does. The nearest two are -0.108 and 0.43. Far
too low is as wrong as far too high, since it would call a hot chip cool. A `TemperatureReply` with a number outside the
range can't be made, so the Eye can't send one, and whoever reads a page with one in it can't take it for a temperature.

A number says little on its own. Is 58 °C a lot? So each temperature has a place for its `Limits`, a `LimitsReply`:
from where on the chip is too warm, from where on it stops the camera, and under what it is cool again. And the numbers
together don't say what the camera may do either. After it was too hot it takes no photo for a while, however cool both
chips are again. So nobody works that out. The Eye says it, in `Camera`, a `CameraHeatReply`. Its `Stage` is `normal`,
`slowed` or `stopped`, and its `Reason` says why it isn't normal. `LastStop` is the newest time the heat allowed no photos,
a `CameraStop` with its beginning and, once it is over, its end. `SeesTheCameraOff` says whether the Eye can see if the
camera is switched off. It is no word on whether it is off: only a switch that can't be read makes it a no.

All of that comes together or not at all. A `WarmthReply` with a camera's heat but without the camera's chip, or without
the limits of either chip, can't be made, and nor can one with any of those and no camera's heat. Limits that are out of
order can't be made either. They only tell: whoever changes one on the page changes nothing in the Eye.

Whoever knows all this answers `IReportsWarmth`, whose `ReadWarmth()` gives one `WarmthReply` of one moment. The real
camera's driver does, and the health of an Eye with that camera serves its answer whole. Any other device's health has the
Pi's chip alone, with `limits` and `camera` both null.

How warm a chip is says nothing of how warm the room is.

A part's last health can be old news when the device can't watch it any more, so the reply also carries `Monitoring`,
a list of each way of watching that is failing now. Each entry is a `MonitoringFault`: a `MonitoringKind` and the
parts it can't see. There are two kinds. `presence_sampling_failed` means reading the radar and the heat sensor keeps
failing, and `health_check_failed` means asking a driver how its parts are doing keeps failing. A fault sits beside
the parts' health and never changes it, so a reader sees both the last answer and that it can't be refreshed. The
readiness does go by it: a camera that would be ready says it is waiting while neither sensor is both ok and seen, and
the list says why. The list is empty while every way of watching works. A fault takes only the contract's own codes: a
kind or a part that
isn't one is refused, naming `monitor` or `parts`.

### 9. The camera's nine states

The camera keeps its own operating state, and the contract names the nine it can be in, `OperatingState`, in Rev L's
order. In Boot it checks its parts and moves nothing until they answer. In Watching it waits, and sweeps its view when
it pans. A sensor waking it takes it to Detection, where it pauses on the event, then Verification to check the event
is real, Tracking to follow a confirmed target, and Interaction once the target is close enough to speak to. Alert
holds while a danger or an authorised request stands, until it is cleared. Recovery holds the view for a while after
an event, then returns home. Fault is where it goes when a part it needs fails: it holds the head still
and keeps sensing with what still works.

Each state travels by a name written on it, such as `watching` and `fault`, as the parts and their conditions do. The
state lives in the contract because it travels: the device service changes it, and whoever reads the camera's health
reads it too. The farm's armed state is another thing altogether, kept by the siren's board, and none of these.

*Decided in:* [decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 10. What the siren's board tells the camera: one flow, two ids

The camera makes an event when it wakes, and the siren's board answers about it later: accepted for a closer look,
confirmed real, not confirmed, a danger confirmed, or finished, its final word. Beside those, the board can send an
authorised request for Alert, and later clear it. The contract carries both on one stream, `IEventFlow`, which the
camera only reads, in the order the inputs came. Each input is a `FlowInput`, and there are exactly two kinds. An
`EventOutcome` names the event, the area it was made in and its `OutcomeKind`. An `AlertControl` names its request
and its `AlertControlKind`, a request or a clear. `FlowInput` is a closed set: an abstract record no one outside can
extend, with its two cases sealed inside it, so whoever reads the stream handles exactly these two.

An event's id and a request's id are both a random Guid inside, but they are two types, `DeviceEventId` and
`AlertRequestId`. Neither converts to the other or to a Guid, so the compiler refuses a request's id where an event's
is wanted. C# can always make a default one of a value type, so each id answers `IsValid`, and a default id is never
valid. Both inputs refuse a default id, naming `EventId` or `RequestId`, and an outcome refuses a blank area, naming
`Area`. Each kind travels by a name written on it, such as `danger_confirmed` and `clear`. An event's id has a JSON
form, its Guid's text with the dashes, and nothing else is read as one. The empty id is refused both ways, so no id that
names no event is sent or read. An alert request's id and the two inputs have no JSON form of their own.

A flow has a connection to the board, and the contract says how its reader learns of it. The reader calls
`OpenAsync` first, which ends only once the flow is connected and its subscription accepted, and only then reads.
When the connection is lost, or can't be made, the flow throws `FlowLostException`, from `Events/Failures/`, whether
on the open or in the middle of a read. It's the one failure that says the trouble is the transport's and passes, so
a reader opens the flow again after it, and after nothing else. It can carry the transport's own failure inside it.
The flow never promises to hand an input on exactly once: one can come again after a new connection, so a reader
keeps each by its id.

![The event flow: IEventFlow hands out FlowInput, a closed set of two sealed cases, an EventOutcome holding a DeviceEventId and an OutcomeKind, and an AlertControl holding an AlertRequestId and an AlertControlKind; neither id converts to the other or to a Guid](diagrams/Nagwag.Devices.Contract-events.svg)

*Decided in:* [decision record 0002](../adr/0002-tools-over-mcp-events-over-mqtt.md),
[decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md),
[the framework's ADR 0040](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md)
and [the framework's ADR 0123](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md).

### 11. A watch: numbered photos, counted losses and one answer

In a watch a program on another computer reads the photos the Eye takes, a few at a time. Two things must never be
mixed up there: a photo that was lost, and an Eye that was started again. So each photo has a `KeptNumber` of two
halves. One is a `StartName`, a random name the Eye's service draws as it starts. The other is the photo's place in
that start, counted from 1. Nothing has to be saved for a number never to come twice. Two numbers of one start have an
order, by `IsAfter`. Two numbers of different starts have none, and asking for it is refused, so a restart never reads
as a loss. `IsFromSameStartAs` tells the two cases apart.

Beside each photo go its `KeptFacts`: its number, when the camera took it, how old it was when it was read, by the Eye's
steady clock, so a reader whose time of day differs still knows its age, how many bytes it is, how warm the camera was,
which movement it belongs to, whether the camera had settled on the light, and the strip under it, so no reader takes
those rows for what the camera saw. What isn't known is said. A temperature nobody could read is "not measured", and a movement
nobody knows is none.

A photo that is missing is told too. A `KeptGap` names the first and the last number without a photo and one `GapReason`
for all of them, such as `queue_full`, `strip_failed` or `heat`, and `CountMissing()` counts both ends. `camera_opening`
is no fault: the camera was still on its way, and a reader never counts such a number as lost. Neither does it count
`camera_closed` for as long as the camera may only be resting after its last closing. One that wouldn't open,
or gave nothing once open, is `camera_failed`. None of the reasons says that nobody was there. The count holds within
one start only: photos nobody had read when the Eye's service starts again are lost, and no gap tells of them.

A program that asks for a watch hears a `WatchReply`: a `WatchState`, the `WatchReason` it isn't open, and since when.
Only `open` has no reason, and an answer that breaks that can't be made. When no sensor noticed anything, the reason is
`no_sign` only while the radar's word counts. Otherwise it is `sensors_not_counted`, since somebody may be there
unnoticed. When one sensor still notices something, but nothing new, and alone had its time for it, it is
`one_sensor_alone`. When one sensor alone noticed a new movement and the time it may have in an hour is gone, it is
`one_sensor_used_up`. `SinceUtc` is the Eye's time of day, which can be set meanwhile, so it is no way to count how long
something lasted.

The tool `camera_watch` answers with that `WatchReply`. The photos come from the resource `camera_watch_photos`, whose
addresses `KeptAddress` writes and reads: `nagwag://camera/<device>/watch` for all there are, and with `/<start>/<place>`
behind it only the ones after that number. An answer begins with a `KeptGroupReply` as JSON: the start, the facts of each
photo, the gaps, the last number it covers in `readUpTo`, to ask after next time, and the oldest photo still held. The
photos follow in the same order, each under its name, the first address with `#<start>/<place>` behind it. Both sides
write and read all of it by `WatchWire.Options`, which refuses a name that is missing or unknown. The rules behind them are
in the device service, told in [its own doc](Nagwag.Devices.Service.md).

*Decided in:* [decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md), and by the rule of
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) that a device's limits live in its own code.
That a watch may keep the camera open is approved by Louis on 31 December 2026, not in the record yet. That one sensor
alone does so only within limits is approved by Louis on 26 December 2026, not in the record yet either.

## Structure

This is the place to look things up.

![Nagwag.Devices.Contract, its types: the DeviceTool enum, ICamera over IAimMount with AngleRange, PictureRequest with its PictureFocus and ViewArea, PictureLimits with its LensReach, CameraFrame with its PictureReading, the aim's AimAngles, AimReach and AimAxis, IPresenceSensor with its three readings, IThermalSensor with Hotspot, ThermalGrid and ThermalReading, ISpeaker, the finished SpeechSound, IInfraredLights with the LightsSample it answers, its LightsReading and the LightsReply that carries it, SceneLight, and the OperatingState enum of the camera's nine states](diagrams/Nagwag.Devices.Contract-classes.svg)

| File | What it is |
|---|---|
| `Tools/DeviceTool.cs` | The tools a device offers, each with the name it travels by: `camera_set_pan`, `camera_set_tilt`, `camera_capture_frame`, `camera_capture_adjusted`, `camera_watch`, `motion_get_presence`, `thermal_get_hotspots`, `audio_speak` and `infrared_set_illumination` |
| `Tools/AnswerNote.cs` | How a value is written into an answer's `_meta` and read back, or nothing when it isn't exactly that value; `RefusalNote` and `FrameReply` both use it |
| `Tools/DeviceResource.cs` | The resources a device serves for reading, each with the name it is listed under: `camera_frame`, `camera_watch_photos`, `health` and `infrared` |
| `Tools/ToolRefusal.cs` | Why a call was refused, where a program may act on it: `state_refused`, `state_changed`, `too_soon` and `camera_busy` |
| `Tools/RefusalNote.cs` | That code as it travels beside a refusal's words, under `nagwag/refusal` in the answer's `_meta`, with the whole seconds left, 1 to 60, under `nagwag/seconds-left`: `MetaOf(why, secondsLeft)` writes them, and `FindIn(meta)` and `FindSecondsIn(meta)` read each or give none |
| `Aim/AngleRange.cs` | One axis's range of angles, from `MinDegrees` to `MaxDegrees`, that answers `Allows(degrees)`, `Nearest(degrees)` and `IsFixed`, whether the two are the same angle |
| `Ranges/AllowedRange.cs` | The values a setting may take, from `Least` to `Most`, that answers `Allows(value)`, both ends among them and never NaN, and `IsOneValue` |
| `Aim/AimAngles.cs` | Where a head faces: `PanDegrees` and `TiltDegrees`, `Home`, both at 0 |
| `Aim/AimReach.cs` | A head's `Pan` and `Tilt` ranges, which answer `Allows(aim)`, `For(axis)` and `IsFixed`, whether neither can turn |
| `Aim/AimAxis.cs` | A head's two axes, `Pan` and `Tilt`, travelling as `pan` and `tilt` |
| `Aim/IAimMount.cs` | A mount that aims what it carries on two axes: `Aim`, where it last stopped, kept in memory, `Reach`, an `AimReach`, and `AimAtAsync(aim, cancellationToken)`, which ends once the motor has stopped and throws the head's `PositionLost` when it can't say where, which every refusal then says until it knows again, with its health through `IReportsHealth` |
| `Camera/ICamera.cs` | A camera that takes pictures, on a two-axis mount or without motors: `IAimMount`, `Parts` (the camera module and the head's position), `FixedParts`, what one without motors answers for (the camera module alone), `Limits`, the `PictureLimits` it keeps by itself, `MayKeepItsModuleOpen`, yes for a camera that doesn't say, `CaptureAsync(request, cancellationToken)` and `ReadSceneLightAsync(cancellationToken)` |
| `Camera/Pictures/PictureRequest.cs` | What one picture is asked for with, for that picture alone: `Focus`, a `PictureFocus`, held unless set, `Framing`, `Light` and `Finish`, nothing of their own unless set, and `Usual`, the camera's own usual picture; `IsRefusedBy(thrown)`, whether a camera refused its request before it began anything |
| `Camera/Pictures/PictureFocus.cs` | Where one picture is to be sharp, one of three: `Held`, `Automatic(Range, Speed)` with an optional `Window` and `KeepsTheUsualTime`, or `AtDistance(LensDioptres)` |
| `Camera/Pictures/FocusRange.cs` | How near and far a search for focus looks: `Normal`, `Macro` or `Full` |
| `Camera/Pictures/FocusSpeed.cs` | How fast a search moves the lens: `Normal` or `Fast` |
| `Camera/Pictures/ViewArea.cs` | A part of the whole view, as shares of it: `Left`, `Top`, `Width` and `Height`, wholly inside it, with no side under `ShortestSide`, 0.01 |
| `Camera/Pictures/LensReach.cs` | How near a lens may be sent, `NearestDioptres`, which answers `Allows(lensDioptres)`, from 0 to there |
| `Camera/Pictures/Settings/PictureLimits.cs` | What one camera lets a picture be asked for with: `Lens`, a `LensReach`, and `Allows(request)`; `SmallestPartSide`, 0.08, `NarrowestPicture` and `WidestPicture`, 368 and 2304, `LowestPicture` and `HighestPicture`, 64 and 1296, `BlockSide`, the 16 each side is a multiple of, `LeastEv` and `MostEv`, -3 and 3, `LeastSharpness` and `MostSharpness`, 0 and 4; `Provisional`, the Eye's own, 10 dioptres until the bench |
| `Camera/Pictures/Settings/PictureFraming.cs` | What part of the view a picture shows, `Area`, and how wide it comes, `Width`, each optional; `WorkOutReading()`, what that really shows on the Eye's sensor and how large it comes, in whole blocks, and `WorkOutSize()`, that size alone |
| `Camera/Pictures/Settings/SensorPart.cs` | A part of the view in the pixels of the Eye's sensor of 4608 by 2592, which it grows to a picture's shape, or to the largest in that shape the view holds |
| `Camera/Pictures/Settings/PictureLight.cs` | How much lighter or darker, `Ev`, 0 unless set |
| `Camera/Pictures/Settings/PictureFinish.cs` | How sharply the edges are drawn, `Sharpness`, 1 unless set |
| `Camera/Pictures/Reported/PictureReading.cs` | What the camera says of how it took one picture: `LensDioptres`, `Focus`, a `FocusResult`, and `FocusScore`, none for what it left out, `Framing` and `Light`; `NotSaid`, the reading that says nothing |
| `Camera/Pictures/Reported/FramingReading.cs` | The part really shown, `Shown`, its pixels on the sensor, `RealPixels`, and the picture's `Size`, each empty when the camera didn't say; `NotSaid` |
| `Camera/Pictures/Reported/LightReading.cs` | `ExposureTime` and `Gain`, each empty when the camera didn't say; `NotSaid` |
| `Camera/Pictures/Reported/PixelSize.cs` | A `Width` and a `Height` in pixels |
| `Camera/Pictures/Reported/FocusResult.cs` | What came of focus, in the camera's own word: `Held`, `Found`, `NotFound` or `NotSaid` |
| `Camera/CameraBusyException.cs` | What a picture's caller hears when the camera was busy and took none; no failure of a part |
| `Camera/HeldBack/CameraHeldBackException.cs` | What a caller hears when a camera that works is held back, with its `Why` and, for a photo that came too soon, `Left` and `SecondsLeft`; made by `CreateKeptClosed()` or `CreateTooSoon(left)`; no failure of a part |
| `Camera/HeldBack/HeldBackWhy.cs` | Why a camera is held back: `KeptClosed`, it may not stay open now, or `TooSoon`, it takes fewer photos for now and this one came before its time, or it still rests after it was held open |
| `Camera/Open/IStaysOpen.cs` | A camera that can be held open: `CanStayOpen` and `OpenAsync(until, token)`, which gives the hold once its first picture is there |
| `Camera/Open/IOpenCamera.cs` | One hold: `HoldOn(until)`, still wanted until that moment, with whether it is still held; `ReadPicturesAsync(token)`; `LetGoAsync(why)`; and `Ended`, why it ended |
| `Camera/Open/LetGoWhy.cs` | What its owner lets go for: `Asked` or `State` |
| `Camera/Open/OpenCameraEnd.cs` | Why a hold ended: `By` and, for the heat and a loss, the module's `Reason` |
| `Camera/Open/OpenCameraEndedBy.cs` | `Asked`, `State`, `Silence`, `Heat`, `Lost` or `Stopped` |
| `Camera/Open/OpenCameraLimits.cs` | 5 s without a word, 7 s for a closing, 5 s of rest after a hold, and ten pictures waiting; `FindLongestUntil(until, clock)`, how long a word holds the camera |
| `Time/SteadyMoment.cs` | A moment on the steady clock, which setting the time of day never moves: `After`, `FindEarlier`, `FindLater` and `FindTimeLeft(clock)`; one nobody made is long over |
| `Kept/Reading/KeptAddress.cs` | Where a device's watch photos are read: `All`, `Template`, `WriteAfter(number)`, `WriteNameOf(number)` and `TryRead`, which takes only the one text an address has |
| `Kept/Reading/KeptGroupReply.cs`, `WatchWire.cs` | What one read tells beside the photos: `Start`, `Pictures`, `Gaps`, `ReadUpTo` and `FirstHeld`; and the JSON options for all a watch answers |
| `Camera/SceneLight.cs` | How lit the scene is, as the camera judges it: `Dark`, `Light` or `Unknown` |
| `Camera/CameraFrame.cs` | One picture: `Jpeg`, its own copy, read-only and never empty, `TakenAtUtc`, `Reading`, its `PictureReading`, and `IsLightUnsettled`, whether an open camera gave it before its light had settled, which no reply says; `CopyWithJpeg(jpeg)` is the same photo with other bytes |
| `Camera/FrameReply.cs` | What a program is told beside a picture's link, in the link's `_meta` under `nagwag/picture`: `TakenAtUtc`, `Aim`, or none on a device that doesn't turn, `IsAdjusted`, whether it had settings of its own, `Reading` and `Strip`; `WriteMeta()` writes it and `FindIn(meta)` reads it back |
| `Camera/Strip/StripReply.cs`, `StripOutcome.cs` | What became of the strip under a photo: `put_on` or `not_put_on`, with `StripRows` and `PhotoRows`, both above 0 when it was put on and both 0 when not, else refused |
| `Presence/IPresenceSensor.cs` | The radar and the heat sensor: `Parts`, the two parts it answers for, said once, `RadarReachMetres`, the furthest its radar senses, `ReadAsync(cancellationToken)`, and each one's health through `IReportsHealth` |
| `Presence/PresenceReading.cs` | The two readings side by side: `Radar` and `Heat`, with `HeatMovements`, how many new movements the heat sensor has counted |
| `Presence/PresenceReply.cs` | What the presence tool answers: `Radar` and `Heat`, each empty unless its sensor was trusted from before the read to after it, `LeftOut`, the `PartHealth` of each sensor not ok after the read, `Unseen`, the `MonitoringFault` naming each sensor its health check can't see after the read, and `ChangedDuringRead`, each sensor whose trust changed between the checks before and after the read |
| `Presence/RadarReading.cs` | `Detected`, and `Metres`, finite and never negative, or empty when someone is sensed at no distance measured |
| `Presence/HeatReading.cs` | `Detected` |
| `Thermal/IThermalSensor.cs` | The thermal sensor: `FindHotspotsAsync(cancellationToken)`, and its health through `IReportsHealth` |
| `Thermal/Hotspot.cs` | A warm region: `Column`, `Row`, `Width` and `Height`, wholly on the grid, and `PeakCelsius`, finite |
| `Thermal/ThermalGrid.cs` | The sensor's grid: `Columns`, 32, and `Rows`, 24 |
| `Thermal/ThermalReading.cs` | What a tool answers for the hotspots: `Hotspots`, the list in the order found, empty when nothing is warm |
| `Speech/ISpeaker.cs` | The speaker: `SpeakAsync(text, volumePercent, cancellationToken)`, done once playback has stopped, and its health through `IReportsHealth` |
| `Speech/SpeechSound.cs` | One finished sound, a whole WAV of 16-bit mono at 22,050 Hz: `Wav`, its own copy, read-only, `Duration`, `FromSamples(samples)`, which writes the header, `TryFromSamples(samples, out sound)`, which answers no where that one throws, `TryRead(wav, out sound)`, which takes only this one format, `FindPromisedBytes(wav)`, how many bytes its header says it has in all, `IsCutShort(wav)`, whether its end is missing, and the format's numbers, `SampleRate`, `BytesPerSample`, `BytesPerSecond` and `HeaderBytes` |
| `Lights/IInfraredLights.cs` | The 940 nm lights behind a driver that protects them: `TurnOnAsync`, which throws with nothing lit when protection refuses, `TurnOffAsync`, `ReadOutputAsync`, the output as read back, `ReadLatest`, the latest trusted reading from memory, `AssertInhibit()`, which holds them dark until the program ends, `StopAsync`, the orderly stop, and their health through `IReportsHealth` |
| `Lights/LightsOutput.cs` | `Off` or `On`, as switched or read back, travelling as `off` and `on` |
| `Lights/LightsReading.cs` | `CurrentAmps` and `BoardCelsius`, each a `Measurement`, and `IsComplete` when both were taken |
| `Lights/LightsSample.cs` | A `LightsReading` with `ReadAtUtc`, the UTC moment it was read |
| `Lights/Reporting/LightsReply.cs` | The lights' reading on the wire: `CurrentAmps`, `BoardCelsius` and `ReadAtUtc`; `Of(sample)` |
| `Measuring/Measurement.cs` | A finite number or `NotMeasured`: `Of(value)`, `IsMeasured`, `Value`, `IsAbove(limit)` and `IsBelow(limit)` |
| `Measuring/MeasurementReply.cs` | A reading on the wire: `Measured` and, only when it was, `Value`; `Of(measurement)` |
| `Time/UtcTimeConverter.cs` | Writes a time as UTC with a `Z`, and reads back only a time written that way |
| `Qualification/IQualifies.cs` | A driver that proves itself once at the start: `QualifyAsync(cancellationToken)`, which leaves it unqualified when its token is cancelled before its proof has come, while one that only begins to watch its parts begins even then |
| `Qualification/IProvesAgain.cs` | A driver whose part stays down after a failure, or after it got too hot, until a trial comes back: `IsTrialDue`, at once and starting nothing, to be asked in every state; `TakeTrialAsync(cancellationToken)`, one trial, and whether it came back, false when none was taken; and `KeepTimeout(parts)`, told that a call for these parts missed its deadline |
| `Stopping/IStops.cs` | A driver with work of its own the device's stop must end: `StopAsync(cancellationToken)`, which fails when the hardware couldn't be left stopped and walks away when its token ends, a second stop doing no new work |
| `Health/IReportsHealth.cs` | A driver that says how its parts are doing: `CheckHealthAsync(cancellationToken)`, one `PartHealth` per part it holds |
| `Health/PartHealth.cs` | One part's health: `Part`, `Condition` and `Reason`, a `PartReason` exactly when it isn't ok, and `Beside`, a second one the first would hide, none unless given; `Ok(part)`, and `Of(failed)`, the health a driver's fault leaves |
| `Health/DevicePart.cs` | The camera's whole hardware, thirteen parts, each with the name it travels by, such as `head_position` |
| `Health/PartCondition.cs` | `Ok`, `Degraded`, `Unavailable`, `NotFitted` and `NotMonitored`, each with the name it travels by |
| `Health/PartReason.cs` | Why a part isn't ok, sixteen codes: `NotCheckedYet`, `NotFitted`, `NotMonitored`, `NoDriver`, `NoResponse`, `BadReadings`, `PositionLost`, `Overheated`, `HeatUnread`, `CannotClose`, `CameraOffUnseen`, `InUse`, `HardwareFault`, `OverCurrent`, `ProtectionLockout` and `DriverTimedOut`, each with the name it travels by |
| `Health/PartFailedException.cs` | A driver's sign of a hardware fault, naming its `Part`, its `Reason` code and, if any, a second code `Beside` it and the driver's own words as `Detail`, for the log alone, and of nothing else; it refuses a part that isn't one, a reason that isn't a driver's and a second that can't stand beside the first |
| `Health/Reasons/PartReasonOwnership.cs` | Who may give each of the sixteen reasons, written out one by one: `Of(reason)`, `IsDrivers(reason)`, which is no for a number that is no reason, and `MayStandBeside(beside, first)`, whether a second reason may be said beside a first |
| `Health/Reasons/PartReasonOwner.cs` | `Register` or `Driver`, the two owners a reason can have |
| `Health/Reporting/HealthReply.cs` | How a device is doing, as one snapshot: its `State`, its `Readiness`, every part's health in `Parts`, its `HeldWork`, if any, each way of watching that fails, in `Monitoring`, the parts it runs as pretend, in `PretendParts`, how the bench's picture switch stands, in `PicturesInWatching`, the newest event the camera opened, in `NewestEvent`, none before the first, and how warm the Eye is, in `Warmth`; and `Address`, `nagwag://health`, the one address every device serves it at |
| `Health/Reporting/Noticed/NoticedEvent.cs` | The newest event the Eye opened: `EventId`, `NoticedAtUtc`, written with a `Z`, `NoticedBy`, the parts that noticed it, and `IsDriving`, whether it drives the camera at the moment of the read |
| `Health/Reporting/Temperatures/WarmthReply.cs` | How warm the Eye is: `AnsweredAtUtc`, when it answered, `Temperatures`, one word on each thermometer, the Pi's chip always among them, and `Camera`, what the heat lets the camera do, or none; the camera's heat, its chip and both chips' limits are there together or not at all |
| `Health/Reporting/Temperatures/TemperatureReply.cs` | One temperature: `Of`, what it is of, `Celsius`, a `MeasurementReply`, `ReadAtUtc`, when a number was read, `Missing`, why there is none, and `Limits`, what the chip is held to, or none |
| `Health/Reporting/Temperatures/LimitsReply.cs` | One chip's three limits in °C, to be told and never to be set: `WarmFrom`, `StopFrom` and `CoolUnder`, refused when they are out of order |
| `Health/Reporting/Temperatures/Thermometer.cs` | What an Eye can take the temperature of: `PiChip` and `CameraChip`, travelling as `pi_chip` and `camera_chip` |
| `Health/Reporting/Temperatures/ThermometerRange.cs` | Which temperatures each thermometer can give at all: `Includes(of, celsius)`, for the Pi's chip from -20 °C on and under 100, but never 0, and for the camera's from 1 °C to 127, both included |
| `Health/Reporting/Temperatures/MissingTemperature.cs` | Why there is no number: `Unreadable`, `Resting` or `NotReadYet`, travelling as `unreadable`, `resting` and `not_read_yet` |
| `Health/Reporting/Temperatures/Camera/CameraHeatReply.cs` | What the heat lets the camera do: its `Stage`, the `Reason` it isn't normal, the `LastStop`, or none, and `SeesTheCameraOff`, whether the Eye can see if the camera is switched off |
| `Health/Reporting/Temperatures/Camera/WarmthStage.cs` | `Normal`, `Slowed` or `Stopped`, each with the name it travels by |
| `Health/Reporting/Temperatures/Camera/CameraStop.cs` | A time in which the heat allowed no photos: `BeganAtUtc`, and `EndedAtUtc`, none while it lasts, both written with a `Z` |
| `Health/Reporting/Temperatures/Camera/IReportsWarmth.cs` | Whoever knows how warm the Eye is and what that lets the camera do: `ReadWarmth()`, a `WarmthReply` of one moment |
| `Health/Reporting/Readiness.cs` | Whether everything the device needs works: `Waiting`, `Ready` or `Lost`, each with the name it travels by |
| `Health/Reporting/HeldWork.cs` | Work the controller stopped trying: the `State` it was held in and its `Error`, the `WorkFailure` code of where it failed |
| `Health/Reporting/WorkFailure.cs` | Where held work failed: `CameraOperationFailed` or `ControllerWorkFailed`, each with the name it travels by |
| `Health/Reporting/MonitoringKind.cs` | A way the device watches its parts: `PresenceSampling` or `HealthCheck`, each with the name it travels by when it fails |
| `Health/Reporting/MonitoringFault.cs` | A way of watching that fails now, its `Monitor` and the `Parts` it can't see, refusing anything but the contract's codes |
| `Health/Reporting/Switches/SwitchState.cs` | How a switch of the bench stands: `Off`, `On`, `OffWithAMotor`, `OffBesideThisFlow` or `OffUnreadable`, each with the name it travels by; only `On` opens anything, and `HealthReply` carries it for the picture switch |
| `State/OperatingState.cs` | The camera's nine states, from `Boot` to `Fault`, each with the name it travels by, such as `watching` |
| `State/DrivingStates.cs` | The four states an event can drive the camera in, `Detection`, `Verification`, `Tracking` and `Interaction`: `Includes(state)` |
| `Events/IEventFlow.cs` | The board's outcomes and alert controls as the camera reads them: `OpenAsync(cancellationToken)`, which ends once connected and subscribed, then `ReadAllAsync(cancellationToken)`, in the order they came |
| `Events/Failures/FlowLostException.cs` | The flow's sign that its connection was lost or couldn't be made, the one failure a reader opens the flow again after; it may carry the transport's own failure inside |
| `Events/FlowInput.cs` | One input, a closed set of two: `EventOutcome` with `EventId`, `Area` and `Kind`, and `AlertControl` with `RequestId` and `Kind`; a default id or a blank area is refused |
| `Events/OutcomeKind.cs` | `Accepted`, `Confirmed`, `NotConfirmed`, `DangerConfirmed` and `Finished`, each with the name it travels by |
| `Events/AlertControlKind.cs` | `Request` and `Clear`, each with the name it travels by |
| `Events/DeviceEventId.cs` | An event's id, made by the camera: `New()`, `IsValid` and its Guid's text; no conversion. In JSON it is that text, dashes and all, never the empty id |
| `Events/AlertRequestId.cs` | An alert request's id, made by the board: `New()`, `IsValid` and its Guid's text; no conversion |
| `Kept/StartName.cs` | The random name one start of the Eye's service goes by: `New()`, `IsValid` and its Guid's text. In JSON it is that text, dashes and all, never the empty one |
| `Kept/KeptNumber.cs` | A watch photo's number: its `Start` and its `Place` there, from 1; `IsFromSameStartAs(other)`, and `IsAfter(other)`, refused across two starts |
| `Kept/KeptFacts.cs` | What is told of one photo: `Number`, `TakenAtUtc`, `AgeMilliseconds`, `Bytes`, its strip included, `CameraCelsius`, a `MeasurementReply`, `Movement`, from 1 or none, `IsLightSettled`, and `Strip`, a `StripReply` |
| `Kept/KeptGap.cs` | Numbers in a row without a photo, `First` to `Last`, with one `Reason`; `CountMissing()` counts both ends |
| `Kept/GapReason.cs` | Why a number has no photo: `QueueFull`, `TooOld`, `TooLarge`, `StripFailed`, `StripsBehind`, `CameraClosed`, `CameraOpening`, `CameraFailed`, `Heat` or `ReasonForgotten`, each with the name it travels by |
| `Camera/Watching/WatchReply.cs` | What a program that asks for a watch hears: its `State`, the `Reason` it isn't open, none exactly when it is, and `SinceUtc` |
| `Camera/Watching/WatchState.cs` | `NotAllowed`, `Open`, `Slowed` or `Stopped`, each with the name it travels by |
| `Camera/Watching/WatchReason.cs` | Why a watch isn't open: `Heat`, `HeatUnread`, `DeviceState`, `NotRenewed`, `NoSign`, `OneSensorAlone`, `OneSensorUsedUp` or `SensorsNotCounted`, each with the name it travels by |

## Configuration

It has no settings. It takes one package, the framework's `LouisAgent.Choices` at 0.3.0, for `[WireName]`, from the
framework's GitHub Packages feed. The framework comes only as released packages, by
[decision record 0015](../adr/0015-the-framework-only-as-released-packages.md).

## Extending it

A new tool is a new member of `DeviceTool`, marked with its `[WireName]`, and the name test checks it at once; a new
resource is a new member of `DeviceResource`, checked the same way. A
new kind of device part gets its interface here, in a folder of its own beside `Camera/`, so its pretend twin and its
real driver keep the same one. Nothing here may reference another project of Nagwag's.

## Tests

`tests/Nagwag.Devices.Contract.Tests` runs them offline, with `dotnet test tests/Nagwag.Devices.Contract.Tests`.
In `Measuring/`, `MeasurementTests` holds that NaN and either infinity are refused, naming `value`, that a reading not
taken is neither above nor below a limit and has no value, and that a reading compares strictly, and
`MeasurementReplyTests` holds the three refusals and both cases of `Of`. In `Lights/`, `LightsOutputTests` holds that
the two outputs travel as `off` and `on`, and in `Lights/Reporting/`, `LightsReplyTests` holds that a reply made from a
sample keeps both numbers, a reading not taken and the time, and reads back from JSON the same. In `Time/`,
`UtcTimeConverterTests` holds that a time is written with a `Z`, a time at another offset as the same instant with a
`Z`, that a `Z` time reads back the same, and that `+00:00`, another offset, no offset, a lowercase `z`, a number and
`null` are each refused; and `TimesAreWrittenZTests` that every time in the contract carries the converter.
`DeviceToolTests` holds that every tool has a wire name that keeps the name rule, and that each of the nine travels by
its own name, turning the camera as `camera_set_pan` and tilting it as `camera_set_tilt` among them.
`DeviceResourceTests` holds the same of every
resource, and that a camera's picture is listed as `camera_frame`, a device's health as `health` and the lights'
reading as `infrared`. `RefusalNoteTests`, in `Tools/` as those two are, holds the note beside a refusal to its exact
JSON, reads it back, also from beside another note, and holds that each of eighteen forms that aren't it is no code. It
holds the seconds left the same way, at both ends of 1 to 60 and past them.
`AngleRangeTests`, in `Aim/`, works on the camera eye's range, -35 to 35. It holds that both ends and the home angle
are allowed, and that one degree past either end is refused. It holds that a backwards range can't be made, and that
`Nearest` keeps an angle inside the range and brings one past an end, by one degree or by many, to that end. It holds
that a range of one angle is fixed, and that one with travel isn't, a single degree too.
`AimReachTests`, beside it, works on a reach of pan -30 to 20 and tilt -10 to 25, lopsided so an axis read as the
other would show. It holds that each corner and home are allowed, that one degree past each of the four ends is
refused, and that each axis answers its own range. A reach is fixed when neither axis can turn, and isn't when one or
both can. It also holds that `Home` is 0 on both axes, and that the pan travels as `pan` and the tilt as `tilt`.

`CameraFrameTests` holds that a frame of no bytes is refused, that changing the driver's buffer after a frame is made
leaves the frame's bytes as they were, that a copy with other bytes keeps the photo's time and reading, and that the
bytes are handed out only as read-only memory. `CameraPartsTests`
holds that a camera's parts are the camera module and the head's position, in that order, that those of a camera without
motors are the camera module alone, and that no reader can change either list. `CameraHeldBackExceptionTests`, in
`Camera/HeldBack/`, holds that the seconds left are rounded up, down to one for the shortest time there is, that a
refusal with no time left can't be made, and that `KeptClosed` carries no time.

What a picture is asked for with is tested in `Camera/Pictures/`. `PictureRequestTests` holds that a request that sets
nothing holds the lens, shows the whole view and changes neither its light nor its finish. The limits of a part, a width,
the light and the sharpness are held by the camera's own shared checks, told in
[the pretend devices' doc](Nagwag.Devices.Emulators.md). `ViewAreaTests` holds that an area at each edge, the whole view and one of a hundredth each way
are kept. It holds that one past any of the four edges, one with a side of 0.009, 0 or below, and one with a number that
isn't finite anywhere are refused, naming the number that's wrong. `LensReachTests` holds that both ends of a reach are
allowed, that a distance past either end or one that isn't finite is not, and that a reach to no real distance can't be
made. `PictureLimitsTests` holds that a lens sent to a distance is held to the reach, that a held lens and a search
always pass, and that the Eye's own lens reaches 10 dioptres and no nearer. `PictureFramingTests` takes 588 parts, each
with no width and at every width allowed. It holds that every size is in whole blocks, that the part shown has the
picture's shape and holds all that was asked for, or nearly all where it fills the view, and that only a multiple of 16
may be asked for. `PictureReadingTests` holds that a lens nearer
than a caller may ask for is kept, that a camera may leave the lens and the score out, and that a lens distance that is
negative or isn't finite, and a negative score, are refused by name. It holds the same of a negative exposure time and of
a gain that is negative or isn't finite. `FrameReplyTests` holds a `FrameReply` to its exact text beside a link, and that
it reads back the same. `StripReplyTests` holds that a strip's rows fit what is said of it, or are refused, and which
strips `IsUnderThePhoto()` believes.

`HotspotTests` holds that a hotspot on the grid is kept, the whole grid and each far corner included, and that one past a
column or a row edge, under a cell wide or high, or starting off the grid is refused, naming the value that's wrong. It
also holds that a peak of 0, below 0 or hot is kept, and that NaN and either infinity are refused, naming `PeakCelsius`.
`RadarReadingTests` holds that a distance of 0 or more is kept, and that a negative one, NaN and either infinity
are refused, naming `Metres`. It holds that someone sensed with no distance is kept, that nobody with no distance is
refused, naming `Metres`, and that no distance is written in the JSON as `null`, never 0, and reads back as it was.
It also holds that two readings are equal when they say the same, someone at a distance, someone at none or nobody,
and differ when the distance or whether someone is there differs, which every test comparing a driver's reading with
the one it expects rests on.
`PresenceSensorPartsTests` holds that a presence sensor's parts are the radar and the heat sensor, in that order, and
that no reader can change them.

`SpeechSoundTests`, in `Speech/`, holds that one second of samples gets exactly the 44 header bytes the test writes out
by hand, and lasts one second. It holds that a good WAV reads as the bytes it was, whatever happens to the sender's
array afterwards, and that nine wrong ones aren't read, each wrong in one thing only: nothing at all, a header with no
sample, half a sample at the end, a sample more promised than sent, one more sent than promised, 24,000 Hz, stereo,
8-bit, and one that doesn't start with `RIFF`. It holds that a sound of no samples, or of half a one, can't be made, from
outside or by us, and that good samples from outside make the same sound. And it holds that seven sounds with their end
missing are told from six answers that are all there, a web page and a sound of another rate among them. The start of a
sound says how many bytes the whole has, and six starts with one thing wrong say nothing.

`PartHealthTests`, in `Health/`, holds that an ok part has no reason and is refused with one, that the parts are
exactly the camera's thirteen, and that the reasons are exactly the sixteen codes, each by its wire name, in order. It
holds that a degraded, unavailable, not fitted or not monitored part is kept with its reason, that each is refused
with no reason, and that a number that isn't a code is refused, each naming `reason`, while a part or a condition
that isn't one is refused naming `part` or `condition`. It holds that every part and
every condition has a wire name of its own, and that `PartFailedException` names the part, the reason and the
driver's words it was given, the camera module and the speaker, and keeps those words out of its message. It holds
that the fault refuses a number that isn't a code and each of the register's reasons, naming `reason`, keeps
each of a driver's, and refuses a part that isn't one, naming `part`. For both it holds that a second reason is kept
beside the first, that there is none unless one is given, and that one that says the first again, the register's own and a
number that isn't a code are refused, naming `beside`. An ok part takes none. `PartReasonOwnershipTests`, in
`Health/Reasons/`, holds the owner of each of the sixteen, that every reason there is has one, and that a number that
is no reason has none and is no driver's. `ReadinessTests`, in `Health/Reporting/`, holds that a
readiness travels as `waiting`, `ready` or `lost`, and that those three are all there are. `WorkFailureTests`, beside
it, holds that held work's failure travels as `camera_operation_failed` or `controller_work_failed`, and that those
two are all there are. `MonitoringFaultTests`, beside them, holds that a way of watching travels as
`presence_sampling_failed` or `health_check_failed`, the two there are, that a fault keeps its kind and its parts, and
that a kind or a part that isn't a code is refused. `SwitchStateTests`, in `Switches/` there, holds a bench switch's
five states, each with its own name, and that one nobody set is off. `NoticedEventTests`, in `Noticed/` there, holds
how the newest event travels: its id as text, its time in UTC with a `Z`, the sensors by their wire names and a yes or
no.
In `Temperatures/` there, `TemperatureReplyTests` holds that a number with its time is kept, and so is a reason alone,
that anything in between is refused, naming what was wrong, and by which names the two thermometers, the three reasons
and the three stages travel. It holds too that a number the Pi's chip can't have is refused, -20.001, 0 and 100 among
them, that -20, -0.108, 0.43 and 99.999 are made, which numbers the camera's chip can give, at both ends and just past
them, and that every thermometer has some number it can give. `WarmthReplyTests` holds that a number read at
the very moment of the answer is kept, and that a warmth with no word on the Pi's chip, with two, or with a number read a
moment after the answer is refused. It holds that the camera's heat, the camera's chip and the limits of both chips are
made together, that each one without the others is refused, and so are limits that are out of order.
`OperatingStateTests`, in `State/`, holds that the states are Rev L's nine, in its order, each with the name written on
it, and `DrivingStatesTests`, beside it, that an event drives in four of them and no other.

`EventIdJsonTests`, in `Events/`, holds that an event's id travels as its text and comes back the same, that what is no
id, the empty one among them, is refused, and that a default id is never written. `EventIdsTests`, in `Events/`, holds
that a new id of either kind is valid and never equal to another, that a default one isn't valid, that an id equals its
copy and finds its entry as a dictionary's key, and that its text is a Guid's. It holds, for each kind, that there is
no conversion and no public constructor from a Guid, and that neither kind can
stand in for the other. `FlowInputTests` holds that an outcome and a control keep what they were given, that a default
id or a blank area is refused, naming it, and that the input is exactly two sealed kinds with no public constructor.
It holds that the outcomes are five and the controls two, each with the name written on it.

`KeptNumberTests`, in `Kept/`, holds that a thousand starts give a thousand different first numbers, that numbers have
an order within one start and none across two, that a number travels and comes back the same, and that seven texts that
name no photo are refused. `KeptFactsTests` holds a photo's facts to their exact JSON, that what isn't known is said,
that facts without the light, the age or the strip can't be read, that a gap counts both its ends and never runs
backwards or into another start, and the reasons' nine names. `WatchReplyTests`, in `Camera/Watching/`, holds an answer to its exact
JSON, that only an open watch has no reason, and the names of the states and the reasons. `KeptAddressTests` and
`KeptGroupReplyTests`, in `Kept/Reading/`, hold a read's two addresses, that nothing else is taken for one, and the exact
JSON of an answer. `SteadyMomentTests`, in `Time/`, holds that a moment never moves with the time of day.

## Limits and plans

It holds nine tools' names and five kinds of part: a camera, a presence sensor, a thermal sensor, a speaker and the
infrared lights. The emulators have a pretend part for each of the first four, and a pretend hardware for the lights'
driver. The drivers hold a real one for three: the camera, the presence sensor and the lights. The device service serves
seven of the tools on the pretend parts by default, the camera's and the presence sensor's on their real drivers when a
setting asks for them, and the eighth, the lights', always on the lights' driver. The contract names all thirteen
of the camera's parts for their health, but only those five kinds of part have an interface, so the sonar, the
microphones, the supplies, the frame store and the board link have none yet. The frame store answers for itself inside
the device service, and the device service's register holds the rest as not monitored. The other tools of the plan's
eighteen, such as listening, aren't named here yet. The name the agent will see has the device's name in front of it,
such as `gate_camera_capture_frame`. Whether the longest device name and the longest tool name still fit 64 together
isn't checked here, since the prefix is made by the framework's side of part 1.

The head's contract is held by the pretend camera and by the head's real driver, `HeadDriver`, which has run only over
pretend motors and which the device service doesn't make yet. What a real head does at power-on, whether it drifts while
unpowered, and what reading its position costs on its bus aren't known: part 7 measures them on the bench, with its
startup check of home and the limits. A tilt is positive up and negative down on every head. Where a mount is fitted
the other way round, its real driver turns the axis over itself, through that axis's calibration, whose volts and pulse
may each rise or fall as the angle rises. What comes next is in [the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Service](Nagwag.Devices.Service.md), which serves the tool and asks the range;
[Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), the pretend parts that keep these interfaces;
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md), a device's limits;
[the building block view](../architecture/05-building-block-view.md), where it sits among Nagwag's projects.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
