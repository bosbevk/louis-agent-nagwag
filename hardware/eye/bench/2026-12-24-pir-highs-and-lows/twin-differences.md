# Twin differences: the motion sensor's highs and lows, 2026-12-24

No test was replayed on both. This compares what the script saw with what the pretend parts do in the tests, read at `c53b8a0b`.

| Case | Twin | Device | Difference | Explanation or investigation |
| --- | --- | --- | --- | --- |
| W1, W3 | `PretendSensorLine` stays where a test sets it. `LastingLowTests` gives a working sensor highs of 1.9 s with lows of 2.3 s | highs of 0.66 to 2.23 s, lows of 2.18 s or more between them | the longest high is a little longer than the test's, and the shortest low a little shorter | Both are far from the limits: a line is stuck after 10 s, and a low counts from 1 s. The test's two numbers could become 2.3 and 2.1 s, for the software engineer |
| W4 | `PretendPresenceSensor` says somebody is there until a test changes it | six short highs in 18.1 s while one person kept moving | the real line blinks while somebody is there; the twin doesn't | Whether that is right for the way this sensor is set is being looked at, for the electronics engineer |
| W7 | `PretendPresenceSensor` gives the same reading until a test changes it | the build from before NFX8, asked once a second, never told of 2 of the 11 highs | a real high can come and go between two asks | NFX8 mends it by holding a sighting for 2 s. `ShortHighTests` holds that on a pretend line; it is still to be shown on the Pi |
| W2, W5 | the pretend radar has no wall and no neighbour | its line stayed high for 224.4 s in the first recording, and was quiet for up to 24.8 s in the second, with people in the next room both times | the real radar may see somebody through a wall | Likely, not proven: who was where wasn't written down. The run is to be done again with that noted first |

Cases not compared, since they weren't run: W6.

[Bench index](../README.md) · Related: [the run's record](README.md)
