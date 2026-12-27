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

4. **Copy it to the Pi.** If an older copy is there, stop it first, and remove it on the Pi with `rm -r ~/nagwag-eye`.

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
   to keep its own name. Keep the `| tee`. Don't send the log straight to a file with `>`: if the card fills up, a later
   line could hold the service still.

6. **See that it runs**, by [the log and one question](#see-that-it-runs).
7. **Stop it** with Ctrl+C in its own window. The log's last line should be `Application is shutting down...`, and then
   your prompt comes back. The `-i` in `tee -i` is what keeps that last line. A program that a shell without job control
   puts in the background, as over `ssh`, ignores SIGINT from its start. So if you started it that way, send it SIGTERM,
   which `kill` does, with the number `pgrep -af Nagwag.Devices.Service` shows.

   Closing the window, or losing the SSH line, stops the Eye the same orderly way. With `tee` the log's last lines are
   then lost. An Eye you started with `nohup` runs on. If the service crashed, or wouldn't stop, look with
   `pgrep -af rpicam` before you start it again. If a line comes back, wait 10 seconds and look again. If it is still
   there, restart the Pi.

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

Three things in the log tell you:

| Look for | What it means |
|---|---|
| `Now listening on: http://127.0.0.1:5100` | It is listening, on the Pi alone. It answers once its parts are proved, at most 15 seconds later |
| `The device service is starting with these parts pretend: …` | The parts that are **not** real. With the real PIR and radar, `radar` and `heat_sensor` (the PIR) are missing from it. With the real camera, `camera_module` and `head_position` are |
| `This Eye has no motors, so it offers no turning.` | It was started with `Composition:Head=None`, as the real camera must be |
| `The radar sent enough good frames in a row` | The real radar is talking |

`The lights are locked out` is normal: no folder is named for their protection history.

`… message(s) dropped because of queue size limit` means that nobody read the log for a while, as when a window hangs.
The Eye kept running and left those lines out. So the log isn't whole, and a line that's missing from it proves nothing.
[When a log counts](../../.claude/skills/test-on-the-bench/when-a-log-counts.md) says how to judge one.

Now ask it once. Wait 35 seconds first, because it checks its parts every 30, and a real radar counts only after a check
finds it well. It listens to the Pi itself and nobody else, so ask from a second window **on the Pi**:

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

## If it won't start

| What it says | What to do |
|---|---|
| `Permission denied` | Run the `chmod` in step 5 |
| `Couldn't find a valid ICU package` | Do step 2 |
| `The settings name no area for the camera` | Give `--Device:Area` |
| `Failed to convert configuration value … at 'Composition:Presence'` | The word isn't `Pretend` or `Real` |
| `No setting takes …, so the device service did not start` | Correct the name it gives, or take that setting out, the environment variable too |
| `One value stands at …, where a group of settings belongs` | Something gives a whole group one value, often a variable of that name, such as `DEVICE`. `unset` it in this window, or write the setting under it that you meant |
| `The setting … holds nothing: it is null or an empty object` | Give the setting it names a value in `appsettings.json`, or take it out there, and it has its default |
| `Address already in use` | Something already uses port 5100, most likely another copy. `pgrep -af Nagwag.Devices.Service` finds one. Stop it with Ctrl+C in its window |
| `The setting … would give the device service an address of its own` | Remove that setting, the environment variable too. It listens on the Pi alone, by [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md) |

The camera's own refusals, and those of `Composition:Head`, are in
[its settings guide](set-the-camera-on-the-bench.md#if-it-wont-start).

---
[Docs index](../README.md) · Related: [Guides](README.md) ·
[Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md) ·
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md)
