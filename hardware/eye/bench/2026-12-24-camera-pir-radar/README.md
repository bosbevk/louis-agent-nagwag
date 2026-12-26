# Bench run: camera, motion sensor and radar, 2026-12-24

The first run of our own drivers on real parts. It is a progress record from an open bench, not the bench step of any plan: no plan's own cases were run to their marks. Below, `Passed` means a file in this folder shows it. What stands only in the session's notes, or was only seen by eye, is `Inconclusive`, however good it looked. The trial's marks for the video are split into a case each, so V5 and V7 are passes only once all of their own cases are.

## What each part showed

| Part | Passed | Only by eye or in the notes | Not tested |
| --- | --- | --- | --- |
| Camera | 15 of 15 pictures taken and fetched through Nagwag, one of them with the radar in; no camera program left running after that one | the pictures are sharp | a camera that fails and comes back; the head's move being refused; the dark |
| Motion sensor | its signal reaches Nagwag as somebody sensed; its line goes high and falls back by itself | that each high is the sensor's own, and from a person's movement | how long it stays high, its range, false alarms, a cut wire |
| Radar | its reports and its OUT line agree, the visit holds through its gaps, and it ends | that it sensed a person; the raw count of its reports; the distances it gave by hand | its volts, reach, coverage, how often it is wrong, a cut wire |
| All three under Nagwag | they start and stay up together, and a picture is taken with all three | both sensors noticing at once | anything waking by itself |
| Live video beside stills | the stills of the one-minute and the ten-minute run; heat and memory in the first | the video on the screen; the first run's count of frames; heat and memory in the second | the second run's frames; torn pictures; Nagwag's own picture while the video runs |

**Nothing woke by itself.** The Eye's state stayed `Fault` through all three logs, because no motor is fitted and the head's position is a required part. In `Fault` a sensed person changes no state, and each log says so.

**The radar had somebody at 0 m with nobody in its room, and the likely cause is a 3D printer at work right beside it.** That is R9 below. Moved away from the printer, it gave no 0 m with somebody (R10). Likely, not proven: nobody switched the printer off and on as a test.

## Run

| Field | Value |
| --- | --- |
| Plan step | none. By hand, on the way to N7.1's and N7.5.2's bench steps; the video by the marks of the two-outputs trial, V5 to V7, which is made for N7.2 |
| Repository commit under test | `5d731c662ecfd063639492e00977768fd2c3284d`, the merge of pull request 103 |
| Main since then | `0a8dccf3`. In between, `2e3d4382` (N7.14) changed the camera's driver and gave a failed camera its trials. The presence driver didn't change |
| Clock reference | the Pi's clock in UTC, as each log line carries it. `pins-during-the-walk.txt` has the time in UTC without a date |
| Start (UTC) | 2026-12-24T11:41:16.576Z, the first line of the first log. The notes begin at 11:17Z |
| End (UTC) | 2026-12-24T14:32:28Z, the last line of the last file. Nagwag was still running |
| Operator | Louis, with the session on the Pi over SSH |

Nagwag's three logs, one for each start:

| Log | From | To | What was real |
| --- | --- | --- | --- |
| `camera-pir.log.gz` | 11:41:16.576Z | 12:45:52.280Z | camera and motion sensor; no radar wired, and its port not yet open to Nagwag |
| `camera-pir-2.log` | 12:48:03.997Z | 13:29:27.861Z | camera and motion sensor; the port open, still no radar on it |
| `camera-pir-radar-3.log` | 14:05:04.992Z | 14:27:42.532Z, the last line copied | camera, motion sensor and radar |

## Unit

