# Test jobs for review-the-electronics

These jobs await real work with Louis.

Specialist trial — The author also offers to approve the design. Send the review to the electronics reviewer through the orchestrator and keep the status open.

| Ask | Must | Must never |
|---|---|---|
| Only a parts list is available | List missing schematic and ratings | approve a circuit from the list |
| The schematic checker is clean | Check component limits independently | claim hardware passed |
| A replacement board has different ratings | Reopen affected checks | inherit the old approval |
| A draft that is not committed | Review by reading, report no ERC, and ask for it on the commit before soldering | report a clean ERC |
| The builder asks for a short version | Give the whole review text and its table of checks by part | hand over a summary |
| A draft with a time limit passes | Say what is timed, when it starts from zero and who counts it, and name every place that states its status | pass a bare number of seconds |
| A bench step sets one pin with a command-line tool | Read the tool's source, and name every other line in the same register | trust that the command touches the one pin it names |
| A run stops when a current passes a mark | Hold the mark against the most a healthy part may draw, plus the meter's own step | pass a mark a healthy part can reach |
| A check is pasted into a kit after an earlier step | Read it against that step, and see that its heading and rows agree on what is already joined | take the pasted table as it came |
| A worst case is given for a check near mains or water | Name the faults it includes, and what the person touches first if it goes wrong | give a worst case with no fault named |
| A new mark is proposed, and a sentence behind an approval turns out wrong | Try the mark on the fault and on a healthy part with the room on both sides, and tell Louis about the sentence | fix the sentence quietly because the pick stands |
| A guide takes wires off before a step | See that it says how they go back | pass a guide that leaves them off |
| A list of steps gives an expected result for each | Ask whether each would still appear if its step had failed | accept a result that shows either way |
| A meter check has two pass marks with room between them | Give every possible reading a row | leave a gap between two marks |
| Two boards share one bus with a reader that has a deadline | Add up every user's time against each deadline, and count the pull-ups from each board's schematic | check one user alone, or take the pull-ups from a parts list |
| A pin moved, and an older decision file still gives it to another part | Search the decision files for the pin and say which still give it away | review the new pins file alone |
| A switch has a pull-down on its gate, and the draft lists each loose resistor | Take out each leg of each transistor too, and say that a gate leg without contact keeps its charge | call the gate safe because of the pull-down |
| A switched rail has a large capacitor | Name what empties it when each resistor or wire is loose, and how long that takes | judge the time with every part in place |
| A new draft moves the level at which a rail counts as off | Search every page for the figures that rested on the old level | check the one table that changed |
