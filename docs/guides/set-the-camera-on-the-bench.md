# Set the camera's settings on the bench

> **How-to.** Choose the camera's driver, tune the real camera's stills, check which camera is running, and allow a
> picture while the Eye watches. **Elsewhere:** every setting and what checks it, in
> [the device service's *Configuration*](../projects/Nagwag.Devices.Service.md#configuration); who may run a real
> camera and where, in [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md#exceptions).

![Setting the camera on the bench at a glance: Composition:Camera picks the pretend or the real driver, the real one with Composition:Head set to None, CameraStill holds the still's numbers, three deadlines sit above what they wait for, and the log and nagwag://health say which camera is running; a switch, on by default, lets a caller take a picture while the Eye watches](diagrams/set-the-camera-on-the-bench.svg)

The device service runs the pretend camera unless a setting asks for the real one. Before you ask, read
[decision record 0004's exceptions](../adr/0004-a-devices-limits-live-in-the-device.md#exceptions): they say who may
run a real camera, and where.

The real camera has taken pictures through the service on a Pi Zero 2 W, on an open bench. A capture answered in 2.5
seconds, and the whole picture was read back by its `nagwag://` address. With the real PIR and radar chosen beside it,
pictures also came through the chat. The radar wasn't wired, so it read `no_response`. Those runs were made before an
Eye without motors was a kind of its own, and that kind hasn't run on the Pi yet.

Know two things before you rely on it. A program can ask for a photo that searches for focus, by the tool
`camera_capture_adjusted`; the chat can't yet. So unless you turn on `CameraStill:UsualPicturesSearchForFocus`, every
ordinary picture you get holds the lens in one place, 3 metres by default, and things close to the camera come out
blurred. And a program that a shell without job control puts in the background, as over `ssh`, ignores SIGINT from its
start. Stop it with Ctrl+C in its own window, or with SIGTERM when you started it in the background. On Linux, closing
the window stops it as Ctrl+C does, and so does losing the SSH line when the call had a terminal.

Holding a failed camera down and trying it again has not run on the Pi. Nor has letting a photo run to its end, looking
for another camera program before a photo, or stopping on a closed window. What this guide says about those, and about
the refusals and failures below, comes from the code and its tests. Slowing and stopping for heat have not run on the
Pi either.

## Before you start

You need the .NET SDK and a checkout of the repository. A real camera also needs Raspberry Pi's still program at
`/usr/bin/rpicam-still`. That path is written in the code, and no setting changes it.
To run the service on the Pi, follow [Start the Eye on the Pi](start-the-eye-on-the-pi.md), and add this page's
settings to its start line.

The real camera runs only beside the pretend event flow. The service's program always gives it that one, so there's
nothing for you to set.

## The steps

![The steps: give the camera's area, the driver and the head, change the still's numbers or the deadlines only if you need to, start the service, and if it stops read the refusal, fix the setting and start again; once it runs, read the log and nagwag://health](diagrams/set-the-camera-on-the-bench-flow.svg)

1. Give the camera's area, and choose the driver and the head, from the repository's folder:

   ```bash
   dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard --Composition:Camera=Real \
     --Composition:Head=None
   ```

   `front-yard` is an example. `Device:Area` has no default, and the service doesn't start without it.
   `Composition:Camera` takes `Pretend` or `Real`, in any case, and leaving it out gives `Pretend`.

   `Composition:Head` says what the camera sits on: `Pretend`, a pretend head that turns, or `None`, no motors at all.
   Leaving it out gives `Pretend` too. The real camera has no motors to drive, so it runs only with `None`.

2. Add any of the still's numbers or deadlines you want to change, the same way, such as
   `--CameraStill:Settle=00:00:02`. A time is written as hours, minutes and seconds. A bare number is read as days.
3. Start it and read what it says. If it stops, find the words under [*If it won't start*](#if-it-wont-start).
4. Check [which camera is running](#see-which-camera-is-running).
5. Stop it with Ctrl+C in its own window. If you started it in the background, send it SIGTERM instead. On Linux, a
   closed window stops it too, and so does a lost SSH line when the call had a terminal.

### Give a setting in the environment instead

Write each `:` as `__`:

```bash
export Device__Area=front-yard
export Composition__Camera=Real
export Composition__Head=None
export CameraStill__Settle=00:00:02
```

An argument on the command line wins over the environment, and both win over `appsettings.json`
([Microsoft's configuration page](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/)). A variable
left over in your shell still counts, and so can one another program set, such as `DEVICE`. So look before a run. This
prints the names only, never what they hold, and finds a name with `DOTNET_` or `ASPNETCORE_` in front too:

```bash
sections='Bench|Camera|CameraFeed|CameraStill|Composition|Controller|Device|Health|Lights|OrderlyStop'
sections="$sections|Presence|PresenceWiring|Qualification"
env | grep -oiE "^((ASPNETCORE|DOTNET)_)?($sections)((__|:)[^=]*)?=" | tr -d '='
```

## The still's numbers

These sit under `CameraStill`. Each has a default, and a range or a choice the code holds. They're checked at
every start, with a pretend camera too, but only a real camera takes a still with them.

| Setting | Default | From and to |
|---|---|---|
| `CameraStill:Width` | `2304` | an even number from 2 to 4608 pixels |
| `CameraStill:Height` | `1296` | an even number from 2 to 2592 pixels |
| `CameraStill:Quality` | `93` | 1 to 100 |
| `CameraStill:JpegCapBytes` | `3145728` | 65536 to 8388608 bytes |
| `CameraStill:Settle` | `00:00:01` | 500 milliseconds to 3 seconds, in whole milliseconds |
| `CameraStill:WarmTimeout` | `00:00:07` | the settle plus 4 seconds, to 30 seconds |
| `CameraStill:ColdTimeout` | `00:00:07` | the settle plus 4 seconds, to 30 seconds |
| `CameraStill:LensDioptres` | `0.33` | 0, which is infinity, to 10, and 0.33 is 3 metres; blank is the lens's hyperfocal position |
| `CameraStill:FocusSettle` | `00:00:03` | 500 milliseconds to 3 seconds, in whole milliseconds |
| `CameraStill:FocusTimeout` | `00:00:07` | the focus settle plus 4 seconds, to 30 seconds |
| `CameraStill:UsualPicturesSearchForFocus` | `False` | True or False. On, a photo that is asked for looks for focus inside its usual time; it does nothing on a camera that can be kept open |
| `CameraStill:Mounting` | `Upright` | `Upright` or `UpsideDown`, in any letter case |

The camera's program refuses an odd width or height. The strip also needs both in multiples of 16, or a photo gets none.

`FocusSettle` and `FocusTimeout` are for a still that looks for focus, which a program can ask for by
`camera_capture_adjusted`. A photo that
searches because `UsualPicturesSearchForFocus` is on keeps the usual settle and times. For every other still,
`ColdTimeout` holds until the first good one, and `WarmTimeout` after it.

A settle shorter than half a second in the Eye's own file, `/etc/nagwag/eye.env`, stops the start, so take it out before
a new version goes on.

When you hang the Eye, choose the lens's place by the tape. For faces within about 2 metres, set `LensDioptres` to 0.5.
For faces at 5 to 10 metres, set 0.2. For anything else, leave it at 0.33.

A blank `CameraStill__LensDioptres` in `/etc/nagwag/eye.env` keeps the lens at its maker's place, the hyperfocal
position. That Eye doesn't get the 3 metres of the default; take the line out to get it.

The 4 seconds are there so that a healthy photo is never killed at work. With the search at its 3 seconds,
`FocusTimeout` already stands at its lowest, so shorten `FocusSettle` before you lower it.

`Mounting` is how the camera sits in its housing. If its pictures come out upside down, set `UpsideDown` and restart the
service: the camera then turns every still half way round. Photos taken before stay as they were, so write down when you
changed it. A script you run on the Pi by hand needs `--rotation 180` of its own.

## Keep the camera open

`CameraFeed:KeepOpen` is off, and then the camera takes its photos one by one. Turned on, the camera's program may go on
running between photos, `CameraFeed:PicturesPerSecond` a second, 2 unless set, from 2 to 10. It works with the pretend
sensors alone, and it has never run on the Eye, so turn it on only for
[the bench run made for it](../../hardware/eye/guides/run-the-bench-runner.md#hold-the-camera-open). Nothing keeps the
camera open yet: the start and a trial open it for one picture and close it again. `CameraFeed:OpeningDeadline`, 20
seconds, must be longer than 19. A change takes a restart.

## The three deadlines

The service gives up on a call, on the start's proof of its parts and on its own stop, each after a deadline. With a
real camera, a call's deadline must be longer than the longest of the three still times plus 2 seconds. Those are what
a stuck still may take to be cleaned up. The cold still counts too, since the first photo after a start that was too hot
runs under this deadline. The start and the stop have more to wait for, as the table says. Equal isn't enough.

| Deadline | Default | Must be longer than |
|---|---|---|
| `Camera:CaptureDeadline` | `00:00:10` | the longest of `CameraStill:WarmTimeout`, `CameraStill:ColdTimeout` and `CameraStill:FocusTimeout`, plus 2 seconds |
| `Qualification:Deadline` | `00:00:17` | `CameraStill:ColdTimeout` plus 9 seconds: 2 for the first reading of how warm the Pi is, 5 of waiting for an older camera program, and 2 for a stuck still |
| `OrderlyStop:Deadline` | `00:00:12` | the longest of `CameraStill:WarmTimeout`, `CameraStill:ColdTimeout` and `CameraStill:FocusTimeout`, plus 4 seconds: 2 for a stuck still, and 2 for the watch over the camera's heat to end |

So if you raise a still's time to 8 seconds or more, raise the call's deadline and the stop's. For `ColdTimeout`, raise
the start's too.

The stop's sum leaves out the second it may wait for the log. The service's own log drops a line it has no room for, and
could hold whoever writes only after a write of it has failed.

## If it won't start

The service stops with an error that carries these words. Fix the setting it names and start it again.

| What it says | What to do |
|---|---|
| `The settings name no area for the camera` | Give `Device:Area` |
| `The setting Composition:Camera is there but blank` | Give `Pretend` or `Real`, or remove the setting, the environment variable too |
| `No setting takes Composition:BenchBoard …` | The bench runner's mark reached the Eye. Move it to its own file, as [the runner's guide](../../hardware/eye/guides/run-the-bench-runner.md#the-word-and-the-boards-mark) says, and start the Eye from a new window |
| `Composition:Camera can't be read, so the device service did not start. …` | The word isn't `Pretend` or `Real` |
| `Composition:Camera is Real, and the real camera has no motors, but Composition:Head is Pretend, which it also is when it is left out` | Set `Composition:Head` to `None` |
| `The setting Composition:Head is there but blank` | Give `Pretend` or `None`, or remove the setting, the environment variable too, to get `Pretend` |
| `Composition:Head can't be read, so the device service did not start. …` | The word isn't `Pretend` or `None` |
| `CameraStill:Mounting can't be read, so the device service did not start. …` | The word isn't `Upright` or `UpsideDown` |
| `The setting CameraStill:Mounting is there but blank` | Give `Upright` or `UpsideDown`, or remove the setting, the environment variable too |
| `No setting takes CameraStill:Widht …` | No setting has that name. Correct its spelling |
| `One value stands at …, where a group of settings belongs` | Something gives a whole group one value, such as another program's `DEVICE`. `unset` it in this window or take the entry out of the file, or write the setting under it that you meant, as in `Device__Area` |
| `'ErrorOnUnknownConfiguration' was set … BenchOptions: 'PictureInWatching'` | The photo switch's name is misspelt, and these are .NET's own words. It is `Bench__PicturesInWatching` |
| `The still's setting CameraStill:… is outside what the camera's own limits allow` | Put that setting inside its range above. A longer `Settle` or `FocusSettle` also raises the lowest its timeouts may be |
| `The setting … is …, and the real camera may need up to … for one still` | Raise the deadline it names, or lower the timeout it names |
| `The setting Qualification:Deadline is …, and the real camera may need up to … for its first still` | Raise `Qualification:Deadline`, or lower `CameraStill:ColdTimeout` |
| `The setting OrderlyStop:Deadline is …, and a real camera's stop may need up to …` | Raise `OrderlyStop:Deadline` |
| `The setting … is outside what a camera that is kept open can take` | Put `CameraFeed:PicturesPerSecond` between 2 and 10, or the photo at 2304 by 1296 or smaller |
| `The setting CameraFeed:OpeningDeadline is …, and a camera that is kept open may need up to …` | Raise `CameraFeed:OpeningDeadline` |
| `The setting OrderlyStop:Deadline is …, and the program of a camera that is kept open may need up to …` | Raise `OrderlyStop:Deadline` |
| `The camera's wait Camera:CaptureDeadline is …, and a wait must be from …` | Give a time longer than zero and no longer than about 49 days |
| `The device service was given real drivers for these parts` | A real driver met an event flow that isn't the pretend one. The program as written gives the pretend one, so look at what was changed in `Program.cs` |

## See which camera is running

At its start the service logs which parts are pretend. With the pretend camera the list begins with
`camera_module, head_position`:

```text
The device service is starting with these parts pretend: camera_module, head_position, radar, heat_sensor,
thermal_sensor, infrared_lights, speaker, board_link.
```

With a real camera neither is in the list: `camera_module` is real, and there is no head to pretend. The log also
says, once: `This Eye has no motors, so it offers no turning.` A pretend Eye started with `Composition:Head=None` says
it too.

For the same answer while it runs, read `nagwag://health`. On the machine that runs the service, with 5100 or
[the port you set](the-settings.md#the-numbers):

```bash
curl -s http://127.0.0.1:5100/mcp -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"resources/read","params":{"uri":"nagwag://health"}}'
```

The answer's quotes arrive written as `\u0022`. Look at `pretendParts`: a real camera has neither `camera_module` nor
`head_position` in it. An Eye without motors says `not_fitted` for `head_position`, and `not_fitted` again as the
reason, so a part that isn't there never reads as a broken one. With its other parts working, its `state` is `watching`.

Such an Eye lists no turning tools, and a call to one from an old caller is still refused. It doesn't sweep, and it
never turns back home.

## Allow a picture while the Eye watches

One switch, `Bench:PicturesInWatching`, lets a caller take a picture while the Eye watches. It is on by default, and
only Louis turns it off. It is there so that an agent that looks into a movement can take a second photo once the camera
is watching again. With the switch off, a watching Eye refuses a picture.
[Decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md#a-pictures-own-switch-amended-2026-12-24)
has the rule.

Know what that opens. The code can't tell who is asking yet, so while the switch is on, any program that reaches the Eye
on that computer, or through the tunnel, can take a picture. It opens nothing but a picture. With a pretend camera there
is nothing to see, so it may stay on. With the real camera away from the Pi's bench, turn it off, since the code can't
tell the Pi from another computer.

It has a cost, too. A camera slowed by heat gives all callers together one photo a minute while nothing moves, and rests
ten seconds after each photo. So a photo taken while the Eye watches can hold up the next movement's photo by up to ten
seconds. A program that keeps asking after a movement can take that photo's turn. The movement is still noticed.

It counts with the real camera too. That Eye has no motors, and an Eye without motors watches like any other.

To turn it off:

1. On the Pi, put the switch in the Eye's own file, which only an administrator can change. It holds the Eye's settings
   and nothing else. The bench runner's mark has
   [a file of its own](../../hardware/eye/guides/run-the-bench-runner.md#the-word-and-the-boards-mark). Do this once,
   since each run adds the line again:

   ```bash
   sudo mkdir -p /etc/nagwag
   echo 'Bench__PicturesInWatching=false' | sudo tee -a /etc/nagwag/eye.env
   ```

2. In the window you start the Eye from, load the file. The Eye doesn't read it by itself:

   ```bash
   set -a; . /etc/nagwag/eye.env; set +a
   ```

3. Start the Eye there, and leave the switch out of the start line, since the start line wins over the file. The Eye
   reads the switch once, at its start.
4. Read [`nagwag://health`](#see-which-camera-is-running): `picturesInWatching` says `off`.

A slip leaves it on: one underscore for two (`Bench_PicturesInWatching`), a misspelt `Bench`, or a file that wasn't
loaded. The start stops only for a wrong name after `Bench__`. So the proof is `picturesInWatching` saying `off` in the
health.

To turn it on again, take the line out of the file. Then open a new window, load the file there and start the Eye again,
since the old window still remembers `false`.

**The Eye says how the switch stands.** `nagwag://health` always has it, in `picturesInWatching`: `on` or `off`,
`off_with_a_motor` or `off_beside_this_flow` when it is set on but opens nothing, and `off_unreadable` when it can't be
read, as the table below says. At its start the Eye's log warns once in every case but `off`: that it is on, or why it
opens nothing. The bench's chat mentions it only when it is on, in its opening line: "Its photo switch is on, so you can
ask for a photo while it watches."

Start the Eye and the chat from the same commit. A chat newer than its Eye can't read that Eye's health at all, and says
it couldn't read which parts are pretend. If the Eye comes back with its switch standing differently while a chat is
open, the chat ends at your next line, so start it again.

With the switch off, the answer to your picture says that `camera_capture_frame isn't allowed while the camera is in
Watching`. With the switch on, a pretend Eye with motors may say that it is still turning, since it turns its head while
it watches. Then ask again.

### What the switch doesn't open

It opens a picture in Watching and nothing else. A turn, a tilt, a sentence and turning the light on are still refused
there. So is a picture while the Eye is starting up. No tool can set the switch. While it is on, the AI may take that
picture too, since the Eye can't tell who is asking.

The Eye keeps watching all the while. When somebody is noticed it wakes as always, and the picture is stopped. A
caller that asked the Eye itself is told to ask again, and so is the AI when it called `camera_capture_frame`. The
chat's two photo tools ask once more by themselves. They also wait up to ten seconds for a slowed camera, and ask a
busy one again for eleven seconds.

A picture that fails takes the Eye to Fault, as in any other state. One refused because the camera is slowed is no
failure: it says how many seconds are left. In Fault, movement doesn't
wake it, but it is written down as an event that waits, with a line in the log. That lasts until every part it
needs works again and it is back to watching.

| The switch is | When |
|---|---|
| On | It says `true`, in any capitals, or there is no such setting, and nothing below is so |
| Off | It says `false` |
| Off | It says anything else, such as `yes`, `1` or a blank. The Eye still starts |
| Off | Any settings file has `Bench` as `null`, `{}` or a single value, even if another says `true`. Take that entry out |
| Off, whatever the file says | A real motor is fitted, or the event flow isn't the pretend one |

The Eye sees only a motor it runs itself, so one that another program runs, such as the bench runner, doesn't turn the
switch off. No program of ours runs a real motor today.

A misspelt name, such as `Bench__PictureInWatching`, stops the start, and the refusal quotes it.

This switch hasn't been tried on the Pi. What stands here comes from the code and its tests. The commit that lands N2.4,
which checks who is asking, takes the switch out again.

## If a still fails

`camera_module` then reads `unavailable`, and the log has a line that starts `A still failed:`. A picture that misses
`Camera:CaptureDeadline` has a line that starts `The call to camera_module missed its deadline` instead. Its reason is
`driver_timed_out`. Once the late still has ended, it is `no_response` from the next health check on.

| The log says | The module's reason | Where to look |
|---|---|---|
| `couldn't start` | `hardware_fault` | Is `/usr/bin/rpicam-still` there and runnable? The line also says this when the Eye couldn't look for running programs, and ends with why |
| `ended with a failure` | `hardware_fault` | What the program said, at the end of the same line |
| `something went wrong while it was read` | `hardware_fault` | The failure at the end of the same line. The program is gone, so the next trial may work |
| `another process on the board holds the camera` | `in_use` | Stop whatever else is using the camera |
| `A camera program is still there` | `in_use` | The line gives its name and number. Stop it if you started it. If you didn't, restart the whole Pi |
| `The camera can't be closed` | `cannot_close` | A camera program is stuck. Restart the whole Pi, not only the service |
| `couldn't be ended` | `cannot_close` | A still program is still running. Every still is refused until it's gone, the camera is seen switched off, and a trial picture has come back. If reading the still failed first, that failure is at the end of the same line |
| `The camera stays switched on, though its program is gone` | `cannot_close` | Wait a minute first. Somebody else's quick program can cause this, and then it ends by itself. Look for a camera program the Eye doesn't know by name, such as a Python script, and stop it if you started it. If `camera_module` still says `cannot_close`, restart the whole Pi, and unplug it if it happens again |
| `no whole picture` | `bad_readings` | What the program said, on the same line |
| `whose own time is missing or can't be right` | `bad_readings` | Only a camera kept open gives it, which isn't fitted yet |
| `had too little memory free for the camera's pictures` | `hardware_fault` | Only a camera that is kept open says it. Restart the Eye, and look at what else uses its memory |
| `passed the most a still may weigh` | `bad_readings` | `CameraStill:JpegCapBytes`, or a lower `Quality`. What the program said, if anything, is on the same line |
| `ran past its time` | `no_response` | What the program said, if anything, on the same line. Then `CameraStill:ColdTimeout`, `WarmTimeout` or `FocusTimeout`, and the deadline above it |

A failed still, or one past its deadline, holds the camera down until it proves itself. About every 30 seconds it tries
a picture by itself, and throws it away. The service tries only while it is in Fault, and a failed camera takes the Eye
there. With `in_use` or `cannot_close`, it first waits until nothing is in the way. A camera that is too hot waits
longer, as [Start the Eye on the Pi](start-the-eye-on-the-pi.md#when-the-camera-is-warm-or-stopped) says.

If the first still at the start fails, the camera tries again by itself, about every 30 seconds, for as long as it is
broken. The log says each kind of failure once, until a still has come back. A try that runs past the service's own
deadline is the exception, and writes its lines each time. A start too hot for a photo waits its ten minutes instead.
While the Pi's own temperature can't be read either, it tries only about every ten minutes.

A failed photo may not say how warm the camera is. Then, of its own heat, only the pause between the tries keeps it
cool, so don't leave the Eye alone with a broken camera.

One start stays down until you start the service again: the one where the watch over the camera's heat couldn't start. A
start whose whole proof missed `Qualification:Deadline`, or broke in a way nobody foresaw, comes back by a try too. The
log then says that the qualification `missed its deadline`, or that it `broke with no part at fault`, and the health
says `driver_timed_out` or `no_response`. The radar and the motion sensor come back by themselves as well, at the next
health check that finds them reading well. What only a person can mend is in
[one table](start-the-eye-on-the-pi.md#when-only-you-can-mend-it).

The Eye also looks at the camera by itself every 10 seconds, photo or no photo. So when another program has the
camera, the health can say `in_use`, and the log can name that program, though you asked for nothing. So stop the
service before anybody takes a picture straight on the Pi. A line that starts `A look at the camera's power` means that
one such look went wrong. The next look comes all the same, and the line comes once until a look has ended well.

`heat_unread` means the Eye can't read how warm it is. If `camera_module` is `degraded`, one reading is missing, and
the camera is slowed until it can read both.
[A slowed camera](start-the-eye-on-the-pi.md#when-the-camera-is-warm-or-stopped) takes a photo a minute at most while
nothing moves, and one in ten seconds after a movement. If it is `unavailable` right from the start and stays so, check
the Pi's temperature and the camera's power. The commands are in
[Start the Eye on the Pi](start-the-eye-on-the-pi.md#run-it-only-as-a-try). The Eye may also have failed to start its
watch, so start the service again. With `overheated` it is too warm. Then `degraded` means it is slowed, as above,
and `unavailable` none at all until it has been off for ten minutes beside a cool Pi. It then tries one by itself.

**Pull the motors' 24 V plug, where motors are wired, before you touch the camera or its cable.** The service turns
none with a real camera, but another program on the bench can, and the Eye tries the camera by itself. Before the cable
goes in or out, stop the service, shut the Pi down and take its power away too. The next start tries the camera again.

---
[Docs index](../README.md) · Related: [Guides](README.md) ·
[Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md) ·
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md)