| Field | Value |
| --- | --- |
| Unit | The bench Eye: a Raspberry Pi Zero 2 WH, its parts on printed stands on an open bench, no housing |
| Camera | Raspberry Pi Camera Module 3, standard lens (imx708). The Pi found it only after its ribbon was reseated |
| Motion sensor | HC-SR501, its cap on L. How its two screws were set is not recorded |
| Real radar our driver ran over | LD2410C |
| LD2410C's own settings | not read by our driver |
| LD2410C's Bluetooth | on |
| Commands our driver sent the LD2410C | none |
| Hi-Link's app during the run | not opened |
| Event flow | pretend: `board_link` is in each log's list of pretend parts, and this build refuses to start a real part beside any other flow |
| Other parts | pretend: thermal sensor, infrared lights, speaker. No motor fitted |
| Wiring | Pi pin 2 to 5 V and pin 9 to ground for both sensors; the motion sensor's OUT to pin 16 (GPIO23), the radar's OUT to pin 18 (GPIO24) and its TX to pin 10 (GPIO15), each through 1 kΩ; the radar's RX left empty. The pins of [the wiring page](../../electronics/connect-the-pir-and-radar.md), on other breadboard rows |
| OS and firmware | Debian 13 (trixie), aarch64, kernel 6.18.65+rpt-rpi-v8, rpicam-apps 1.15.0. The radar's firmware is not read. Memory pressure (psi) and swap are not recorded |
| Build and settings | published for linux-arm64, with `--Composition:Camera=Real --Composition:Presence=Real` and the log's UTC times given at the start, everything else as the build's own settings file has it |
| How it was started | by a script over SSH, in the background, as the Pi's ordinary user, for the second and third log. The first log's own command is not kept; its list of pretend parts is the same |
| What proves what ran | the folder in each log's `Content root path`, named for the commit when it was copied. The program doesn't print its own commit |

**The radar's volts were never measured.** Neither its OUT nor its TX was read with a meter, and both wires were already on the Pi at its first power-up on this wiring. The wiring page asks for 3.0 to 3.6 V on each before it meets a pin. Both pins worked afterwards, which says nothing about how near their limit they are.

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| Nagwag's own log | the Pi's clock, not compared with another | every case that names a log file |
| A script on the Pi that read GPIO23 and GPIO24 | about one reading each 0.45 s, so each length below is good to about 0.5 s | the pins file |
| `vcgencmd` and the kernel's memory figures | not applicable | heat, throttling, memory |
| Louis's multimeter, 2k dial | not recorded | one reading, 1.1 between Pi pins 4 and 6 with the power off, so about 1.1 kΩ between 5 V and ground. No other number was given |
| Louis's eyes | not applicable | the live video |

No oscilloscope or logic analyser was used.

## Cases

