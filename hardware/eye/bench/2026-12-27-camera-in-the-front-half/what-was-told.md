# What was told about the camera in the front half, 2026-12-27

The words were passed on, and this page writes down what arrived. The writer of the record saw nothing.

| About | What arrived |
| --- | --- |
| The build | the user built the Eye's own working camera into the printed front half alone, with its ribbon |
| The stand | the half stands in the PETG stand, upright with the ribbon in |
| The ribbon | it runs in a loose loop, not taped yet |
| The picture | the camera hangs upside down, as the guide says. Turned by 180 degrees the picture is upright, and no edge of the housing's face shows in it |
| Ten photos | ten single photos in a row, 2304 by 1296 out of the full-size mode, by the Pi's own programs. The autofocus found the subject each time, 3.1 to 3.5 dioptres, a box about 30 cm away |
| Heat | over the ten, the camera's chip went from 34 to 43 °C and the Pi from 40.8 to 41.9 °C, the back open. The room's temperature wasn't measured |
| PIR and radar | both answer after the move |
| How they were read | a small throwaway script on the Pi, not our service or driver. It only read: the two pins with `pinctrl` five times a second, and the radar's ordinary reports on the serial port at 256000 baud. It sent nothing. The script isn't kept |
| The parts | the LD2410C and the first HC-SR501, wired as before the move |
| First 40 s, nobody asked to move | the PIR's pin never high, the radar's pin never high, 400 good reports, 0 bad, all `none` |
| Then 55 s with a person moving about | the PIR on GPIO23 went high 3 times, in 23 of 270 looks. The radar's pin on GPIO24 went high once, in 81 of 270 looks. 550 good reports, 0 bad: 385 none, 9 moving, 118 still, 38 both; distances 32 to 302 cm |
| What it shows | the wires survived the move. No reach, no rate of misses and no waking. Which way each sensor faced wasn't recorded, nor the person's real distance |
| How the photos were taken | with `rpicam-still`, by hand |
| Cracks round the camera's four screws | the user says there are none, by their own look by eye. The photos are too coarse to confirm it |
| The cover | on. Read by the one who passed the facts on, from two enlarged phone photos of 27 December 2026: the flat plate with the square window sits behind the camera's board, below the connector, as in the guide's picture. The user didn't say it in words. The photos aren't kept here |
| The screws | the same photos show what look like screw heads at the cover's two lower corners and at the carrier's upper ears. Their length, how they went in and how tight they are is not known |

[Bench index](../README.md) · Related: [the run's record](README.md)
