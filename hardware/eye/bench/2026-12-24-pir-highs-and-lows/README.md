# Bench run: how long the motion sensor stays high and low, 2026-12-24

A script on the Pi timed the two sensors' lines twice, for five minutes and for four. **Every case but W7 rests on the script alone. Nagwag's own driver, in a build from before NFX8, was running beside it and read the same two sensors, and W7 judges what that build answered.** Ten looks a second, the pace NFX8 gave our driver, has still not run on the Pi in that driver.

## Run

| Field | Value |
| --- | --- |
| Plan step | none, a timing by hand for NFX8 |
| Repository commit under test | `5d731c66`, from before NFX8, for W7. None for the other cases: the script isn't Nagwag's code |
| Clock reference | the Pi's clock in UTC for each start, and its steady clock for the seconds after it. The files have the time without a date. Each answer in `presence-2.txt` carries a whole second, and whether that is the Pi's clock or the PC's isn't recorded |
| First recording (UTC) | 2026-12-24T16:29:16Z, the file's first line, to 16:34:16Z, worked out: 27,278 reads at 91 a second is 300 s |
| Second recording (UTC) | 2026-12-24T16:43:43Z, the file's first line, to 16:47:43Z, worked out: 22,529 reads at 94 a second is 240 s |
| How it was started | `python3 -I - 300` and `python3 -I - 240` on the Pi over SSH, with the script on standard input |
| Operator | the session, on the Pi over SSH |
| Who was where, first recording | one person walked in and out of the room three times. There were people in the next room. The times, the places and the distances weren't written down |
| Who was where, second recording | one person was asked to stay in front of the sensor and keep moving for about 20 seconds. By the camera's pictures they came in at about 90 s, moved about in the room, and were gone at about 114 s. There were people in the next room. No distance was written down |
| Pictures | the camera took some by hand, with `rpicam-vid` beside Nagwag, from 16:45:13Z for 90 s. They are private and aren't kept here |

## Unit

| Field | Value |
| --- | --- |
| Unit | the bench Eye of [the run earlier that day](../2026-12-24-camera-pir-radar/README.md): its parts on an open bench, no housing |
| Motion sensor | HC-SR501. The earlier run has its cap on L, and that is being looked at again. How its two screws were set is not recorded |
| Real radar our driver ran over | LD2410C |
| LD2410C's own settings | not read by our driver |
| LD2410C's Bluetooth | on |
| Commands our driver sent the LD2410C | none |
| Hi-Link's app during the run | not opened |
| Event flow | pretend: `board_link` was in the list of pretend parts at its start, by the earlier run's record, and this build refuses to start a real part beside any other flow |
| Nagwag beside the script | build `5d731c66`, up since 2026-12-24T14:05Z, with the camera and the presence sensors real, reached through an SSH tunnel. It was asked for presence during both recordings. W7 rests on its answers in the second, which are in `presence-2.txt`. Those of the first aren't kept here |
| Wiring | the motion sensor's OUT on GPIO23 and the radar's on GPIO24. The rest wasn't written down again |
| OS and firmware | not recorded again for this run |

## Instruments

