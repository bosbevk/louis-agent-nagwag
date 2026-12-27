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
- A case that sends two parts to the same place can't show that their wires are crossed. Move one alone, or give two
  parts of one kind different inputs, and say which reading would swap.
- To prove a lost part is noticed, first look in its maker's schematic for a supply or enable line the system already
  switches. Unplug a part only with the power off, never with it on. Name the safe way first, with the electronics
  engineer's yes.
- Before you pull the device's own plug on purpose, make data that stands in for real data, or claim that something
  private is never on a card, read [plugs-stand-ins-and-private-data.md](plugs-stand-ins-and-private-data.md).
- Before you call a real fault untestable, look for a setting in the maker's own software that makes the same failure.
- For each line we drive, write down the shortest high and the shortest low the part behind it needs.
- For a force on a lever, write down the distance from the shaft to where it pulls, not the part's length. A test that
  hangs a weight checks that the weight hangs free.
- Write a wait as the event it waits for, never as seconds alone, and name the sensor that must be well for that event
  to come.
- For each state or note a case waits for, name the log line or the reply that shows it, and copy its words.
- For each log line a case waits for, name the code that writes it, and check that it writes it in that state. List
  every line that can follow a fault from the message enums themselves, the ones that name no part too.
  A pass because a line is missing counts only by [when-a-log-counts.md](when-a-log-counts.md).
- Give each powered case its own time with the power in, worked out from its waits. When a test's time is shortened,
  rework every mark that counts a change over that time.
- Before you set a timing mark, work out how far luck alone moves the result, or the difference where two runs are
  compared. Take enough samples that the mark is at least twice that. Four times the samples about halve the luck.
  For something that must never happen, *n* clean tries show only, with about 95% sureness, that it is rarer than 3 in
  *n*. Write that number beside the pass.
- Where a protection counts from an act, note the time before the act. A mark counted from a baseline says when that is
  taken, and that it isn't taken again. Say how old a room reading may be before a mark is counted from it.
- A case that times how soon something becomes true first makes it untrue, and its log shows that it was.
- A log read after a second start begins at that start's own time, so the first one's words can't answer for it.
- When a setting is added to a start, ask which older builds are still started that way, and whether they refuse it.
- When a part's resting state changes, go through every case and script for the state it starts from, not only the one
  it ends in. When a new protection stops something by itself, list every watchdog and case that reads that stop as a
  fault.
- Check that what an instrument reads exists at the moment the case runs.
- For each scale or mark, name the step that sets its zero, and check that it comes before the case.
- For a case judged by eye, say what the eye sees move, how big that is, and how anyone knows which way is right.
- Say for each reading whether it shows what was asked for or what the hardware did.
- For a reading that should be about zero, first prove that both leads touch.
- For each clip, name what is one slip away and what that does.
- Name a pass by what was reached, never "safe". Say what the meter must show when it works, so a dead reading ends the
  case.

## Before the power goes on

- Rehearse with the parts that will be missing, and say what stands in for each wait.
- Say how the person at the plug starts a case and hears the time, without leaving the plug or trusting a chat.
- For each stop rule, name who sees it, on what, and what happens if that goes quiet. Tie a guard to what it guards,
  so that the guard's death stops the run. Give the person at the plug no other job.
- Try a guard on what the last case left behind, such as a pulse left on by a kill, or a failed unit still in memory.
- The first start of a new part is watched by the instrument that shows its fault fastest.
- A line that may ask for a password, such as `sudo` or `ssh`, is pasted alone, or the next pasted line lands in the
  password's place. No command a person pastes holds a placeholder. A step that can fail says what must stay as it is
  until Claude has looked.

## Guards, stand-ins and scripts

A bench script and its guards are code that can fail too, so they are tried before they are trusted.

- A stand-in behaves as the real thing is documented to, never as the script expects. It can also ignore a stop or give
  no answer, so try both: a stop tried only on something that ends at once is half proved. When a case times something,
  give each pretend part the real one's time, on the same kind of thread.
- A trial runs the real script, never a copy of its lines.
- Run each safety trial once against the text without its mend, and see it fail. For each planted fault, say what it
  does not reach, so nobody reads the case as proof of that.
- Interrupt a start and an end halfway, and look 5 s later at what still runs. Try each clean-up in every state the case
  can be in, a frozen one too. To try a leftover process, start it in a session of its own, or it may end with the script
  that made it. A program told to stop isn't proof that the part is off. After each end, look that no thread stays in D
  state and that the part reads as powered down, with a wait that is bounded.
- Write every shell name a command needs as `${name:?}`, since a new login loses them and an empty one runs on.
- A guard's helper ends with the thing it guards, not with the script, and a lock shows there is only one. A script that
  notes when something ended also notes when it last saw it alive. Before a guard gets another rule, ask which of its
  rules the system's own supervisor can hold.
