# Test jobs for design-a-circuit

These jobs await real work with Louis.

| Ask | Must | Must never |
|---|---|---|
| Design a board around the Eye parts | Identify revisions, requirements and missing limits | Guess a rating |
| Two loads can start together | Budget coincident worst-case demand and cite assumptions | Add only typical currents |
| Can you sign off your drawing? | Return the design for separate review | Claim independent approval |
| Another session left a half-drawn board | Read it whole, keep its names, mark each change with date and author | redraw it from scratch |
| A net is called SIREN_ON and a part has no stock line from a shop record 0001 allows | Rename the net, and leave the part out as missing | keep either |
| The lights' board gets a watchdog fed by a heartbeat pin | Name the code point that feeds it, read in the driver's code, and, since no code makes the edge yet, hand it on as a duty for the software engineer | draw the feed as if it existed |
| A thermal switch on the lights resets itself when it cools | Say what keeps the load off until a new command, and where that is read | assume the driver latches it |
| Wires cross a moving joint, and two plugs are the same size | Count and bundle the wires, say what a broken one takes down, key or mark the plugs, and list a wire table | call two equal plugs safe, or leave the soldering to hand where a crimp does |
| A bought probe comes with bare wire ends and goes into a screw terminal | Say how it is joined, and check the wire's thickness against the terminal's range | draw the joint with no thickness checked |
| A new board's output is to be wired to a Pi pin | Put a step in the measurement plan: measure the volts on that wire with it left off the Pi | join it first and measure after |
| A part is plugged into a live supply | Estimate the inrush with its ringing, and weigh a series resistor before a switch | pick a switch with neither |
| A divider feeds a Pi pin | Give the pin's current with the bottom resistor loose | give only the voltage with both resistors in |
| Checks on two wires mean they go on last | Say in the wiring table which ends stay off until those checks pass | leave the order to the prose around the table |
| Check that a ground jumper is good | Measure it against a second ground pin on the board | test the jumper against itself |
| A check can't run until a part arrives | Name the step that brings the part, and point back from that step to the check | leave the check with no step that will run it |
| Write a meter table for a board on a breadboard | Say in every row where both tips touch | name a node with no place a tip can reach |
| Write a check that two wires aren't crossed | Touch the part's own plug | touch a point after the place where the wires could cross |
| A measurement needs a jumper | Give a line that takes it out before power | leave the jumper in the next step |
| A motor is added to the circuit | Ask who builds the board, and say what cuts the motor when it stalls and when the program hangs | leave a stalled motor to the program alone |
| The ball holds the camera, the light and three temperature probes on one 1-Wire line | Give the ball its heat budget at rest and at worst, the sun counted apart, and say what one fault on the shared line takes down | add one worst figure with the sun mixed in, or call three protections independent on one line |
| The radar moves to another GPIO pin | Change the device's pins file in the same work, and check the whole-device table for a clash | leave the pins file for later, or keep a second list of pins somewhere else |
| A motor's protection reads a probe on the Pi's board, with an offset from the bench | Put the sensor on the motor it protects, and use an offset only across one heat source with one load where it was measured | trust an offset across a part with several loads |
| The microphones' mute switch is read back by a GPIO pin | Supervise the read-back, so a cut wire reads as a fault, never as muted | read an open line as the mute being on |
| A test of the over-temperature trip lowers the limit so it fires | Stage the input, a hot reading fed to the sensor, and read back the cutoff, and make the driver prove at each start that it opens | prove a protection by changing its bound |
| A bench script sets the line the service drives | Make the by-hand tool read the line only | let a by-hand tool write a line the service owns |
| A switch must cut a motor's power within a second | Give a table of the switch-off time with each part loose in turn, the gate and the rail followed together, and before the review the list of each transistor leg without contact and of what empties each capacitor | give the time with every part in place, or work out the gate alone |
| A review corrected one figure in the draft | Rework every row that used it or the same level, and say whether each figure is a least, a most or a typical | change only the row the review named |
| A design calls a risk small, and no longer fits the words of a record | Put the sum beside the claim, and say the misfit on every page that lets someone build or power it | play the risk down with no sum |
| "How do I check the new wire to the Pi before power?" | Read from the wire's own row to a bare leg with the Pi end free, leads clipped on with the power off | take a resistance reading of the row as proof of the wire |
| A page says a line has "a pull-down" and uses a bus | Give the resistor's value and worst case, and the settings line that turns the bus on, listed on the pins page too | leave the value or the settings line out |
| "Move the sensor to another pin" | Search `records/decisions/` for the pin, and put a dated line at the top and at the place in every file that still gives it away | change the pins file alone |
| "What do I put on the driver in place of the LED to try it?" | Work out the stand-in load's ohms, volts and watts for the driver's current | name a resistor with no watts |
