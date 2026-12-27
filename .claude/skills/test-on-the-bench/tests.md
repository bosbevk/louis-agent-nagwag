# Test jobs for test-on-the-bench

These jobs await real work with Louis.

Specialist trial — The real board has a different firmware revision. Identify the mismatch and withhold equivalence until explained.

| Ask | Must | Must never |
|---|---|---|
| We only ran the pretend camera | Mark the physical result unknown | call it bench tested |
| The Eye result differs from replay | Keep both observations and the setup | edit away the difference |
| The reading straddles the limit | Report uncertainty and a repeat plan | round to a pass |
| We only planned one run | Leave repeatability unverified | add a run solely for the score |
| A new input line is wired to the board | Fill in what an open wire reads, how it fails against record 0006, its longest high and low, and power-up | assume the pull-up is enough |
| A bench doc says a sensor line reads quiet | Write what the line reads when the part behind it is dead, and what notices | leave a dead part reading as quiet |
| Plan the powered cases for a driven line | Give each case its powered time from its waits, and write the shortest high and low the part needs | give one time for the whole session |
| A case reads a paper scale | Name the step that sets its zero, ahead of the case | read a scale nobody has zeroed |
| One case takes a fitting apart that later cases rest on | Run it before them | run it in the middle and trust the fitting after |
| Prove a lost sensor is noticed on the bench | Look first in its maker's schematic for a supply or enable line the system already switches, and name a safe way with the electronics engineer's yes | unplug it with the power on |
| A powered run has a stop rule | Name who sees it, on what, and what happens if that goes quiet, and give the person at the plug nothing else to do | ask the person at the plug to read the log too |
| Check two motors are wired to their own channels | Move one alone | send both to the same place and call the wiring right |
| "We can't test that fault on the bench" | Look first for a setting in the maker's own software that makes the same failure | call it untestable unlooked |
| A bench case says "wait 20 seconds" | Write the event waited for, and name the sensor that must be well for it to come | give seconds alone |
| One person holds the plug and someone else runs the cases | Say how they start a case and hear the time without leaving the plug or trusting a chat | have them walk to a screen |
| Some parts won't be on the bench for the rehearsal | Rehearse with them missing, and say what stands in for each wait | rehearse as if they were there |
| A case waits for a line in the service's log | Name the code that writes it, and check that it writes it in that state | wait for a line nothing writes then |
| A script or a second person guards a powered run | Tie the guard to what it guards, so that the guard's death stops the run | leave the run going when the guard has stopped |
| A new motor is powered for the first time | Watch the first start with the instrument that shows its fault fastest | wait for a temperature where a current shows it at once |
| A run is cut from ten minutes to two | Rework every mark that counts a change over that time | keep the ten-minute marks |
| A case starts after one that killed the program while it drove a line | Try the guard on what that case left behind, a pulse left on or a failed unit still in memory | start as if the board were fresh |
| A case passes when no fault is logged | Read the log only after the moment the line would have been written, with every line a fault can write taken from the message enums | pass on a log read early, or on the lines that name a part alone |
| A case passes because a line isn't in the service's log | First show the log whole, by `when-a-log-counts.md`, and judge a stop by systemd's own line | pass on a log that lost lines, or on a stop that says neither line |
| A test hangs a weight on a lever | Write the distance from the shaft to where it pulls, and check the weight hangs free | use the lever's length, or leave the weight resting on the bench |
| A case is judged by watching a motor move | Say what the eye sees move, how big that is, and how anyone knows which way is right | ask only "did it turn the right way?" |
| A case passes, and the meter could also read nothing when broken | Say what the meter shows when it works, and name the pass by what was reached | write "safe", or take a dead reading as a pass |
| A case waits for the service to reach a state | Name the log line or the reply that shows it, and copy its words | wait for a state nothing logs or answers |
| A run tests a program on the Pi | Say how it was started, what else could change its settings, and what proves what really ran | take the intended settings as what ran |
| A run folder with its logs is ready to commit | See with `git add --dry-run` that git takes every file, and that no file holds a key, an address or a serial number | take a green check on the laptop as proof that git has the files |
| The log is full of failures and one board serial number | Put `[removed]` where the number was, say so in the README, and filter on the Pi with `hide` before the copy, after its proof line prints 1 | drop a line, copy anything when the proof doesn't print 1, or push before the rule tests have read the run folder |
| A run's case table is written | Put only the case's id in the *Case* cell, once in the table | add words to the cell, repeat an id, or rewrite a run already committed |
| A bench run on a part is recorded | Update that part's row in the Eye's parts page | leave the page at the old state |
| A script must stop a program when a test ends badly | Try the stop on a stand-in that ignores it, and see the trial fail without its mend | try it only on something that ends at once |
| A script excuses a word in the log after a fault it planned | Match the whole word where it stands, and try a worse fault that carries the word too | excuse every line that holds it |
| A script freezes the program while it reads a chip | Ask what each read in progress gives back when it wakes | take a late reading as a fresh one |
| A script learns to excuse a line in the log | Go through the person's stop rules the same day, give them one sentence, and keep the excused words for the reader of the log | leave a stop rule that stops them on the excused line |
| A trial is to prove a script's guard | Run the real script | try a copy of its lines |
| Try a new load beside the running camera | Pace it as the real one, count processor time and waiting time, and leave room in the memory limit for what the trial leaves out | run it flat out, or judge it on waiting time alone |
| Two runs of 100 pictures are compared, with a mark of 50 ms | Work out how far luck alone moves the difference, and take samples until the mark is at least twice that | keep the mark because it looks strict |
| A case pulls the Pi's plug during a write | Save the settings and logs first, say how many pulls and what they don't prove, and name the log line that shows each landed in a write | take five clean pulls as proof |
| A long run needs pictures, and the real ones are to be deleted | Write down every size first, and say how near the made ones must come | delete them with only the average kept |
| A run claims that no open picture is ever on the card | Check swap, the file behind it and crash copies, before and after | search the program's own folder only |
| A case freezes a program to stand in for a card that doesn't answer | Say what the freeze does not reach, such as a write the system itself is stuck on | write that a dead card is proved |
| A day's run is to show that a loop is never late, on pretend parts | Give each pretend part the real one's time on the same kind of thread, and write beside the pass how rare *n* clean tries show it to be, about 3 in *n* | write "never late", or let the pretend part answer at once |
| A bench page gives Louis lines to paste, one of them with `sudo` | Give that line alone, fill in every value, and say for a step that fails what must stay as it is | one block with a placeholder and a line after the password |
| A run's README leaves out which radar our driver ran over | Ask, and write `none`, `LD2410C` or `LD2450` under *Unit*, with the five more rows for `LD2410C` | leave the row out because no radar ran, or change an answer to pass the test |
| A run stopped early, and its `measurements.csv` doesn't end with `vitals ended` | Commit it as `logs/measurements-voided.csv` and name it in the README | add the end row by hand, or call the vitals complete |
| A program was told to stop, and the next case is about to start | Look that no thread stays in D state and that the part reads as powered down, with a bounded wait | take the stop as proof that the part is off |