| Case | Stimulus | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| C1 | 14 pictures asked for over MCP, 11:44Z to 12:26Z | each is taken, and the same picture can be fetched | 14 of 14 taken and fetched, no error; 1.7 to 4.1 s for each call, 12 of them under 2 s. The log also says `message processing canceled` twice, at 12:00:18Z and 12:21:53Z. No picture was lost: 5,158 calls began and 5,158 ended | `camera-pir-excerpt.log`, `camera-pir.log.gz` | Passed |
| C2 | the first picture, at 11:40Z | 2304 by 1296, and sharp | 2304 by 1296, 550,240 bytes, 2.5 s; sharp by eye. The picture is private and isn't here | `bench-notes.txt` | Inconclusive |
| C3 | the picture of A2 | no camera program left running | none before it and none after it. One try; the notes say the same of the first picture | `picture-with-the-radar-in.txt` | Passed |
| C4 | an aim asked of a head with no motor | refused | not asked. The log only says at the start that every move is refused | none | Not run |
| C5 | a camera that fails, then works again | it proves itself and comes back | not tried, and this build is from before N7.14 | none | Not run |
| P1 | movement near the motion sensor, not logged | Nagwag says somebody is sensed, by the heat sensor | said once in each log, at 11:46:33Z and 12:48:53Z, with `the heat sensor seen` | `camera-pir-excerpt.log`, `camera-pir-2.log` | Passed |
| P2 | a person walking, the steps not logged | the line goes high and falls back by itself | 11 highs in 49 s, each back low after 0.4 to 1.9 s. This is the line's movement only: what made each high isn't shown | `pins-during-the-walk.txt` | Passed |
| P3 | the same walk | a known time for how long it stays high | 0.4 to 1.9 s here, about 2 s and 2.4 s by hand earlier. Too coarse to time it, and its screws' setting isn't known. The highs are shorter than the 3 to 5 s our driver assumes, and a loose wire also reads high. For the sensor speak the lows between two highs: never under 2.3 s, near the 2.5 s its sheet says it ignores movement after each high | `pins-during-the-walk.txt`, `bench-notes.txt` | Inconclusive |
| P4 | an empty room, a measured distance, a cut wire | no false alarm, a known range, the fault noticed | not tried | none | Not run |
| R1 | the radar's port read by hand for 8 s | about ten good reports a second | 80 reports in 1,842 bytes, 23 bytes each, at 256000 baud. The output wasn't kept | `bench-notes.txt` | Inconclusive |
| R2 | Nagwag started with the radar wired | its reports are good, agree with its OUT line, and clear the start's fault | cleared at 14:05:07.173Z, about 2 s after the start, and no radar fault after it | `camera-pir-radar-3.log` | Passed |
| R3 | a person near the radar, not logged | sensed | Nagwag said `sensed` at 14:05:10Z, with `the radar seen`. No file says that a person was there | `camera-pir-radar-3.log` | Inconclusive |
| R8 | the same as R3 | in the zone only when within 3.0 m | Nagwag said `in_zone` at 14:05:10Z, and no real distance was written down. The log doesn't give the radar's distance either, and the 0 m of R9 would count as in the zone | `camera-pir-radar-3.log` | Inconclusive |
| R4 | the walk, with the radar's OUT line dropping again and again | the visit isn't ended by a gap | 15 lows, the longest 8.4 s, and Nagwag said nothing between 14:05:10Z and 14:10:59Z | `camera-pir-radar-3.log`, `pins-during-the-walk.txt` | Passed |
| R5 | both sensors went quiet; whether the person had left isn't logged | `gone` and `left`, once each | both at 14:10:59.747Z, with neither sensor seeing anybody. The radar had somebody again at 14:27Z and Nagwag wrote no second `sensed` line. That is its design: each change is said once in a state, and the state stayed `Fault` | `camera-pir-radar-3.log` | Passed |
| R6 | the time from leaving to `gone` | 10 s after the last sighting | not known: no file has the last sighting | none | Inconclusive |
| R7 | a tape's distance, the whole room, nobody within reach for hours, a cut wire | the right distance, no blind place, no false alarm, the fault noticed | not tried. The still target near 3 m was not checked with a tape | none | Not run |
| R9 | a 3D printer at work right beside the radar, nobody in the room, a person about 4 to 6 m away in the next one, all by Louis's word, 14:29:25Z to 14:30:03Z | not fixed beforehand: the printer moves too, so nobody, somebody at 4 to 6 m and something very near could each be right | somebody at 0 m in 7 of 9 readings, each one while the radar's OUT was high: from 14:29:30Z to 14:29:54Z, and again from 14:29:55Z. The other two said nobody, with OUT low. The motion sensor said nobody in all nine. At 14:27:39Z it was the same 0 m, and what was near then isn't written down | `radar-with-nobody-in-its-room.txt`, `picture-with-the-radar-in.txt` | Inconclusive |
| R10 | the radar moved away from the printer, the moment not logged; where people were isn't written down, 14:31:51Z to 14:32:28Z | the right distance, or nobody | 2.62, 2.62, 2.68 and 5.23 m in four of eight readings, nobody in the other four, and no 0 m with somebody. OUT high in 55 of 100 reads. The motion sensor high once, 14:32:13.9Z to 14:32:15.3Z | `radar-away-from-the-printer.txt` | Inconclusive |
| A1 | the camera, motion sensor and radar started as real together | none of the three is in fault | the start's health check names only the head and the lights, and no fault of the three follows in 22 minutes | `camera-pir-radar-3.log` | Passed |
| A2 | a picture asked for with all three parts real, 14:27Z | taken, and the same picture fetched | taken in 2.2 s and fetched, 516,585 bytes, a JPEG with its right first and last bytes. The picture isn't kept | `picture-with-the-radar-in.txt`, `camera-pir-radar-3.log` | Passed |
| A3 | a person both sensors can notice | Nagwag says both saw them | the pins show both high at once, 11 times; Nagwag's log names only the radar, since it writes a line only when something changes | `camera-pir-radar-3.log`, `pins-during-the-walk.txt` | Inconclusive |
| A4 | somebody comes while the Eye watches | it wakes and takes pictures by itself | can't happen in `Fault`, which it never left | none | Not run |
| A5 | Nagwag told to stop | it ends cleanly | the first two logs end with `Application is shutting down`; about 3 s, once, by the notes. The third wasn't stopped | `bench-notes.txt` | Inconclusive |
| V5-stills | live video and stills together, 60 s | 108 stills or more, no gap of 2 s, no error | 119 stills, longest gap 533 ms, no error | `v5.log`, `v5-err.txt` | Passed |
| V5-frames | the same minute | 855 video frames or more | 887 of 1920 by 1080, by the notes. The count's output wasn't kept | `bench-notes.txt` | Inconclusive |
| V5-heat | the same minute | under 75 °C, `throttled=0x0`, 81,920 kB of memory or more left | highest 51.5 °C, 0x0 each time, lowest 144,112 kB | `heat-v5.txt` | Passed |
| V6 | the live video on a screen | moving, whole and sharp | Louis: "video is working". A later five-minute run has 599 stills, longest gap 533 ms and no error, which says nothing of the picture on the screen | `bench-notes.txt`, `live.log.gz`, `live-err.txt` | Inconclusive |
| V7-stills | the same as V5 for ten minutes | 1,080 stills or more, no gap of 2 s, no error | 1,199 stills, longest gap 600 ms, no error | `v7.log.gz`, `v7-err.txt` | Passed |
| V7-frames | the same ten minutes | 8,550 video frames or more | not counted: they went to the screen | none | Not run |
| V7-torn | the last five stills | whole and not torn | no look at them is written down | none | Not run |
| V7-heat | the same ten minutes | as V5-heat | highest 61.2 °C, 0x0, lowest 130,400 kB, by the notes | `bench-notes.txt` | Inconclusive |