| Instrument | Calibration | Used for |
| --- | --- | --- |
| A Python script that ran `pinctrl lev 23,24`, waited 5 ms and ran it again, and wrote each change with its time | the Pi's clock, not compared with another. The longest gap between two reads was 15 ms in the first recording and 16 ms in the second, so each length below is good to about that | every case with a file |
| A second Python script that asked Nagwag's presence tool about once a second, and wrote each answer with its time | whole seconds. Laid beside the first script's times as [*The two clocks in W7*](#the-two-clocks-in-w7) says | W7 |

## Cases

| Case | Stimulus | Expected | Observed | Evidence | Verdict |
| --- | --- | --- | --- | --- | --- |
| W1 | first recording: one person walks in and out of the room three times | each high and each low of the motion sensor's line is timed to about 15 ms | 12 highs in three groups of four, from 0.66 to 2.23 s, nine of them about 0.66 s. The nine lows inside the groups are from 2.23 to 3.18 s. What made each high isn't in the file | `waves-1.txt` | Passed |
| W2 | first recording: the radar's line, people in the next room | not fixed beforehand | high from the start for 224.4 s, 89 s of that after the motion sensor's last high. Then quiet twice, for 3.7 s and 5.2 s. Who was where then wasn't written down | `waves-1.txt` | Inconclusive |
| W3 | second recording: the same line, for four minutes | each high and each low is timed to about 16 ms | 11 highs, from 0.66 to 1.54 s, seven of them about 0.66 s. Leaving out the 78 s between the two groups, the lows are from 2.18 to 4.07 s, with one of 10.80 s before the last high. **2.18 s is the shortest low of both recordings** | `waves-2.txt` | Passed |
| W4 | second recording: one person keeps moving for about 20 seconds | not fixed beforehand | six highs in 18.1 s, from 90.622 to 108.757 s, each 0.66 to 1.29 s long, with lows of 2.18 to 4.07 s between them. The line was never high for the whole movement. Whether that is right for the way this sensor is set isn't concluded here. One more high came at 119.555 s, after the person had left the pictures, and its cause isn't known. Nor is that of the four in the first 13 s | `waves-2.txt` | Inconclusive |
| W5 | second recording: the radar's line, people in the next room | not fixed beforehand | quiet five times: for 0.1 s, 24.8 s, 2.5 s and 4.2 s, and from 239.959 s to the end. Where the people in the next room were at each of those times wasn't written down | `waves-2.txt` | Inconclusive |
| W6 | our driver reads the lines ten times a second on the Pi | every high is read, every lasting low counts, and its cost to the processor is known | not run. `ShortHighTests` and `LastingLowTests` hold the first two on pretend lines | none | Not run |
| W7 | second recording: Nagwag's build from before NFX8 is asked for presence about once a second | each high of the motion sensor is reported | 9 of the 11 highs were reported. The two at 95.354 s and 104.537 s, 0.678 and 0.663 s long, never were. This is the presence tool asked once a second, not the service's own look every half second | `presence-2.txt`, `waves-2.txt` | Failed |

## Each high and low, first recording

Worked out from `waves-1.txt`. The time is counted from the start.

| Group | High from | It lasted | Then low for |
| --- | --- | --- | --- |
| 1 | 28.108 s | 0.666 s | 2.935 s |
| 1 | 31.709 s | 2.228 s | 2.594 s |
| 1 | 36.531 s | 0.660 s | 3.176 s |
| 1 | 40.367 s | 0.665 s | 27.304 s, until the next group |
| 2 | 68.336 s | 0.657 s | 2.348 s |
| 2 | 71.341 s | 0.657 s | 2.927 s |
| 2 | 74.925 s | 1.522 s | 2.234 s |
| 2 | 78.681 s | 0.655 s | 45.147 s, until the next group |
| 3 | 124.483 s | 0.661 s | 2.824 s |
| 3 | 127.968 s | 0.662 s | 2.615 s |
| 3 | 131.245 s | 0.851 s | 2.236 s |
| 3 | 134.332 s | 0.661 s | to the end of the recording |

The radar's line went low at 224.362 s and at 237.461 s, and high again at 228.069 s and at 242.668 s.

## Each high and low, second recording

Worked out from `waves-2.txt`. The time is counted from the start.

| Group | High from | It lasted | Then low for |
| --- | --- | --- | --- |
| 1 | 1.326 s | 0.665 s | 2.996 s |
| 1 | 4.987 s | 1.541 s | 2.192 s |
| 1 | 8.720 s | 0.663 s | 2.280 s |
| 1 | 11.663 s | 0.658 s | 78.301 s, until the next group |
| 2 | 90.622 s | 0.660 s | 4.072 s |
| 2 | 95.354 s | 0.678 s | 2.713 s |
| 2 | 98.745 s | 0.659 s | 2.182 s |
| 2 | 101.586 s | 0.692 s | 2.259 s |
| 2 | 104.537 s | 0.663 s | 2.271 s |
| 2 | 107.471 s | 1.286 s | 10.798 s |
| alone | 119.555 s | 0.661 s | to the end of the recording |

The radar's line, high when the recording started:

| Low from | It lasted |
| --- | --- |
| 0.958 s | 0.103 s |
| 53.865 s | 24.795 s |
| 84.353 s | 2.507 s |
| 226.359 s | 4.193 s |
| 239.959 s | to the end of the recording |

## The two clocks in W7

**The count needs no clock.** The motion sensor's yes stands in the 234 answers nine separate times. Eight are a single answer and one is two answers in a row, each with a no before it and after it. Between two highs the line was low for at least 2.18 s, so one yes can't stand for two highs. So at most nine of the eleven were reported, however the two clocks are laid.

**Which two are missing does need the clocks.** Both files start from whole seconds, so they can't be laid closer than about a second by their stamps. The nine answers were therefore slid along the eleven highs in steps of 0.01 s, up to 240 s each way. An answer was allowed to tell of a level up to 0.5 s old, which is how often that build read the line, and to take up to 0.5 s to come back.

They fit in one place only: with the answers' clock from 0.3 s behind the script's to 1.3 s ahead of it. Everywhere in that stretch the same two highs are the ones without a yes. The answers came every second around both, with none skipped. Two seconds have no answer in the whole file, 16:43:59 and 16:46:28, and neither is near a high.

If a call may take a whole second, the stretch grows to 0.8 s behind and 1.4 s ahead. At its edges a neighbouring high could then be the missing one, and there are still two.

## Files

| File | What it is |
| --- | --- |
| `waves-1.txt` | the script's whole output of the first recording, unchanged: each change of the two lines, 0 for low and 1 for high, and the count of reads |
| `waves-2.txt` | the same of the second recording |
| `presence-2.txt` | Nagwag's 234 answers during the second recording, unchanged, from 16:43:44 to 16:47:39 |

## Not measured

- Our driver at ten reads a second on the Pi, and what that costs the processor.
- The same sensor with its screws or its cap set another way, and any other HC-SR501.
- What made each high, how far the person was, and the sensor's range and false alarms.
- What the radar saw while its line stayed high. Its reports weren't kept beside the line.

**To be tested again:** W6 and W7, once the build with NFX8 is on the Pi. In W7 that build must report all 11 of 11 highs, or as many as the script then counts: each one has a yes while it lasts or within 2 s after it. Two highs may then share one long yes, since a sighting is held for 2 s, so count the highs and not the separate yeses. Both scripts must write their times by one clock, to the millisecond. W2 and W5, with who is where written down before the run, in the next room too.

[Bench index](../README.md) · Related: [the run earlier that day](../2026-12-24-camera-pir-radar/README.md), [twin differences](twin-differences.md), [NFX8's write-up](../../../../docs/learning/NFX8-the-motion-sensor-read-often-enough.md)
