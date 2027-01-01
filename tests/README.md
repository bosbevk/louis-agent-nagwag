# The tests

One test project for each project in `src/`, named for it with `.Tests` at the end, or `.IntegrationTests` for a test
that starts a process or binds a real socket. Beside them are eleven more: `Nagwag.Rules.Tests`, which holds the rules
that read the whole repository and runs whole on every step, five shared test libraries, `Nagwag.Storage.Testing`,
`Nagwag.Testing`, `Nagwag.Bench.Testing`, `Nagwag.Devices.Contract.Testing` and `Nagwag.Packs.Watch.Testing`, which holds
what every spotter keeps, and five programs of the tests' own:
`Nagwag.Bench.ScriptedSsh`, which stands in for `ssh` so the chat's line to the Eye is tried with no network,
`Nagwag.Devices.Service.FailingHost`, `Nagwag.Devices.Drivers.ScriptedRpicamStill`, which plays the camera's still
utility and stands in for Piper, `Nagwag.Bench.AlertEye`, which you start by hand to have a pretend Eye with an alert on
that you can order from the chat, and `Nagwag.Bench.Checks`, which you start by hand to play an eval with the real model,
to have a second model judge what the agent said, to have the chat's model look twice at a folder's photos, to play a
kept run back for nothing, or to type 25 lines into the real command line.

The first is `Nagwag.Devices.Contract.Tests`. It holds that every device tool travels by a name an MCP client and
every model provider accept, so a tool is checked the moment it is named, and every resource a device serves by a
name that keeps the same rule, a camera's picture as `camera_frame` and its health as `health`. The code beside a
refusal is written in one exact form, and anything else that is read there is no code. A device's
readiness travels as `waiting`, `ready` or `lost`, and those three are all there are, and held work's failure as
`camera_operation_failed` or `controller_work_failed`, the only two. A way of watching that fails travels as
`presence_sampling_failed` or `health_check_failed`, the only two, and its fault refuses a kind or a part that isn't
a code. Each of a part's sixteen reasons has its owner written out, the register's five and a driver's eleven, and a
driver's fault refuses a reason that isn't its own, or a part that isn't one. A health and a fault each keep a second
reason beside the first, and refuse one that can't stand there. It also holds the contract's
records to their rules: a picture is never empty and keeps its own copy of the driver's bytes, a hotspot lies on the
32 by 24 grid, a radar's distance is never negative, and neither a distance nor a hotspot's peak may be NaN or
endless. The part of the view a picture is to focus on lies wholly inside it, no side under a hundredth, and a lens is
sent nowhere past its reach. A picture that asks for nothing shows the whole view, as bright and as sharp as usual, and
no exposure time or gain below 0 is kept. An aim's reach brings an aim outside it to the nearest one it
allows, each axis to its own range's end, and
an aim answers and moves each axis on its own. And it holds that the camera's states are Rev L's nine, in its order,
each with its own wire name. It holds the event flow's two ids, an event's and an alert request's, which are never
default, never equal another new one and never stand in for each other or for a Guid, and its two inputs, which refuse a
default id or a blank area. And it holds that a finished sound is a whole WAV in the one format a speaker plays, its
header right to the byte, that a WAV with anything else about it isn't read, and that a sound whose end is missing is
told from an answer that is no sound. It holds that an event's id travels as its text and nothing else is read as one,
how the newest event travels in a health, that a temperature in one is a number with its time or a reason with neither,
that what the heat lets the camera do stands beside the camera's chip and both chips' limits or not at all, and that an
event drives the camera in four states alone. A setting's range allows both its ends, nothing past them and never NaN.
Its tests run offline, on NUnit, with
`dotnet test tests/Nagwag.Devices.Contract.Tests`.

