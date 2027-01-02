# Run the bench runner on the Pi

> **How-to.** How to run the drivers' tests on the Eye's real parts, for someone alone beside the Pi. **The gate opens
> only when `NAGWAG_BENCH_RUN` is exactly `eye` and the mark names this board.** It hasn't been tried on a Pi yet.
> **Elsewhere:** what the tests are is in [the tests' page](../../../tests/README.md), and the sitting's ten starts are
> in [the plan's page for them][starts].

![Run the bench runner at a glance: what must be ready, one start, its end and teardown, and what you keep](diagrams/run-the-bench-runner-overview.svg)

The *bench runner* is the drivers' integration tests, built as a program. You publish it on the laptop, copy it to the
Pi and start it there. No SDK goes on the Pi. A *start* is one run of that program, and it keeps its readings in a
folder of its own.

The publish has been tried on a laptop. **Nothing on this page has been run on the Pi.** Where what you see differs from
what is written here, stop and write down what you saw.

![One start from top to bottom: publish and copy, check the Pi, start, wait within the limit, tear down or stop it by hand, read the end and copy the folder](diagrams/run-the-bench-runner-steps.svg)

## Have these ready

You need the Eye's Pi Zero 2 WH, with Raspberry Pi OS based on Debian 13, and a login called `nagwag-eye`. That is the
user name you give in Raspberry Pi Imager when you write the card, with SSH on. The first account made that way is
already in `gpio`, `dialout`, `video` and `sudo`. This page also takes `nagwag-eye` as the Pi's name on the network;
if yours has another, use it in place of `nagwag-eye.local`. **Check it first:** `ssh nagwag-eye@nagwag-eye.local id`
must name those four groups.

If the Pi already has another first account, log in with that one and type `sudo adduser nagwag-eye`, then
`sudo usermod -aG gpio,dialout,video,sudo nagwag-eye`, and log in again. That stays on the Pi, so whether to make that
second login is your own choice.

The PIR and the LD2410C radar are wired by
[connecting the PIR and the radar](../electronics/connect-the-pir-and-radar.md), which also sets up the radar's serial
port. The camera is on by [connect the bench camera](connect-the-bench-camera.md).

On the laptop you need this repository, the .NET SDK and PowerShell. The sitting has more checks of its own, written
in [the plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/N7.6-the-bench-runner.md). Do those too
before a real part is driven. The ten starts may be split over days, with S1 always first and again after a new publish;
they are on [step 9's page][starts].

## Publish it on the laptop

In PowerShell, from the repository's folder:

```powershell
git status --porcelain    # must print nothing: the Pi must run a commit, not loose changes
$commit = git rev-parse --short HEAD
$publish = "$env:TEMP\nagwag-runner-$commit"
Test-Path $publish    # False. If it says True, choose another name: the folder must be new
dotnet publish tests/Nagwag.Devices.Drivers.IntegrationTests -c Release -r linux-arm64 --self-contained true -o $publish
```

You should see the build succeed, with no `NETSDK1150` or `NETSDK1151`. Then see that each program carries .NET itself:

```powershell
Select-String 'includedFrameworks|"version"' "$publish\*.runtimeconfig.json"
```

You should see `includedFrameworks` once for each of three programs, `…IntegrationTests`, `…ScriptedRpicamStill` and
`…Service`, with .NET's versions under it. A program without that line can't run on its own, so copy nothing.

The runner's folder holds a copy of the service. Never start the service from there. The one start that runs beside the
service needs it published on its own, as the plan says.

## Copy it to the Pi

```powershell
ssh nagwag-eye@nagwag-eye.local "mkdir -p nagwag/$commit && ls nagwag/$commit"
```

The list must not show `runner`. If it does, an older copy is there, and `scp` would put yours inside it.

```powershell
scp -r $publish nagwag-eye@nagwag-eye.local:/home/nagwag-eye/nagwag/$commit/runner
$LASTEXITCODE    # 0. Anything else: the copy isn't whole
ssh nagwag-eye@nagwag-eye.local "chmod +x /home/nagwag-eye/nagwag/$commit/runner/Nagwag.Devices.Drivers.IntegrationTests"
```

## Check the Pi once

Log in as `nagwag-eye`, from the laptop:

```powershell
ssh nagwag-eye@nagwag-eye.local
```

Then, on the Pi:

```bash
uname -m; grep PRETTY /etc/os-release
id nagwag-eye
sudo -n true && echo ok
dpkg -s ca-certificates libc6 libgcc-s1 libgssapi-krb5-2 libicu76 libssl3t64 libstdc++6 tzdata | grep -E '^(Package|Status)'
command -v dotnet; ls -d /etc/dotnet /usr/share/dotnet /usr/lib/dotnet; env | grep DOTNET
command -v lsof pinctrl vcgencmd rpicam-still    # four paths
```

You should see `aarch64` and Debian 13, the groups `gpio`, `dialout`, `video` and `sudo`, and `ok`. A group more than
the four is fine. Each of the eight libraries says `install ok installed`; add a missing one with `sudo apt install` and
its name. The `dotnet` line finds nothing, so `ls` only says it can't find those folders. The last line prints four
paths. If `lsof` is missing, `sudo apt install lsof`.

If `sudo -n` says it needs a password, that is fine: type `sudo -v` and your password at the start of each part of this
page, never in a script. Stop if it says you aren't allowed to use `sudo`, or if `dotnet` is found.

Now see that the folder holds the commit you published, and that the program starts:

```bash
runner=/home/nagwag-eye/nagwag/<short commit>/runner
grep -ahoE '[0-9.]+\+[0-9a-f]{40}' "${runner:?}"/Nagwag.*.dll | sort -u
"${runner:?}/Nagwag.Devices.Drivers.IntegrationTests" --list-tests
```

The `grep` must print one line, such as `.1.0.0+` and then 40 letters and digits. What follows the `+` must start with
your short commit. After it the program lists its tests. That shows only that it starts: the list takes no notice of
`--filter`.

## The word and the board's mark

The gate asks two things of you. `NAGWAG_BENCH_RUN` must be exactly `eye`, and the start command gives it. The *mark*,
`Composition__BenchBoard`, is this Pi's own serial number. It lives in `/etc/nagwag/bench-runner.env`, which only you
write.

**A line in that file wins over `--setenv`** ([systemd.exec](https://www.freedesktop.org/software/systemd/man/latest/systemd.exec.html)),
and it reaches every start of the runner. So that one line is all it ever holds. The Eye's own settings live in another
file, `/etc/nagwag/eye.env`, and the mark never goes in there: the Eye refuses to start with it. `NAGWAG_BENCH_RUN` and
`NAGWAG_BENCH_OUT` never go in the runner's file, and neither does any other name: one such as
`DOTNET_DbgEnableMiniDump` would have .NET write the program's memory to a file when it crashes, and a picture may be in
that memory.

If the file isn't there yet, make it:

```bash
sudo install -d -o root -g root -m 0755 /etc/nagwag
tr -d '\0' < /proc/device-tree/serial-number; echo     # read the number here, and copy it by hand
sudo nano /etc/nagwag/bench-runner.env                 # one line: Composition__BenchBoard=<the number>
sudo chown root:root /etc/nagwag/bench-runner.env; sudo chmod 0644 /etc/nagwag/bench-runner.env
```

If an earlier version of this page had you put the mark in `eye.env`, move it once. This shows nothing of the number:

```bash
sudo sh -c 'cd /etc/nagwag && umask 022 && [ ! -e bench-runner.env ] && grep -q "^Composition__BenchBoard=" eye.env && grep "^Composition__BenchBoard=" eye.env > bench-runner.env && sed -i "/^Composition__BenchBoard=/d" eye.env' && echo moved
```

If it doesn't say `moved`, stop and look before you go on: `bench-runner.env` may be there already, or `eye.env` holds no
mark. Then close every window in which you loaded the old file, since it still remembers the mark.

Never write that number into a note, a log or a commit. This compares the two without printing either:

```bash
board=$(tr -d '\0' < /proc/device-tree/serial-number)
mark=$(sed -n 's/^Composition__BenchBoard=//p' /etc/nagwag/bench-runner.env)
[ -n "$board" ] && [ "$board" = "$mark" ] && echo same
```

It should print `same`. If it prints nothing, open the file again and check the line. Go on only once it says `same`.
Without the file, a start doesn't begin at all.

## Get ready for one start

After each login, paste the two lines that hide private values, from
[what never goes in](../../../.claude/skills/test-on-the-bench/what-never-goes-in.md). The second must print `1`, or
save no log.

A new login also loses `runner`, `out`, `filter` and `from`. Set `runner` again. If a start is still running or not yet
torn down, set the other three again too, to the same values, and don't make its folder again. `filter` is the line you
used, and `from`, the time the start began, is read back with `out=<its folder>; from=$(cat "${out:?}/logs/from.txt")`.

Every start gets a new folder, already made, with no `measurements.csv` in it. The runner refuses one that has the file.

```bash
runner=/home/nagwag-eye/nagwag/<short commit>/runner
out=/home/nagwag-eye/nagwag-bench/<yyyy-MM-dd>-<slug>
mkdir -p /home/nagwag-eye/nagwag-bench
mkdir "${out:?}" "${out:?}/logs"
```

If `mkdir` says the folder exists, you have used that name: choose another. On the sitting's first start, keep the line
that names the commit:

```bash
grep -ahoE '[0-9.]+\+[0-9a-f]{40}' "${runner:?}"/Nagwag.*.dll | sort -u | hide | tee "${out:?}/logs/commit.txt"
```

Then check that nobody holds a part, and read the board:

```bash
{ systemctl list-units --all 'nagwag-*'
  systemctl is-enabled nagwag-eye-bench
  sudo lsof /dev/gpiomem /dev/gpiochip0 /dev/ttyS0 /dev/media* /dev/video*
  sed -n 's/=.*//p' /etc/nagwag/bench-runner.env    # the names only, never a value
  sudo pinctrl get 15
  cat /proc/uptime
  uname -r; vcgencmd get_throttled; vcgencmd measure_temp
  grep -E '^(pswpout|oom_kill) ' /proc/vmstat
  grep -o 'psi=[^ ]*' /proc/cmdline; ls /proc/pressure/memory; cat /proc/swaps
} 2>&1 | hide | tee "${out:?}/logs/before.txt"
```

You want no `nagwag-` unit, `disabled` or `not-found`, and nothing from `lsof`. The file's names show
`Composition__BenchBoard` once and nothing else. If there is another name, don't start: take its line out first. Pin 15,
the radar's TX, reads `hi` with the radar joined. The first number of the uptime is over 60.

If something holds a part, stop it with `sudo systemctl stop` and its unit's name, never with `kill`. The one start that
is meant to meet a held part is in the plan. If `psi=` finds nothing and there is no `/proc/pressure/memory`, note
"memory pressure: not switched on".

### With the radar unheard, read its wire first

This is for a start with the radar unheard only, and with no other program running. Type `sudo -v` first, so a password
prompt can't come in the middle. Then type this, leave the room at once and stay out for two minutes:

```bash
sudo pinctrl set 24 ip pu; sleep 90; sudo pinctrl get 24 | tee "${out:?}/logs/radar-wire.txt"
```

It must read `lo`. If it reads `hi`, the wire is loose or the radar still sees something: look at the wire with the plug
out and read it once more. Don't start until it reads `lo`. It is the first row of
[step 19 of connecting the PIR and the radar](../electronics/connect-the-pir-and-radar.md#e-the-checks-by-the-session),
so compare it with that.

## Start it

Choose the filter and its limit. These are the empty room's, 8 cases. Be out of the room from a minute before the start
until it has ended. The filters, counts and scenes of every start are in [the plan's page for them][starts].

```bash
filter='Category=Bench&FullyQualifiedName~BenchEmptyRoomRig'
```

```bash
from=@$(date +%s); echo "$from" > "${out:?}/logs/from.txt"
sudo systemd-run --unit=nagwag-eye-runner --uid=nagwag-eye \
  --working-directory="${runner:?}" --service-type=exec --remain-after-exit \
  -p Restart=no -p KillMode=mixed -p TimeoutStopSec=60 \
  -p EnvironmentFile=/etc/nagwag/bench-runner.env \
  --setenv=NAGWAG_BENCH_RUN=eye --setenv=NAGWAG_BENCH_OUT="${out:?set out}" \
  "${runner:?}/Nagwag.Devices.Drivers.IntegrationTests" \
  --output Detailed --filter "${filter:?set filter}"
```

You get your prompt back, and the program runs on if your SSH window closes. `--output Detailed` is what shows a passing
case's output. The unit runs with `nagwag-eye`'s own groups, so the command names none. If it refuses because the unit
is already loaded, the last start wasn't torn down: do [the teardown](#tear-it-down).

## Wait for it, and know the limit

Count from the moment `systemd-run` gives you the prompt back. Longer than normal is no reason to stop: write it down
and wait. **Only the limit decides.** One scene is one start.

| What you started | Normal | Limit |
|---|---|---|
| Any start with the gate shut, or with the device held by another program (P6) | under 30 s | 2 minutes |
| One presence case or one camera case | under 30 s | 2 minutes |
| Two presence cases (P-S1) | under 30 s | 3 minutes |
| Two camera cases, the stopped still included (P-S2) | under 1 minute | 3 minutes |
| One scene's eight presence cases | under 1 minute, or up to 2 with a silent radar | 7 minutes |
| The camera's thirteen cases | 1 to 3 minutes | 13 minutes |
| The strip under a folder of photos (`BenchStripTests`) | 18 s for ten photos, 51 s for 43 | 8 minutes |
| The camera held open (`BenchOpenCameraTests`), one light | the minutes you asked for | those minutes and 3 more |
| Any other number of cases | not worked out | 60 s, plus 45 s for each presence case and 55 s for each camera case, rounded up to whole minutes |

The normal lengths are estimates but for the strip's, the only one timed on the Pi.

One case drives no part: `BenchStripTests` puts the Eye's strip under every JPEG in the folder `NAGWAG_BENCH_PHOTOS`
names, and is Ignored without it. It ends itself after five minutes. Its pictures go to `strips/` in the run's folder.

Follow it with `journalctl -fu nagwag-eye-runner -o short-iso`. Ctrl+C ends the following, never the runner. A quiet
screen in the first minute is no hang, and neither is one case's name staying for up to 75 s. If `journalctl` shows
nothing or speaks of permission, put `sudo` in front of it.

To wait for the end, with the start's own limit in place of `7m`:

```bash
timeout 7m bash -c 'while [ "$(systemctl show -p SubState --value nagwag-eye-runner)" = running ]; do sleep 2; done'; echo $?
```

`0` means the runner ended: go on with [the teardown](#when-the-runner-ended-by-itself). `124` means the limit has
passed: [stop it by hand](#when-you-have-to-stop-it-by-hand).

## Hold the camera open

Two cases open the camera and keep it open, `HeldOpen_InTheLight` and `HeldOpen_InTheDark`, at two pictures a second.
They are Ignored unless you say for how long, from 10 to 60 whole minutes. They need Louis's word that day, and somebody
beside the Eye all the time. **None of this has run on the Pi yet.**

Set the light yourself, since the case can't. One light is one start, in a new folder. Take one of these filters:

```bash
filter='Category=Bench&FullyQualifiedName~BenchOpenCameraTests.HeldOpen_InTheLight'
filter='Category=Bench&FullyQualifiedName~BenchOpenCameraTests.HeldOpen_InTheDark'
```

Then use the start command [above](#start-it) with one more line beside the other `--setenv`s:

```bash
  --setenv=NAGWAG_BENCH_HOLD_MINUTES=10 \
```

No picture is kept. If you want some, add `--setenv=NAGWAG_BENCH_KEEP_PICTURES=yes` too. Then one a minute goes to
`pictures/` in the run's folder, which is first closed to everybody but its owner.

The camera opens twice: once for the driver's proof, and once for the hold. The driver's own heat limits hold all the
while, and 48 °C for the camera or 70 °C for the Pi closes an open camera. Then the case reads Inconclusive, "it grew too
warm", and its numbers so far are kept. Don't start again before it has cooled for ten minutes.

These rows come in `measurements.csv` under the case's own name. The first four come every 30 seconds.

| Instrument | What it says |
|---|---|
| `pictures so far` | How many pictures the hold has given by then |
| `camera`, `Pi beside the camera` | How warm each chip is, in °C |
| `handles` | How many files, pipes and sockets the runner has open |
| `MemAvailable`, `VmRSS` | These stand under `pi-vitals`, once a minute: the free memory, and that of the runner and of `rpicam-vid` |
| `handles`, `MemAvailable` and `runner memory`, each `at the start` and `at the end` | The same before the camera is opened, and after it was closed |
| `held`, `pictures`, `longest gap` | The minutes from the first picture to the last, how many came beside how many should have, and the longest wait between two |
| `lightest picture`, `usual picture`, `heaviest picture` | How many bytes they weighed |
| `first picture after`, `light settled after` | How long both took from the moment the program was started. An empty one never came |
| `minutes to 45 C`, `47 C` and `48 C` | When the camera first was that warm. An empty one never was |
| `closing 1 killed`, `closing 2 killed` | How each program ended, the proof's first: `0` by itself, `1` killed, empty when nobody saw it go |

What you want to see: a longest gap well under 2000 ms, since a camera that is quiet for 2 seconds counts as lost, every
closing `0`, and as many handles at the end as at the start, but for a few. In the last ten minutes of an hour at least
1,080 pictures came. A `1` at a closing is a finding, though the case passes.

### The whole run of the open camera, in order

Do these on one day, each with its own folder and teardown, and stop at the first that surprises you.

1. Ten minutes in the light, and then ten in the dark.
2. An hour in the light, only once both of those stayed under 48 °C.
3. The service, killed while the camera's program can't answer.
4. The service, frozen for a short time.
5. The heat rule, with a lower limit.

**For 3 and 4 the service runs, not the runner.** Start it by
[Start the Eye on the Pi](../../../docs/guides/start-the-eye-on-the-pi.md), with the real camera and pretend sensors, and
add `--CameraFeed:KeepOpen=true` to its start line. The service opens the camera only for its proof at the start, for a
few seconds. So the lines below wait for that opening, and you paste them in a second window before you start the
service. Each needs the same user as the service, and `ps` must list no `rpicam-vid` before you begin.

**Killed while its program can't answer.** The camera's program is stopped, so it can't be asked to end, and then the
service is killed. Do it three times:

```bash
timeout 60 bash -c '
  until vid=$(pgrep -x rpicam-vid); do sleep 0.05; done
  service=$(ps -o ppid= -p "$vid" | tr -d " ")
  kill -STOP "$vid"; kill -9 "$service"; sleep 10
  ps -C rpicam-vid -o pid,ppid,stat,args'
```

It should print the heading alone: Linux ends the camera's program with its parent. An `rpicam-vid` still there is a
finding, and the camera is still on. End it with `kill -9` and its number, and see that it is gone. Then start the
service again, and see that it gets its first picture.

**Frozen for a short time.** While the service stands still, nobody reads how warm the camera is, and nothing of ours
ends the camera's program. So stay beside it, and never make it longer than these 30 seconds. The lines let it go again
by themselves:

```bash
timeout 120 bash -c '
  until vid=$(pgrep -x rpicam-vid); do sleep 0.05; done
  service=$(ps -o ppid= -p "$vid" | tr -d " ")
  trap "kill -CONT $service" EXIT
  kill -STOP "$service"; sleep 30
  ps -C rpicam-vid -o pid,ppid,stat,etime,args'
```

It should list the one `rpicam-vid`, which shows that a frozen service leaves it running. Look again ten seconds after
that. The service must have closed it, and be back by itself or say in its log why not. If the window closes before the
30 seconds are over, type `pkill -CONT -f Nagwag.Devices.Service`.

The service writes no line for a camera's program it had to kill, so the count of those comes from the runner alone.

**The heat rule with a lower limit.** No setting reaches the heat limits, so this takes a build of its own. It is the
one publish from loose changes, from a scratch copy of the repository that you delete afterwards. In its `HeatLimits.cs`
lower the camera's three numbers in `Highest`, and never raise one:

- **While the camera is open.** An open camera closes at `Warm`. Read how warm it was after two minutes of the ten in
  the light, and set `Warm` to that, `Stop` 1 higher and `Back` 2 lower. The hold must end by itself at about two
  minutes, as Inconclusive.
- **While the light still settles.** Set `Warm` 1 below the first `camera` row of that start, `Stop` 1 higher and `Back`
  2 lower. The first picture that says how warm it is must close the camera, though its light hasn't settled. That is
  the proof's own picture, so nothing is held open, the rows about the hold's pictures are missing, and the case is
  never Passed.

After each, `ps -C rpicam-vid` lists none. Copy that build into a folder of its own on the Pi, `runner-lower-limit`, and
delete it once both are done.

## Tear it down

Every start ends here, however it went. If this is a new login, paste the two hiding lines and set your names again
first, as [Get ready for one start](#get-ready-for-one-start) says.

### When the runner ended by itself

Do these six in this order.

**1. Make sure it has ended.** This must read `exited`, `failed` or `dead`:

```bash
systemctl show -p SubState --value nagwag-eye-runner
```

Don't go by `systemctl is-active`. It says `active` while the runner runs, and still says it after the runner has
exited.

**2. Keep what systemd knows about the run.**

```bash
systemctl show -p LoadState,ActiveState,SubState,Result,ExecMainCode,ExecMainStatus,NRestarts,MainPID,InvocationID,ControlGroup \
  nagwag-eye-runner | hide | tee "${out:?}/logs/show.txt"
systemctl show -p ExecStart,Environment,ExecMainStartTimestamp,ExecMainExitTimestamp \
  nagwag-eye-runner | hide | tee -a "${out:?}/logs/show.txt"
```

It counts only if it says `LoadState=loaded`. The second command keeps how the runner was started and how long it took.

**3. Look for anything left running.**

```bash
group=$(systemctl show -p ControlGroup --value nagwag-eye-runner)
{ [ -n "$group" ] && cat "/sys/fs/cgroup$group/cgroup.procs" || echo "no group, so none"; } 2>&1 | hide | tee "${out:?}/logs/leftovers.txt"
```

"no group, so none", a missing file or an empty one all mean nothing is left. If it lists numbers, ask who each one is:

```bash
ps -o pid,user,comm,args -p <each number>
```

Anything still listed after the runner has exited is a finding for the run's README. An `rpicam-still` there is a camera
fault: decision record 0004 calls it "a process that can't be reaped".

**4. Stop the unit, then keep its journal.** Stopping kills anything that was left.

```bash
sudo systemctl stop nagwag-eye-runner
sudo journalctl -b -u nagwag-eye-runner --since "${from:?}" -o short-iso-precise | hide > "${out:?}/logs/journal.log"
```

Then see whether the Pi's own log lost anything:

```bash
sudo journalctl -b -t systemd-journald -o short-iso-precise |
  grep -E 'Journal (started|stopped)|Suppressed [0-9]+ messages from' | hide | tee "${out:?}/logs/journald.txt"
```

You should see the "Journal started" of this boot, which shows that the search works.

**5. Clear a failed unit.** Only if step 2 read `ActiveState=failed`:

```bash
sudo systemctl reset-failed nagwag-eye-runner
```

**6. Check that nothing is left.**

```bash
{ systemctl list-units --all 'nagwag-*'
  systemctl is-enabled nagwag-eye-bench
  systemctl is-active nagwag-eye-bench
  vcgencmd get_throttled; vcgencmd measure_temp
  grep -E '^(pswpout|oom_kill) ' /proc/vmstat
} 2>&1 | hide | tee "${out:?}/logs/after.txt"
sync
```

The first command must list no units. `is-enabled` must read `disabled`, or `not-found` on a Pi where the bench unit was
never installed. `is-active` must read `inactive`. Only then copy the folder off the Pi, so that nothing is still
writing to it.

### When you have to stop it by hand

Do this only once the limit has passed, except in S9, the start that is stopped on purpose, which begins at step 3 (said
below). The order matters, because some of it can only be read while the runner still runs.

**1. Keep what it looks like now.** Run the commands of steps 2 and 3 above while it is still running. An
`rpicam-still` or `rpicam-vid` listed now is no finding, since the run hasn't ended.

**2. Stop it.** For an ordinary stop by hand, wait first, 10 s at most, until `ps -C rpicam-still` lists none, and then
stop. Two starts don't wait: S9, since it stops during a still on purpose, and a camera that is held open, since its
`rpicam-vid` runs until the hold is over.

```bash
sudo systemctl stop nagwag-eye-runner
```

The runner ends at once, with no clean-up of ours, and systemd kills what it had started. The run reads Inconclusive,
"the runner was stopped by hand".

**3. See that nothing still holds a part.**

```bash
ps -C rpicam-still,rpicam-vid -o pid,ppid,stat,args
sudo lsof /dev/gpiomem /dev/gpiochip0 /dev/ttyS0 /dev/media* /dev/video*
```

You want no process and no holder. An `rpicam-still` still there is a camera fault: restart the Pi before any new start,
but only after step 6 and the copy, so that the logs of step 4 are saved first.

**4. Keep the journal, and set the readings aside.**

```bash
sudo systemctl stop nagwag-eye-runner
sudo journalctl -b -u nagwag-eye-runner --since "${from:?}" -o short-iso-precise | hide > "${out:?}/logs/journal.log"
mv "${out:?}/measurements.csv" "${out:?}/logs/measurements-voided.csv"
```

The `stop` may answer that the unit isn't loaded. After a stop by hand that is normal. The readings have no
`vitals ended`, which is why they are kept as voided. The `mv` finds no file if the start never wrote one.

Then see whether the Pi's own log lost anything:

```bash
sudo journalctl -b -t systemd-journald -o short-iso-precise |
  grep -E 'Journal (started|stopped)|Suppressed [0-9]+ messages from' | hide | tee "${out:?}/logs/journald.txt"
```

Do this before any restart of the Pi. `-b` shows only the boot you are in, so after a restart neither log command shows
this run.

**5. Clear a failed unit.** Only if this now reads `failed`, do step 5 above:

```bash
systemctl show -p ActiveState --value nagwag-eye-runner
```

**6. Check that nothing is left,** with step 6 above. Your next run gets a new folder. This run has no end
to read, so go on with [Copy it off](#copy-it-off-and-what-you-may-keep).

What a stop by hand leaves behind has only been read from source code. The plan tries it once, as `P-S3`, with a still
open. **Until P-S3 has passed, restart the Pi after every stop by hand,** once these six steps are done and the folder
is copied off. If P-S3 comes out Failed, that stays the rule until it is settled.

**Between S9 and S10 you don't restart the Pi.** S9 is the start that is stopped in the middle, and S10 the one after
it. Those two starts are P-S3 itself. A restart frees the camera whatever the stop left behind, so S10 would then prove
nothing. In S9, P-S3's own command stops the runner before the limit, so begin at step 3 above. That command and what it
must print are on [the page for a stop during a still][still]. Restart after S9 in two cases only:

- **The stop left something:** a still or a holder is there, or P-S3's two times are more than 2 seconds apart. Here
  systemd ends the still, not our driver, so the 9 seconds a photo may take after a call-off don't count. P-S3 has
  Failed, and S10 isn't done as its second half. If `measurements.csv` does end with `vitals ended`, our own clean-up
  ran after all: that is Inconclusive, and it goes to the embedded engineer.
- **The stop missed the still:** P-S3's output lists no camera, or the still wasn't the runner's. That is Inconclusive.
  Do S9 once more after the restart, in a new folder, and then S10.

## Read the end

```bash
grep -E 'total:|failed:|succeeded:|skipped:' "${out:?}/logs/journal.log"
tail -n 1 "${out:?}/measurements.csv"
cut -d, -f1 "${out:?}/measurements.csv" | sort | uniq -c
```

For a presence start, run these two as well:

```bash
grep -oE '[^ ]+Z said at the start: .*' "${out:?}/logs/journal.log" | sort -u | cut -d' ' -f2- | sort | uniq -c
grep -E '_line_unreadable|heat_sensor_(stuck_high|locked_out)|radar_(silent|frames_refused|noise_detection|cross_check_failed|line_lost)' "${out:?}/logs/journal.log"
```

**Count the cases by `total:`.** It must be the number of cases your filter picks, 8 for one scene. Never go by the exit
code: it is 8 when every case was Ignored, and 8 when the filter found nothing. Never count with `--list-tests` either.

**The last line of `measurements.csv` must say `vitals ended`.** If it doesn't, the Pi's heat and memory weren't all
kept, even when the run says it passed. Keep the file as `logs/measurements-voided.csv`, with the `mv` line of
[a stop by hand](#when-you-have-to-stop-it-by-hand). A start whose every case is Ignored writes no file at all.

**Then compare that line's two numbers.** The first is how many times the Pi's heat should have been read, the second
how often it was. If the second is a little lower, write both in the README under *Not measured*. If it is `0` or empty,
the heat was never read: keep the file as voided in the same way, and write "the Pi's heat" under *Not measured*. The
cases keep their own results, and the start isn't repeated for it. Before the next start,
`cat /sys/class/thermal/thermal_zone0/temp` must print a number.

The `case_id` column says which scene ran, since all three presence scenes print the same case names. Every row but the
`pi-vitals` ones must name your start's own rig.

**For a presence start, read what the two sensors said.** Each case whose sensors started writes one such line, and a
case that never got that far has none. The first of the two presence commands counts them by what they say. A pin
whose wire is loose reads as someone there, so a PIR that isn't connected still passes every case, and only these lines
give it away. The PIR is `heat_sensor` in them.

| The scene | What must be said |
|---|---|
| The empty room, with fans off and curtains still | The PIR says `nobody` every time. The radar says `nobody` at least once, which proves its output wire, since a loose one says `someone` every time. If it isn't all eight, write the count in the README |
| Someone there. Let them move about, since a PIR sees only movement | The PIR says `someone` at least once, and the radar every time |
| The radar unheard | The radar says `someone` every time, or the case about its distance proved nothing. This doesn't prove the radar's output wire: a loose one says `someone` too. The read of pin 24 just before the start does |

If it isn't so, the scene is Inconclusive in the README, whatever the runner printed. Look at the wires with the plug
out, and do it once more in a new folder. If it says the same again, that is a finding.

The second command should print nothing. A line there is a pin or a sensor lost on the way, and its case is Failed in
the README even when the runner says Passed.

**"Nothing" and "every time" count only if no line was lost.** First, `total:` is there, with the right number. If it
isn't, the start is *Not measured*, as the table below says. Then two more things. There is at least one `said at the
start` line for each case that passed, since no case passes without writing one. And in `logs/journald.txt` nothing is
newer than this start: no "Journal started" or "Journal stopped", and no "Suppressed … messages from
nagwag-eye-runner". If one of these two isn't so, the scene is Inconclusive, and you do it once more in a new folder. A
fault that you do see is Failed all the same.

| You see | What it means | What you do |
|---|---|---|
| Passed, counted in `succeeded:` | The real part kept that check. For the sensors, both pins could be read when the case began. It doesn't say that the PIR noticed anybody | For a presence start, read what the sensors said, above |
| Failed, counted in `failed:` | A part is missing or misbehaved, a pin couldn't be read, or something wasn't left stopped and free. One that says `the reading … hadn't ended at its deadline` means the Pi's own process files hung, not the sensor or the camera | Keep the output. Never repeat it until it passes |
| Inconclusive, printed among the skipped, naming who holds the part | The part was held, or nobody could tell | If you didn't expect it, find the holder and run it once more, in a new folder |
| Inconclusive, `spent by` another case | That case left the part unfit, so this one never ran. In the README it is `Not run` | Look at the named case first |
| Ignored, naming `NAGWAG_BENCH_RUN` or `Composition__BenchBoard` | The gate is shut | Check the start command, then the mark |
| *Not measured*: the wrong `total:`, or another rig's name in `case_id` | The start didn't run what you asked | Find out why before any later start |

If a case says a child the driver couldn't reap may still hold the camera, look with `ps -C rpicam-still`. An
`rpicam-still` there means you restart the Pi before the next start.

## Copy it off, and what you may keep

The repository is public. Before you copy or commit anything, follow
[what never goes in](../../../.claude/skills/test-on-the-bench/what-never-goes-in.md). The run's folder under
`hardware/eye/bench/`, its README and its rows about the radar are set out in
[the bench skill](../../../.claude/skills/test-on-the-bench/SKILL.md).

Then, on the laptop, once the teardown is done:

```powershell
scp -r nagwag-eye@nagwag-eye.local:/home/nagwag-eye/nagwag-bench/<yyyy-MM-dd>-<slug> <a folder on the PC>
```

**No camera picture is kept** but by `BenchStripTests`, which keeps the photos you gave it, with their strip, and by a
camera that is held open, one a minute, when the start asked for them. A still
goes to the check that asked for it, and nowhere else. No camera's alarm is built
yet, and the runner builds none. So "the camera's alarm relies on no reader" (and on no LED, button or microphone) holds
in the runner only because there is no alarm here. No bench run proves it; the alarm's own plan does.

---
[Docs index](../../../docs/README.md) · Related: [Eye guides](README.md), [the tests' page](../../../tests/README.md), [bench evidence](../bench/README.md), [decision record 0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md)

[starts]: https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/picks/test-engineer/n7.6-step-9-starts.md
[still]: https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/picks/test-engineer/n7.6-a-stop-during-a-still.md