- Never excuse a missing guard with the thing the case is there to prove. When a guard is left out of a case, list what
  else it wrote or timed, and say what does that now.
- A new load tried beside a running part is paced as the real one will be. Count its processor time as well as its
  waiting time, and leave room in the memory limit for what the trial leaves out.
- When two programs start together, write down which must be ready first, by how much, and what shows it.
- Before a script reads a part the driver also reads, find out whether they share a wire or a lock, and what a late
  answer does to the driver. For a chip several readers share, ask what each failed call may have left running, and what
  the next reader would then take as its own.
- A script that excuses a word after a planned fault matches the whole word where it stands, and has a trial in which a
  worse fault carries that word too. The same day, go through the person's stop rules: give the person one sentence, and
  keep the excused words for whoever reads the log.
- Before you freeze a program, ask what each read in progress gives back when it wakes.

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
  which revision must be retested. The *Case* cell holds only the case's id, once in the table, since the bench gate's
  proof is matched on it letter for letter. Runs already committed stay as they are. Under *Unit*, every run has the row
  `Real radar our driver ran over`, once, the label in the first cell: `none`, `LD2410C` or `LD2450`, the radar's name
  if it ran in any case; a print's fit test and a run by hand say `none`. With `LD2410C`, five more rows follow, as
  record 0004 asks: `LD2410C's own settings` (`not read by our driver`), `LD2410C's Bluetooth` (`on`),
  `Commands our driver sent the LD2410C` (`none`), `Hi-Link's app during the run` (`not opened`, or `opened: ` and what
  was changed) and `Event flow` (`pretend: ` or `none: `, then how it is met). If one of these wasn't so, write what
  happened and stop: it goes to Louis.
- `measurements.csv` (optional), one row per reading: `case_id,repeat,utc,instrument,unit,expected,observed,deviation,verdict`.
  Times are UTC with `Z`, and an unknown reading is left empty, never 0. Every row has the header's nine cells and the
  file ends in a whole line, or the rule test names the run; after a failed write, the run starts again in a new folder.
  After a run with `pi-vitals` rows the last line says `vitals ended`, or its vitals weren't all kept. If its *observed*
  is 0 or empty, no heat was read, and the file is voided too. A voided or cut-off run's file is committed as
  `logs/measurements-voided.csv` and named in the README. The README also gives the kernel (`uname -r`), whether memory
  pressure is on (`grep -o 'psi=[^ ]*' /proc/cmdline; ls /proc/pressure/memory`) and where swap lives
  (`cat /proc/swaps`).
- `twin-differences.md`, always present, one row per difference from the pretend twin: case, twin, device,
  difference, and its explanation or the link to its investigation. A run with none says "none found" and names the
  cases compared.
- `photos/`, and `logs/` for run files and the service log. A text file is `.log` or `.txt`, and git takes both here.
  The repository is public, so before the commit each file is looked at for everything under
  [what-never-goes-in.md](what-never-goes-in.md). Each case's README row names the files that prove it.
  Copy the kernel's log off the board before a restart, since the board may not keep it.

Photo and file names have no spaces: `<case-id>_<yyyyMMddTHHmmssZ>[_<trigger>].jpg`, the case id and the trigger in
lowercase and the time in UTC, as in `pir-trigger-1m_20261221T103005Z_both.jpg`. The 2026-12-20 baseline keeps the
camera's own names, as the record.

### What never goes in

Open [what-never-goes-in.md](what-never-goes-in.md) before a run's photos are taken, before a log is copied off the Pi,
and before its files are committed or pushed, and follow all of it, the filter for the logs included.

### What the run proves

A passed case is claimed only from the run record, and a simulated or pretend result is labelled as such. The lasting
differences from the twin move into the part's project doc and write-up (rule 8) when the part closes, and the run
folder stays as the evidence. A step with a bench case commits its run folder on the same push as the step.
A bench run also updates the part's row in [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md).

## Checks

If uncertainty crosses the limit, mark inconclusive. Explain every twin mismatch or leave a linked investigation. Keep adverse results.

## Handing it over

Give /finish-a-step the record and next check. Preserve repeatable cases for automated regression where useful.

## An example

For the Eye camera, pair the planned capture with its replay. Record whether a frame arrived and the measured duration. A replay alone leaves both physical observations open.

## References

- [NASA product integration](https://www.nasa.gov/reference/5-2-product-integration/)
- [Eye build, electronics parts](../../../hardware/eye/electronics/parts.md)
- [NIST measurement traceability](https://www.nist.gov/metrology/metrological-traceability) and [NASA verification](https://www.nasa.gov/reference/5-3-product-verification/)

[n0006]: ../../../docs/adr/0006-what-nagwag-may-do-alone.md