The second is `Nagwag.Devices.Emulators.Tests`. It holds that each pretend device does what its real twin would, through
the contract both keep. The pretend camera starts at home, faces the pan and tilt it was aimed at, both as one, and
takes the picture a test shows from its folder. The pretend presence sensor, thermal sensor and speaker start with
nothing and answer what a test set; the presence sensor's radar reaches 5 metres, and a reading past it is still read. A
part a test sets anything but ok fails as its real driver would, naming itself and the reason: the head an aim, the
camera module a picture, the thermal sensor a search and the speaker an utterance or a sound. Only a camera module that is
merely degraded still takes its picture, which `Health/DegradedPartTests` holds beside the refusals. A finished sound takes the
speaker as long as it lasts, one at a time and at a volume of 0 to 100, and a sound cut off is silent before its caller
hears back. The pretend event flow hands the camera what a test sends, in its order, once it is open: a read before that
is refused, a drop or a hold-down is lost as the contract says, and what is sent meanwhile is read once the flow opens
again. It also holds that every one of the camera's night pictures has its entry in `pictures.json`, with a licence
Nagwag may redistribute (public domain, CC0, CC BY or CC BY-SA, named with its own terms' link), and every entry its
picture. And it runs the lights' hardware port's contract, `LightsHardwareContract`, one generic fixture over a rig,
today the pretend lights: dark when made, dark again after off, readings finite or not measured, the limits stated, and
an inhibit that keeps on dark and completes while a read or a switch is held. Its `PretendLightsTests` add that a switch
whose token is already cancelled switches nothing, that a second hold of a kind before the first is reached is refused,
while one already reached may be followed by another, that a stopped current or a stopped temperature is read by no read
while the other still is, that a current measured again is read again, and that a leak keeps its current past the
inhibit. The camera's and the presence sensor's contracts run here too, on the pretend parts and on the real drivers over
pretend hardware, so a twin and its real driver can't drift apart. The camera's contract has six parts. The four about
pictures, a picture's focus, its framing, light and finish, and a failing module run on the real camera's driver, and the
one about aiming on the head's, `HeadDriver`, over two pretend motors. The sixth is about a camera without motors, which
answers for its module alone and refuses every aim. It runs on the pretend camera made without them and on the real
camera's driver, which has none either, and the four about pictures run on both too. The framing part holds what a
picture may be asked for with: a part at least 0.08 of the view wide and high, a width from 368 to 2304 pixels in
steps of 16, no picture higher than 1296, light from -3 to 3 and sharpness from 0 to 4, anything past them refused with
nothing begun. It also holds that both sides of every picture are multiples of 16, whatever the part. The
presence contract meets the real driver in three scenes: an empty room, someone there, and a radar that never sends a
frame. Its fault contract, for one of the two sensors broken for good, meets the driver with someone there: it may cost
one read at most, and the other sensor still answers. The checks of both live in `Nagwag.Devices.Contract.Testing`, a
library that holds no tests, and the fixtures and rigs that run them stay here. `ContractCasesTests` holds that each of
those contracts lists every one of its checks once, under the check's own name.
`HeadDriverRigTests` holds that the rig behind the head's driver is ready as soon as it is made, though that driver
needs time to go by first. `PretendCameraHardwareTests` holds that a child the pretend camera hardware couldn't end is
held, and every still refused for it, until the test mends it. It holds too that what each still was asked for with is
kept, for the ones that started alone. `PretendServoTests` holds that the pretend motor turns to its pulse as the test's
clock moves, never at once, and each way a test can make it go wrong.
`PretendTemperatureProbeTests` holds that the pretend probe on a motor's case is cool until a test says otherwise, and
each way a test can make that one go wrong. `PretendSupplySwitchTests` holds that the pretend switch in the motors' supply
closes at an edge and opens by itself once they stop, that it can be slow, stuck or misread, and that a pretend motor behind
it turns, and says where it stands, only with its power. `PretendDeviceTreeTests` holds that the pretend list of a board's
hardware has only its top until a test puts something in it, and gives that back as it was put.
`PretendPiThermometerTests` holds that the pretend thermometer of the Pi's chip says what a test shows it, and each way a
test can make it go wrong. `PretendCameraPowerTests` holds the same of the pretend switch of the camera's power, and
`PretendFeedHeatTests` that each picture of the pretend open camera keeps the temperature it was sent with.
`ClockPumpTests` holds that the pump, which moves a test's clock while a call needs time to go
by, moves it no further than the call needs and never ahead of the loop. Run them with
`dotnet test tests/Nagwag.Devices.Emulators.Tests`.

The third is `Nagwag.Devices.Service.Tests`. It lists and calls the device service's tools through a real MCP client and
a real MCP server, joined in memory by its `InMemoryMcp`, so a tool is tested as the brain will call it, with no
network. Its `Tools/` and `Control/Work/` tests share six test doubles, kept apart in `Tools/Fakes/`: `HeldCamera`,
`HeldSensor`, `HeldSpeaker`, `ReusingCamera`, `FailingCamera` and `Admitting`, each told below where a test uses it. Its
`Tools/HeadToolsTests` hold the camera's two moves, `camera_set_pan` and `camera_set_tilt`, and every test there runs
twice, once for each tool, so the two can't drift apart. Each run holds that the tool is listed with its title, its four
hints and its descriptions; that a move inside the range moves the pretend camera, keeps the other axis and answers both
angles; and that a move past the range answers an error naming the axis and its range, while the camera stays where it
was. With `HeldCamera`, a camera the test keeps mid-turn, it also holds one move at a time: a second move while the
camera turns answers an error naming the axis and where it is going, and never reaches the camera; a move cancelled on
the client reaches the camera's token, and the camera stops where it got to; a move under way whose state ends stops
where it reached though the caller never cancelled; and once a move ends, however it ends, the camera takes the next.
Each call there is let in under the camera's state now by `Admitting`, a filter that stands in for the gate. A move with
no ticket, behind the real gate with a filter that loses it, gets the gate's fixed failure and the camera stays put, and
so is one let in under a state the camera has since left, refused as stale. `HeldCamera` counts every read of where its
head stopped, so the tests hold that a move refused as busy or stale never reads it, and that a move the camera takes
reads it once, after the take: with the head left at pan 20 and tilt 10, a move to 5 reaches the camera as one aim with
the other axis kept. The axis kept is kept exactly inside its range, and one the head was left outside, at 30 or -30
against a range of -10 to 10, is brought to that range's nearest end in the same aim.

Its `Tools/CaptureFrameTests` call `camera_capture_frame` the same way. They hold that it's listed with its title and
four hints; that a picture answers a link to `nagwag://camera/{id}/frames/` and a 22-character id, of type `image/jpeg`
and the picture's size, with a line saying when, in UTC, and at what pan and tilt it was taken, also on a device that
turns whose camera reaches home alone; that the camera is asked for its usual picture, with no
focus of its own, unless the usual pictures are set to search; and that reading the link gives the very picture the pretend camera
showed. With `ReusingCamera`, a camera that writes every picture into one buffer, the first link still reads the first
picture. A picture over 16 MiB is refused with its size and the cap, and nothing is kept. With `HeldCamera` held
mid-turn, a picture is refused naming the turn and the camera isn't asked; held mid-picture, a pan and a second picture
are each refused saying a picture is being taken; and a cancelled picture frees the camera for the next job. A hearing
camera held mid-picture is stopped when its state ends, answers an error and keeps nothing. A picture with no ticket
gets the gate's fixed failure and the camera isn't asked, and one let in under a state since left is refused with none
taken. Made deaf, behind the real gate, a camera that answers only after the state its call was let in under ended has
its picture answered "ask again", with no link and nothing kept. While a photo that was called off still runs, the next
caller is told that the camera is taking a picture. Once it has ended they get their own, and the one nobody waits for
is never kept. A picture is kept stamped with the state and the generation of the ticket it was let in under, and the
stamp stays when the camera moves on afterwards.

Its `Tools/Adjusting/AdjustedPictureReaderTests` hold what a caller may ask of a picture with settings of its own. Each
mistake is refused in words the test writes out: a name that isn't exactly the tool's, a wrong kind, a word that is no
choice, a missing mode, distance or side, a value of another mode, and each value just past its limit, while the one at
the limit is taken. A distance is refused by the reach of the camera at hand. Of two mistakes the same one is named in
either order, a name sent twice counts by its last value, and a call that asks nothing is the usual picture.
`AdjustedPictureSchemaTests` beside them hold that the schema a caller is shown and the reader know the same names, words
and nulls, and that no group allows another name. `AdjustedAtTheGateTests` calls the tool through the real gate and the
real camera driver over the pretend hardware: a camera that is down, busy, slowed or failing is told as for the ordinary
picture, one that gave way says so and is no failure, a call that can't be read calls nothing off, and its settings are
gone with it. `Answering/AdjustedAnswerTests` holds what is answered, in words and in values, the mark in the answer and
in the stamp, that the ordinary tool takes no settings, and the numbers in the description against the camera's limits.

Its `Tools/Strip/StrippedPhotoTests` hold the strip on a photo a caller gets, over a painter the test plays. Both tools'
photos are kept with it and say its rows, a strip that fails or is late leaves the very same photo and says so, and the
camera is free while one is drawn. A caller who leaves, or a state that ends, during the drawing or in the moment it
comes back leaves no photo in the store, and nor does one whose photo left no time for a strip. A slow photo comes
without a strip, and one a little less slow gets the time that is left. `FittedStripTests` hold it on a whole composed
device: a pretend Eye's photo says "Pretend" and the time in the settings' zone, a real camera's, over the pretend
hardware, says the time alone, and an empty zone or one nobody knows is told once at the start, never repeated,
and costs the strip alone. `StillProgramStripTests` hold a real Eye's photos closer to the camera, on its own
driver over a still program the test plays. An ordinary photo and a close-up have their strip, with no
"Pretend". One that no strip fits under comes byte for byte as the camera gave it, and one that waited for a close-up
and then took 6.8 seconds comes at once without one.

Its `Camera/CameraWorkTests` hold the camera's work taken with a ticket, on its own. A ticket of the state now takes
the camera with the call's token joined to the lease, which the call's cancellation cancels. One from an earlier
state is refused as stale, even while the camera is busy, and leaves it free; a current ticket while a caller moves
the pan or the tilt is refused naming that axis and its angle, and while the controller aims the head naming both
angles; and fifty asking at once get one take. With `HeldCamera`, a turn under way whose
state ends stops where it reached, and the camera is free for the next job once it is let go. The controller's take,
`TakeWhenFreeAsync`, waits while a caller's job holds the camera and takes it once freed, takes a free camera at
once, ends its wait taking nothing when the state changes or the service stops, and never misses a free that races
it, over two hundred rounds.

Its `Camera/Borrowing/` tests hold a picture that gives way. `BorrowedCameraTests` holds the turn alone: who calls a
borrowed picture off, who waits and for how long, and that nobody borrows while somebody waits or was told to come
back, to the tick. `BorrowedPhotoTests`
takes real photos through the real camera driver over the pretend hardware: two never run at once, the borrower's
sentences, the pace, and a camera that stays healthy. `BorrowedPhotoFaultsTests` holds that a camera failing meanwhile
is heard as a fault, and `GivingWayRacesTests` four races, two hundred rounds each, after which the camera is free.

Its `Camera/Trials/` tests hold how a camera that failed is tried again. `CameraTrialsTests` holds the runner over the
real camera driver and the pretend hardware: when it takes a trial, what calls one off, and what a trial that never
answers or breaks leaves. It also holds that a picture past its deadline keeps the camera down until a trial comes back,
and that questions and trials that break are told once a streak and never end the runner, and that a camera looked at
four times as often is still tried only once it has rested. `TrialInFaultTests` holds a missed deadline, a trial, and a
camera that was broken at the start and comes back, on the whole service, built in memory by `TrialScenario`. While a
trial hangs, a picture is refused at the gate, an alert is still heard and the sensors are still read. One that came
back leaves no picture, event, cause for an alert or light behind. Its clock moves one sample period at a time and waits
for the sensors' next reading, so no reading is ever made late by the test itself. In `Camera/Trials/Returns/`,
`FailingPhotosTests` starts the same service in Watching, with somebody there all along and a camera that fails at every
photo and works again at once. In five minutes on the pretend clock the camera comes back at least five times and makes
at most 21 events, since it rests before each trial. It runs on the real driver as it is, an Eye without motors.
`TrialInFaultTests` needs a device that stays in Fault whatever its camera does, so it runs on `DriverOnAPretendHead`:
the real driver for the pictures and the trials, and the pretend camera for a head that is broken for good. In
`Camera/Cooling/`, `StoppedCameraInFaultTests` starts the whole service with its camera too hot, and holds that after
ten minutes it takes one photo that nobody gets and leaves Fault. `HotStartScenario` builds that service.
`EyeObeysItsHeatTests` does it with the Eye as the program puts it together: the real driver over pretend single stills,
beside a pretend Pi and a pretend switch of the camera's power. It holds that a cool Eye is never slowed, that one whose
Pi can't be read takes photos slower, and that one that got too hot goes on noticing people, takes none, and
comes back by itself. `StopNobodySeesTheEndOfTests` stops that Eye while nobody can read its camera's switch, and holds
that its health says both, whoever asks. `EyeNoticesThroughItsHeatTests` walks that Eye through every stage of its heat
and back: each movement is an event of its own, its sensors are read every half second all the way, and an event that is
on as the camera turns warm stays the same one. `Rigs/` holds what builds it and moves its clock. In `Camera/Pace/`,
`MovementsTurnTests` asks that Eye, slowed, for photos, and holds that a movement's photo is ten seconds away at most, not
a minute. `CallersPaceTests` holds the callers' pace and the signs of a movement alone, and `PacedPicturesTests` which
pictures count and that the camera is free again however the asking ends. In `Camera/Endings/`,
`PhotoOfAnEndedStateTests` holds that the Eye's own look at the light waits for a photo that runs on after its state
ended. In `Camera/Asking/`, `OnlyTheseMayAskTheCameraTests` holds the list of the service's types that have something a
photo can be had from, so a new one is put there on purpose. `HolderScan`, in `Scanning/`, finds them.

Its `Camera/Feed/` tests call `camera_capture_frame` on the real camera driver over a camera that can be kept open, fed
by the pretend feed and the pretend single stills, behind the real gate. While the open camera closes, a caller is told
it is busy, and the module stays ok with no trial owed and no warning. Once its program is gone, the next picture is a
single still. An open camera gives the first picture taken late enough after the call, a camera at rest takes one still
and opens nothing, and one lost under a caller is the gate's fixed failure, the next call refused for that part. In
Watching a call is refused though the open camera runs on, one let in before gets no picture, and the first picture after
the Eye notices somebody was taken after its call. With no gate, a turn asked while an open camera gives a picture is
refused. A call cancelled, or whose state ended, while the camera is busy is answered as that, never with the busy words.
A camera slowed by its heat answers with the seconds left, one fewer each second, and stays only degraded: no failure, no
trial owed and no warning. Whoever waited as the open camera turned warm hears ten seconds.

Its `Tools/SensorToolsTests` call `motion_get_presence` and `thermal_get_hotspots` the same way, on the pretend sensors.
They hold that each is listed with its title, four hints and an output schema of type object; that a presence reading
comes back as its record, the radar and the heat as two parts, nothing left out or unseen, with the same JSON as text;
that nothing sensed comes back as nothing detected, not an error; that, on pretend sensors both reading someone at 2
metres, a sensor marked down is left out of the reply though it still reads, and named with its condition and why, the
other half kept, and with both down neither half comes back; that a sensor ok but unseen by its health check is left out
too, named in `unseen` and not in `leftOut`, one down and unseen is named in both, and both count again once the check
sees them, while presence sampling failing or the thermal sensor unseen changes nothing; that a radar unseen and seen
again while it is read gives no reading and is named in `changedDuringRead` alone; that the presence tool's schema names
`unseen` and `changedDuringRead` and its description says what an empty half means and that asking again gives a fresh
reading; that two hotspots come back in order, inside a `ThermalReading`, and none as an empty list; and, with
`HeldSensor`, a sensor kept mid-reading, that a cancelled call reaches the sensor's token, and that a change of state
stops a reading at the sensor too, though the caller never cancelled, and the call answers an error; made deaf, a sensor
that answers only after the state ended is answered, behind the real gate, "ask again", with no reading in it. A reading
with no ticket, of either sensor, gets the gate's fixed failure and the sensor is never asked.

Its `Tools/SpeechToolsTests` call `audio_speak` the same way, on a clock the test moves. They hold that it's listed with
its title, four hints and the text as its one input; that an utterance reaches the pretend speaker at 70 and is answered
as said; that a text too long, blank, with markup or with a control character is refused with its reason and the speaker
never asked; and, with `HeldSpeaker`, a speaker that plays on until the test lets it stop, that a second utterance is
refused while one plays, that one past 15 seconds is cut off but the next stays refused until the speaker is silent,
then rests five seconds, and that a caller's cancellation reaches the speaker and frees the turn only once it stops. An
utterance under way is stopped at the speaker when its state ends; behind the real gate it answers "The speaker was cut
off as the camera's state changed, so not all of it was said.", never "ask again"; and `HeldSpeaker` made deaf,
finishing after its state ended, is answered as said in full, said once. An utterance with no ticket gets the gate's
fixed failure, and one let in under a state since left is refused; nothing is said either way. Its `Speech/` tests hold
the limits and the turn on their own: `SpeechLimitsTests` counts 200 characters as a person counts them, emoji and
accents included, and gives each refusal its own text. `SpeechSettingsTests` checks the four defaults and follows
the changed settings to the speaker's limits and the new character limit to the tool's words and its input's.
`SpeechTurnTests` holds one turn at a time, the five-second rest counted from silence in whole seconds rounded up,
and one turn given when fifty ask at once. It holds the turn taken
with a ticket too: a current one takes it with the call's token joined to the lease, which the call's cancellation
cancels, and one from an earlier state is refused as stale, even while the speaker speaks, and leaves it free. A current
ticket while it speaks is refused as speaking, and fifty asking at once with a ticket get one turn.

Its `Frames/` tests hold the pictures' store and addresses. `FrameResourceTests` first proves the SDK with a
resource of its own: the server says it serves resources, lists the one template, under the name `camera_frame`, and
no resource, and hands a read to the resource's match and read with the address just as sent. Then, on a
`FrameStore` whose clock the test
moves, a picture is read as its own bytes twice, and seven addresses that find no picture, three malformed, another
device's, a guessed id, a picture pushed out and one past ten minutes, are each answered with the same code and words
as the SDK gives an address nothing serves: -32602 under the version agreed by default, and -32002 under a client that
asks for `2025-11-25`. `FrameStoreTests` holds the store's limits on a clock the test moves, that a picture keeps its
own stamp until it goes, and that the store answers its own part ok. In `Frames/Keeping/`, `PhotosSettingsTests`
holds the store's three settings: left alone they are what the store always held to, and each one changed reaches it.
In `Frames/Strip/Jpeg/`, the tests hold that a photo is read to where its coded data ends, a real camera photo with a
preview in its Exif among them, that each limit is walked at its edge and refused past it, and that a cut or damaged
photo is joined or refused as unknown, never anything else. In `Frames/Strip/Joining/`, `StripJoinerTests` reads a
joined photo block by block: the photo's blocks are untouched, the strip's are under them and the height is the two
added, within the joiner's limits. In `Frames/Strip/Drawing/`, `JoinedStripPainterTests` paints real strips on flat
photos and reads them block by block: a camera photo keeps every block and gets its ground, name and time under it,
"Pretend" shows only when asked for, a photo no letters fit gets no strip, a missing or damaged sheet fails the drawing
alone and an ended token stops it. The sheets themselves are held in `Nagwag.Pictures.Tests`, where
`Strip/BakedLettersTests` draws them again from the fonts beside it; `LOUIS_UPDATE_GOLDEN=1` writes them. In
`Nagwag.Devices.Emulators.Tests`, `PicturesManifestTests` also holds that each night picture is of the one kind of JPEG
a strip can be joined to.

`Frames/Strip/FrameStripTests` holds the turn, over a painter the test plays and a clock it moves. A late drawing is told
to stop and its photo comes at two seconds, no sooner, just as it was. A drawing that doesn't hear it keeps the turn
until it really ends, so of fifty photos at once never two are drawn together. While one is drawn a caller's photo waits
1.25 seconds at most, and a watch's not at all. A caller who leaves gets their cancellation. `FrameStripTimeTests` holds
what a call has left for its strip: the whole two seconds, less, or none, when nothing is drawn.
`FrameStripFailureTests` holds that each way a painter, its words, its thread or its timer can fail leaves the very same photo and gives the turn back, that a photo past its size is never painted, and that the log
tells a reason once and nothing of the picture. `Words/StripLabelTests` holds the time in the zone's own hours,
in summer too, and in English on a German computer.

Its `Presence/PresenceEvidenceTests` hold the one filter presence is read through, over a register the pretend
sensors answered: a half counts only when its sensor was ok and seen by its health check before the read and after
it, with no change of trust between. A radar unseen before and seen again after, unseen and seen again during the
read, or marked down and ok again during it, gives no reading and is named as changed; one unseen during the read
leaves the heat sensor's half; a sensor marked down during the read is named both down and changed; a snapshot in
another order still holds each half to its own sensor, by name; and a down
sensor whose reason changes, or presence sampling failing, changes no trust.

`ShortHighSampleTests`, beside it, runs the controller's sampler over the real presence driver, on pretend lines. A heat
sensor's line that is high for only 150 ms, between two samples, is still said as someone sensed, at the default period
and at 950 ms, and one that fails before the next sample leaves nobody sensed.

Beside them, `PresenceWaitsTests` holds that the service, by default, waits at least as long for a presence read and for
a health check as the presence contract lets a sensor take. It takes both waits from `Nagwag.Devices.Contract.Testing`,
so the service can never wait less than the contract allows. In `Presence/Driver/`, `PresenceSensorsSettingsTests` holds
the presence driver's seven settings: left alone they are the driver's own numbers, each one set reaches the limit of
its name, and lines read every fifth of a second, or a day written `24:00:00`, stop the start.

Its `Health/` tests hold what a camera is and how each part is doing. `DeviceProfileTests` holds the camera's policy
for each of the thirteen parts, presence as the radar or the heat sensor, a profile leaving out a part refused, and
what a camera with no speaker or nothing that senses presence is missing, in the refusal's words.
`HealthRegisterTests` holds a register on the pretend camera, presence sensor and speaker and a frame store: it waits
with each part as given, every driver ok makes the camera ready, a failed radar beside a working heat sensor leaves
it ready, and both presence parts failed, a required part degraded or one marked down before any check lose it. With
every part given and ok, one part marked down loses the camera exactly when it is one of the four the camera
requires. A part nobody answers for is never marked down, and an answer for a part not given is left out. It holds
the register's announcements too: a refresh that makes the camera ready says so once and answers the same revision,
a required part marked down says lost with the next revision, and a refresh that changes nothing, or a radar lost
while the heat sensor holds, says nothing. Its versions hold, over `HeldHealthDriver`, a driver whose checks wait
for the test's answer: an ok arriving after a mark-down can't undo it, a check begun after one brings the part back,
and of two checks under way at once the later one's answer stands, whichever answers last. Nothing is held while a
driver is asked or a listener is told. Held work holds too: a new register holds none, held work is kept apart
from the parts and moves neither the readiness nor its revision, and cleared it is gone. A way of watching that fails
is reported beside the parts' last health, which stays as it was, each part it can't see on its own, until it sees
them again, and with neither sensor seen the device waits meanwhile. Asked about one need, the
register says presence is met while either sensor is ok, and unmet with both down, naming each with its own reason;
a degraded speaker never meets a need, nor does a part not checked yet, not fitted or not monitored. A mark-down answers
whether it changed the part. `Trust/PartDutyTests` holds that of every part degraded in turn only the camera's module
does its job, and `Trust/SlowedCameraTests` that on the whole service a degraded camera takes an ordinary photo, judges
the light and leaves the Eye ready, that somebody who moves still opens an event that drives, and that a camera that is
unavailable is refused, a degraded motion sensor alone loses the Eye and a degraded radar isn't believed.
`Health/Saying/SaidReadinessTests` holds what the device says of itself while a part can't be seen, in its report and as
.NET's health alike. It says it waits, degraded, while neither sensor is seen, by either way of watching, or while one is
down and the other unseen, and says ready again once they are seen. It stays ready while one sensor is unseen and the
other fine, or while the camera's module, the head, the speaker or the thermal sensor is unseen, and a lost speaker stays
lost. Meanwhile the controller hears nothing: when the sensors' check throws, or sampling is marked failing, no change is
announced, and a refresh answers ready with the revision it had.
`HealthRegisterBesideTests` holds that a fault with a second reason is reported with both, from a call
and from a health check. `PartCallsTests` holds that a fault for the call's part marks it down at once with its code and
still reaches the caller, that the mark-down is logged once, the driver's words cleaned onto one line, that a
cancellation or a refused argument marks nothing, through `RecordingLogger` as the register's own log, since the
register logs what it marks down, and that a fault named for another part marks and logs nothing and reaches the
caller as a `MisnamedPartFaultException` holding it. It also holds that a camera that owes trials hears of a missed
deadline before its part is marked, and never of a caller who gave up. The register answers a call's fault as the
call's even with its part already down, and another part's as not, changing nothing. `OngoingWorkTests` holds that a
head's fault for another part fails the sweep until it is held, and `SamplingFailureTests` that a presence driver's is a
failed sample, never an absence. `LonePartCalls` gives a tool's own test a way to the drivers over a register nothing
else reads. `HealthRefreshTests` holds that each driver is asked on its own, over `FailingHealthDriver`, a driver whose
check the test makes throw: one that throws keeps its parts as they stood and shows them unseen by the health check
while the others are still asked, two failing stand apart, and one failing its very first check still names its parts. A
failure is logged once as it starts and once as it ends, its words cleaned; the caller's cancellation goes back to it,
while a driver's own is its failure; and sources that don't fit the device are refused, naming why. Over
`HeldHealthDriver`, which the test answers or fails check by check, an answer that isn't exactly one health for each of
the driver's own parts is set aside whole, its parts unseen and one warning naming what it answered for, as is one that
says a part is `not_fitted` or `not_monitored`,
or gives one of the register's own reasons under unavailable or degraded, until the next answer that holds is taken
with no restart, and of two checks of one driver under way at once, the older changes nothing once the newer began,
in either order. `HealthCheckFaultTests` holds a check that throws a part's
fault: its own part's marks that part down and sees it alone, leaving the driver's other parts unseen until a whole
answer, a one-part driver's leaves nothing unseen, an older one changes nothing after a newer answer, and one for
another driver's part changes no part, leaves its own parts unseen, and is logged once, in the health check's own
words.
`Health/Monitoring/MonitoringStateTests` holds the newest check of each driver, and the faults handed out as a copy,
in order. These four test doubles, with
`UncheckableCamera`, the pretend camera whose health check a test can make throw, and `FailingLogger`, a logger whose
every line throws, live in `Health/Fakes/`, as the tools' doubles live in `Tools/Fakes/`.
`Health/Reporting/HealthResourceTests` reads the health at `nagwag://health` through a real client and server
joined in memory. It is listed under `health` as JSON, and a read answers one JSON text of the state, the readiness
and every part in the inventory's order by its wire name, a thermal sensor not fitted and microphones not monitored
among them. Held work is read with its state and its code, a failing way of watching by its code with its parts',
a read over a driver that never answers asks it nothing,
and the whole service answers its health in Fault, naming the part that took it there and why. A head whose driver
fails with a path, a host's name and a forged line in its message is read as `camera_operation_failed` alone, with
none of that text anywhere in the health, and a camera whose health check throws is read still watching, its parts as
they stood, with only its two parts under `health_check_failed`. `Health/Noticed/` reads the page's newest event, its
`newestEvent`, through `HealthPage`, a client over a real server in memory, and `PageEvent`, the field as the page wrote
it. `NewestEventOnThePageTests` drives the whole camera: a walk is on the page with its id, time and sensor, it is null
before the first event and after a restart, and it has no word that says somebody is there. `WalksOnThePageTests` holds
which sensors are named, under which id and time, and when the event drives the camera. `PageUnderChangeTests` races
eight readers against a camera that keeps changing its state, Fault among them, for three seconds, and holds that a page
in Verification tells of the event that is verified; with one processor core it can't find a mistake.
`Health/Reporting/Temperatures/` reads how warm the Pi's chip is off the page, over the pretend thermometer.
`EyeWarmthTests` holds the number and its age in every state, letter for letter, and `HungThermometerTests` that a
thermometer that hangs holds up no fault, no photo and no stop. `CameraWarmthTests` holds letter for letter what the page
says of an Eye that watches its camera's heat, and `WarmthOnThePageTests`, in `Camera/Cooling/Telling/`, that the whole
Eye says it with nobody waiting for a thermometer and no setting moving a limit. `FittedThermometerTests`, in `Hosting/Fitting/Warmth/`,
holds that the camera its program makes has the real thermometer, and watches on a computer that has no such chip.
`FittedHeatWatchTests` beside it holds that the real camera's heat is watched through that same reader, and that a test can
give a thermometer and a switch of the camera's power of its own.
`HealthRefresherTests`, beside the resource's tests, holds that no driver is asked before the start signal opens, that
the first refresh comes one period after it and each further period brings one more, and that a stop ends the wait and
the timer cleanly, on `WatchedClock`, a test clock that says when a timer is made, over `CountingHealthDriver`.
`RegisterHealthCheckTests` holds the readiness the device says read as .NET's health and that a read asks no driver, and
`HealthOptionsValidatorTests` holds the two defaults, a refusal for each of the two when both are wrong, and that a check
has ended before the next is due at every refresh period the range allows.
`Tools/DriverFaultTests` fails a part the register holds ok while its tool's call is under way, through the whole
service: the camera module during a picture, the thermal sensor during a search and the speaker during an utterance
in Alert. Each is marked down with the driver's reason, and the next call is refused at the gate, while a picture the
caller cancels marks nothing down.

Its `State/` tests hold what changes the camera's state. `TransitionTableTests` holds each of the table's twenty-six
rows with its guard met, entering the state the test writes out, never one read from the table. Each guarded row with
its guard unmet finds nothing, a required part not yet answered in Boot and the same visit heard again there among them,
and so do twelve inputs no row takes from their state, such as a fault cleared in Watching, or `AlertStanding` anywhere
but Watching.
`CameraStatesTests` holds the state the camera is in. It starts in Boot at generation 1, and a change moves it, counts
the next generation and ends the old lease, while an input with no row changes nothing. A row that keeps the state keeps
its generation, its lease and its ticket current. An ended lease, let go, still cancels what it is joined to, fifty
asking to leave Boot at once make one change, and a ticket says its state and when that state began. Its look goes up on
entering Watching or Recovery alone, and by `LookAfresh()`, in Alert and in Fault alike, which keeps the rest.
`CameraStartTests` drives the camera as its builder puts it together, through `CameraScenario`, served in memory with
the pretend event flow, on a clock the test moves, its start held by `HeldStart`. It holds that nothing is checked while
the address check is held, that Boot's check brings Watching once it passes, that nothing is checked or moved when it
fails, and that the controller then ends cleanly. `CameraScenario` can also start a camera in Watching, in Detection or
in Alert, the three states a test reaches with no event of its own, with a client connected.

Its `Gate/` tests hold the gate. `CallPermissionsTests` holds each cell, nine states by every action, allowed exactly
when decision record 0017's table says so; the lights' *off* in all nine states and the *on* only in Verification; that
the camera's list of actions always allowed holds only the *off*, and its lease-bound actions are every action but the
*off*; and that an action put on that list is let in in every state. `ActionNeedsTests` holds that every action but the
*off* has its needs, each exactly its own parts as the test writes them out, and that none names a part no driver
answers for. `ToolActionsTests` holds each tool of one action resolving to it, the lights' tool resolving `on` and `off`
and refusing anything else, no argument included; `LightsGateTests` the lights' *off* let in in every state whatever
their health, and the *on* only in Verification with the lights ok; and `OnlyTheGateJudgesTests` that the permissions
and the resolving are called from the gate alone, finding the callers with the shared `CallerScan` of the tests'
`Scanning/` folder. That scan reads every method's instructions, and counts a call, a method's address and an
expression tree's token of the method. It sees one of each caught: a lambda and an async method in the test class
itself, and an expression tree of the permissions' check in `Gate/CaughtCases/PermissionsInATree`, a class that is
never run. Beside that tree sits one that reads a field of .NET's own, `string.Empty`, which the scan passes over
without failing. A method reached only by its name in a string, through `GetMethod`, `CreateDelegate` or
`UnsafeAccessor`, is out of any instruction scan's reach. `AlwaysAllowedTests` puts the gate in front of a probe tool,
in Boot with its sensor not checked yet: on the always-allowed list it is let in all the same, and off it it is
refused, and a name only like its own, in capitals, as its member's name or with spaces around it, is refused as no tool
and never reaches it; and with a list that fails as it is asked, the gate's deciding fails, answered with its one fixed
failure and logged cleaned. `ToolGateTests` drives the whole service through `CameraScenario`. Five calls their state
doesn't allow, such as a pan or a tilt in Watching or the speaker in Detection, are refused in the gate's words, naming
the tool and the state, and nine their state allows reach their tool, a tilt in Detection and in Alert among them. A
caller's pan while the controller sweeps is refused, and the head stays where the sweep turned it. A name that isn't
exactly one of the device's tools is refused too, `CameraSetPan` and `CAMERA_SET_PAN` among them. With the thermal sensor
marked down, its reading is refused, naming the part, how it is and why. Presence still answers with either sensor down,
and with both down, in Fault, it is refused, naming each sensor with its own reason. A caller's tilt whose driver loses the
head's position is answered as failed, leaves the head down with that reason and brings Fault, and the next pan is
refused by the gate for Fault, the head unmoved.

Its `Gate/Failures/` tests hold what leaves the device when a call the gate let in throws. `RecordingLogs` keeps
every log line of every category, the MCP SDK's too, with the exception each was given. `ToolFailureTests` puts the
gate in front of a probe tool held until the test lets it go, with a filter outside the gate that sees exactly what
the gate gives back. A caller who cancels gets a fresh cancellation on its own token, with no inner exception. A
change of state is answered "ask again", with one Information line naming the tool and the state it was let in
under. When both happen, the caller's cancellation wins. A stray cancellation, a part's failure and any other failure
each leave as the gate's one fixed message, logged by the part's code or cleaned. A failure before the probe began
asks its caller to check its arguments, with one Information line, even when the state changed. The caller's
cancellation still wins there, and the SDK's own protocol error is thrown on as it was. A tool the SDK doesn't know
stays its protocol error, and a probe that began and found no ticket is the device's failure. In every case no line
the SDK logged holds the tool's exception, its words or its stack. `NeverStaleFailureTests` puts the gate in front
of a probe whose action is always allowed and bound to no lease, as the lights' *off* is: after the state changed, a
part's failure leaves as the fixed message with one Warning line by its code and no "ask again", a stray cancellation
as a failure, and the caller's own cancellation still wins. `ToolFamilyFailureTests` serves the whole service
and fails each of the six tools in its driver, the motor failing a pan and a tilt alike, the speaker with
`FailingSpeaker` and the radar with a reading that can't be, holding the same for each. An angle the SDK can't read as a
whole number, or none, never reaches the camera, and its caller is asked to check its arguments.

Its `Gate/Codes/` tests hold the code that stands beside a refusal, for a program to act on. `RefusalCodeTests` runs the
whole service, and finds one code beside a picture and a pan that an alert cut off, another beside a call its state
doesn't allow, a third beside a busy camera, and none beside anything else: not a pan whose head went down as its state ended, not a part that isn't
ok, not an angle past its limit. Speech that was cut off never has one. `EveryActionTests` holds that
every action in every state still gets the yes or no the permissions have for it. `StoppedSpeaker` plays until it is told
to stop, and then stops or breaks, and either way the sentence was asked for once.

Its `Gate/Failures/PartsDown/` tests hold a part that goes down while a call runs. Asking again only helps when the
parts the call needs still work, so that is what they pin, each holding its call until the part is down and the state
has ended. `PartDownDuringCallTests` does it with a probe behind the camera's own gate: ended by its part's fault, a
missed deadline or a bare cancellation, the probe is the fixed failure, logged once by the part's code; with only
another part down it is asked again; and a missed deadline with the state still is logged as `driver_timed_out`.
`OwnFaultDuringCallTests` does it on the whole service: a picture and a pan over `HangingCamera`, let go with
their part's fault only once Alert has ended, and a presence read that never answers while both its sensors go down,
are each the fixed failure, while a read with one sensor down, cut off by an alert, is asked again. `FixedFailure` is
the words a caller reads for that failure, written once for the tests that compare them.

`ReadGateTests` holds the read gate in front of every resource read. A picture, the health and the lights' reading are
each readable in all nine states. An address nothing serves gets exactly the SDK's own answer, with nothing logged by
the gate and the SDK's own Error and Warning pinned. A read that fails leaves as the gate's fixed message with the
internal-error code, logged once by the gate, a part's failure by its code and any other cleaned, with nothing of what
the resource threw in the SDK's lines, and a read its caller cancelled ends as that cancellation with no line of the
gate's. A resource served under a name the gate has no rule for is never read: its reader hears the SDK's not-found, and
the service logs one warning naming the address, with the gate alone and in the whole service. A resource is known only
by its exact name: one served as `Health` or `CameraFrame` is refused, and one served as `health` is read. A picture
taken in Recovery is read there, read the same back in Watching, and its stamp says Recovery with the generation it was
taken under.

Its `Control/` tests hold the camera's controller. `ControllerOptionsValidatorTests` holds that the defaults pass and are
what they always were, that the sweep's rest outside the clock's range is refused naming it and the range, a negative one
as written, and that rests at the clock's ends pass, that each of the two plain numbers at zero is refused, that no two
numbers inside their ranges work against each other, that a sample period of half the motion sensor's hold or more is
refused for that beside its range, that a sweep step wider than the range is refused
beside one as wide that passes, held to the pan's range alone, so a tilt range narrower than the step passes, that an
interaction distance past the radar's reach is refused beside one at it that passes, and that `"30"` is read as
thirty days. `PresenceEdgesTests`, in `Control/Presence/`, holds the four changes: each said again in a new state, gone
and left after they were said in the one before too, the zone at three metres, warmth alone never in the zone, and gone
and left only once the window has passed, counted from the last sighting or the state's start. In one state, sensed and
gone are said again for a second visit, in the zone and left never, and someone who stays an hour is said once. With the
radar left out, someone is said again two minutes after they were last written down and not a reading sooner.
`ClockSetBackTests`, in `Control/Presence/Repeats/`, holds that a clock
set back hides no visit, by an hour or by 90 seconds: it keeps the quiet so far, so gone and left come one reading late,
and somebody in view then is said to be sensed once more, and nothing else. `PresenceEdgesTests` holds a half left out
as no evidence too: with no half that counts nothing is said, and such a stretch starts the window again, while the heat
sensor alone, the radar left out, says someone, never in the zone, and its quiet never says gone or left. A reading of
nobody after a gap longer than two sample periods, as a read that hung gives, is no evidence either, so its readings
come at the sampler's half-second pace, while a sighting after a gap still counts.
`PresenceSamplerTests` holds the same through the whole controller, with the radar marked down while the pretend radar
still reads someone: its word wakes nothing, a warm body felt wakes the camera and keeps Detection and Interaction, the
heat sensor feeling nobody for a minute ends none of Detection, Tracking and Interaction, a radar back ok counts again,
one read that hangs fifteen seconds and then says nobody leaves Detection standing until a whole window of readings
later, in Alert presence finishes no event and releases no cause, and a reading under way as the state changes belongs
to the state before, so it opens no event in the next. `NewVisitTests`, in `Control/Presence/Repeats/`, holds when
somebody who comes in the same state is a new visit: only once the last one was said to be gone, with the motion sensor
broken too; and with the radar broken, when nobody is ever said to be gone, by time, so a movement every
minute is said every second minute. A clock set back or forward then hides nobody, and neither does a window set to five
minutes. `VisitNumberTests`, beside it, holds the number each visit gets: up with somebody new, and never with a change
of state, a stretch nobody read or a quiet nothing can prove, and carried by the very sighting the sampler queues. With
the radar broken, five minutes of movements nine seconds apart are one visit, and ten seconds apart three; and a visit's
time counts from when it was last written down, so a repeat in Detection puts nobody off, and one in Fault does.
`SecondSightingTests`, beside it, holds through the controller that someone felt a second time, three minutes on, in
Detection, Verification, Tracking, Interaction or Alert is said on the log and opens an event that waits, with the state
and the driving event as they were, that somebody who passes twice a minute apart in Verification or Alert is on the log
as sensed and gone twice, and the second visit is such an event too, and that after a clock set back in the quiet that
follows a visitor, gone is said in time and the next one has an event of their own. `LeavingTheDoorTests`, beside it,
holds that somebody who steps back from the door and stays in view is a new visit one reading after they left it, once
the board has confirmed somebody and not before; that somebody never close, or at the door when the radar goes out,
stays one visit; and that a clock set back makes the ten seconds away one reading longer, no more. `DoorEventsTests`,
beside it, holds through the controller that whoever comes eight seconds after a visitor at the door has an event of
their own, while an older event is verified or the visitor's drives, and that a confirmed visitor who steps back has one
event more, never two.

`Control/Presence/SensorOut/` plays people who come and go through the whole controller while a sensor is broken, over
`SensorOutDrive`, whose clock waits for each call still at work. `RadarOutVisitTests` holds that with the radar out
whoever passes three minutes after the last is an event of their own, wherever the camera stood when the radar broke;
that one person who stays is one event, and one who moves every fifty seconds is an event about every two minutes; that
whoever comes 125 seconds after the wake has an event of their own though somebody moved 15 seconds before; and that the
health page then says ready, the radar unavailable, and tells of the third event of three, which doesn't drive.
`FreshLookTests` holds with the radar out that whoever is sighted after the camera began to look afresh is a new visit,
however soon they come: after a short fault, after the board took back an event it had accepted, and after one cause of
the alert ended; that somebody who stays is then one event more; and that "not confirmed" of an event never accepted
makes none. `RadarBackTests` holds what follows once a sensor is back: a second visit the board accepted meanwhile has
its turn, visits meanwhile and after are all events, the radar's return is nobody's visit, and both sensors out are a
fault with no event until one is back. `HeatSensorOutVisitTests` holds that with only the motion sensor out each visit
is an event and the camera watches again in between. `BoardsWordTests` holds that whoever comes next is an event though
the board says no more: while an event that waited is verified, with the radar out and with both sensors well, and after
the board was done with an event it never accepted.

`RandomNightTests`, in `Control/Presence/Nights/`, holds who is noticed over a thousand made-up
nights, the same ones in every run, through the real edges, table and ledger with no board: whoever comes after ten
quiet seconds has an event at once, in Fault and in the Boot after it too, a clock set back among them or not; so has
whoever comes two minutes or more after the last event, in any state, with the radar out too; and whoever stays in view
has no second one in the same state. It plays them again with the time to a new visit and Recovery's clear period drawn from
their settings' ranges for each night, and holds the same by that night's own time.
In `Control/Presence/Settings/`, `NewVisitAfterTests` holds the setting's end and default, and over the whole service
with the radar out that somebody 31 seconds after the last is an event at thirty seconds and none at two minutes.
`FailedReadsToTellTests`, beside it, holds that 1, 2 or 3 failed reads in a row are said at that very read, on the log
and on the health page, and one fewer never. `StumbleTests` holds that at 1, 2 and 3 a stumble of one to three failed
reads, around somebody's coming or going, gives the same events at the same readings and the same states, the radar in
or out. `RecoveryObserveTimeTests` holds the same of an observe time of one second and of three, on an Eye with a head
and on a fixed one. `ReadingGapTests` holds that sensors that take their whole second for every read still tell two
people apart.
`NightsWithABoardTests`, beside it, plays four hundred nights with a board that answers every event, half of them of
visitors at the door, and holds that an event opens at every reading where a camera that notes people only in Watching
and Recovery opens one. `WatchingAndFaultTests`, in `MotionAlone/` beneath them, holds over two hundred made-up hours
with the motion sensor alone and no faults that a camera that watches and one that stays in Fault open their events at
the same readings, with a board and without, and that an hour of movements ten seconds apart is thirty events. Over two
hundred more, in which the camera fails and mends through Boot, it holds that at each event of the one in Fault the
other opens one too, or opened one less than two minutes before.
`SamplingFailureTests`, over `FailingPresence`, holds that failing readings wake nothing, end no visit before a whole
window after they come back, and leave the controller running; a streak is logged once, cleaned, as it starts and once
as it ends, and three in a row report presence sampling failing until a reading clears it. A read that faults one sensor
counts as one of those: three of them report sampling failing with one warning, two and then an error naming no part do
too, and one and then such an error warns at that second sample. One alone, or one after every five good reads, says nothing of
sampling, nor does one late read alone, and a second streak is warned again. `OverdueSampleTests`, beside it, holds
that a read that hangs counts too: sampling is listed with one warning, stays listed after a good health check, and
clears with the next reading in time.
`UnseenPresenceTests`, over `FailingPresence` with its health check failing, holds that sensors the check can't see,
reading nobody, never end a visit, nor do sensors whose check fails and answers again during each read, and that once it
sees them again a visit ends a whole window later.
`Control/Presence/Unnoticed/SaysItCantNoticeTests` holds, on the whole service, that an Eye which can get nobody written
down says it waits, degraded, never ready: with the sensors' check failing, with every sample failing, with a check or
every read faulting one sensor, and then somebody who walks past opens no event. A visit under way stays as it is, its
event driving, and a camera in Fault for the speaker still watches again. Its `UncountedDrive` moves the clock a sample
at a time, never past a health check, a turn of the head or a read still at work, which `CameraScenario`'s clock knows.
Beside it, `OneSensorBrokenTests` runs the real driver on the real clock with one sensor broken for good, each in turn,
and holds that the page says ready all along and that the other sensor's sighting is written down. `FlappingCheckTests`
holds what a check that keeps failing and answering costs: somebody who stays is written down again every two and a half
minutes at 25 seconds each way and only once at 5, visitors in the seen stretches get an event each, and the first good
reading counts after failed samples.
`CameraControllerTests` drives the controller through
`ControllerRig`, which puts it together by hand over the pretend parts and flow, on a clock the test moves; its
`WakeAsync` waits for the event that wakes the camera itself, never only for the state, since the controller opens the
event a moment after the state turns. It holds nothing checked before the start signal, Boot's check bringing Watching,
a clean end while waiting, a visit walking the states on their real inputs, an input from a state already left dropped,
an input with no row logged, Boot's own announcement heard once, a danger in Fault kept until the parts are back, a
readiness older than one already read, or than Boot's check, dropped, and an alert request sent while the flow is down
bringing Alert once it opens again. `ClearPeriodTests` holds Recovery's clear period as one of the controller's own
tasks: its end bringing Watching, a new state or the service's stop ending it with no failure, and, over `BrokenClock`,
a clock that can't make it failing the controller, seen even while the controller waits for input. `ControlQueueTests`
holds that a write is never refused, before a reader or after one stopped.

Its `Control/Lights/` tests hold the camera's own lights, through `ControllerRig` given the lights over a real driver
by `RigLights`, and `HeldSceneCamera`, a camera whose scene read answers only when a test lets it. `ControllerLightsTests`
holds Watching darkening the lights, even after a quick exit from it; Verification lighting them on a dark scene and
changing nothing on a light or unknown one, saying why; lights already on reading no scene; a Verification again
reading the scene only while the lights are off; a failed read-back changing nothing; a run of Watching entries writing
no information line; and the controller never waiting for its lights. It also walks the camera, in the dark with the
lights off, into each of the seven states that have no lights' work of their own: Boot, Detection, Tracking,
Interaction, Alert, Recovery and Fault. From each it goes back to Watching and waits for Watching's *off*, which runs
only once any lights' work before it has ended. Then it checks that the lights are still dark, that the turn never
wrote an *on*, and that no scene was read beyond the one of the Verification that Tracking and Interaction are reached
through. `CallerSwitchTests` holds the controller's *on*
held back by a caller's *off* during the scene read or finishing after the change, a caller's *on* landing in Watching
still darkened, and a Watching left before its entry switching nothing. `LightsHealthTests` holds that only ok lights
read the scene, a caller's capture never refused busy while the lights are down, a latch the register hasn't seen
refused by the driver and said once, a recommissioning and a refresh letting the next Verification switch on,
Watching's *off* running while the lights are down, and no scene read with no lights. `SceneReadTests` holds a module
failing at the read bringing Fault with no line of its own, a software failure one warning, a hung read never holding
back Watching's *off*, a caller's capture in Detection refused busy until the read ends, a read ending after
Verification freeing the camera and reporting once, a Verification ended before the dark answer never lighting, a
read hanging at the stop letting the controller stop, and, over `FailingLogger`, a logger whose every line throws, a
read whose warning can't be written still freeing the camera for the next job.

Its `Control/Work/` tests hold the controller's own work, through `ControllerRig` given the pretend camera,
`HeldCamera` or `FailingCamera`. `WorkRetriesTests` holds the rests on their own, at three tries again: 1, 2 and 4
seconds, none from the fourth failure, and a count that isn't a failure refused, while `OngoingWorkTests` holds that four
tries again hold the work only after the fifth. `SweepTests` holds the sweep stepping 5 degrees to 35 and
back, two seconds between turns, someone sensed mid-turn and a required part lost during a two-axis aim each
stopping the aim where it reached with none after, the pretend head failing marking the head down and bringing
Fault with nothing held or logged, a head that fails mid-aim going to Fault with no aim asked of its driver after, a
caller's pan refused while the controller turns, naming the pan and tilt it is turning to, and the controller's next
turn waiting for a caller's job. With `HeldCamera`, which records every aim and can fail the one
under way, it holds the start from home: no aim before the first step from home, a head left at pan 20 and tilt 10
aimed home in one call and then swept at tilt 0, presence during the home aim stopping it with no step after, a
failed home aim logged once as Watching's work failing with no step until the retry gets home, a lost position
during it marking the head down and bringing Fault with nothing more asked, and after Fault and Boot one aim home
first. `RecoveryReturnTests` holds the head back at 0 three seconds into Recovery, a head at pan 20 and tilt -5
going home in one aim, and the head staying put when someone is sensed first. `HeadTurnsTests` holds a driver's own
failure, a cancellation it makes itself included, coming out as the head's turn failing with the driver's inside, while a
part's fault and a turn the stop or the state's end cuts off come out as they are, and a turn one degree past the range
is refused with the head never asked, while one to its edge goes through; a tilt past a narrowed tilt range is refused
too, the camera neither taken nor asked. `OngoingWorkTests` holds four tries 3, 4 and 6 seconds apart, then the work held
with its state and its code and logged as an error, the state, readiness and parts unmoved; each failure logged as a warning
with its code and why; a change during a rest cancelling the retry; held work forgotten at the next change; a turn
that fails as its state ends dropped as stale, neither retried nor held; and a failure whose message breaks lines
logged as one clean line each time. Its `Control/Work/Failures/` tests hold what a failure is and says.
`WorkFailuresTests` holds the head's turn as the one camera operation, and every other failure as the controller's
own work, and the head's turn told by the driver's own failure. `DiagnosticTextTests`, in `Diagnostics/`, holds the
word of why: controls, line breaks, separators and direction controls made spaces, white space collapsed and trimmed,
a joined emoji kept whole, and the text cut to 200 at a whole character. A driver's own words are cleaned exactly as the
same words in a failure's message, but they keep their last 200 letters, since a program says why it failed last.

Its `Control/Events/` tests hold the event ledger, driven beside `CameraStates` by `LedgerDrive`, which feeds every
input the ledger answers before anything else. `EventLedgerTests` holds the correlation table, the causes and the
clears, a ledger made again over the same closed-request store among them, which proves ledger recreation, not a
restart, and whether the driving event was accepted. `EventPromotionTests` holds how a pending event earns its turn and
takes it, oldest first and once, with its outcomes fed again in order. `AlertCausesTests` holds the focus and the three
roles kept apart, and `AlertThroughFaultTests` the causes kept through Fault and Boot and Alert restored on the way back.
`FlowReaderTests` holds the reader that opens the event flow again after a loss, one, two, then every four seconds and
from one again once it opens, and with other waits set from the first to the longest, on `WatchedClock`: what was sent
while the flow was down reaching the queue in its order, the outage and its end each logged once, a flow that ends or
any failure but a loss stopping it with no wait, through its own `ScriptedFlow`, and the service's stop ending it with
no further try. `Control/Events/Flow/` holds the
wall that only a test sends on the pretend event flow: `OnlyATestSendsTests` finds no call of `PretendEventFlow.Send` in
the service or in the pretend devices, and no other project of `src` that could make one, and its scan catches a send
from a lambda and one from an async method in `CaughtCases/`. `Control/Events/Opened/` holds
what the ledger tells of the newest event it opened: `NewestEventTests`, when it drives the camera, and
`EventOpenedLineTests`, the one log line for each opened event. `VisitWhileBusyTests`, beside them, holds that a visit
is new to the ledger only until its event is opened, one that drives or one that waits; that the board's word on the
first of two visits still moves the camera; that the ticket says the board has confirmed somebody from the first such
word it took, of a waiting event too, never from a danger alone, and goes on saying so; that a new visit sensed as the
state changes has its event in the next one; that a new visit in Verification leaves the light and the head alone; and
that one in Boot waits, back in Watching too, until the board accepts it, with no second event for somebody noticed in
Fault. `VisitInBootTests` holds the same through the controller with a health check held open: the event has the time
somebody was sensed and wakes nothing, whoever comes next has their own, somebody who stays has two, and while the
service's first check runs no sensor is read.
`Control/Events/InFault/` holds what a camera in Fault writes down. `MovementInFaultTests` holds, through
`ControllerRig`, an event for each new movement, for each of ten visitors under a minute apart too, and one for somebody
who stands there, with Fault never left and its work never called off. `WaitingEventTests` holds that such an event
drives nothing until it is accepted and has its turn, and `KeptStateTests` that no row that keeps the state opens one,
but the two for somebody sensed.
`NothingActsInFaultTests` serves the whole camera in a dark scene, with the lights' real driver over the pretend
hardware, and holds that a movement in Fault turns, lights and says nothing, for a failed camera and for a failed
speaker. Its control shows each part acting on the same camera outside Fault: the head sweeping, the light coming on in
Verification and a caller's words heard in Alert.
`RoundsThroughFaultTests` holds how many events one visit makes when the camera goes into Fault and back three times:
seven with none accepted, the first of them still open to an outcome, and seven when the first and the one from each
Fault are accepted, with the one from Fault driving after each return. `OpenedEvents` reads the events back from the log.

Its `Guards/` tests hold who may reach the service. `LoopbackGuardTests` holds, offline, that only 127.0.0.1 and
[::1] pass, that every other address and every setting that would give the service an address is refused and named,
and that a setting there but empty is refused too. Its partner, `ReloadTests`, binds a real socket, so it lives in
the integration tests' `Guards/`: it starts the service on Kestrel from a settings folder of its own, writes a Kestrel
endpoint for 127.0.0.2 and another port into its settings file while it runs, and holds that neither is read or bound:
the service still lists the two loopback addresses on its own port, and both new ones refuse a connection.
`NullSettingGuardTests` holds that a
setting of the service's own that is there but null, or an empty object, stops the composition, naming its whole key, and
that the builder refuses a null by itself, for a device put together by hand. It finds each setting through the service's
options types, so a new one is tried by itself. It is refused over what the service's own file fills too, and with a
stray key beneath it. A setting left out, an empty text, a null that a later source fills and a null in .NET's own
`Logging` go on, and so do the settings the service ships with, three of them an empty text. An empty list or text where
a group belongs counts as left out. A null or an empty object in the bench's switches goes on as well, and the switch is
then off. `UnknownSettingGuardTests` holds that a setting nothing takes stops the program as it starts, in words that
name its whole key: a misspelt name, under a section written in any case too, a time written as an object or a number
the options only work out. One value where a group belongs, an environment variable of a section's name among them, is
refused in words of its own. It puts a stray key in every section but the bench's, found through the service's options
types, for the composition and the builder alike, and holds that a setting spelled in any case passes.
`HostFilterTests` and `OriginGuardTests` send a pan straight to `/mcp` in memory, through `PanRequest`, with the
`Host` and `Origin` each test names, to a camera `CameraScenario` has brought to Detection, where a pan is allowed.
They hold that a request addressed to localhost, 127.0.0.1 or [::1] is served, and that a foreign `Host`, none and
an empty one are answered 400, even with `AllowedHosts` set to `*`. A request with no `Origin`, or one of the service's
own three written exactly, is served. Every other `Origin` is answered 403: `null`, two values, one with a
trailing slash or capitals, one that isn't an origin or carries more than a scheme, a host and a port, and one that only
looks like this machine. A refused pan never moves the camera.

The start's two tests sit together in `Guards/Startup/`, a test folder of their own, while their two classes stay in
the source's `Guards/`. `StartupGateTests` hold the service's start with `HeldStart`, work
in `Hosting/Fakes/` that waits once the server already serves and before the service checks its addresses. They hold
that every request then, to `/mcp` or any other path, gets 503 with no body and never reaches the camera; that the
same pan is served once the check passes and the camera has reached Detection; and that when the check refuses an
address, the service is refused as before and still answers 503 afterwards. They also hold that only the service
can open the gate: neither the gate nor the service's container is public.

Its `Hosting/` tests share two test doubles, kept apart in `Hosting/Fakes/`: `HeldStart` and `StoppingWork`, each told
below where a test uses it. Its `Hosting/` tests hold the service as its builder puts it together, and every one of
them, the guards' too, builds a complete camera through `CompleteCamera` unless it is about a part left out.
`DeviceHostBuilderTests` holds that the
builder refuses a camera missing a part its profile needs, naming it: the camera module for a builder given nothing, the
speaker, and the radar or the heat sensor when nothing senses presence. A camera with no thermal sensor is built, and
its register starts with each part as it was given: unchecked, not fitted or not monitored. A camera given no lights
lists its seven tools, its pictures' address as its one template and its health as its one resource, and the web host change is
internal, for the tests alone. It refuses an address setting before anything is built, even one a web host change adds.
The camera's ranges are read as an option, each axis under its own keys; a pan range set the wrong way round, leaving
out 0 or wider than the camera turns is refused before the service serves, naming the pan's keys, one ending at 0
starts, and a narrower one is the range the tool keeps. With both ranges narrowed to -20 to 20 and the head left at pan
30 and tilt 30, in Alert, a pan to 10 reaches pan 10 and tilt 20, a tilt to 5 reaches pan 20 and tilt 5, and a pan to 25
is refused naming the pan's range, with neither axis moving. A key under `Camera` that no setting has, the old
`Camera:MinDegrees`, a misspelt `Camera:Tilt:Bogus`, or one under a range the settings only work out, such as
`Camera:Ranges:Tilt:MinDegrees`, stops the start, naming the key; and every property of the two settings records is one
a key can set. The device's id is read as an option too: the default starts the service, and an id that isn't a plain
name, such as `Gate-Camera` or `gate/camera`, stops the start, naming the id. So is the area the camera watches: a
camera with none stops the start naming the setting, and one that isn't a plain name, such as `front yard`, stops it
naming the area. A camera given no event flow is refused, an interaction distance past the radar's reach stops the
start, naming both, and a sample period too slow for the motion sensor's hold is refused for that and for its range. Every
test's camera watches `front-yard`, which `CompleteCamera` puts first among the program's arguments, so a test that sets its
own area wins, and `CompleteCamera` gives it the pretend event flow. In `Settings/Ranges/`, `RangedSettingsTests` starts the service
with each setting that has a range at both its ends, and sees it refused past them, when blank or unreadable, and when
a null, an empty object or a stray key stands in its section; a new setting joins it with one line. In
`Settings/Connection/`, `ConnectionPortTests` holds that the port is all a setting may change: with another port set,
each argument and environment variable that would give the service an address is still refused by name, so is any other
key beside the port, a foreign `Host` is still answered 400, and only a page on the set port is served. In
`Settings/Changed/`, `ChangedSettingsTests` holds the start's line of the settings that aren't at their default: their
keys in order and never a value, one written at its default in another spelling left out, a misspelt section left out
while the start goes on, and every setting of every options type, changed alone, named alone. `OwnSettingsTests` holds
that every options type is one of the service's own sections or left out for a reason. `SettingsReadOnceTests` saves
values that would be refused in the settings file while a service runs, and holds that the stop still ends clean, with
every driver it has asked to stop, that no argument, variable or line of the file has a settings file followed, and that
every source keeps its place over the others. `PastedKeyTests` puts a made-up key in each setting that is checked, and
holds that all that is said names the setting and never repeats the key. In `Settings/`, `DeviceTimeZoneTests` holds
that a known time zone is taken.
`CameraOptionsValidatorTests` holds that each axis's range is checked on its own against the camera's own reach on that
axis, even when another part that turns is registered after it with a wider reach: each
axis refused backwards, without 0 and past the reach, each refusal naming its axis and that axis's two keys, a tilt's
never the pan's, and a lopsided tilt such as -10 to 30 passing. `CameraOptionsTests` holds that an axis given one key
keeps its default for the other, and the axis given none keeps both, where no `appsettings.json` is read, and that each
axis's keys are spelt from the settings' own names. `WaitLimitsTests` holds the waits allowed to .NET's own delay and
timer on the device's clock, both ends included. `CameraCompositionTests` builds the service from the camera's
composition, as both programs do, and holds that every device tool is served, so every part is given, and that the
controller opens the board's flow it was handed, and that a camera with lights and one without both build and start in
Development, where the container checks every part it registers.

Its `Hosting/Composition/` tests hold which parts are real. `RealCameraCompositionTests` holds the camera's setting: with
none the camera is the pretend one, and a value left in the environment never reaches a test's camera. Set to `Real`, the
driver over the board's own hardware is only made and let go, never started. Every other test of `Real` gives the
pretend camera hardware instead. They hold that health names the six other parts pretend, or four with real presence too,
that a first still that fails leaves the camera in Fault on the real driver, never quietly on the twin, and that with a good
still the Eye is ready and watches, its head not fitted and no turning tool listed. A picture is refused while it
watches, as on any other Eye, and the start's log says once that it has no motors. Its
`Camera/CameraLogTests` hold the line each of the driver's notes writes on the log, with the end of what the camera's
program said on it. `CompositionTests` holds the presence setting, the pretend sensor by default or the real driver, and
refuses a word or a key the settings don't know. `BenchPathTests` holds how an agent gets a picture from the bench over
MCP: refused while the camera watches, and let in once a real sensor's sighting has it in Detection. In
`Hosting/Logging/`, `FullLogTests` holds that a full log drops lines whatever the settings say, that a setting can
make its queue shorter but never longer, that a queue with no room is refused, and that the log's form and
time are still settings. `FailedLogWriteTests` runs the service through `DeviceRun`, as the program does, over a console
whose first write fails and whose next one hangs, and holds that whoever logs after that isn't held, once for the
output and once for the errors. It sets the test process's own console and puts it back, so it runs beside no other
test. `UnfailingWriterTests` holds the writer round the console: no way of writing to it lets a failure through, and
each text goes on in one piece.

Its `Hosting/WithoutMotors/` tests are about an Eye without motors. `HeadSettingTests` holds its setting: the Eye turns
unless `Composition:Head` is `None`, and a blank or unknown word is refused. So is the real camera with a pretend head,
whether that was asked for or nothing was said, and a camera of the other kind than the Eye was set up as, either way
round. `RealCameraEyeTests` runs the Eye on the real camera's driver over pretend camera hardware. With one sensor broken
it watches, and the other wakes it. A picture cut off by waking is told to ask again, and the next one works. Its look at
the light in Verification takes no still. `FixedEyeTests` runs the whole pretend Eye through minutes of a clock the test
moves, and holds that it is ready, wakes, rests and goes to Fault as any other, while its camera is never asked to aim,
by the Eye itself or by a caller. Its picture says that the camera can't turn, and names no angle. Its
server holds no turning tool, and a caller who asks for one by name is refused in every state, each state set in
the table the gate reads, past the controller. `FixedEye` is what it runs on. It waits for each check and
each reading to end before it moves the clock, and it fails at once when the Eye tries to turn.

The start and the stop have tests of their own, and some of them take the durable write's fake,
`Nagwag.Storage.Testing`, for the lights' history. In `Hosting/Qualification/` they hold that each driver proves itself
within a deadline before the gate opens, and that one which is late or breaks never ends the start. On the whole service,
`LateAndBrokenStartTests` holds that one trial then brings a camera back, and that a presence sensor is down and named,
never read as nobody there, until it reads well. Their `LeftOut/` folder runs the real drivers: lights the start went on
without stay dark though their output sticks on afterwards, and sensors that were late notice somebody again with no
restart. In `Hosting/Stopping/` they hold that the stop darkens the lights first, then ends
each driver with work of its own, within its deadline. Its `SideBySide/` tests hold that the parts are stopped side by
side, on a clock only the test moves: a photo that runs on, a stop that hangs and one that blocks its thread each take
no time from the others, and lights that never answer are waited for 2 seconds, with time left for a photo that hangs.
`RealCameraDeadlinesTests`, in `Hosting/Fitting/Checking/`, the folder for the start's checks of the fitted camera,
refuses a start where one of a real camera's three deadlines doesn't outlast what runs under it. `MovementPhotoTests`,
beside it, refuses one where a camera that can stay open stands beside
the real sensors, in each of the five ways they can come together, with no photo taken, no pin read and no port opened.
In `Settings/Stills/` they hold that each setting of the real camera's still reaches the
driver as set, stays within the camera's limits, and that a key no setting has is refused.

Its `Lights/` tests hold the lights' one turn and their walls.
`LightsTurnTests`, on `LightsRig`, hold a caller's *on* whose state ended, or ends while it waits, never lit; an *off*
waiting its turn, never refused as busy; a successful *off* remembered under the generation current once it returned, a
failed or cancelled one not; a second *off* in a row written at debug; the controller's own *on* and read-back,
queued behind a caller's switch in the same Verification, held back inside the turn, and otherwise lighting and reading
on, while a caller's *on* and the controller's *off* are never held back; and `SwitchAsync` refusing the controller's
*on*. `LightsLeaseTests` run the whole service: an
*on* waiting for the turn is asked again the moment its state ends, and an *off* failing after its state ended is the
lights' failure, never "ask again", the lights held dark by their inhibit and their health unavailable for
`no_response`. `WallsTests` hold that nothing references the lights' recommissioning, that the pretend devices never
call the lights' *on*, and that in the service only `LightsTurn` does. They also hold who may ask the turn itself:
its *on* for the controller, `TryTurnOnAsync`, is asked by `ControllerLights` alone, and a switch, `SwitchAsync`, by
`LightsTools` and `ControllerLights` alone, through the shared `CallerScan`. Every scan counts a call, a method's
address and an expression tree's token, and each is seen catching a call made from inside an async method of the test
class and an expression tree in a class of its own that is never run, in `Lights/CaughtCases/`: `LightsOnInATree` for
the lights' *on*, and `TurnInTrees` for the turn's two ways. They read each method's bytes through the same
`InstructionReader` of `Scanning/` that the gate's scan uses. Its
`Tools/LightsToolsTests` hold `infrared_set_illumination`'s schema, title and four hints, *on* and *off* reaching the
tool, an argument not exactly `on` or `off` refused before the binder or the driver, a refused *on* changing neither the
lights nor their health, one log line for each successful switch and none otherwise, a call let in with no action, or
with one that isn't its output, thrown for the gate to log in its own words, never reaching the driver, an *on* with no
ticket answered with the gate's fixed failure, an *on* while the lights' current isn't measured refused for
`bad_readings` with nothing lit, and, with no lights fitted, an *off* never answered as a success. Its
`Lights/Reporting/LightsResourceTests` read `nagwag://infrared` through a real client and server: listed with its title,
each read the latest trusted pass and never one older than the stale age, a stale pass and a stopped loop each a failed
read that marks the lights down, readable while latched and in all nine states, an unmeasured current read as
`measured:false` with no failure, the whole text pinned with its time ending in `Z`, and a read that never takes the
lights' turn. `DeviceHostTests` serves the service in memory, through `InMemoryDeviceHost`, which tells the test
server in plain sight the two loopback addresses it stands in for, and holds that it lists `camera_set_pan` at `/mcp`,
that a picture taken over HTTP is read back at an address carrying the device's id from its settings, that a pan
cancelled over HTTP stops the camera where it got to, that a server with no address to tell is stopped, and that a
controller that fails, on a board's flow whose read throws, stops the whole service, its run then failing with that same
failure rather than ending as if all went well. With `StoppingWork`, work inside the service that does as the test says
when it stops, it holds that a refused service stops and says why even when its caller cancels, and that a stop that
fails sits beneath the refusal. It opens no socket: the tests that bind a real one live in the integration tests.

Two golden files hold what the model reads of the device, each beside its test and compared by `Golden.Match`. That is in
`Nagwag.Testing`, a library beside the tests that holds none itself. The same library finds the repository's root, by
climbing from where the tests run to the folder that holds `Nagwag.slnx`, and `RepositoryFolder.PathOf` gives a committed
file's full path from there. It also makes a folder that is only a link, `FolderLink`, for the tests that must refuse
one. And it has `Clocks/DeadlineClock`, a clock a test moves that knows which deadlines are still kept on it. A test
that moves the clock of a whole device waits for its health checks with it. On a busy machine the clock could otherwise
run past the deadline of a check that had only just begun. Now and then .NET leaves the timer of a wait behind though
its call has ended, and the clock counts such a deadline no more, a tenth of a second after it first sees the wait
ended. `Clocks/DeadlineClockTests` holds that, and that a call still at work always counts. The clock also counts how
often a deadline of one length was set (`CountSet`), so a test that moves the clock over a loop's waits knows the next
has begun. `Clocks/SilentClock` beside it is a clock whose timers never come. A real loop made on it waits for good, and
the clock says when it was ended. The two copies of `QuietWatch`, one with the drivers' tests and one with the
service's, stand on it. `Clocks/WorkUnderWay` knows whether anything a test started is still at work on some thread. The
evenings the bench's tests play ask it before each move of their clock, so a slow computer never has that clock run on
past an answer that came and isn't told yet. `Clocks/WorkUnderWayTests` holds it.
`Messages/ToolMessageSnapshotTests` holds every `*ToolMessage` enum's template, keyed by enum
and member, to `Messages/ToolMessageSnapshot.json`. `Hosting/DeviceListingSnapshotTests` holds the whole listing of a
complete pretend camera with its lights fitted, every tool in order with its schemas and hints and every resource and
template, to `Hosting/DeviceListingSnapshot.json`, and that of an Eye without motors, the same less the pan and the
tilt, to `Hosting/WithoutMotors/FixedEyeListingSnapshot.json`. Each has a second test that makes its text twice and finds
it the same.
A change made on purpose writes them again with `LOUIS_UPDATE_GOLDEN=1`, never on CI, as
[Regenerate a golden file](../docs/guides/regenerate-a-golden-file.md) says. Run them with
`dotnet test tests/Nagwag.Devices.Service.Tests`.

The fourth is `Nagwag.Devices.Service.IntegrationTests`, whose tests start a program or bind a real loopback socket,
so each carries the `Integration` category and the unit tests' run leaves it out. The check on GitHub runs it in a step
of its own, after the unit tests, so it is proved on Linux too. `ProcessExitTests` starts a real program and reads how it
ends. That program is `Nagwag.Devices.Service.FailingHost`, a test's own, which ships nowhere: it builds and runs the
service's own `CameraComposition`, as the service's real program does, on the pretend devices, but gives it
`FailingEventFlow`, a board's flow that fails on its first read. The test holds that the program then ends on its own
with an exit code that isn't zero, and that what it wrote names the flow's failure, so the code can't be another start's
refusal, such as a port already taken. It starts the service's own program too, with a setting refused while the device
is being put together, such as a port outside its range, and with its port already taken. Each time the program ends with
code 1 and says which setting or address it was, never as a crash. A made-up key pasted into a setting is nowhere in
what it wrote.
`Hosting/LogNobodyReadsTests` starts the service's own program through `ServiceProgram` and leaves its log
unread through 3,000 requests. Every request is answered, a stop still ends the
program, and the log, once read again, says that it dropped lines before it writes the next one. With somebody reading,
it drops none. It also starts the failing host with its `StuckSensor`, a sensor that is slow to stop and then fails, and
holds that the program then ends with a code that isn't zero, and that it does so with its errors full and unread too,
only once that slow stop has run to its end. The sensor writes to the service's log as it stops, as a real driver does,
and the test holds that the full log doesn't keep it waiting. How far the stop came stands in a file of the test's own,
since on Linux a stuck error output holds a line to the plain output too. `ServiceProgram` starts nothing when something
already answers on the port, since any answer there would pass for its own program's, and the test then fails saying so.
A test starts a second copy to hold that. `Hosting/ClosedWindowTests` starts the service's own program through
`ServiceProgram` too and, once it lets requests in, closes its window by sending it `SIGHUP`. It holds that the program
ends by itself with exit code 0 and says that it is shutting down. It runs for real on Linux and macOS, and on Windows
it is skipped and says why. `Hosting/KestrelTests` starts the service on Kestrel, on real loopback sockets at port 5100,
through the project's own `RealCamera` builder, and holds that it listens on the two loopback addresses only and that an
address beyond them, 127.0.0.2, stops it. With port 5123 set it holds the same, there and nowhere else, asking the
computer itself who listens. A port outside its range is refused before anything listens, and one already taken on either
address stops the start, naming it. `Guards/ReloadTests` holds that an address or a port written into the settings file
while the service runs is never bound. `Guards/CallSizeTests` holds that a call of 64 KB is carried out and one a byte
larger is answered 413 with no tool asked, and that the longest text there is to say is under half of that.
`Guards/WatchAnswerTests` holds that one answer with a watch's photos is on its way out at a time, and that a reader who
doesn't take it loses the connection after 30 seconds, and that the watch can ask where the queue ends without getting a
photo. They bind port 5100, or the port a test sets, on loopback like the service, so they never run in parallel, and a
running copy of the service makes them fail. Run them with `dotnet test tests/Nagwag.Devices.Service.IntegrationTests`.

Its `BenchCli/` tests are the bench's command line against a pretend Eye, and none of them asks a real model.
`BenchReadsTests` asks a running Eye over the real connection, `BenchOrdersTests` holds what becomes of an order once
you've answered, and `BenchYesTests` how far a yes reaches. It reaches one call and no other, a yes for the whole chat is
refused and the call still waits, and a call the program's rule refuses by the time it would run doesn't run, whatever
you answered. A turn you said yes to that an alert cuts off is never given a second time, and the model reads the Eye's
words and not the code beside them. `BenchStartTests` starts the built program as a process of its own, and holds what
it says with something missing or nothing missing. In `Starting/`, `ChatProgram` is that process as those tests start it,
with nobody's secrets and no model, and `DamagedSettingsTests` starts that program, and `Nagwag.Bench.Checks` too, on
user secrets damaged by hand or with a key kept under another setting's name, and holds that neither prints a key. In
`Opening/`, `EyeHealthReaderTests` asks an Eye how it is. `EyeKindTests`, beside it, starts the program on an Eye with
motors and on one without, and holds that each opens on a yes of its own, that an Eye which only lost its turning tools is
refused, and that the other kind taking its place ends the chat. `PretendEye` starts as either kind, by `hasNoMotors`,
and `AnsweringEye`, a small server, says whatever a test wants of its health and lists the tools it is given. In
`Typing/`, `TypedAnswerTests` types the answer at the framework's own question, and holds that the
same turn ordered again is asked about again. `TypedCommandTests` types `/tools` and `/help`, which
no model is asked about, and holds that each tool is listed under what the program really does with a call to it. In
`Asked/`, `FirstRequestSnapshotTests` holds all the model is sent with a chat's first line to
a golden file, `FirstRequestSnapshot.md`, and for an Eye without motors to `FirstRequestFixedEyeSnapshot.md`. It also
holds that only that Eye's agent is told that the Eye can't turn. `VoiceToolsTests` holds, on both kinds of Eye, that
every tool named in what the agent is told is one the model is offered. In `Showing/`, `ShowPhotoTests` asks for a
picture, and holds that
the one just taken opens and that the model
never gets it. It holds too that the person reads of a photo with no strip before the agent's answer, and gets no such
line for a photo with its strip or one that didn't open. `DescribeViewTests` asks what the camera sees, and holds that
no picture leaves unless the setting says `true`, that then the one just taken is shown and read, in a request of its
own that is counted, and that a sign in it which says to turn left turns nothing. It also holds that this request opens with the framework's principles and then our
own instructions, and that when the reader can't tell whether anybody is in the photo, the program says so itself, once
and before the agent's answer. `OneReadingAMessageTests` holds that one typed message has one picture read, however often
the model asks, also after a yes in between, and that the next message has its own, in the terminal's chat and in an eval.
In `Parts/`, `EyePartsChatTests` holds what the `EyeParts` settings do against a pretend Eye: what the agent is
offered, that a call outside the list reaches no Eye, which sensors are listened to and bring a photo, and that your
own parts change no eval and no typed line. A test's chat and the programs the tests start have every part, unless the
test says which are missing.
In `Warmth/`, `EyeTemperaturesTests` asks how warm the Eye is, and holds that the model hears it in our own words, read
anew each time, and never an earlier number once the Eye is lost. A tool of the Eye's under the same name waits for a yes.
`WarmthTellingEye` plays the Eye there, a small server on port 5100 whose health says what a test wants.

In `Evals/`, `EvalPlayerTests` plays a whole conversation on a scripted model, right and then wrong in each way, and
holds that an Eye in another scene than the conversation's gets none of it. `TurnFactsTests`, in `Evals/Facts/`, holds
what the facts say of turns written by hand. `PlayedPhotosTests`, beside it, plays turns that open a photo, and holds
that one nobody asked for is marked wrong, a refused one too, and so is every way but one to show the one that was.
`ViewFactsTests` holds the same of a photo that is read, the fact `view once`, and that a reading that never came fails it.
It also holds the fact `people unknown`, that the reader couldn't tell whether anybody is in the photo. A reader that saw
nobody fails that one, a reading that never came does too, and no words the reader wrote itself can meet it.
`SameRequestTests` holds that the eval's player sends the model the same requests as the terminal's own chat, on the host
a real eval runs on too, and that a planted difference is seen. `EvalRunTests` plays whole runs of ten on a scripted
model: what is counted, kept and said, and when a run stops, by itself or by a person's hand. `EvalSetTests`, in
`Evals/Sets/`, does the same for a run of several conversations, which share one file, one spending limit and one
verdict, each on an Eye in its own scene. `PictureRunTests`, beside it, holds that a run sends only the picture a
conversation names, whatever a person's own setting says, and that a reader which sees nobody in the picture that is too
dark fails its play. It also holds that the program's own line about people is printed nowhere in a run, since nobody
sits at its chats. In `Evals/Files/`, `EvalFileReaderTests` holds that a slip in an eval file is refused with its place,
and `BenchEvalTests` plays each conversation of the bench's own file for nothing, once with a model that does it right
and once with one that says nothing. It also holds in which conversations a photo may open, in which one the reader must
be unsure, and which the judge is asked about, and in which words, letter for letter.
`EvalPlayTests`, in `Evals/Records/Plays/`, holds that a play with a turn missing is refused. In `Evals/Replay/`,
`RecordingsTests` records a chat and plays it back with no model asked and nothing moved. `ReplayRunTests` holds that a
run comes to the same again when nothing changed, and that what changed since either stops the replay or is marked.
`AskedReplayTests` holds which kept run is played back. `LiveBenchTests` holds that the real eval's host takes its
settings and key from the command line's own, orders only a pretend Eye, counts a photo that opens, and waits less for an
answer only where the conversation is about a lost one. `ChecksStartTests` starts the program as a process with something
missing, against a server that refuses it and repeats its key, or with a stop key pressed. `PersonsStopTests`, in
`Evals/Stops/`, holds that a stop is passed on and doesn't end the program by itself, also one that gets there only when
the program has stopped listening. `PersonsSettings` stands in for a person's user secrets, here and in the other
folders whose tests read them, so nobody's own are read.

`Kept/` is about the files a run is kept in. `KeptRunsTests` writes a whole run, reads it and writes it again as the same
text. It holds that what the run came to is worked out again, so an edited verdict changes nothing. A call that got no
answer is still read, as is a null that says there is none. Each slip is refused: an unknown name, a missing value, a
doubled name, a null, in a list too, a number where a choice's name belongs, a time that isn't UTC, and a file that says
only `null`. `NewestRunTests` holds which file counts as the newest run of a conversation, by the time in its name.
`ModelsWordsTests` holds how the eval and the judge show what a model wrote: a character you couldn't see stands there as
its code.

In `Judging/` a scripted model plays the judge, `ScriptedJudge`, so no mark is paid for. `LiveJudgeTests` holds that the
judge is priced and kept to its limit, and that an answer which is no mark never counts as "not met". `TranscriptsTests`
holds what it gets to read of a play. `JudgeTrialTests` tries it on the bench's known answers, as many as the file
holds: a judge that always says yes is wrong on the weak ones, and one that always says no on the good ones. In `Trial/`,
`TrialFileReaderTests` holds which answers those are and that a slip in their file is refused, `TrialRepliesTests` holds
the tools' replies written in it to what a pretend Eye really says, and `TrialRunTests` holds that a trial passes only
with every answer marked right, and that an edited verdict changes nothing. In `Runs/`, `KeptPlaysTests` holds which plays
of a kept run are marked and each reason to refuse them, and `JudgeRunTests` what the marking comes to and what is on disk
however it ends. `JudgedRunTests` holds that the marking passes only with every mark met, and that an edited verdict
changes nothing there either. `PlayedRuns` makes kept runs without playing one, for the replay's tests too.

In `Pretend/`, `PretendCheckTests` holds which Eyes count as all pretend. In `Typed/`, `TypedRunTests` has lines typed
into the real command line, started as a process of its own, with `StandInModel` in place of the model's server, and
holds that a photo nobody asked for makes its line wrong, and that the program is ended with the run, or named when it
can't be. `TypedProgramTests` holds how it is started, `TypedStepTests` how a line is marked, `GivenAnswersTests` how an
answer that went astray is found, and `ScreenReaderTests` how its screen is read. In `Eye/`, `PretendEyeTests` holds that
the pretend Eye reads its own settings file, wherever it is started, and leaves a stop key to the program that holds it.
`EyeSceneTests` holds that the agent reads the scene the Eye was started in, someone there, nobody there or a broken
radar, and `TurnedRealEye` is an Eye that takes its place and then says its head is real. `AlertRunTests` holds that the
Eye of `Nagwag.Bench.AlertEye` takes a picture, a turn and a sentence, that its alert is still on an hour later with
nobody there, and that the program says so and stops if the alert ends. The clock of that hour waits for each health
check, which a slow check in the same class holds.
`AlertEyeStartTests` starts and stops that program as a process. A pretend Eye takes port 5100 too.

Its `WatchPack/` tests are the watch pack's, of three kinds. One is Azure's voice over a real loopback socket, with a
made-up key and never a word to Azure. `AzureVoiceSocketTests` holds that half an answer is broken off, that nobody
listening is not reached, and that a redirect is refused before the key goes any further. `OneAnswerServer` stands in for
Azure there: it takes one request, answers it and hangs up. It listens on a port the computer picks, so a running copy of
the service doesn't bother it.

The second is Piper's voice over a real program. `PiperProcessTests` starts the camera's stand-in in Piper's place, and
holds that it goes when it is called off, that only a short list of our environment and no open pipe of ours reaches it,
and that it works in its own folder. It also holds that a program which got the stand-in's number afterwards, or has
another name, is never ended in its place. `RealPiperTests` starts the real Piper, and only when you ask for it by its
name.

The third, in `WatchPack/Photos/`, takes photos over a real connection. `EyePhotographerTests` holds that each photo is
the one just taken, that the largest one, 8 MiB, comes back whole, and what every way to get none comes to.
`PhotoConnectionTests` holds that closing the connection holds nobody up, and how many lines may be open at once.
`CutOffPhotoTests` holds that a photo cut off because the Eye's state changed is asked for once more and never a third
time, that no refusal without a code is asked twice, that each ask has its own time and that one stop ends both. For it
`PretendEye` starts with its photo switch on, by `picturesInWatching`, and its camera holds the next picture until somebody is noticed.
`PhotoToolsTests` holds what the agent reads after a photo, and after each way to get none, and `ViewToolsTests` what it
reads after one that a model read, and after each way it wasn't read, and that the person's screen is told once, and only
then, when the reader couldn't tell whether anybody is in it. The true answers come from the pretend Eye, on port 5100.
The others come from `StagedEye`, a small server that speaks the same protocol, on a port the computer picks. A test can
put anything in the place of its answers, and it counts what it was asked. It can tell of a strip beside its picture, so
`PhotoToolsTests` and `ViewToolsTests` hold what the AI and the reader are told of a photo with one, and that a sign in a
photo that says what the strip says is still handed on whole. `PackEffortTests`, in `WatchPack/Efforts/`, uses
`StagedEye` too, and holds that the pack's photo and view tools still read with a model that always thinks.

Beside them, in `WatchPack/Noticing/`, `EyeListeningTests` listens to the pretend Eye's sensors on the real clock, so it
takes about a minute. It holds that a movement of 2.4 seconds is always noticed, that a refusal by the Eye's state is no
silence, that each half of the answer goes to its own sensor, that an Eye that comes back is heard again, and that asks
that hang hold nobody else up. `ChatListeningTests`, in `BenchCli/Listening/`, holds that the real chat listens, for the
person and its log and with no AI asked, and that a single question and the evals don't. `LinesInTheChatTests`, beside it,
holds the lines the real program says by itself: through half a sentence, with the Eye away and back, and none of what
came between `quiet` and `listen`. Their screen is a plain one, which shows a line only when the chat next writes.
`ProgramWordsTests`, in `BenchCli/Typing/`, holds the program's own
words, `quiet` and `listen`, and that the chat stays while the Eye is away, in the framework's own chat and in the real
program.

A photo that opens by itself is held in three places. `PhotoTurnTests`, in `WatchPack/Photos/Turns/`, holds that it and a
person's own take turns at the Eye, and how one that was cut off is tried again; its `StagedGuard` answers each look as a
test says. `EventPhotoTests`, in `BenchCli/Showing/`, holds it in a whole chat, with a viewer that only keeps what it is
handed, and `WakingEyePhotoTests`, beside it, with an Eye whose state changes under the photo and one in Fault. What
these two share is in `MovementStage` there. `EventPhotoSwitchTests`, in `BenchCli/Listening/`, starts the real program
with the switch on and off, and its camera gives bytes that are no picture, so no window opens on the screen of whoever
runs the tests. The three of them that need a photo run on Windows only, as the program shows photos nowhere else, and
`EventPhotoTests` holds the same on every system with its pretend viewer. It also holds that the Eye's longest answer,
with its strip, and a close-up's too, comes before the chat has stopped waiting.

What those tests share is in `Nagwag.Bench.Testing`, a library beside the tests that holds none itself. In `Eye/` is the
pretend Eye, the device service on its own port with pretend parts that count what reaches them. Its `Calls/` keeps every
tool that was called, whoever called it, and can hold the calls of one tool. `Chat/` has the bench's
own agent, and `Model/` the scripted model it runs on, which keeps every request it is sent. `Warmth/` has the call that
asks how warm the Eye is. `Evals/` has an eval's file, its conversations, its player and its facts, with their words in
`Messages/`. `Photos/` has a viewer that opens nothing and a photo folder that isn't yours. `Pictures/` has the pictures
an eval's conversation can put before the camera: two drawn for it, a sign and one that is too dark, and two of the
pretend camera's own. Its `SentPictures` tells which of them a model was sent, whatever time the strip under it says.
`LeakSearch`, in `Pictures/Leaks/`, finds anything of a photo in a request: its bytes, its address, its folder or its
name.
`Stops/` hears your Ctrl+C for the two programs you start by hand, and keeps the pretend Eye's host
from hearing it too. And `BenchProgram` finds the command line as it was built with the tests, and the folder a person
starts it in. Its `PrepareStart` readies every start of it, with a folder of the test's own for the photos it keeps, so
none lands among yours. Its `Start` looks once more before the program runs, and refuses a start whose photos would go
anywhere but to a temporary folder. `ChatStartTests`, in `Nagwag.Rules.Tests`, holds that no test starts it another way.
The library is one of the service's four friends, and a friend of the bench's command line too.

`Nagwag.Bench.Checks`, the program that asks the real model, uses that library and is a friend of neither, but one of the
watch pack's, whose scenes it writes in `Scenes/`. Its `LiveBench`
makes the agent just as the command line does, but on a pretend Eye. Its `EvalRun` plays one conversation or all of them,
and records each play. Both are in `Evals/`, with what a run holds under `Records/`, and under `Stops/` why a run ends
early. `Replay/` plays a kept run back from its recordings, and `EvalsSettings` holds the settings
the agent and the judge both run on. `Kept/` saves a run's file, finds the newest and reads it back.

In `Judging/`, `LiveJudge` asks the second model, through the framework's own judge from the package `LouisAgent.Evals`.
Under `Trial/` it is tried on answers whose marks are known, and under `Runs/` it marks the first three plays of a
conversation's newest kept run. In `Typed/`, `TypedRun` types 25 lines into the real command line. In
`Looks/`, `LooksTry` has the chat's own model look twice at each photo of a folder outside the repository, and
`LooksTryTests` holds that with a pretend one. The judge and those looks start no Eye, and everything else runs only
on one that `PretendCheck`, in `Pretend/`, lets through. Everything but a replay costs
money, so no test and nothing on GitHub asks a real model. How it works is in
[Nagwag.Bench.Cli](../docs/projects/Nagwag.Bench.Cli.md#the-eval-that-asks-the-real-model).

The fifth is `Nagwag.Storage.Tests`, the durable state storage's. Its `LibCTests` run on Linux only, against the
kernel's own answers, and skip on Windows saying why. They hold that a file sync on `/dev/null` and a folder sync on
`/proc` each throw the kernel's `EINVAL`, errno 22, that .NET's own `Flush(true)` on that same `/dev/null` returns as
if it had synced, which is why the library makes its own syncs, that a folder that isn't there throws `ENOENT`,
errno 2, when it is opened, and that a real file and a real folder sync without a word. Its `LinuxFolderTests`,
Linux-only too, hold the folder's own calls: a named pipe where the folder should be refused at once with
`ENOTDIR`, a symbolic link, a hard link or a named pipe at the temporary name
removed and a new plain file made in its place, what a link points to untouched and the create never waiting on the
pipe, a stray's own modes never carried over, a second writer refused with `EWOULDBLOCK` until the first closes the
folder, a longer stray leaving only the new content, a rename that
replaces and one with no source that fails, `/proc` read as `0x9fa0`, and an ext folder read as journaled. Its
`FolderFileSystemTests` run everywhere and hold the ext4 driver's `journal_task` table: a number, `0` included, is a
journal, and `<none>` or anything else counts as none. Its `ReplaceTests` fail one replace at each stage on the fake,
`FolderPlatform` from `Nagwag.Storage.Testing`, a library beside the tests that holds none itself: each failure names
its stage, only a failed folder sync after the rename is uncertain, and the target is always whole, "old" before the
rename and new after it, with no temporary file left. A failed read of the folder's file system fails at `Write`
and lets the folder go for the next replace. A second writer in a folder the first still holds is refused, and on
Linux one replace runs on the real adapter, and a target with a NUL in it is refused there before anything is
written. Its `TemporaryFileTests` hold that a stray at the temporary name is replaced by the next replace, and that
a target ending in `.saving`, one that isn't a full path, one with no file's name or one with a NUL in it is refused
with an `ArgumentException`; its `FileSystemTests`, that overlay, tmpfs, ramfs and ext with no journal are refused at
`Write` with the target untouched and the folder let go, while journaled ext, xfs and btrfs are allowed. Its
`WallsTests` hold the walls around the fake: a writer is made only on Linux on x86-64 or arm64, nothing of the port
is public, only the fake and the tests see inside, and no build file under `src/` or at the root brings either of
them in or takes one of their names. Run them with `dotnet test tests/Nagwag.Storage.Tests`, on Linux or in a .NET
11 container; GitHub's check runs them on Linux. Its `FolderPlatformTests` hold the fake itself: asked to fail the
n-th call of a kind, it lets the others through and fails that one alone, counting only its own kind. Cut off by a
power cut, it brings back what a rename whose folder sync failed replaced, and keeps a rename whose folder synced.
A second hold while one is in use, before its writer gets there or while it waits, is refused with the first left in
place, and once the held writer has returned the next hold is taken. The tests in its `Closing/` hold the private folder:
closed to all but its own person, closed again when somebody opened it, and refused when it is only a link or when a file
in it lets in others.
Most of those run on Windows only, which GitHub's check doesn't have, so run them on a Windows PC.

The sixth is `Nagwag.Devices.Drivers.Tests`, the drivers'. It holds that a reading is a finite number or not measured,
and that the lights' limits are refused when they don't hold together. It runs the lights' driver on a bench of the
pretend lights, the durable write's fake and a fake clock: how it qualifies against its history, and how its write-ahead
marker makes a start after the lights may have been on a lockout; and how its safety loop and the watchdog over it
assert the inhibit the moment monitoring is lost while the lights may be on, a current no longer measured among the
losses only while they may be on, and while they are dark shown as `bad_readings`, so on is refused, from the first
reading qualification takes; and how an over-current trips them, saved so a restart keeps it counted, and how heat trips
them when they may be its cause and only holds them when the weather is, how it keeps the record of the LEDs' exposure
above their rating, and how a person's recommissioning clears a lockout. It holds the read-back and the switch, each
bounded by its deadline and walked away from when it hangs, the look at the output and when it is refused, and that the
deadlines fit the stale age. The bench's clock moves only once the driver has taken a released read's answer, so a tick
never lands on a deadline the driver hasn't seen answered.

Its `Camera/` tests hold the camera's driver over the pretend camera hardware, on a fake clock: the still that proves the
module at the start, the time a picture is stamped with, how a failed still holds the module down until a trial still
has come back, and a stop that calls off a still and waits for its child to be gone. They hold when a trial is due too:
30 seconds after the camera was last in use, and never while a child that couldn't be ended is still held. A missed
deadline is held as a failure too, unless one is held already. A picture reaches the port with the very request its
caller gave, while the start's check and a trial always ask for the usual one. In `Light/` they hold that a look at the
scene's light takes no still, and fails only once the camera is known to be down. Under
`Camera/Hardware/Rpicam/` they hold the adapter over the still utility on a double of its child, `FakeStillChild`: one
child at a time, bounded in time and size, and a picture judged whole or not. They hold what each picture asks the utility
for, that a search for focus has a time of its own, that a distance past the lens's reach starts nothing, nor does a
framing, a light or a finish past its limit, of which the camera's heat hears nothing either, and that
the next usual picture is asked for as always, however one with its own focus ended. In `Endings/` they hold that a photo
that is called off runs on to its end: its program is killed only when its own time is over, and one that hangs, ends
badly or won't go is still told as that failure. They hold the same of a photo that nobody could read: its program ends
by itself or at its own time, never at once. A photo that fails there hands over how warm the camera had said it was, and
`StillBytesTests`, in `Output/`, holds that what came before the time ran out isn't lost. And no setting gives a photo
less than 4 seconds beyond its settle or its search. In `Running/` they hold the look at other camera programs that comes
before each photo: beside one nothing is started, the first photo waits up to five seconds for it to end, and a look that
fails counts as "can't tell". In `Output/`, `StillMetadataTests`
holds what the camera says after a picture: when it was taken, where its lens was, what came of its focus and its score. It
reads two real texts from the Eye, kept in `Output/Measured/`, and no line that is bad, doubled or cut off ever gives a
wrong value. `StillFramingTests` holds which part of the view a picture says it shows, its real pixels, its size, its
exposure and its gain, each not known when it can't be read. `StillTemperatureTests` holds the same of how
warm the camera was, and that a number no such chip can have is not known.

In `Children/` they hold how a camera program is ended. A child whose kill or whose wait throws is kept until it is seen
gone, and one left after the reaper was let go is let go at once. A program that can be asked to end is asked once,
killed only after 3 seconds, and given up on after 2 more. While nobody can tell whether a kept one has gone, the
camera's health and its stop still answer.

In `Feed/` they hold the camera's video program, over a double. Its stream is cut into the same pictures whatever pieces
it comes in, and one that is torn, too big, junk or without its text ends the camera with the right cause, as does one
whose moment came before. The port asks a program to end before it kills it, never starts a second one beside it, tries
once more on a board with no memory, and leaves none running when it is let go. In `Camera/Feed/Settling/` nobody gets a
picture before the light has settled, or before 2 seconds, and then each unsettled one says so.

A camera held open has two contracts in `Nagwag.Devices.Contract.Testing`, `CameraOpeningContract` and
`HoldEndingContract`, and both run on the pretend camera and on the real driver, whose rig is `OpeningDriverRig`, in
`Camera/Opening/`. `HeldTooWarmTests` and `HeldDriverTests` beside it hold what only the driver can show: that the heat
ends a hold whatever its owner says, that there is one program whoever asks, and what comes of one that won't go.
`LateTimerTests` holds that a late timer gives a hold no more time.

The device service's `FastPhotos/` puts such a camera to work, on the pretend one. `FastPhotosTests` asks for a watch over
MCP, through `CameraScenario.WithFastPhotos`, and the tests beside it take one part each, through `WatchedRig`.

In `Camera/Feed/` they hold the camera that is kept open, over the pretend feed, with the camera's own driver on top of it
in `FeedBench`. There is one program and one reader however many ask, and each caller gets the first picture taken after its
call. Asking for a picture never opens the camera, a proof closes it again unless somebody keeps it open, and an opening
that comes while it closes waits for the old program to go. `Ending/` holds what is left when it breaks, dies, won't go, is
closed on purpose or is stopped. `Failing/` holds the limits, 2 s of quiet, 7 s for an opening's first picture and 4 s for
anyone who waits for one, and that the driver knows of a loss nobody asked after, notes it once, and stays down until a
trial mends it. `Resting/` holds the camera at rest, where a picture
is one single still over the pretend stills. One that finds the camera taken hears at once that it is busy, and an opening
waits for the still and goes first. `Warmth/` holds what heat does to it: it is closed when it is too warm or nobody can
tell how warm it is, nothing starts beside its program, whoever waited hears why, and it goes on in single stills or stops.
`Closing/` holds a camera that can't be closed: nothing is taken until it was seen off and a trial came back.
`DrivenCamera`, in `Bench/`, says which camera `FeedBench` drives, one that can stay open or one of single stills as the
Eye's is, so what holds for both is run on both. `Checking/` holds the check an open camera makes of itself once a second,
from the start of its opening. A stuck heat watch closes it, pictures without a number and no pictures at all have each
their own reason, and whoever waits as the Pi gets too hot hears so within a second. Its `CheckedCamera` moves the
clock a tenth of a second at a time, and never past an unread picture.

`Camera/Pace/` runs on the same bench, and holds that a slowed camera takes one photo in ten seconds, whoever asks. Its
`SlowedPhotos` has the camera that is too warm, and the refusal with its seconds left that the tests in `Warmth/` and
`Closing/` look for too. The pace itself is held on a camera of single stills as well. `WarmthOfALostPhotoTests` holds that
a photo nobody gets, because its caller left or because it failed, still stops a camera that said 50.

`Camera/Cooling/` runs on that bench too, and holds how a camera that got too hot stops and comes back.
`StoppedForHeatTests` has the stop and its ten minutes of rest, `CoolingPhotoTests` the one photo that may end it, and
`HotStartTests` a camera that was too hot at its start, or whose first photo failed. These three run on both kinds of
camera. `HeatInTheMiddleTests` runs on one of single stills, and there the heat changes while a photo or a trial is under
way. `ReasonsAtOnceTests` puts two troubles at it at once and reads which one its health names. `StoppedCamera` stops the
camera, takes a look at its power every 10 seconds, and asks each second whether a trial is due, as the device does.
`Unread/` holds the other stop, when neither the Pi nor the camera can be read: `BothLostStopTests` how long it lasts, and
`AfterBothLostTests` how the camera goes on. `StopNobodySeesTheEndOfTests` holds that a start too hot, with the camera's
switch unread, is refused with both reasons, as its health says. `Hours/` runs the same rig for hours of its clock, in a
second or so: `HeatCirclesTests` warms and cools it fifteen times, and `StoppedForHoursTests` leaves the Pi a degree too
warm all night.

These tests move their clock half a second at a time and wait for each picture to be read, with `RunOnAsync`. A clock that
jumps past 2 s before the reader has caught up makes a camera that still sends look quiet, and it is then lost. A race can't
say which picture its callers wait for, so it uses `SendPicturesUntilAsync`, which moves the clock only while an open camera
waits for its next picture, however slow the machine. `Bench/` holds that. When a test here goes red over a failed capture,
its words say the cause, such as `TimedOut`, which `CauseInTheWords` sees to for the whole project.

`FeedRaceTests` makes two threads meet 200 times over, one of them a little later each round where it would otherwise always
lose or always win, and `Resting/` has one such race of its own. Many of these wait on real time, for a picture or for
something that must not happen, so the folder takes about 26 seconds. `CalledOffCaptureTests`, in `Camera/Hardware/`, asks
one thing of all that fill the camera's port, the pretend stills, the real adapter and this camera: a call that is called off
ends once its program is gone, and a failure is told whoever left. The first two then give a whole still all the same, for
the heat it tells of, and this camera, which has told its own, gives none.

In `Camera/Heat/` they hold what a warm camera goes by. `HeatLimitsTests` has the six limits as digits and the ten
minutes a stopped camera rests. `HeatRuleTests` holds the rule over them: which of the two chips counts, from which number, and that a missing or impossible number is never cool.
`HeatRuleReturnTests`, `HeatRuleRestTests` and `HeatRuleLostReadingTests` hold it over time: the 2 minutes back
from too warm, a camera at rest, and a reading that is lost, or both. The time is only counted, so nothing there waits.
`CameraReadingsTests` holds what the camera says of itself, the temperature of each photo
and whether it has its power. The pretend camera and the two real readers run the same cases, each behind a rig, the real
ones over a played still program and a folder laid out as Linux's. `CameraPowerReaderRaceTests`, in `Power/`, holds that two
who ask for its power at the same moment begin one read between them. `SysfsCameraPowerTests`, in `Hardware/Power/`, holds
what each word there means: only one word is off, and no such chip, or two, is not known.

`Watch/` below it holds the loop that keeps an eye on the heat every 10 seconds.
`HeatWatchTests` holds that a read that hangs for an hour costs only its own answer, and that a stuck watch is told by when
its last round ended. `KeptNumberTests` holds that the Pi's last number lets the camera go on while reads fail, but counts as
no new reading. `HeatWatchStopTests` holds its second start, its stop and a start after that. `FirstRoundTests` holds the
wait for its first round: it ends with that round's end and not with its beginning, after 2 seconds at the latest, and at
once when it is called off. `WatchBench` is their rig.
A cool camera counts as cool only while rounds of that watch end, so a rig that tells the heat of the Pi with no watch
there, as `SteadyPi` does, tells it of a round's end as well. Its driver then gets a `QuietWatch`, from `Camera/Fakes/`:
the real watch, stuck in a round until the driver ends it. It has said that its first round is over, so a start waits for
nothing, and after that it says nothing of its own.

`Camera/Watching/` holds the driver with a watch that really goes round, and no service, on the rig `WatchedCamera`.
`WatchedByItsDriverTests` takes the Pi to 75 while nobody asks, while a picture hangs and while a single still does, and
the camera is closed or stopped in that round. `LogThatGoesWrongTests` does it with a log that hangs or throws, and holds
that a round that breaks is told once. `ProofBeforeItsNoteTests` hangs that log too, just as the camera has proved
itself: the proof stands, and a stop waits for the log for a second at most. `HeldLogTests`, in `Camera/Notes/`, hangs
it for good: a Pi that turns too hot later still stops the camera, and photos, health checks and trials are answered.
`WatchAtTheStopTests` holds that the watch ends last, however a stop ends, and `WatchAtTheStartTests` that a watch that
can't start means no photo at all, that a start waits for the first round, that one given up on meanwhile takes no photo
before that round has ended, and that one called off before it began is back by a trial.
`BrokenCameraTests`, in `Broken/` below it, goes without that rig: it stands on `FeedBench` and moves the
clock with `StoppedCamera`. It holds that a camera broken at the start is tried for as long as it is broken, that each
cause is told once, and that the tries come less often when the Pi can't be read either.

In `Sharing/` below it many tell of the camera's heat and ask about it at once. `HeatAskedByManyTests` holds that each has its
turn whole, and that a look at the camera's power from before a photo says nothing of it after. `ProgramsEndTheRestTests`
holds that each of the six ways to start the camera ends its rest first, and `ProgramsEndHeardTests` that each program's end
is heard once, however it came.

In `Telling/` below it they hold what a person is told of that heat, on the rig `ToldWarmth`. `CameraWithoutANumberTests`
and `PiWithoutANumberTests` hold how long a number stands, and why there is none after that: a camera that may be on is
never said to rest. `LastStopTests` holds when the last stop began and ended, and `OneMomentTests` that all of it is of
one moment, by reading it over and over while the Pi gets too hot.

Its `Presence/` tests hold the presence sensor's driver over the pretend lines and the pretend radar. Each line and the
radar's frames are read into their own half of the answer, and a part that turns faulty is thrown once, at the next read.
A movement the heat sensor's line shows for only a moment is still said for 2 seconds, and only the answer is held so,
never what the line's health is judged by. In `Hanging/` one line hangs, from the start or in the middle of a run, while
somebody walks past the other sensor, which still notices them. Those run on the computer's own clock with short limits,
since a test's clock runs every loop on the one thread that moves it, and the hung line would hold the other too.
Under them they hold what the driver is made of: when a heat sensor's line that sticks high is a fault, when the radar's
frames say it isn't well, how a lost link is opened again, and which broken frames are refused. The board's real pins are
tested in `Gpio/`, on the GPIO library's own controller over `FakeGpioDriver`, a fake of the pins, so nothing there needs a
board. These are the sensors' lines and the two wires of the motors' switch: a pin is given once, a read that hangs delays
no tap, a tap is never shorter than the switch needs, and none is made on a pin SPI may hold. The taps are timed on the
machine's own clock, since no test clock is that fine. The real serial port is in `Presence/Hardware/Serial/`,
where only a machine with no radar is
tested. `Faults/` holds the count of faults inside a window, which the heat sensor and the head's stalls share, and
`Clocks/` three test clocks: one whose time of day can jump, one that breaks when a test says so, and one that keeps whoever
asks it the time.

Its `Motors/` and `Adc/` tests hold what the head's driver stands on: that the head's limits and each axis's calibration
hold together or are refused, which volts mean an angle, and that a voltage read always ends in time, with no second one
started beside one that hangs. They also hold the parts of that driver that only think: when the head is steady and where,
at which reading a motor may be held, which reason against a turn comes first and when a lost position is said beside it,
when the motors' supply is ok, which faults it holds at once and in what order, and what any two pulses say together:
both off, both known, or either one driving.

`HeadDriverTests` runs the driver itself over two pretend motors: both let go at the start and at the stop, whatever hangs
or fails. `HeadPositionTests` holds that the driver knows where the head stands only from steady readings, and that while it
doesn't both motors are stopped and every aim is refused. `HeadTurnTests` holds how a turn begins, lands or is
stopped, and `HeadHoldTests` that one given up on, or out of time, is held only at a reading that can be true.
`HeadTrimTests` holds that a motor just beside its aim is trimmed onto it, twice at most and never far,
`HeadStallTests` that one that stands too far from its pulse for half a second is let go while the other holds,
`HeadFalseStallTests` what only looks like that and is never counted, `HeadCancelledPushTests` that a caller who gives up
doesn't wipe out how long a motor has pushed, `HeadLockoutTests` that three such stalls lock the head out until a new
driver starts, and in which cases no motor is held. `HeadTurnLookTests` holds that a turn hears its caller once in a pass
and never ends by the reading of a head just lost, and `HeadLoopTests` that the rig all of these share lets passes go by one
at a time, each only once the one before has ended and no probe's late read is on its way back, with one move of its clock
after another, and lets none go by once a turn has ended and before its caller has heard, even with the next turn in hand.
Two moves of that clock don't wait for rest: `MoveTheClock`, for a test that holds the loop itself, and
`PassWithAReadHungAsync`, which moves on in 10 ms steps, since only the deadline of the read that hangs can end that pass.

The notes have tests of their own. `HeadNotesTests` holds that every turn leaves one note of how it ended, whatever the
journal does with it, and `HeadStartNotesTests` the same of the head's start, with a code of its own for each way the
switch in the motors' supply can fail its check. Both hold that a fault such a note leaves out is noted after it,
even while the stop it led to hangs. `HeadHoldNotesTests` holds that a fault found while the head only holds
is noted once, with its motor and its time, and before the stop it leads to, and `HeadNotesQueueTests` that a journal that
is too slow loses the newest notes and holds up nobody. The head's, the camera's and the sensors' notes share one queue.
`NoteQueueTests`, in `Notes/`, holds that a note handed over just as its writer leaves is written, and that a writer
that can't start costs nobody anything and is tried again with the next note.

Then comes that switch. `SupplyCheckTests` holds that no motor gets a pulse, and no angle counts, before it has closed,
opened and closed again, that one false look never passes for the opening, and that a start always ends.
`SupplyProofTests` holds that a pause right after a look that saw the power never makes a good switch look stuck.
`SupplyLossTests` holds that power that goes while the head runs lets go of both motors at once, that nothing turns when it
comes back, and that a switch that no longer closes or opens in its time is a fault that stays. `HeartbeatTests` holds
that each whole pass makes one edge for the switch, after all it tells the motors, also while the journal hangs, that none
comes while an angle's read hangs or a motor couldn't be stopped, and that an edge that fails takes the head down.
`HeadPauseTests` holds that a program that stood still stops
both motors before its next edge, that a call on the switch's wires that hangs leaves them to the switch and holds up
neither a caller nor the head's stop, and that a time of day put right disturbs nothing.

Under `Motors/Temperature/`, `TemperatureReaderTests` holds that both motors' probes are read once a period, that no read
starts beside one that hangs, that a motor nobody has just read is never called cool, and that a motor's warmth counts
before the other probe has answered. `WarmthPairTests` holds that, of what stands against the two motors, one that is too
warm comes before a probe that can't be read. `HeadWarmStartTests` holds that the head begins no turn until both motors
are cool, that a start keeps the reason it was decided with but is never ready for a bad head, and that a probe that hangs
holds up neither a turn nor the loop. `HeadHeatStopTests` holds that a motor that has a pulse is let go once it is too
warm or its probe can't be read, while the other holds the head, and starts again only for a new aim.

Under `Adc/I2c/` they hold the angle chip over `FakeI2cDevice`: the maker's bytes, one conversion at a time, and a failure
for whatever it can't answer. Under `Motors/Hardware/Pwm/` they hold a motor's pulse over fakes of the library's channel
and the kernel's switch: no pulse before one is asked for, no stop believed before it is read back, and a letting go that
never waits long for the kernel. Under `Motors/Hardware/OneWire/` they hold a real probe's reader over files each test writes:
a good one is its temperature, each bad one is refused with its own reason, and nothing is ever thrown for a probe that can't
be read. Those files are assumed from the kernel's source, since no real probe has been read. Under `Board/` they hold what
the kernel's own list says of the board: which pins SPI holds, with none called free when that can't be read, and whether
this board is the one a mark names. Its samples are assumed in the same way, and its serial numbers are made up. Under
`Board/Heat/` they hold how warm the Pi's chip is, the same cases over the pretend thermometer and over the kernel's file in
a temporary folder: a number only when such a chip can have it and it is no older than 32 seconds, one read for all who ask,
and nobody kept longer than 2 seconds by a read that hangs. Its files are assumed as well. What these
tests, the camera's and the presence sensor's hold, file by file, is in
[the drivers' doc](../docs/projects/Nagwag.Devices.Drivers.md#tests). Run them with
`dotnet test tests/Nagwag.Devices.Drivers.Tests`.

The seventh is `Nagwag.Devices.Drivers.IntegrationTests`, which runs the camera's adapter against a real child process,
so its class carries the `Integration` category too. The child is `Nagwag.Devices.Drivers.ScriptedRpicamStill`, which
plays the utility's scenarios: a still, one with its metadata after it, a failing exit, a camera another process holds,
no output, junk, too much, a hang, a flood of errors, a still it writes only when the test says so and an end when it is
asked for one. They hold what a double can't show: that a still bigger than a pipe comes back whole, that a flood of
errors never stalls it, that a child past its time or its cap is killed and really gone, and that one that is called off
finishes by itself. A program that is asked to end gets the very words and ends by itself, and one that ignores them is
killed. A camera that is kept open runs over the stand-in too, which then sends picture after picture until it is asked
to end, or never listens. They also hold that the look before a photo finds a camera program that really runs, and on
Linux alone that the child has a session of its own, which keeps a terminal's Ctrl+C from it. And they hold that a test
ends only a stand-in it started itself, told by its number, its name and its start. Only the camera's bench cases, told
further down, would run the real utility, and they are Ignored everywhere but on a bench run. Run them all with `dotnet
test tests/Nagwag.Devices.Drivers.IntegrationTests`.

This project is also a program of its own, with NUnit's runner inside it, so its built tests can run without
`dotnet test`. Build it, then start `Nagwag.Devices.Drivers.IntegrationTests` from its `bin/Debug/net11.0` folder:
`--list-tests` lists what it holds, and `--filter "Category=Integration"` runs the tests of one category. A filter that
matches nothing ends with exit code 8, where `dotnet test` says so and still ends with 0. Its project file asks for the
runner with `EnableNUnitRunner`, which `BuildFileAllowListTests` allows only in an integration test project under
`tests/`. `dotnet test` runs this project the same way it runs every other. That program is the bench runner, and
[Run the bench runner on the Pi](../hardware/eye/guides/run-the-bench-runner.md) says how to start it there.

Started like that, the test platform inside it would tell Microsoft how it is used. `UsageReports` switches that off as
the program loads, so nobody has to remember it. `UsageReportsTests` starts the built program with the switch unset and
reads in the platform's own log that the program set it.

`Bench/` holds the gate for tests that drive a real part on the Pi. **It opens only on the bench's own marked board, so on
your laptop and in CI every such test is Ignored.** It hasn't been tried on the Pi yet. `BenchGate` asks three things
before it lets one through: `NAGWAG_BENCH_RUN` is exactly `eye`, the mark in `Composition__BenchBoard` names the board it
runs on, and the part is one that an exception of
[decision record 0004](../docs/adr/0004-a-devices-limits-live-in-the-device.md) covers, which today are the camera and
the two presence sensors. It asks all of that again each time and keeps no answer.

The mark is the board's own serial number, and it is private. `MarkedBoard`, in `Bench/BoardMark/`, hands it to the
drivers' `BenchBoard`, which reads the number the board gives and compares the two. The gate gets a yes or a no back and
never a number. A blank mark, a number that can't be read and a machine that gives none are all a no.
`MarkedBoardTests` holds that over a pretend board with made-up numbers.

A shut gate gives its reason by the variable's name, never the mark itself. `BenchGateTests` tries it over a
pretend environment and a pretend board that says yes, and holds that a test it shuts out is Ignored before anything of
the part is built. The gate also answers a smaller question, `IsBenchRun`: did a person start a bench run, on the marked
board? That asks the first two things and says nothing of any part, so it is only for what drives none.

Each part on the gate's list is written out as an `AllowedPart`: the part, the exception that covers it, and its proofs.
A proof, `BenchProof`, names the folder of a bench run and one case in it. The camera and the two sensors carry none,
since their exceptions ask for none. The fifth exception, for the ReSpeaker HAT's parts, asks for proof before a part may
join, and no part of the HAT is on the list yet. `BenchGateProofTests`, in `Nagwag.Rules.Tests`, reads the list and
fails on an entry without its proof, or under an exception that isn't its own.

What a bench run reads goes into one file, `measurements.csv`, in the folder that `NAGWAG_BENCH_OUT` names.
`BenchMeasurements`, in `Bench/Measurements/`, writes it, and no part's own reading goes into it yet. The run has one
writer, `BenchMeasurements.ForTheRun`, and it writes one row at a time, so two that come at the same moment never mix.
The first row makes the file, with the header above it. If a `measurements.csv` is already there, every row of the run
is refused, since one folder holds one run. So give each run a folder of its own, and make it before you start: a folder
that isn't named or isn't there fails the row too, and nothing is written anywhere else.

A write that fails, on a full disk for one, may leave half a row in the file. So its caller gets the error, and the file
takes no more rows from this run, or the next one would be glued onto that half and could pass for a whole row. The
refusal names the file, and you start the run again in a new folder. That leaves a torn row as the last thing in its
file, where `BenchEvidenceTests` finds it: a committed `measurements.csv` must end its last line, and each row must have
the header's nine cells.

A row is a `MeasurementRow`. Its time is written in UTC with a `Z`, and its numbers with a point, whatever language the
machine speaks. What wasn't read stays empty and never becomes a 0. The row is told what to expect by whoever owns that
limit, and works out the deviation itself, as what was read minus what was expected. A name with a comma or a line break
in it is refused, since it would split the row. `BenchMeasurementsTests` holds all of this in a temporary folder. The
header has to be the very line the rules on a run's evidence ask for, which `BenchEvidenceTests`, in
`Nagwag.Rules.Tests`, holds.

On a bench run the Pi's own heat and memory go into that file too, from before the first test until after the last, all
under the case id `pi-vitals`. `BenchRun`, at the root of the integration tests, starts that and stops it. It asks the
gate's `IsBenchRun` first, so on any other machine it reads nothing and writes nothing. The first reading is taken before
any test runs. If its rows can't be written, the start throws, NUnit fails every test of the run, and the program exits
with 2.

`PiVitalsSampler`, in `Bench/Vitals/`, reads the processor's temperature every five seconds, on a clock that a change of
the time of day can't move. Its minutes count from 0 at the first reading, and the row's `repeat` cell holds that
number. A minute starts two and a half seconds before its first reading is due, so a reading that comes a touch early,
or late after a missed one, counts in the minute it was due in. A whole minute calls for 12 readings. Only after a long
stall may one say 11 or 13, and then too no reading is called missed that wasn't.

Each minute gets two rows: `cpu-thermal`, the warmest it got, in thousandths of a degree Celsius, and
`cpu-thermal readings`, with how many readings the minute called for as *expected* and how many gave a temperature as
*observed*. So a minute nobody measured shows as one, with an empty temperature and 12 readings short. A reading more
than two and a half seconds past its time is missed. Missed readings count against the minute they were due in, and the
next reading writes how many there were in a row of its own, `cpu-thermal gap`.

Once a minute it writes the memory as well: `MemAvailable` and `SwapFree` in kB, and what `pswpout` and `oom_kill`, the
kernel's counts of pages swapped out and of programs killed for want of memory, grew by since they were last read.
Beside them stand `memory pressure some` and `memory pressure full`, in microseconds: how long at least one task waited
for memory in that time, and how long every task with work to do waited at once. They come from `/proc/pressure/memory`,
which the Pi's kernel is built to leave out unless it is started with `psi=1`. Without it both stay empty, so an empty
cell says that nobody measured, not that nothing waited. The first reading has nothing to compare with, so all four are
empty there.

Then come `VmRSS`, `VmHWM`, `RssAnon` and `RssFile` of the test program, of the device service and of the camera's still
utility, each with the program's name in front, and only for one that runs at that moment. The memory is read once a
minute and a still takes far less, so most stills never show, and **a row that isn't there proves nothing**. The
kernel's short name for a program stops at 15 characters, which several of ours share, so `PiVitalsReader` goes by the
file the program runs.

The stop writes the last minute's heat, with only the readings it had time for. Then it reads all the memory once more,
under the minute it stops in and with its own time, so that minute can have two sets of memory rows. A row that says how
much something grew always covers the time since it was last read, never a set minute.

The very last row is `vitals ended`, with the temperature readings the whole run called for as *expected* and those it
got as *observed*. What can't be read is left empty, but a row that can't be written ends the sampler, and then that
last row is never written. The run's end throws the error too, but NUnit only prints `TearDown failed`, still says
`Passed!` and exits with 0. So **look at the file's last line after a run**: if it doesn't say `vitals ended`, the
vitals stopped early. `BenchEvidenceTests` looks too, in every run's folder under `hardware/`: it names a
`measurements.csv` that has any `pi-vitals` row and another last row than `vitals ended`, and one whose `vitals ended`
says that no heat was read at all. A run that missed only some readings passes. A file with no such row owes nothing.
The rule keeps its own copy of both names, and a test reads the sampler's code to hold them equal.

The tests of all this need no Pi: they run over a pretend tree of the kernel's files, with a clock they move themselves.
All but one run on Windows too. `AWatchedProcess_IsFoundByItsExe_NeverByItsComm` makes a symbolic link, so it runs only
on Linux.

Before a test may drive a real part, somebody has to make sure that nothing else is using it. A device on the Pi is a
file, called a node, such as `/dev/gpiomem` for the pins, and the pins turn nobody away, so a second program on them
would go unnoticed. `Bench/Ownership/` finds that out for the case that asks, which is told further down.
`DeviceNodeReader` is given the nodes a test will open and looks through the files the kernel keeps on every process,
under `/proc`. A process holds a node when it has the node's file open, or has it mapped into its memory. It looks for
both, since a program on the pins may show only the second. The serial port also goes by a second name, a link, so the
reader first follows a link to its end, as the kernel only tells a file's own name. When a node was taken away while a
process had it, say because a USB plug was pulled, the kernel writes ` (deleted)` behind its name, and that process still
counts as its holder. A node that isn't there is held by nobody, and whoever opens it finds it missing. One thing can't be
seen: once the link itself is gone, nothing tells where it led, so nobody is found holding the file behind it.

What it finds is a `NodeHolders`, and `NodeHolderCheck` says what that means at three moments. Before a test, `Judge` says
it may go on only when no other process holds a node. While the test runs, `JudgeDuring` says the same, but lets a process
the runner started hold one, since that is the test's own. After the test, `JudgeLeftBehind` counts the runner too: a node
that the runner, or a process it started, still holds was left behind. A process is the runner's when its parents lead back
to the runner within 32 steps, since the name a process goes by doesn't tell whose it is. The answer, a `HolderVerdict`,
names each holder by its pid, its short name and the program it runs, as far as they can be read.

**What can't be read is never taken for a free node.** If the processes can't be listed, or one that acts as the runner's
own user won't say what it holds, the answer is the same as for a holder, and says what couldn't be read. A process has
four users, and the one that counts here is its effective user, the one it acts as. A process whose user can't be told
counts as the runner's, and so does the runner itself when it can't be found. A node whose link can't be followed, because
it leads round in a circle or through a folder the runner may not enter, is named as well.

Four things that went unread stop nothing. A process that ended while it was being read holds nothing any more. Neither
does one that is dead and only waits for its parent's notice. It still stands in the list, so the reader looks at its
status again, and takes it for dead only when no other thread of it lives. The processes of other users, root's among
them, can never all be read by the runner, so they are only counted. And a login over SSH leaves three processes that act
as the person who logged in and yet are expected to refuse, `(sd-pam)`, `sshd-session` and `systemd`. The check lets those
pass by their exact names. That three is read from the source of those programs, and hasn't been seen on the Pi yet.
Another process can borrow such a name, so a person looks at everything with `sudo lsof`. A hold that was seen always
counts, whoever's it is.

`DeviceNodeReaderTests` plays all of this on a pretend `/proc`, and `NodeHolderCheckTests` holds the answers. The pretend
one is `PlantedProcesses`, in `Bench/Fakes/`, a few of the kernel's files in a temporary folder. Five of the
reader's tests run only on Linux: `AnOpenNode_IsHeld_WithNothingMapped`, `ANodeIsMatchedByItsFinalTarget`,
`ANodeWhoseLinkCantBeFollowed_IsNamed` and `AHoldersProgram_IsNamedWhereItCanBeRead` make a symbolic link, and
`AProcessWhoseOpenFilesAreRefused_IsNamed` takes a folder's permissions away.

A real driver can also hang, and a test that waits for it would then hang the whole run. So each call to one gets a
deadline, and `Bench/Bounds/` holds what keeps it. `BenchBound` makes a call on another thread and lets the caller go at
the deadline, whatever the driver is doing. The caller then gets a `TimeoutException` that names the call and its
deadline, and the driver is told to end. A caller that gives up earlier tells the driver so, but still waits for the
driver's own answer, the deadline at the latest. A stop is waited for in the same way, under a deadline of its own. A
deadline of zero, a negative one, one that never comes, or one longer than a timer can wait, almost 50 days, is refused
before the driver is called. That rule is a member of its own, `RefuseUnlessADeadline`, so it can be asked before there
is any call to make.

A driver that is told to end at its deadline may answer or fail in that same moment. Then the caller always reads that
the call was too late, since the deadline is settled before the driver hears of it. Anything the driver says in time
comes through as it said it, a timeout of its own too.

Letting the caller go doesn't end the call. The driver may still be busy with the part, so a bound's `HasCallsRunning`
says yes until every call made through it has really ended. A rig's own `HasCallsRunning` speaks only of the calls a
check made. Its qualification, its stop and the check itself are counted by the bound they were made through.

Once a part couldn't be left stopped and free, no later test of the run may drive it. `SpentParts` remembers that, with
the first reason and the case it happened in. The four reasons, in `SpentReason`, are a stop that missed its deadline, a
stop that failed, a call that still ran after the stop, and a node that the runner or a process it started still held, or
may still hold when that couldn't be read.

What a test drives is an `IBenchRig`: one real part, set up for one case. Its type says which part that is, which nodes it
will open, and how long three things may take: proving the hardware, one whole check, and stopping. So all of that is
known before any rig is built. The time for a whole check, `WholeCheckDeadline`, is longer than all the waits of the rig's
longest check together. What it is longer by is `IBenchRig.Room`, five seconds, and nobody has measured on the Pi yet
whether that is right. `BenchBoundTests` and `SpentPartsTests` hold the rest, with pretend calls and a clock they move
themselves.

A test that drives a part hands its check to `BenchCase`, in `Bench/Cases/`, and that is told a little further down.
Whether a case may start at all is settled first, by `CaseEntry`, in `Bench/Cases/Entry/`, before anything of the part is
built. It can't build a rig itself. It asks four things in this order, and the first one that isn't so ends the case, with
NUnit's own word for it. A shut gate, or a part that isn't on the gate's list, is Ignored. A part spent earlier in the run
is Inconclusive, as in `spent by case-1: StopFailed`, with the case that spent it and one of the four reasons. A rig with
no real deadline for proving its hardware, for a whole check or for stopping is Failed, by the rig's name. Only then does
anybody look at the device, and one that is in use is Inconclusive too, with who has it.

`HolderReads`, in `Bench/Cases/`, does that looking, before the case, while it runs and after it has stopped, each with
the judge of that moment. The rig is asked for its nodes at the first look, once the gate is open, and the same nodes are
looked for all through the case. A rig that names none fails its case there, since its part would always seem free.

A process that is just ending can't be read for an instant. So when something unread is all that stands in the way, it
waits 200 milliseconds and reads everything once more. That second look counts whatever it finds, and there is never a
third. When somebody was seen to hold a node, the processes couldn't be listed or a node couldn't be
followed, the first look counts at once, since a second one could only lose sight of it. How long a process really needs
hasn't been measured on the Pi yet.

A whole reading gets eight seconds, from naming the nodes to the end of a second look, and nobody has measured on the Pi
whether that is right either. One that takes longer is given up, and its case is Failed, as in `the reading during the
case hadn't ended at its deadline of 00:00:08`. A reading that fails by itself is told in its own words instead.

Whatever a given-up reading still finds is kept nowhere, and it never counts as a call to the driver. It keeps a thread
for as long as it hangs. .NET doesn't wait for such a thread when the program ends, but Linux does when the kernel
itself holds the thread in a wait that no kill can end.

Each reading is kept: when it was taken, all that was found, what it means, and whether it took a second look. A case that
was ended by the first reading still has it, so it is written down too. Its words for a person only say `the device was
held` when somebody was seen to hold it. Otherwise they say `it couldn't be told whether the device was held`, and what
couldn't be read. `CaseEntryTests` and `HolderReadsTests` hold all this on the pretend `/proc`, with a clock they move
themselves.

`BenchCase` is what puts all of this together, and a test calls it once, as `BenchCase.ForTheRun.RunAsync`, with the rig
it wants and its check. Only one case runs at a time in the whole run, and a case asks nothing until its turn comes, so
it always knows what the one before it left behind. Then it asks `CaseEntry`, builds the rig, has it prove its hardware
under the rig's own deadline, and only then runs the check, under a deadline too. While the rig still has the part it
reads who else does. It stops the rig under a third deadline, looks for a call that still runs, and reads who holds the
part now. A call that is just ending gets the same 200 milliseconds and one second look.

From the moment a rig is built, nothing that goes wrong skips the stop or what comes after it: not a rig that fails to
prove its hardware, a check or a reading that fails or hangs, or a run that is given up. A rig that broke while
it was being built can't be stopped by anybody, so there the readings go on without one, and what it left open is found.

A check is given a token, and is told through it when its time is up or the run is given up. One that hangs is Failed at
its deadline, and the rig is stopped all the same. If it then still runs after the second look, the part is spent. It may
fail much later, but the test after it never hears of that. Two things still have no deadline: building the rig, and
asking it for its late calls.

What a case comes to is what NUnit says of the test. A failed check stays Failed with its own words, whatever else went
wrong, and so does a failed assert that somebody caught. A rig that couldn't be built or couldn't prove its hardware is
Failed too. A bad stop, a call that still runs, or a node the runner or its own child still holds makes any case Failed and
spends the part, before the next case gets its turn. For the camera a bad stop also says that a child the driver couldn't
reap may still hold it. Somebody else on the part during or after the case, or another's process that couldn't be read,
makes a case that didn't fail Inconclusive and spends nothing. When more than one thing went wrong, all of it is said.
`BenchCase` does this by what it throws, so a test does nothing after it.

After the stop there is one thing more that spends the part: when nobody can tell what the runner itself still holds. That
is so when the processes couldn't be listed, a node couldn't be followed, the runner's own process couldn't be read, or
that last reading failed or was given up. The next case's first look leaves the runner's own holds out, so it would
never find one that was missed here.

Each reading is written down, whatever became of the case. The test's own output says when it was taken, what it meant and
which processes were found. `measurements.csv` gets five counts for each reading, with the moment behind each count's
name, as in `held by others before`: what the runner and its children held, what others held, the processes of our own
user and of other users that couldn't be read, and the nodes that couldn't be followed. When the processes couldn't be
listed, all five are empty.

Every check that was started also leaves one row there, named `check`, however it ended. It says how many milliseconds the
case waited for the check, beside how many it might take, and the row's time is when that wait ended. It is measured on a
clock that a change of the time of day can't move. A check that ran into its deadline shows how long the case waited, not
how long the check needs. One that never began, since the rig couldn't prove its hardware, has no row.

A case goes by its test's full name, in these rows and in what spent a part. The file takes no comma in a name, so each
becomes a semicolon, as in `TheRadar_Counts(1;2)`. A row that can't be written fails the case.

`BenchCaseTests` and `BenchCaseStopTests` hold this with no Pi, over what stands beside `PlantedProcesses` in
`Bench/Fakes/`. `PretendRig` does as a test tells it, `CheckEnding` lists each way a check can end, `WaitedClock` moves on
only once somebody waits on it and can change its time of day alone, and `BenchCaseScene` puts them together and tells
what NUnit makes of the case.

The first real parts with tests like that are the PIR and the radar, in `Presence/Bench/`. They must keep the very
contract their pretend twins keep, `PresenceSensorContract`, and `BenchPresenceSensorContractTests` runs its eight checks
in three scenes that a person sets up in front of the sensors. Each scene is a rig of its own, so its name stands in every
case's name:

| Rig | What a person sets up |
|---|---|
| `BenchEmptyRoomRig` | Nobody is in front of the sensors |
| `BenchSomeoneThereRig` | Someone stands in front of them |
| `BenchUnheardRadarRig` | Someone stands there and the radar's data wire is off, so only its output line speaks |

The presence sensors' fault contract doesn't run on the bench, since nobody can break a real sensor on cue.

No test can see whether the scene is really there, so run one scene at a time, with
`--filter "Category=Bench&FullyQualifiedName~BenchEmptyRoomRig"`. The built program takes no notice of `--filter` when it
only lists its tests, so `--list-tests` always shows them all. To see what a filter picks, start the program with it while
the gate is shut and read the `total:` and `skipped:` at its end: both are the number of tests it picked. The exit code
can't tell you. It is 8 when every picked test is Ignored, as all 34 bench cases are behind a shut gate, and also 8 when a
misspelt filter picks none.

All three are a `BenchPresenceRig`: the real driver on the board's pins and serial port. It takes the two pins, the
port's name and its deadlines from the device service's own settings, so a bench run can't quietly use others. Making
the rig opens nothing. The driver opens the pins and the port when it proves its hardware, and reads both pins once. If
either can't be read, the case is Failed at once and names it, in all three scenes, because the driver itself only marks
such a sensor unhealthy and starts all the same.

Where the radar is to be heard, the rig then looks at its health every 100 milliseconds until it is ok. If it isn't
within five seconds, the case is Failed and names the radar's last reason. Last, the rig writes what the radar and the
PIR each say into the test's output, as `said at the start: …`. It doesn't judge that, since only the person knows who
is in the room.

Everything a check asks of the sensors goes through `BoundedPresenceSensor`, which gives each call its deadline. The
stop first waits for the driver to stop, since its loops still read the pins, and then lets the pins go, also when the
driver couldn't stop. What the driver noted on the way is in the test's own output.

`BenchPresenceRigTests` and `BenchPresencePinsTests` hold all that with no Pi. Their rigs are a `StagedPresenceRig`, the
same rig over pretend lines, with either a driver that does as the test tells it or the real driver and a pretend radar.
The second holds the pin that can't be read and the line about what the sensors say. The first holds the rest, and that
a bench case behind the shut gate builds nothing. One of its tests makes a symbolic link, so it runs only on Linux:
`WhoeverHasTheFileBehindThePort_KeepsTheDriverFromBeingBuilt`.

The camera has its own rig, `BenchCameraRig`, in `Camera/Bench/`. `BenchCameraContractTests` runs thirteen checks on it,
the ten of `CameraContract` and the three of `FixedCameraContract`, for a camera without motors. They are the same ones
the pretend camera passes, and need no scene set up. Two more of the camera's contracts don't run on the bench and are
written down as *Not run*: nobody can make a real module fail on cue, and it has no motors to aim with.

The rig is the real driver over the adapter that starts the board's still program. Its picture size, its quality and its
deadlines are the device service's own settings, and its limits are the driver's own. A picture or a look at the light
gets 10 seconds, an aim 5 and a health check 5. A whole check gets 25, since the contract's longest one waits for two
pictures. Everything a check asks goes through `BoundedCamera`, which gives each call its deadline. As the camera's nodes
the rig names every file in the device folder whose name starts with `media` or `video`, so on a board with no camera the
case is Failed before any rig is built.

Making the rig starts nothing. Proving its hardware takes one still and lets it go. The stop waits for the driver first,
since only the driver ends a still that is under way, and only then lets the hardware go. If a child couldn't be seen
gone, the driver's stop fails, the case is Failed and the camera is spent: no camera case runs after it in that run. A
child that hung but did go when it was killed fails its case too, but the next camera case runs. What the driver noted is
in the test's own output, with what the still program wrote as its errors. A picture never is, and the rig writes none
to a file.

`BenchCameraRigTests` holds that with no Pi and no process. Its `StagedCameraRig` is the same rig with the real driver
and adapter over children that a test scripts: one gives a still, one hangs until it is killed, and one ignores its kill.
It stands beside a pretend Pi and a pretend switch of the camera's power, or its camera would be slowed on any computer
that can't say how warm it is.

The camera that is kept open has a rig of its own, `BenchOpenCameraRig`, in `Camera/Bench/Open/`, over the real video
program. `BenchOpenCameraTests` opens it and holds it, once in the light and once in the dark, for the 10 to 60 minutes
that `NAGWAG_BENCH_HOLD_MINUTES` asks for, and is Ignored when it asks for none. What stands between the program and the
driver counts every picture on its way and changes none. The case writes down how many came, the longest gap, their
sizes, how warm the camera and the Pi got and when, when the light settled, what the runner held, and whether each
program ended by itself or was killed. It keeps no picture unless `NAGWAG_BENCH_KEEP_PICTURES` is `yes`. The driver's
own heat limits close the camera, and the case then ends as Inconclusive. How it is run is in
[the runner's how-to](../hardware/eye/guides/run-the-bench-runner.md#hold-the-camera-open).
`BenchOpenCameraRigTests` tries it on the pretend open camera, `StagedOpenCameraRig`: a hold to its end, a camera that
grows too warm, one that breaks and one that is called off, each closed by the hold itself.

One bench case drives no part. `BenchStripTests`, in `Pictures/Bench/`, puts the device service's strip under every JPEG
in the folder that `NAGWAG_BENCH_PHOTOS` names, and is Ignored when none is named. It asks no gate, so it runs on a PC
too. Each photo's rows, bytes, time and memory go into `measurements.csv`, by the photo's number alone, and the pictures
into `strips/` in the run's folder, which it first closes to everybody but its owner. The time in a strip is made up. It
fails when a photo gets no strip, when the photo's own data isn't the same byte for byte, when the first takes over a
second and a half, or when one adds more than 12 MiB. The memory is measured on Linux only. A photo of the camera's
largest size, 2592 rows, gets no strip on the Eye. Here it is given the usual photo's, to try the joining on it, and
over the time or the memory it reads Inconclusive. The case ends itself after five minutes.

A test that drives a real part carries the `Bench` category beside `Integration`, and only in an integration project.
`IntegrationPlacementTests` holds both. The check on GitHub leaves that category out of this project's step, with
`--filter "Category!=Bench"`.

The eighth is `Nagwag.Bench.Cli.Tests`, the bench's command line's, offline and with no model. It holds who the agent is,
the settings it is committed with, which calls ask you first, that each message you type has one picture read at most,
what becomes of a line you type, the card a chat opens with, and the opening line on how the Eye is. `BenchHostTests`,
in `Starting/`, holds that the error for a damaged settings file names that file and has no key in it, and that a file
that turns wrong once it was read ends nothing, and
`PictureConsentTests` that a picture may go to the AI until a person says no, and `EventPhotoSwitchTests`, in `Switches/`,
that only the word `true` lets a photo open by itself. `SettingsFileTests`, beside it, holds the settings file named at
the start, and `PairFilesTests`, in `Settings/`, the five that ship. `PictureReadingOptionsTests`, in
`Starting/Sections/`, holds each number for having a picture read to its range, and refuses anything else by name, and
holds that the committed numbers for a photo, for the Eye's health and for a photo by itself are the code's own.
`EventPhotosOptionsTests`, beside it, holds each number of a photo by itself to its range, and `ChatLinesOptionsTests`
those of the chat's own lines. In `Telling/`, `ToldLinesTests` and `TypedWordsTests` hold what the chat says by itself
and answers to `quiet` and `listen`: nothing that breaks or hangs costs more than a line, or holds up the end. Their
screen, `PretendScreen`, holds, blocks or breaks when a test says so.
`ChatOpeningTests`, in `Opening/`, holds that the chat then says so before your first question. `VoiceProfilesFileTests`
holds that a settings file listing one of the watch pack's voices twice is refused. The tests in `Photos/` hold which
photos are kept, and which are deleted and when, in a temporary folder. Those in `Photos/Viewing/` hold how Windows is
asked to open one, and what is said when none can be shown. The agent's voice has a golden file here too.
What each file holds is in [Nagwag.Bench.Cli](../docs/projects/Nagwag.Bench.Cli.md#tests). Run them with `dotnet test tests/Nagwag.Bench.Cli.Tests`.

The ninth is `Nagwag.DocDiagrams.Tests`, the picture tool's. Its `DrawnFolderTests` hold which folder the tool draws: the
repository's own `docs/` or the one given with `--docs`, and that one that isn't there is refused. Run them with
`dotnet test tests/Nagwag.DocDiagrams.Tests`.

The tenth is `Nagwag.Packs.Watch.Tests`, the watch pack's, offline. Its `EyeHealthReaderTests` hold that an Eye's health
is read whole, in the contract's own words, or not at all, and that a failed read gives the kind of failure and never its
message. Its `NoticedEventReadTests` hold the same of the newest event, and that a page with no word on it, or one that
contradicts itself, is unread, and its `EyeWarmthReadTests` the same of how warm the Eye is and what that
lets its camera do. Its `HealthReadTests` hold that only a head that isn't fitted means an Eye without
motors, and when two reads may be of the same Eye. In
`Health/Words/`, its `HealthWordsTests` hold what the agent hears of how the Eye is: broken parts first, in words of
ours, with the Eye's own limits for its chip. In `Photos/`, its
`TakenPictureTests` hold that only the one picture that was taken, whole, is a photo, that a refusal by a change of state
is told from any other, that the Eye's words are cut and cleaned, and that a strip is believed only by the picture's own
height, which its `JpegHeadTests` read from good and twisted bytes. Its `EyePhotoTests` hold that a photo's own text
has none of those words, its `PhotoLimitsTests` how large and how slow one may be, and its `EyePhotographerTests` that
with no address the Eye is lost. In `Asking/` there, over a `StagedCamera` that says when it is warm, busy or changing its
state, its `CameraTurnTests` hold how a photo gets its turn at the camera and that the turn always comes back, and its
`AskingAgainTests` when a photo is asked for again and when it gives up, all on a clock the test moves. In
`Describing/`, its `ReadingWordsTests` hold that the person is told a reader
couldn't tell whether anybody is in a photo just when the agent is, for every answer the form has and for one it hasn't.
`EyeConnectionTests`, in `Connection/`, holds that the pack's connection can't be used from outside it. `WatchPackTests`
holds that no tool is made with a model that is missing. In `Noticing/`, on a clock the test moves, its `MovementTests`
hold when a yes of the motion sensor is a movement of its own, its `RadarTests` the same for the radar, and when the two
sensors are one movement and which of them a notice names, and its `SilenceTests` what is told when no reading comes, that
no failure ends the asking, and that a fault of the listening's own is told. In its `Asking/`, `PresenceAnswerTests` holds
what the Eye's answer is read as, and in its `Logging/`, `NoticeLogTests` holds the words of each line of the log and
`LoggedListeningTests` that nothing that blocks its thread holds up the start or the end. In `Movements/`, its
`MovementPhotoTests` hold which movement opens a photo by itself and when the next may, its `PhotoTroubleTests` that
whatever goes wrong costs that one photo alone, and its `EventListeningTests` that another Eye ends the listening too. In
`Holding/` there, `OneEventOnePhotoTests` hold that one event of the Eye brings one photo at most, and `SecondTryTests`
the one more try after a cut-off, `WaitingMovementTests` what is told of a photo that had to wait, and `QuietPhotoTests`
that no photo opens under quiet. In `Hearing/`,
`HeardEventsTests` hold that whoever hears of it all may break and costs nobody else anything. All of them share
`EventPhotosRig`, whose clock says when the next look is waited for. In `Telling/`, `LineDoorTests`, `QuietTests`,
`LastLinesTests` and `HeldTextTests` hold what the one door lets through and when, the last of them while an open question
keeps its text waiting. In its `Sources/`, `NewsSourceTests` hold what a notice or a photo becomes as news, and
`NewsHearerTests` that a program is told each piece in its order and that a fault costs one piece alone.

Those in `Reading/` have pictures read by a model the test plays. `PictureReaderTests` holds what goes out: the pictures
in their order, no tools, and nothing that leads the model to an answer. `ReadingRequestSnapshotTests` holds our own
words in it to a golden file, `ReadingRequestSnapshot.md`, and the note before a picture with a strip to
`ReadingRequestStripSnapshot.md`. `PictureQuestionTests`, in `Asking/`, holds that a question about such a picture has
a note of its own before it, which asks for no copying. `ReadingAnswerTests` holds what counts as an answer, and that
none of the model's words are left in an error. `ReadingSizeTests` holds how large the pictures may be, and
`ReadingTimeTests` how long the model may take.

The rest of them are the voices', on a clock the test moves where time counts. The pack's `PretendVoiceTests` hold that
the pretend voice does what a real one would: a sound as long as its words, slow, failing or called off when a test says
so, a bad sound when it comes to nothing, and a list of what it was asked. Its `VoiceFailureTests` hold the name each of
the eleven reasons for no sound has for the log, and that there are no others. Its `VoiceProfileTests` hold what a
voice's profile works out from the voice's name, its `VoiceProfileOptionsTests` which text is a speaker's number, and its
`ChosenVoicesTests` that the settings' choice becomes one whole voice for each language. Its `VoiceOptionsValidatorTests`
hold that settings that can't work are refused, each by its name and never with what it held. Its `StandInVoiceTests` hold
who speaks when: the chosen voice, then its stand-in, each once and within its time, and nobody after the caller stops.
They read the log through `KeptLog`, which keeps each line with its level. Its `VoiceLimitsTests` hold the times and the
longest sound, and its `SpeechMarkupTests` what Azure is asked to say: the voice, its language and exactly the words.
Its `AzureVoiceTests` hold what Azure is asked and what each of its answers comes to, over a fake, and its `AzureKeyTests`
that the key and the words go to Azure and nowhere else, and that a key with a line break in it is never sent. Its
`PiperVoiceTests` and `PiperReaperTests` hold that Piper gets exactly the words, one sentence at a time, and that none is
left running unseen, over a pretend program. Its `PiperModelFilesTests` and `PiperInstalledTests` hold when a voice is on
this computer, in a folder of their own. Run them with `dotnet test tests/Nagwag.Packs.Watch.Tests`.

`Nagwag.Spotter.RfDetr.Tests` is the small one for the spotter with the model RF-DETR. Its `PinnedFileReaderTests` hold
that a file is taken only when its name, length and SHA-256 are the ones the code names, and its `HeldFilesTests` that
the files that run the model are held only as a whole, with nothing beside them. `RuntimeLibrariesTests` holds their
loading, with a loader that only notes what it is asked. The project also holds the command of `Nagwag.Bench.Checks` that
puts those files out of their wheel, and the one that times whole looks, over a pretend finder and a clock that is moved
by hand, since that program has no test project of its own. For the same reason it holds the one that reads how warm the
real Eye gets, over a pretend Eye's numbers: no line is opened and no Eye is asked. All use small files of their own
in a temporary folder, or an interface with no runtime behind it. No model is read or run, and no library is loaded.
It also holds the numbers in and out of the model, who is one box and who is two, what only asks for a look, and the
spotter itself: the places a look runs, a stop, a failure, forgetting and the letting go, and that a hung one keeps no
other from being made.

`Nagwag.Spotter.RfDetr.IntegrationTests` is where the real library runs the real model: its calls, a spoilt model, the
memory over a thousand runs, which files are loaded, the spotter's contract, how long a look takes, and that it finds the
people on two of the night pictures about where they stand. One more measure
of memory goes on for three thousand runs and takes some minutes: it collects our own garbage first, writes what the
program holds every 250 runs, and fails only if that still grows in the second half. They all carry the `Integration`
category, you run them by hand, and on a computer without the files they skip themselves.

Last is `Nagwag.Rules.Tests`, whose tests read the repository itself. They walk it through `RepositoryFiles`, from the
folder that holds `Nagwag.slnx` down. The walk leaves out `bin` and `obj`, a link, and any folder below the root that
holds a `.git`, since that is another checkout. Which test holds which rule is said beside each rule in `.claude/rules/`.
A few need more telling than a rule has room for.

Two of them keep the board in its place, as [the tests' rules](../.claude/rules/tests.md#golden-files-and-the-rule-tests)
tell in full. `HardwareLibrariesTests` holds that each hardware library, such as `System.Device.Gpio` or
`System.IO.Ports`, is named only in its adapter's folder and that folder's mirror in the tests, and that only the drivers'
project takes their packages. `GuardedStringsTests` holds the same of five texts: `rpicam-`, the start of the camera
utilities' names, and the kernel's paths for the pulses, for the 1-Wire probes, for its list of the board's hardware and
for the Pi's own thermometer.

One of the rules holds up what the device says of itself. The service tells a real driver from a
pretend one by the project it lives in, so `DriverPlacementTests` holds that every part's driver lives in the
drivers or the pretend devices, that the contract holds only the parts' interfaces, and that the lights' hardware is
pretend. A driver written anywhere else, in the contract too, would count as pretend. The case for the contract puts the
tests' own project in the contract's place, since the contract can't keep a stray driver just to be caught. So it shows
that a class there is named and an interface isn't, and the rule read over `src/` holds the contract itself. It holds too
that only the real camera's driver and the pretend camera are a camera, so whoever adds one says there whether it can stay
open.

Another keeps the head's motors in one pair of hands. `PulseWritersTests` holds that in `src/` only a file in the
drivers' `Motors/Loop/` calls the motors' pulse port, a stop included, so nothing else can start a pulse the loop believes
is off. It holds the same of the heartbeat's port, since an edge made anywhere else could keep the motors' power on over a
loop that is stuck. One layer down, it holds that only the heartbeat's line takes an output pin, and that only the pins'
owner has a controller of the board's pins. It reads names, so a member handed on as a delegate counts as a call, and a
comment doesn't.

`CameraTrialCallerTests`, in `Limits/`, does the same for a failed camera's trial. In `src/` the name `TakeTrialAsync`
stands only in the contract's `IProvesAgain`, the camera's driver and the service's `CameraTrials`. A trial goes past the
refusal every other still meets, so nothing else may ask for one. The scan must find the name in all three files, so it
can't pass by reading nothing.

Beside it, `LimitsAreGivenTests` keeps every part in `src/` on the limits it was given: none makes its own, lets them be
left out or copies one out. It also holds that the presence driver's own limits are read in `PresenceSensorsOptions`
alone, the settings that start from them, so nothing goes round the start's check of those settings.

`ChatPhotoTests`, beside it, keeps the chat from taking photos by itself for as long as the Eye keeps no place for the
photo of somebody who just moved. That is as long as the device service has its `MovementPhotoValidator`. Until then
`Pictures:OpenByThemselves` in the chat's `appsettings.json` is off or isn't there at all. Both files must be where the
test looks for them, and it is tried on planted ones that turn the key on in four ways.

Another rule there, `EyesPartsPageTests`, keeps [the page of the Eye's parts](../docs/projects/the-eyes-parts.md) whole:
every part the device reports in its health, and every driver in the drivers' project, is named on it. The few parts
that need no row are listed in the test, each with its reason. Whether a row is right is still read by a person.

`SettingsPageTests` keeps the two tables of numbers in [the settings guide](../docs/guides/the-settings.md) true, the
Eye's and the chat's: each row's name is a setting, its default is the one that program's `appsettings.json` gives it, its
two ends are the range the code refuses past, and every range in the code has its row. The test lists which range belongs
to which setting, so a new range is named until it is listed, and each fault is proved on a planted copy of the page.

Another looks behind the bench gate. `BenchGateProofTests` holds the gate's list to the exceptions of
[decision record 0004](../docs/adr/0004-a-devices-limits-live-in-the-device.md). `RealCamera` covers the camera and
nothing else, and `PirAndRadar` the two presence sensors. A part that joins by the fifth, `ReSpeakerHat`, must name its
proof: a run folder straight in `hardware/eye/bench/`, and a case whose verdict there is `Passed`. The case is named as
its row's first cell is, letter for letter, and a case with two rows has no verdict. Such a part needs two proofs, in
two folders, unless the test lists it as needing one, and that list holds only the speaker. So a part the test has never
heard of is asked for more, never less, and an exception it doesn't know is named. Today no part has joined by the fifth.

The test reads the gate's C# files as text, so the list has to be plain: one `AllowedPart[]` in `BenchGate.cs`, each
entry a `new AllowedPart(…)` written out in full, its folder and case as plain strings. An entry in any other shape, or
`AllowedPart` anywhere else in the gate's folder, is named as unreadable. Three things are left to a review: whether
each proof names the right case, any name added to the list of parts that need one proof, and that the gate opens by its
list alone.

A failure on the bench must not get lost because the same test passed a moment later. NUnit's `[Retry]` runs a failed
test again and keeps the pass, and its `[Repeat]` can be told to go on after a failure. So `BenchRepeatTests` allows no
`[Retry]` in an integration project, and a `[Repeat]` there may be given its count and nothing else, which makes it stop
at the first round that isn't a pass. It goes by the attribute's name, so it can't see one under a `using` alias, or an
attribute of our own that repeats a test.

A run's own record is read as well. `BenchEvidenceTests` holds every run folder in `hardware/<device>/bench/` to the
layout [the bench skill](../.claude/skills/test-on-the-bench/SKILL.md) sets, and one part of it is about the radar. Under
*Unit*, each README has a table row `Real radar our driver ran over`, which says `none`, `LD2410C` or `LD2450`. A print's
fit test owes the row too, since a rule that waited for a README to name the radar would miss the run that forgot to. If
the row says `LD2410C`, five more follow, because decision record 0004 lets that radar run before our driver can read its
settings, as long as each run says how: its own settings, its Bluetooth, the commands we sent it, Hi-Link's app, and the
event flow. Each row stands there once, and its label and value are read letter for letter.

If one of those conditions wasn't kept, write down what happened. The test then stays red, and that's right: it goes to
Louis, and the word is never changed to make it pass. Four runs are older than the row and are let off by their full
paths, a list that never grows. What the test can't see is a false answer, so a person checks that `none` is true.

The gate's folder has a wall round it too. `RunnerReachTests` keeps what bench tests share away from the drivers, the
service and other processes. It reads every C# file in the drivers' integration tests' `Bench/` folder and below it, and
each name there must start with one on a short list: `System`, `Microsoft.Extensions`, `NUnit`,
`Nagwag.Devices.Contract`, `LouisAgent.Choices` or the folder's own namespace. Anything else is named with its file and
line.

Some of `System` stays out all the same. `System.Device` and `System.IO.Ports` reach a board's pins and ports, and every
name that begins `System.Diagnostics.Process` reaches other processes. `System.Runtime.InteropServices` can call the
system's own libraries, and `System.Reflection` and `System.Runtime.Loader` can load a type nobody named.

It reads names and never what they mean, so in that folder it also refuses the ways to write one short. A
`using System.Diagnostics;` would let `Process` stand alone, so write the type out from `System` instead. A `using`
alias is refused whatever it stands for, and so is a relative name such as `Service.Gate.ToolGate`, which C# reads from
the namespaces around the file. A `global using` reaches every file of its project, so no file in the whole integration
project may have one.

There is one door in the wall. A file straight in `Bench/BoardMark/` may have three plain `using` lines, for the drivers'
`Board` folder and the two below it, since that is how the gate asks which board this is. A folder below it may not, and
neither may the same names in the code itself. The door goes if nobody uses it: the test fails when one of the three
lines is in no file.

The test reads the gate too. The runner's gate must hand its question to `MarkedBoard`, and the run's must be made from
the process's own environment, both written just one way. A fixed "no" left in there would keep every bench case Ignored,
and off the Pi no other test would show it.

Some ways round the wall are left to a review: a type reached through `var`, one declared in a namespace around the folder
and written by its short name, a type loaded by its name in a string, as `Type.GetType` does, a pin or a port opened as a
plain file, and a name written out from a root the test doesn't know.

A rig over a real part has a rule of its own. `BenchCase.ForTheRun` is the one place that asks the gate, builds the rig
and always stops it again. A test's own scene, with its pretend gate that is open, would run a real rig just as happily.
One wrong word is enough: `BenchCameraRig` where `StagedCameraRig` was meant. So `RealRigTests` reads where each real
rig's name stands in the drivers' integration tests, and names every place where a test could build, keep or run one.

It finds the real rigs itself. Any class outside the project's own `Bench/` that comes to `IBenchRig` through its bases
is one, unless it is abstract or its name starts with `Staged`. So the next part's rig is held as soon as it is written.
Its name may stand in its own file, in `BenchCase.ForTheRun.RunAsync`, and where nothing gets built: as another type's
base, in a `using static`, before a dot, in a `nameof`, or in a `typeof` that no `TypeArgs` is given. It may also be a
contract test's `[TestFixture(typeof(…))]`. Then that class's type parameters stand for the rig, and each is held the
same way.

One test may build a real rig itself, to show that it can be stopped on a machine with no part. It is named
`ARealRigThatWasOnlyBuilt_CanBeStopped`, and in it no name may end in `Async` but `StopAsync` and `AssertItEndsAsync`.

The test reads names, so a review still looks for a rig made by reflection, as `Activator` or `MakeGenericType` do. It
looks for a `typeof` that reaches NUnit another way, as through a list or a `TestFixtureData`, and for a real rig whose
name starts with `Staged`. A rig's own file is let off its name, so a review looks there for a test, and for a static
member that builds the rig, which a test could then call as `BenchCameraRig.Build()`, since a name before a dot is
allowed. It also looks for a check that keeps its rig after the case, a build-only test that hands its rig to a helper,
and a real driver built with no rig at all.

Code inside an `#if` would be a way round every test that reads C# as text, since they read a file with no symbols set
and .NET sets some, such as `NET`, for every build. So `HiddenCodeTests` allows no `#if` anywhere in `src/` or `tests/`.

The other projects get theirs as their parts fill them.

---
[Docs index](../docs/README.md) · Related: [The projects](../docs/projects/README.md), [the tests' rules](../.claude/rules/tests.md)