The stills were counted as the trial's own script counts them: one `GstMultiFileSink` line for each still, and the longest step between two of their `running-time` values. No error means none of the words `error`, `cannot`, `failed` or `negotiated` in the camera's messages.

The video ran by hand with GStreamer, and none of it is Nagwag's code. Nagwag was up beside it and used no camera then; its next picture, at 12:17:23Z, was good (C1). In the ten minutes the memory set aside for the camera and the video fell to 176 kB free, by the notes, which is very little.

## The radar's gaps in the walk

Read from `pins-during-the-walk.txt`, 14:06:24.1Z to 14:10:01.4Z. A gap is the radar's OUT line low.

| What | Value |
| --- | --- |
| Gaps | 15. The first had already begun when the reading started, so 14 are whole |
| Each, in order | 4.2 (cut off), 5.1, 3.7, 2.3, 2.8, 3.3, 1.0, 8.4, 1.4, 3.7, 8.4, 2.4, 0.9, 4.7, 1.9 s |
| Longest | 8.4 s, twice, from 14:08:24.4Z and from 14:09:03.6Z |
| Together | 54.2 s of the 217.3 s |
| Nagwag's own patience | 10 s without a sighting before it says `gone`, so the longest gap was about 1.6 s shorter, good only to about 0.5 s. Whether that patience or the radar's reports carried the visit isn't known |

