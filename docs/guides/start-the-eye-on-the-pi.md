# Start the Eye on the Pi

> **How-to.** Build the device service on the PC, and copy it to the Pi Zero 2 WH. Start it there with the real parts
> you choose, see that it runs, and stop it. **Elsewhere:** the camera's own settings are in
> [Set the camera's settings on the bench](set-the-camera-on-the-bench.md). Asking the Eye in plain words is in
> [Ask the Eye from a terminal](ask-the-eye-from-a-terminal.md).

![Start the Eye on the Pi at a glance: the PC builds one folder with .NET inside, the folder is copied to the Pi, each real part is chosen on the start line, the log and one question show that it runs, and Ctrl+C stops it](diagrams/start-the-eye-on-the-pi.svg)

The device service is the program that runs on the Eye, Nagwag's camera device. You build it on the PC, because the
folder you get already holds .NET. You don't install .NET on the Pi.

The service has run on a Pi Zero 2 W with the real camera, and then with the real PIR beside it. The PIR read `true`
for about 2.4 seconds after a movement. The radar wasn't wired, so no radar reading has been seen there. That run was
made before an Eye without motors was a kind of its own: the head it didn't have held it in `fault`. Such an Eye now
watches, and that hasn't run on the Pi. What else this page says about real parts comes from the code and its tests.
Nothing about the camera's heat has run on the Pi either.

## Before you start

**On the PC** you need the .NET SDK and this repository, building. Its packages need a sign-in, which
[`nuget.config`](../../nuget.config) explains.

**On the Pi** you need 64-bit Raspberry Pi OS built on Debian 13. .NET 11
[supports Debian 13](https://learn.microsoft.com/dotnet/core/install/linux-debian), and not 12. You also need to be able
to log in over SSH.

**For a real part**, first read
[decision record 0004's exceptions](../adr/0004-a-devices-limits-live-in-the-device.md#exceptions). A real part may
run only on the Pi bench, under the conditions they name. Then wire it:

- the motion sensor (the PIR) and the radar, by
  [their wiring guide](../../hardware/eye/electronics/connect-the-pir-and-radar.md), which sets up the radar's port too;
- the camera, by [its own](../../hardware/eye/guides/connect-the-bench-camera.md).

## Run it only as a try

This version runs on the Eye only for a try, with somebody beside it all the while, and it is stopped when they go.
Before each start, one after a crash too, three things are read by hand: the Pi is under 65 °C, the sensor reads
'suspended', and no camera program is there. The camera has then been off for 10 minutes. What can't be read means no
start. After a stop for heat nobody starts it again to get a photo sooner. Whoever sits there hears first that the
chat still says nothing judges the heat, and that a stop shows only in the camera's line in the health.

Read the three on the Pi:

```bash
vcgencmd measure_temp
cat /sys/bus/i2c/drivers/imx708/*-001a/power/runtime_status
pgrep -af 'rpicam|libcamera'
```

The first prints the Pi's temperature. The second must print `suspended`. The third must print nothing. If the second
prints an error or another word, don't start. These three haven't been tried as written here.

That matters most after a stop. If the Eye can't read that power file, a stopped camera stays stopped, and the Eye
doesn't say why. The second command shows you.

A camera program with another name, a Python script for one, isn't found by the third command, nor known to the Eye.

These commands only show how things are now. To see the 10 minutes through, read the three, wait ten minutes without
starting anything, and read all three again.

## The steps

![The steps: check the Pi and add its libraries once, build on the PC, copy the folder, start the service with the parts you choose, fix what a refusal names and start again, read the log and ask it once, then stop it with Ctrl+C](diagrams/start-the-eye-on-the-pi-flow.svg)

`YOU@YOUR-PI` stands for your own login and the Pi's name or address.

1. **On the Pi, check the system.**

   ```bash
   uname -m; grep PRETTY /etc/os-release; id -nG
   ```

   You should see `aarch64`, then Debian 13 (trixie). For the real PIR and radar, the last line must hold `gpio` and
   `dialout`.

2. **On the Pi, add the libraries .NET needs**, once. The folder doesn't bring these, and
   [Microsoft lists them](https://learn.microsoft.com/dotnet/core/install/linux-debian#dependencies). Any that are
   already there do no harm.

   ```bash
   sudo apt update
   sudo apt install ca-certificates libc6 libgcc-s1 libgssapi-krb5-2 libicu76 libssl3t64 libstdc++6 tzdata
   ```

3. **On the PC, build it**, in PowerShell, from the repository's folder. The result is about 122 MB.

   ```powershell
   dotnet publish src/Nagwag.Devices.Service -c Release -r linux-arm64 `
     --self-contained true -o $env:TEMP\nagwag-eye
   ```

4. **Copy it to the Pi.** If an older copy is there, stop it first. Then keep it, in a folder of its own, so there is
   a way back. On the Pi:

   ```bash
   mkdir -p ~/nagwag-eye-old && mv -n ~/nagwag-eye ~/nagwag-eye-old/$(date +%F-%H%M%S)
   ```

   To go back to a kept copy, stop the Eye and move the newer one aside the same way. Then move the kept one back
   with `mv ~/nagwag-eye-old/<its folder> ~/nagwag-eye`. Nobody has tried these commands yet. Each copy is about 122 MB, so
   remove the ones you won't go back to. Then, on the PC, copy the new one:

   ```powershell
   scp -r $env:TEMP\nagwag-eye YOU@YOUR-PI:
   ```

5. **On the Pi, start it**, from inside its own folder, since it reads `appsettings.json` from the folder you're in.
   This line runs the real PIR and radar. For other parts, change it by [the table below](#choose-the-real-parts).

   ```bash
   cd ~/nagwag-eye && chmod +x Nagwag.Devices.Service
   ./Nagwag.Devices.Service --Device:Area=front-yard \
     --Composition:Presence=Real \
     --Logging:Console:FormatterName=simple \
     --Logging:Console:FormatterOptions:SingleLine=true \
     --Logging:Console:FormatterOptions:UseUtcTimestamp=true \
     --Logging:Console:FormatterOptions:TimestampFormat="yyyy-MM-ddTHH:mm:ss.fffZ " \
     2>&1 | tee -i ~/eye.log
   ```

   `front-yard` is an example of an area's name. The four `Logging` settings go together: without `FormatterName`, the
   log has no times. The log is on your screen and in `~/eye.log`, which each start writes over, so give a run you want
   to keep its own name. Keep the `| tee`, so you see the log as it comes. If the card fills up, `tee` gives up on the
   file at the first write that fails. The log goes on on your screen, but the file stops there, even once there is room
   again. To have a file again, start the Eye again.

6. **See that it runs**, by [the log and one question](#see-that-it-runs).
7. **Stop it** with Ctrl+C in its own window. The log's last line should be `Application is shutting down...`, and then
   your prompt comes back. The `-i` in `tee -i` is what keeps that last line. A program that a shell without job control
   puts in the background, as over `ssh`, ignores SIGINT from its start. So if you started it that way, send it SIGTERM,
   which `kill` does, with the number `pgrep -af Nagwag.Devices.Service` shows.

   Closing the window stops the Eye the same orderly way. So does losing the SSH line, but only when the call had a
   terminal. It has one when you log in with `ssh YOU@YOUR-PI` and start it there. With `tee` the log's last lines are
   then lost. A plain `ssh YOU@YOUR-PI <command>` has no terminal.
   [The signal comes from the terminal](https://pubs.opengroup.org/onlinepubs/9699919799/functions/close.html), so it
   should get none, and the Eye would run on. That hasn't been tried on the Pi. An Eye you started with `nohup` runs on.

   If the service crashed, or wouldn't stop, look with `pgrep -af 'rpicam|libcamera'` before you start it again.
   If a line comes back, wait 10 seconds and look again. If it is still there, restart the Pi.

If you write a systemd unit for the service, give it a `TimeoutStopSec` above 42 seconds. That is .NET's own
[30 for a shutdown](https://learn.microsoft.com/dotnet/core/extensions/generic-host) and the Eye's 12 for its stop.

Before you pull the Pi's plug, type `sudo shutdown -h now` and wait until the green light stops.

## Choose the real parts

Every part is pretend unless the start line asks for the real one. You can choose two real parts today, and you may
give both.

| Add to the start line | What becomes real | Left out |
|---|---|---|
| `--Composition:Presence=Real` | The radar and the PIR | Both are pretend, and never notice anyone |
| `--Composition:Camera=Real --Composition:Head=None` | The camera, on an Eye without motors | The camera and its head are pretend |

The real camera has no motors to drive, so it needs `Composition:Head=None` beside it. Without it the service doesn't
start, and says why. An Eye without motors is ready and watches, and it lists no turning tools. A watching Eye refuses
a photo unless [its photo switch](set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches) is on.

A real part that fails is never swapped for its pretend one. It is marked down instead, and the log says so. The real
PIR is read on GPIO 23, the radar's OUT on GPIO 24, and the radar's reports on `/dev/serial0`. Those are the defaults
under `PresenceWiring`, and they match the wiring guide.

## See that it runs

The log tells you, where `5100` is the port unless you [set another](the-settings.md#the-numbers), here and below:

| Look for | What it means |
|---|---|
| `Now listening on: http://127.0.0.1:5100` | It is listening, on the Pi alone. It answers once its parts are proved, at most 17 seconds later |
| `The device service is starting with these parts pretend: …` | The parts that are **not** real. With the real PIR and radar, `radar` and `heat_sensor` (the PIR) are missing from it. With the real camera, `camera_module` and `head_position` are |
| `This Eye has no motors, so it offers no turning.` | It was started with `Composition:Head=None`, as the real camera must be |
| `The radar sent enough good frames in a row` | The real radar is talking |

`The lights are locked out` is normal: no folder is named for their protection history.

`… message(s) dropped because of queue size limit` means that nobody read the log for a while, as when a window hangs.
The Eye kept running and left those lines out. So the log isn't whole, and a line that's missing from it proves nothing.
[When a log counts](../../.claude/skills/test-on-the-bench/when-a-log-counts.md) says how to judge one.

Now ask it once. Wait 35 seconds first, because it checks its parts every 30 unless set otherwise, and a real radar
counts only after a check finds it well. It listens to the Pi itself and nobody else, so ask from a second window
**on the Pi**:

```bash
curl -s http://127.0.0.1:5100/mcp \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"motion_get_presence","arguments":{}}}' \
  | grep -o '"radar":.*"leftOut":\[[^]]*\]'
```

An answer looks like this example:

```text
"radar":{"detected":true,"metres":1.2},"heat":{"detected":true},"leftOut":[]
```

A sensor that isn't working reads `null`, and `leftOut` names it and says why. That never means nobody is there. If
nothing is printed, leave out the `grep` line and read the whole answer: with both sensors down, the call is refused.

To ask from the PC, you need a tunnel. [The Eye on the bench](ask-the-eye-from-a-terminal.md#the-eye-on-the-bench) has it.

## When the camera is warm or stopped

When the camera is too warm it slows down. While nothing moves, all callers together get at most one photo a minute,
counted from the end of the last one. For ten minutes after a movement, and as long as somebody whom both sensors
noticed is still there, it takes one photo in ten seconds. Ask too soon and it says how many seconds are left. The chat
waits up to ten of them by itself and asks again. While the camera is busy, it asks again too, for eleven seconds.

None of this is a fault. The camera slows the same way when it can't read one of its two temperatures, the Pi's or the
camera's. The health then says `degraded`, with `overheated` or `heat_unread`.

When it is too hot, or can read neither, it takes no photo and the health says `unavailable`. A stopped camera comes
back by itself. Once it has been switched off for ten minutes and the Pi is cool, it takes one picture and throws it
away. The log then says:

> The camera was stopped, too hot or with nobody able to tell how warm it was. It has rested, so it took one picture
> by itself to read that. Nobody gets that picture.

If either chip was read too hot, the camera comes back only when that picture reads under 45 °C. Otherwise it waits ten
minutes more. It has to see the camera switched off, so where it can't read the power file, a stopped camera stays
stopped.

### See how warm it gets

From the PC you can have the warmth of a running Eye written down every ten seconds, for half an hour. Stay beside the
Eye all the while. From the repository's folder:

```powershell
dotnet run --project tests/Nagwag.Bench.Checks -- warming 30 eye-logs/eye.log
```

`30` is the minutes. `eye-logs/eye.log` is the Eye's log, in the folder of the account the chat logs in with, and only
the last 256 KiB of it are read each time, so a long log doesn't warm the Pi. Each line has both
temperatures, how busy the processor is, the free memory with the camera's own part after it, whether the Pi slowed
itself, and the movements counted since the test began. Each new movement is written as the Eye's log has it. An Eye with
no such line in its log shows a 0, and one with no log a question mark.

The camera's own temperature is there only while the camera is open. The test only reads, and it opens no camera. It stops
by itself when the camera reaches 48 °C, or when a temperature is missing three times in a row. It can't close the
camera: the Eye does that itself at 48 °C. This hasn't been tried on the real Eye yet.

### When only you can mend it

No code can mend these three today, only a person at the Eye. In all three the health says that `camera_module` is
`unavailable`.

| What happened | The reason in the health | What the log says | What you do |
|---|---|---|---|
| The camera's power file can't be read. It shows only once the camera was stopped, for heat or because it couldn't be closed, or once a broken camera waits while the Pi's temperature can't be read either | `overheated`, `heat_unread`, `cannot_close` or, for a broken camera, its own reason, such as `hardware_fault`, and it stays so | Nothing names the file | Stop the service. `cat /sys/bus/i2c/drivers/imx708/*-001a/power/runtime_status` must print `suspended`. If it doesn't, shut the Pi down, wait ten minutes, start it and read again. Still not: don't run the camera. Before you start the service again, do as [*Run it only as a try*](#run-it-only-as-a-try) says |
| A camera program can't be ended, or the camera stays on | `cannot_close` | One of: `A still failed: the program that takes it couldn't be ended, so it may still hold the camera. Every still is refused at least until it is gone.` `The camera can't be closed: …, number …, holds no memory in two looks and can't end. No picture is taken. Restart the whole Pi, not only the service.` `The camera stays switched on, though its program is gone. Every picture is refused until it is seen off and a trial picture has come back.` | Wait a minute. If it still says so, restart the whole Pi, not only the service. If it happens again, shut it down and unplug it |
| The watch over the camera's heat couldn't start | `heat_unread`, from the start on | `camera_module was marked down as heat_unread. Its driver said: …` | Start the service again. If it says so again, restart the Pi |

### Taking a picture straight on the Pi

Stop the service before anybody takes a picture straight on the Pi, with `rpicam-still` or `rpicam-hello`. A quick one
can go unnoticed, so do it always. The Eye looks at the camera every ten seconds. If it finds your program there, its
health says `in_use`, and at its next health check it goes to Fault. It starts nothing beside your program and ends
nothing of yours. About half a minute after your program is gone, it takes a trial picture and comes back.

## If it won't start

| What it says | What to do |
|---|---|
| `Permission denied` | Run the `chmod` in step 5 |
| `Couldn't find a valid ICU package` | Do step 2 |
| `The settings name no area for the camera` | Give `--Device:Area` |
| `Composition:Presence can't be read, so the device service did not start. …` | The word isn't `Pretend` or `Real` |
| `No setting takes …, so the device service did not start` | Correct the name it gives, or take that setting out, the environment variable too |
| `One value stands at …, where a group of settings belongs` | Something gives a whole group one value, often a variable of that name, such as `DEVICE`. `unset` it in this window, or write the setting under it that you meant |
| `The setting … holds nothing: it is null or an empty object` | Give the setting it names a value in `appsettings.json`, or take it out there, and it has its default |
| `Address already in use` | Something already uses port 5100, or the port you set, most likely another copy. `pgrep -af Nagwag.Devices.Service` finds one. Stop it with Ctrl+C in its window |
| `The setting … would give the device service an address of its own` | Remove that setting, the environment variable too. It listens on the Pi alone, by [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md) |

The camera's own refusals, and those of `Composition:Head`, are in
[its settings guide](set-the-camera-on-the-bench.md#if-it-wont-start).

---
[Docs index](../README.md) · Related: [Guides](README.md) ·
[Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md) ·
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md)
