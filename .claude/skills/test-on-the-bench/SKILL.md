---
name: test-on-the-bench
description: Checks Nagwag hardware measurements on the bench. Use when asked to compare a real device with its pretend twin. Holds the checks, evidence and handover.
---

# Test on the bench

Compare a real device with its pretend twin. Record the result in the existing part write-up.

1. Use an approved setup within documented limits. Stop on an unsafe or unexplained condition.
2. A simulation or a missing reading leaves the physical claim open.

## Steps

1. Read the current maker instructions for this revision and the instrument specifications online. Identify the requirement and its acceptance range before the run.
2. Record unit, firmware, fixture, instrument, calibration status, units and conditions. Replay the same input on the twin and the device where possible.
   Say how the program under test was started, what else could change its settings, and what proves what really ran.
3. Keep the raw observation, timestamp, expected value and deviation. Use repeat results from planned runs
   and identify changed conditions. Otherwise mark repeatability unverified and name the next relevant check.
   What may be taken out of a committed log is under [*What never goes in*](#what-never-goes-in).

## Compare equivalent runs

Match hardware, firmware, calibration, inputs and clock reference to the planned comparison. Label differences before attributing a mismatch to the driver. Hand the builder (the software engineer for a driver, the electronics or mechanical engineer for the hardware) a reproducible input and expected observation through the orchestrator.

## Each input line

For every line a board reads, such as a button, a sensor output or a switch, write this down before the run and fill it
in from the bench:

- What an open wire reads under each pull: the pull-up, the pull-down and none.
- Which way that reading fails against [decision record 0006][n0006]: a line that reads quiet when its wire is cut
  can keep the house asleep, which the sensors may never do.
- The longest the line can sit high and the longest it can sit low in normal use, and what the code does at each.
- How it behaves at power-up, before the code has set the pin.
- What the line reads when the part behind it is dead, and what notices.

## Write each case

In the order you meet the questions, from what the case does to how it is judged.

- If a case takes a fitting apart, run it before the cases that rest on that fitting.
- A case that sends two parts to the same place can't show that their wires are crossed. Move one alone.
- To prove a lost part is noticed, first look in its maker's schematic for a supply or enable line the system already
  switches. Unplug only with the power off, never with it on. Name the safe way first, with the electronics
  engineer's yes.
- Before you call a real fault untestable, look for a setting in the maker's own software that makes the same failure.
- For each line we drive, write down the shortest high and the shortest low the part behind it needs.
- For a force on a lever, write down the distance from the shaft to where it pulls, not the part's length. A test that
  hangs a weight checks that the weight hangs free.
- Write a wait as the event it waits for, never as seconds alone, and name the sensor that must be well for that event
  to come.
- For each state or note a case waits for, name the log line or the reply that shows it, and copy its words.
- For each log line a case waits for, name the code that writes it, and check that it writes it in that state. List
  every line that can follow a fault from the message enums themselves, the ones that name no part too.
  "No fault in the log" counts only after the moment the line would have been written.
- Give each powered case its own time with the power in, worked out from its waits. When a test's time is shortened,
  rework every mark that counts a change over that time.
- Where a protection counts from an act, note the time before the act.
- Check that what an instrument reads exists at the moment the case runs.
- For each scale or mark, name the step that sets its zero, and check that it comes before the case.
- For a case judged by eye, say what the eye sees move, how big that is, and how anyone knows which way is right.
- Name a pass by what was reached, never "safe". Say what the meter must show when it works, so a dead reading ends the
  case.

## Before the power goes on

- Rehearse with the parts that will be missing, and say what stands in for each wait.
- Say how the person at the plug starts a case and hears the time, without leaving the plug or trusting a chat.
- For each stop rule, name who sees it, on what, and what happens if that goes quiet. Tie a guard to what it guards,
  so that the guard's death stops the run. Give the person at the plug no other job.
- Try a guard on what the last case left behind, such as a pulse left on by a kill, or a failed unit still in memory.
- The first start of a new part is watched by the instrument that shows its fault fastest.

## Bench and live-driver evidence is committed, one folder per run

Louis, 2026-12-21: "all testting photos and results must be put in a folder structured and commited".

It lives at `hardware/<device>/bench/<yyyy-MM-dd>-<slug>/`, the date being the run's start in UTC and the slug the
part and what was tried (`2026-12-21-pir-radar-live`). `hardware/<device>/bench/README.md` is the index, a table with
one row per run: folder, parts, plan step, revision, verdict.

A run folder holds:

- `README.md`, a record and not a story: a table. It names the plan step and the repository commit under test, the
  unit, OS and firmware, the build or composition setting, how the program was started and what proves what ran, the
  wiring revision, and the instruments with their calibration status. It gives the conditions, the clock reference (UTC), the operator, and the start and end in UTC
  written with `Z`. Its headings are *Unit*, *Instruments*, *Cases* and *Not measured*. The case table has one row
  per acceptance case: id, stimulus, expected, observed, evidence file, and a verdict that is exactly `Passed`,
  `Failed`, `Inconclusive` or `Not run`. A row says `Passed` only with an observation and an evidence file, and a
  case that was only simulated says `Not run` and names the twin test. *Not measured* says what was not measured and
  which revision must be retested.
- `measurements.csv` (optional), one row per reading: `case_id,repeat,utc,instrument,unit,expected,observed,deviation,verdict`.
  Times are UTC with `Z`, and an unknown reading is left empty, never 0.
- `twin-differences.md`, always present, one row per difference from the pretend twin: case, twin, device,
  difference, and its explanation or the link to its investigation. A run with none says "none found" and names the
  cases compared.
- `photos/`, and `logs/` for run files and the service log. A text file is `.log` or `.txt`, and git takes both here.
  The repository is public, so before the commit each file is looked at for everything under
  [*What never goes in*](#what-never-goes-in). Each case's README row names the files that prove it.

Photo and file names have no spaces: `<case-id>_<yyyyMMddTHHmmssZ>[_<trigger>].jpg`, for example
`pir-trigger-1m_20261221T103005Z_both.jpg`. The case id and the trigger are lowercase, and the UTC timestamp keeps
its `T` and `Z`. The 2026-12-20 baseline keeps the camera's own names, as the record.

Size: a photo is a JPEG or PNG of at most 3 MB, so set the capture size at the camera and don't edit afterwards. A log
over 5 MB is gzipped (`.log.gz`). A file still over 5 MB, such as a 24-hour soak log, stays on the Pi or on Louis's
machine, and the run README records its name, size, sha256 and counts. Over about 25 MB of new evidence in one run, or
about 50 MiB in one file, goes to Louis before the commit. Git LFS is not used.

### What never goes in

Never committed: raw or recorded audio ([decision record 0018][n0018]); keys, tokens, passwords and SSH material;
EXIF location data; stills with a person other than Louis, unless he says yes. Nor is a board's serial number, a
network or Bluetooth address, a device's name that holds part of one, or a picture that shows one or a square code.

Only a key, a token, a password, an address, a serial number or a name holding one is taken out of a log, with
`[removed]` in its place. No other line is dropped, and the README says what was removed. The unfiltered log may stay on
the Pi, outside the folder that is copied off, until the run is merged, and is then deleted.

So a log is filtered on the Pi, before it is copied off. These two lines are pasted at each login:

```bash
hide() { sed -E -e 's/((macaddr|serial|token|password|secret|psk|api[_-]?key)[[:space:]]*=[[:space:]]*)("[^"]*("|$)|\x27[^\x27]*(\x27|$)|[^[:space:]]+)/\1[removed]/Ig' -e 's/(serial([ _-]?number)?"?[[:space:]]*[:=][[:space:]]*"?)[0-9a-f]{8,16}(\.?([^.[:alnum:]_]|$))/\1[removed]\3/Ig' -e 's/\b[0-9a-f]{2}([:-])([0-9a-f]{2}\1){4}[0-9a-f]{2}\b/[removed]/Ig' -e 's/[0-9a-f:]*ff:fe[0-9a-f]{2}:[0-9a-f]{1,4}/[removed]/Ig' -e 's/(HLK-LD24[0-9A-Z]*[_-])[0-9A-F]{4}\b/\1[removed]/Ig' -e "s/[0-9a-f]{0,8}$(tr -d '\0\n' < /proc/device-tree/serial-number | tail -c 8 | grep . || echo no-number)/[removed]/Ig"; }
tr -d '\0\n' < /proc/device-tree/serial-number | hide | grep -cxF '[removed]'    # must print 1
```

If the second line doesn't print 1, nothing is saved or copied. Then each log is saved through it:
`hide < <unfiltered log> > <run folder>/logs/<name>.log`.

It takes out the value of a named secret written with `=`, an address written with `:` or `-`, the `ff:fe` kind of IPv6
address too, 8 to 16 hex digits straight after `serial` or `serial number`, a radar's name with its tail, and the Pi's
own serial number. It leaves three things for `RunPrivacyTests` to find: a quoted name with a colon, as JSON writes a
secret, a `Bearer` token and a private key.

Neither can see a picture; a secret with no name beside it, under another name such as `passphrase`, `pwd` or `key`, or
after a plain colon or only a space; the later words of a secret without quotes; a secret in escaped JSON; another part's
serial number, unless it is 8 to 16 hex digits straight after `serial` or `serial number`; an address with its pairs
joined by anything but `:` or `-`, or by nothing; a home network address; a Wi-Fi name; or the name of any device but a
Hi-Link radar. The test also passes a secret of under eight characters. So a person still looks for all of these.

The filter can take too much. A frame joined by `-` or `:` loses its first six bytes, and six numbers joined by `-`, such
as `10-30-05-10-31-05`, go too. After a secret's name, `macaddr` or `serial` and an `=`, everything to the next space
goes, so `serial=deadbeef,pan=12.5` loses the angle. The unfiltered log on the Pi still has it. The patterns have been
tried on made-up lines, and the part that reads the Pi's number hasn't been run on a Pi yet.

Before the commit, `git add --dry-run <run folder>` shows whether git takes every file of the run: on a new folder, a
file it doesn't list is one git leaves out. Before the push, `Nagwag.Rules.Tests` is run whole with the run folder in
place, since GitHub's check runs once the text is public.

### What the run proves

A passed case is claimed only from the run record, and a simulated or pretend result is labelled as such. The lasting
differences from the twin move into the part's project doc and write-up (rule 8) when the part closes, and the run
folder stays as the evidence. A step with a bench case commits its run folder on the same push as the step.
A bench run also updates the part's row in [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md).

The repository is public, and photos are committed to it. Louis, 2026-12-21, asked whether that suits: "who cares".
So a still is published, which is why a stranger's face stays out. The visibility is still checked by hand
([tests.md](../../rules/tests.md#what-is-still-checked-by-hand)).

## Checks

If uncertainty crosses the limit, mark inconclusive. Explain every twin mismatch or leave a linked investigation. Keep adverse results.

## Handing it over

Give /finish-a-step the record and next check. Preserve repeatable cases for automated regression where useful.

## An example

For the Eye camera, pair the planned capture with its replay. Record whether a frame arrived and the measured duration. A replay alone leaves both physical observations open.

## References

- [NASA product integration](https://www.nasa.gov/reference/5-2-product-integration/)
- git's [gitignore](https://git-scm.com/docs/gitignore) and [git add](https://git-scm.com/docs/git-add): an ignored
  file is skipped without a word when its folder is added, and `--dry-run` adds nothing

- [Eye build, electronics parts](../../../hardware/eye/electronics/parts.md)
- [NIST measurement traceability](https://www.nist.gov/metrology/metrological-traceability) and [NASA verification](https://www.nasa.gov/reference/5-3-product-verification/)

[n0006]: ../../../docs/adr/0006-what-nagwag-may-do-alone.md
[n0018]: ../../../docs/adr/0018-raw-audio-never-leaves-the-camera-by-default.md
