# Set the camera's settings on the bench

> **How-to.** Choose which camera driver the device service runs, tune the real camera's stills, and check which
> camera is running. **Elsewhere:** every setting and what checks it, in
> [the device service's *Configuration*](../projects/Nagwag.Devices.Service.md#configuration); who may run a real
> camera and where, in [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md#exceptions).

![Setting the camera on the bench at a glance: Composition:Camera picks the pretend or the real driver, CameraStill holds the still's numbers, three deadlines sit above what they wait for, and the log and nagwag://health say which camera is running](diagrams/set-the-camera-on-the-bench.svg)

The device service runs the pretend camera unless a setting asks for the real one. Before you ask, read
[decision record 0004's exceptions](../adr/0004-a-devices-limits-live-in-the-device.md#exceptions): they say who may
run a real camera, and where.

The real camera has taken pictures through the service on a Pi Zero 2 W, on an open bench. A capture answered in 2.5
seconds, and the whole picture was read back by its `nagwag://` address. With the real PIR and radar chosen beside it,
pictures also came through the chat. The radar wasn't wired, so it read `no_response`.

Know two things before you rely on it. The camera and its driver can look for focus, but no tool, chat or person can
ask them to yet. So every picture you get holds the lens in one place, and things closer than about half a metre come
out blurred. And a program that a shell without job control puts in the background, as over `ssh`, ignores SIGINT
from its start. Stop it with Ctrl+C in its own window, or with SIGTERM when you started it in the background.

Holding a failed camera down and trying it again has not run on the Pi. What this guide says about that, and about the
refusals and failures below, comes from the code and its tests.

## Before you start

You need the .NET SDK and a checkout of the repository. A real camera also needs Raspberry Pi's still program at
`/usr/bin/rpicam-still`. That path is written in the code, and no setting changes it.
To run the service on the Pi, follow [Start the Eye on the Pi](start-the-eye-on-the-pi.md), and add this page's settings to
its start line.

The real camera runs only beside the pretend event flow. The service's program always gives it that one, so there's
nothing for you to set.

## The steps

![The steps: give the camera's area and the driver, change the still's numbers or the deadlines only if you need to, start the service, and if it stops read the refusal, fix the setting and start again; once it runs, read the log and nagwag://health](diagrams/set-the-camera-on-the-bench-flow.svg)

1. Give the camera's area and choose the driver, from the repository's folder:

   ```bash
   dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard --Composition:Camera=Real
   ```

   `front-yard` is an example. `Device:Area` has no default, and the service doesn't start without it.
   `Composition:Camera` takes `Pretend` or `Real`, in any case, and leaving it out gives `Pretend`.

2. Add any of the still's numbers or deadlines you want to change, the same way, such as
   `--CameraStill:Settle=00:00:02`. A time is written as hours, minutes and seconds. A bare number is read as days.
3. Start it and read what it says. If it stops, find the words under [*If it won't start*](#if-it-wont-start).
4. Check [which camera is running](#see-which-camera-is-running).
5. Stop it with Ctrl+C in its own window. If you started it in the background, send it SIGTERM instead.

### Give a setting in the environment instead

Write each `:` as `__`:

```bash
export Device__Area=front-yard
export Composition__Camera=Real
export CameraStill__Settle=00:00:02
```

An argument on the command line wins over the environment, and both win over `appsettings.json`
([Microsoft's configuration page](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/)). A variable
left over in your shell still counts, so look before a run:

```bash
env | grep -E '^(Composition|CameraStill|Camera|Qualification|OrderlyStop|Device)__'
```

## The still's numbers

These sit under `CameraStill`. Each has a default and a range the camera's driver holds in code. They're checked at
every start, with a pretend camera too, but only a real camera takes a still with them.

| Setting | Default | From and to |
|---|---|---|
| `CameraStill:Width` | `2304` | 1 to 4608 pixels |
| `CameraStill:Height` | `1296` | 1 to 2592 pixels |
| `CameraStill:Quality` | `93` | 1 to 100 |
| `CameraStill:JpegCapBytes` | `3145728` | 65536 to 8388608 bytes |
| `CameraStill:Settle` | `00:00:01` | none to 3 seconds, in whole milliseconds |
| `CameraStill:WarmTimeout` | `00:00:05` | the settle plus 2 seconds, to 30 seconds |
| `CameraStill:ColdTimeout` | `00:00:07` | the settle plus 2 seconds, to 30 seconds |
| `CameraStill:LensDioptres` | blank | 0, which is infinity, to 10; blank is the lens's hyperfocal position |
| `CameraStill:FocusSettle` | `00:00:03` | 1 millisecond to 3 seconds, in whole milliseconds |
| `CameraStill:FocusTimeout` | `00:00:07` | the focus settle plus 2 seconds, to 30 seconds |

`FocusSettle` and `FocusTimeout` are for a still that looks for focus, which nothing can ask for yet. For every other
still, `ColdTimeout` holds until the first good one, and `WarmTimeout` after it.

## The three deadlines

The service gives up on a call, and on its own stop, after a deadline. With a real camera, a call's deadline must be
longer than the still's time plus 2 seconds, which is what a stuck still may take to be cleaned up. The stop's must be
longer than those 2 seconds alone. Equal isn't enough.

| Deadline | Default | Must be longer than |
|---|---|---|
| `Camera:CaptureDeadline` | `00:00:10` | the longer of `CameraStill:WarmTimeout` and `CameraStill:FocusTimeout`, plus 2 seconds |
| `Qualification:Deadline` | `00:00:10` | `CameraStill:ColdTimeout` plus 2 seconds |
| `OrderlyStop:Deadline` | `00:00:10` | 2 seconds, what a stuck still may take to be cleaned up |

So if you raise a still's time to 8 seconds or more, raise its deadline too.

## If it won't start

The service stops with an error that carries these words. Fix the setting it names and start it again.

| What it says | What to do |
|---|---|
| `The settings name no area for the camera` | Give `Device:Area` |
| `The setting Composition:Camera is there but blank` | Give `Pretend` or `Real`, or remove the setting, the environment variable too |
| `Failed to convert configuration value … at 'Composition:Camera'` | The word isn't `Pretend` or `Real` |
| `'ErrorOnUnknownConfiguration' was set … not found on the instance of …: 'Widht'` | No setting has the quoted name. Correct its spelling |
| `The still's setting CameraStill:… is outside what the camera's own limits allow` | Put that setting inside its range above. A longer `Settle` or `FocusSettle` also raises the lowest its timeouts may be |
| `The setting … is …, and the real camera may need up to … for one still` | Raise the deadline it names, or lower the timeout it names |
| `The setting OrderlyStop:Deadline is …, and a real camera's stop may need up to …` | Raise `OrderlyStop:Deadline` |
| `The camera's wait Camera:CaptureDeadline is …, and a wait must be from …` | Give a time longer than zero and no longer than about 49 days |
| `The device service was given real drivers for these parts` | A real driver met an event flow that isn't the pretend one. The program as written gives the pretend one, so look at what was changed in `Program.cs` |

## See which camera is running

At its start the service logs which parts are pretend. With the pretend camera the list begins with
`camera_module, head_position`:

```text
The device service is starting with these parts pretend: camera_module, head_position, radar, heat_sensor,
thermal_sensor, infrared_lights, speaker, board_link.
```

With a real camera those two are missing from the list. The log then also says, once: `The camera's head has no
motor, so it stays at home and refuses every move.`

For the same answer while it runs, read `nagwag://health`. On the machine that runs the service:

```bash
curl -s http://127.0.0.1:5100/mcp -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"resources/read","params":{"uri":"nagwag://health"}}'
```

The answer's quotes arrive written as `\u0022`. Look at `pretendParts`: a real camera has neither `camera_module` nor
`head_position` in it. With a real camera, expect `head_position` to be `unavailable` for `hardware_fault`, since
there's no motor, and the `state` to be `fault`. A picture may still be asked for in that state, and a turn is
refused.

## If a still fails

`camera_module` then reads `unavailable`, and the log has a line that starts `A still failed:`. A picture that misses
`Camera:CaptureDeadline` has a line that starts `The call to camera_module missed its deadline` instead. Its reason is
`driver_timed_out`. Once the late still has ended, it is `no_response` from the next health check on.

| The log says | The module's reason | Where to look |
|---|---|---|
| `couldn't start` | `hardware_fault` | Is `/usr/bin/rpicam-still` there and runnable? |
| `ended with a failure` | `hardware_fault` | What the program said, at the end of the same line |
| `something went wrong while it was read` | `hardware_fault` | The failure at the end of the same line. The program was stopped, so the next trial may work |
| `another process on the board holds the camera` | `hardware_fault` | Stop whatever else is using the camera |
| `couldn't be ended` | `hardware_fault` | A still program is still running. Every still is refused at least until it's gone. If reading the still failed first, that failure is at the end of the same line |
| `no whole picture` | `bad_readings` | What the program said, on the same line |
| `passed the most a still may weigh` | `bad_readings` | `CameraStill:JpegCapBytes`, or a lower `Quality`. What the program said, if anything, is on the same line |
| `ran past its time` | `no_response` | What the program said, if anything, on the same line. Then `CameraStill:ColdTimeout`, `WarmTimeout` or `FocusTimeout`, and the deadline above it |

If the first still at the start fails, the module stays down until you start the service again. After a good start, a
failed still, or one past its deadline, holds the camera down until it proves itself. About every 30 seconds it tries a
picture by itself, and throws it away. The service tries only while it is in Fault. With a real camera it always is
today, since the camera's head has no motor yet.

**Pull the motors' 24 V plug before you touch the camera or its cable.** The Eye tries the camera by itself, and the
head may turn when it works again. Before the cable goes in or out, stop the service, shut the Pi down and take its
power away too. The next start tries the camera again.

---
[Docs index](../README.md) · Related: [Guides](README.md) ·
[Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md) ·
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md)