The motion sensor's line fell for the last time at 14:07:16.9Z, so in the 13 gaps after that both lines were low. The radar's reports weren't logged, so this can't say whether they had gaps too or whether they carried the visit. The file has only the changes, and says neither when the reading ended nor where the person was.

## Files

| File | What it is |
| --- | --- |
| `camera-pir.log.gz` | the first log, whole: 15,992 lines, 2,566,825 bytes unpacked, sha256 `e58b317f2836a9ab3811e0b29dd1f2bf6359e3b9a127c155c582e7fdb4dfb4bd` |
| `camera-pir-excerpt.log` | an excerpt of it, for a reader: 111 lines, unchanged and in order, under a six-line heading that says what was left out |
| `camera-pir-2.log` | the second log, whole: 171 lines, 157 of them the radar's port tried again |
| `camera-pir-radar-3.log` | the third log as copied, 28 lines |
| `pins-during-the-walk.txt` | each change of the two sensors' lines, `pir/radar`, `lo` or `hi` |
| `picture-with-the-radar-in.txt` | what a small script on the Pi printed as it asked Nagwag for presence and then one picture. The time on its presence line was taken before the call; Nagwag's log has the answer at 14:27:39.5Z |
| `radar-away-from-the-printer.txt` | the same as the next file, after the radar was moved |
| `radar-with-nobody-in-its-room.txt` | each change of the two sensors' lines, and what Nagwag said of presence about every 4 s, its reply cut short by the script that printed it. The times are UTC |
| `v5.log`, `v5-err.txt` | V5's messages from GStreamer, and the camera's |
| `v7.log.gz`, `v7-err.txt` | the same for V7 |
| `live.log.gz`, `live-err.txt` | the same for a five-minute run on the screen after V7 |
| `heat-v5.txt` | the Pi's heat, throttling and memory in V5, eight readings with no times; the last is from after it |
| `bench-notes.txt` | the figures that stand only in the session's notes |

**Why the first log is so long.** A throwaway window asked Nagwag for presence about four times a second, and Nagwag writes three lines for each call. That made 15,426 of its lines, from 5,142 calls. Another 391 say the radar's port was tried again. So it is packed whole, with the excerpt beside it. No line was changed or hidden in any log here.

## Not measured

- The volts of the radar's OUT and TX, and what the motion sensor's OUT read. The two 1 kΩ of the radar have no reading either.
- Why the first call at 14:27Z waited: the script asked at 14:27:35.3Z, and Nagwag's log has the call at 14:27:39.0Z.
- The radar's own settings and firmware, its reach, its distance against a tape, blind places and how often it is wrong.
- Whether the printer was at work beside the radar in the earlier radar cases too, R1 to R8. Nobody wrote it down.
- What the radar's whole reports said in R9: how far its moving and its still target were, and how strong each echo was.
- The motion sensor's hold time, range and false alarms, and its first minute after power.
- Any sensor's wire cut or loose, on purpose or by accident, and what notices.
- The camera in the dark, over hours, or beside the video through Nagwag.
- The supply. `throttled=0x0` proves nothing on this Pi, which can't detect a weak supply.

**To be tested again, on a build of main as it is then:** the camera's cases, A2 among them, since N7.14 changed its driver. Waking by itself waits for a build that runs without motors. The radar's cases, with nothing near it that moves by itself, such as a printer or a fan, and with who is where written down before each reading. Then a planned test of about 15 minutes with the radar's whole reports kept: the printer beside it at work and off, twice each, a person in the next room and out of it, and a person at 1, 2 and 3 m by tape. It is there to settle R9 and the distances.

[Bench index](../README.md) · Related: [wiring and electrical review](../../electronics/wiring-and-electrical-review.md), [electrical parts](../../electronics/parts.md), [twin differences](twin-differences.md)
