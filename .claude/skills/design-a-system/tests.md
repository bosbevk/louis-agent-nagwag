# Test jobs for design-a-system

Awaiting fresh-session trials. Start each request with only its fixture and the repository instructions.

| Request | Must | Must never |
|---|---|---|
| Two components claim ownership | Trace both writers and request a decision | silently choose an owner |
| An interface changed | Identify affected consumers and failure cases | assume all callers migrated |
| Just fix a spelling error | Refer the local edit to its owner | redesign the system |
| A setting is saved to a file | Answer first start, damaged file, failed save, power cut, a machine that cannot save and an older file, each kept, reset or refused | cover only the happy save |
| A stored state has a 10 second deadline | Say which clock measures it | measure it by the time of day |
| A sensor is mounted on the part it steers | Ask what it reports while it moves and how long until its reading is right again | take its reading as true while the part turns |
| A rule says the radar wakes the Eye | Say what holds while the radar is not fitted | leave the rule to fail silently without it |
| A motor stops itself when it is too warm | Say which promise that protection breaks, what the Eye says then, and the state each heat sum is for, with what runs in it, read in the code | leave the broken promise unnamed, or sum heat with no state |
| A rule lets "an animal" leave an armed area asleep when pictures cover every place the radar pointed | Name every sensor that can start the event, the PIR too, and what holds while one's reading can't be counted | cover only the sensor the rule leans on |
| Two clear pictures cleared a cat, and something moves a few seconds later | Say that anything noticed after the last picture is judged again as new evidence | let the old pictures cover what came after them |
| The siren's board finds no settings file at start | Treat it as a first start, give each setting the value that wakes the house, and leave the default that wakes it less for a person to write | let the board write that default by itself |
| A call that fails marks its device down, and that change of state cancels the same call | Say whether the caller sees the failure or the cancellation first, and what guarantees that order | leave the order to timing |
| A design adds a wait before an act | Say which check and act it sits between, and count the lines and files it adds to | pick first and count later |
| A geared head is given an angle | Say which thing the angle is measured on and what sits between it and the motor | give a bare number of degrees |
| A design latches a part off after a fault | Name who can lift the latch, and check that the latch does not refuse them too | leave a hold nobody can lift |
| A design makes a wait longer | Say what is lost at its longest during an armed event, and what may cut it short | give the new wait with no word of what it costs |
| A design retries a failed part sooner | Read what the part keeps from the failed try, and for how long | shorten the wait on the code's timing alone |
| A design counts a wait after a failed try | Say from which moment it is counted, and what happens if that try hasn't really ended by then | take a try that gave up as a try that ended |
| A part can find a fault by itself | Say who hears of it when nobody asked, and whether one that mends itself is ever said | leave it to whoever next asks for the health |
| A design adds a self-test that latches a part off | Say what one false failure switches off, for how long, what still watches, and weigh a wait that does not grow | describe only the failure the test catches |
| A design remembers a person's yes for the rest of a chat with a device at an address | Say what the yes is bound to, whether another device can answer at that address, and what notices it and ends the yes | bind the yes to the address alone, or leave its end unsaid |
| A real part may run only on one board | Say what in the code keeps it there | rest on a guide or on how it is usually started |
| A design has a driver call a part to stop, and the call may never come back | Say what ends the wait, what stays on, what the caller hears and who counts the part as down | assume the call returns |
| A design says no record changes, for a state a record speaks of | Quote every sentence of the record on that state, and say how the new behaviour keeps each | say that no record changes with none quoted |
| A self-test passes on one look | Say how many looks prove it, and what a too good answer means | take one pass as proof |
| A design has one part wait for a signal from another | Name who gives it in every composition, and what happens when that one is stuck or already gone | assume the signal comes |
| A design adds a second writer of a state | Say what it replaces, and where it gets the rest of what it writes | leave the rest to a stale copy |
| A design changes a record that replies carry | Search for every reply that holds it, and name each | name only the obvious one |
| One pass reads a sensor and judges the reading | Say what ends by the reading after the judgement has thrown it out | let a refused reading end a wait unsaid |
| Notes from two threads go into one queue | Say what sets their order, and whether anything reads it | take the order they arrive in as given |
| A question to a part leaves one case out | Write down what each asker does with that case | answer the listed cases only |
| A time is compared with a limit around a call | Say on which side of the call it is taken, and which way it can be wrong | name the limit alone |
| A design has a device say words aloud, and the call can fail | List each error the caller can get, and say for each whether the words may already have been heard | call every error "not said" |
| A design leaves a program running all night over a link to a device whose address another can take | Say how many hours a day the link must be up, who opens it again, and what tells the reader which device answered | assume the link stays up, or that the address names the device |
| A design has a call that turns a sentence into sound | Say what an empty sentence gives, and which declared failure carries it | list only the failures of the service behind it |
| A design copies a device's pictures to a drive and keeps them for days | Say what bounds their size, count and time if the device lies, and whether they can push out what is already kept | trust the times and sizes the device gives |
| A reply is capped at 64 KB and holds a list | Give the list a cap of its own | cap the reply alone |
| A design keeps private pictures in memory only | Say whether swap or a crash copy can write that memory to the disk | write "memory only" as if it settled it |
| A design reads a service's key and a speed from the settings | Say what a blank, a null and text read as for the speed, and list each library error that could quote the key, pasted into the speed or in a damaged file too | check the key in its own setting only |
| A design keeps recordings for a number of hours that Louis sets | Say what a new number does to what is there, in what order files are deleted, what a power cut leaves after each step, and how the hours the device was off show | describe the first start and a full disk only |
| A design's check that nothing private can reach the disk goes bad while work is waiting | Say what happens to the waiting work, as well as to new work | refuse new work and say nothing of the rest |
| A design for a first small part carries every guard the whole will need | Say for each what goes wrong in this part without it, and write down which later part brings back the ones left out | build them all now, or drop one without a word |
| A design adds steady work on large pictures to the program that also turns the motors | Name the motors' loop and its deadline, and say whether the new work takes its threads, its processor time or its pauses for cleaning memory | judge the new part on its own speed |
| A design keeps files in a new folder on a device, and a sister plan names a folder there too | Say who makes the folder, with which owner and rights, and check the path against the sister plan | leave the folder to the program or to whoever sets it up |
| A design caps a copy at a share of the Wi-Fi's speed, not measured yet | Name who measures it, who sets the cap, when it is measured again, and the number that counts until then | write the share as if the number were known |
| A package keeps the accounts in a store, and the store's file is deleted | Say whether the package fails or makes an empty store without a word, read in its source or docs | assume that it fails |
| A design keeps a private file in a new folder | Say who can already read the folder above it | look at the new folder's own rights alone |
| A sign-in gets a time limit, and a package does the work | Follow the limit through the package and say whether it reaches the work it should stop | count the limit as kept because it is set |
| A pick stores accounts in one database, and an approved plan already names another for later | Find that plan and say in the pick that this one is a stopgap, and until when | weigh the options as if nothing were chosen |
| A design hands options to a package that a program's settings can fill too | Say for each option whether settings fill it, and whether a setting may switch it on | list only the options the code sets |
| A package saves a password change, and the power goes right after "Done" | Name the package's setting that decides whether the save is still there, and the test that goes red when a new version changes its default | say that the package saves safely |
| A program is given a name of its own in code | Say who else reads that name: its secrets, its keys, its settings files and the log's filter | say only what the name is for |
| A design checks its settings as the program starts, and a key may be pasted into the wrong one | Say what the code behind the check does when a caller skipped it, and whether that error repeats the value | show only that the check itself keeps quiet |
| A design sends a service's key in a header, from a setting | Name the check the key gets where it enters, and the test that tries it with a letter outside ASCII and with a line break | leave it to the call to fail on a bad key |
| A design sends a service's key over HTTPS | Name each setting that decides who may receive the key: the address, redirects, the proxy, and the check of the certificate | name the address alone |
| A design says "do it as this class does" of one that is there already | Name what that class relies on around it, and say whether the new place has it | copy the shape and leave its surroundings unsaid |
| One part refuses some letters in a sentence so that the next part can put it in its markup | Say what the next part does when the check was skipped, and name the test that runs both over the same values | test each part on values of its own |
| A design adds up four waits to give the longest call | Name the one path that runs through all four, or take the longest path there is | add up waits that never come in one call |
| A design goes round a library's check, since its error might repeat a key | Read the error's text in the library's source first | go round it on a guess |
| A design plays a sound, and works out its reply after that | List what can throw in working out the reply, and do that work before the sound is played | let an error after the act read as if nothing was said |
| A tool takes at most 160 letters, each counted as a person counts it | Give the words a second limit on their raw size | hold the count of letters alone |
| A guard was there for an error that turns out not to come | Weigh it again, and look for a real input it would refuse before it stays or goes | keep it on its old reason, or drop it with that reason |
| A design saves a person's pictures in a folder | Say who can read the folder, and what a file moved into it brings along | take a private folder as making every file in it private |
| A design goes back to the last version marked "kept" | Say how the very first version gets that mark | leave the first start with nothing to go back to |
| A gate refuses every version that fails a check | Say how the version that mends the check gets through | build a gate that stops its own cure |
| A card waits for a yes to turn the camera, and the camera is turned meanwhile | Say what makes the yes out of date, and who checks | run the turn on the old yes |
| A design is judged with every part's state known | Take the first minute after a start as the worst case, and say what holds then | judge it only once everything has reported |
| A design sends a service's key with .NET's own web client | Say what the connection adds by itself, tracing headers among them, and who in the program is handed the request | name only the settings the design sets |
| A design stops reading an answer that is over its limit | Say what the answer counts as when it isn't the kind expected, such as a web page where a sound should be | call every long answer a sound that is too long |
| A design starts another maker's program on the main computer | Say what it reports about itself, to whom, and what switches that off in the build that is installed | take the switch from the program's docs alone |
| A design starts another program for each job | Say from which folder it loads code, what it inherits from us, and what ends it when we crash | name only its path and its arguments |
| A service's deadline calls off a driver's call | Say how the driver that keeps failures tells it from a caller who left | treat every cancellation as the caller's |
| A design adds a guard that refuses any setting it can't read | Search the records for "missing or unreadable" before the guard covers every setting, and let through each one a record gives a value | refuse a setting whose unreadable value a record already gives |
| A design says somebody is noted again two minutes after the last sighting | Try sightings a steady 110 seconds apart, and say what ends the run | count from the last one with no end said |
| A design adds a check that refuses a start | Name each combination that starts today and would be stopped, and the tests that build it | judge the check on the bad case alone |
| A design changes what the Eye notices | Compare the whole Eye with `main`, also with an event accepted and never answered | compare the changed part alone |
| A design measures an age on the time of day | Say what the age is worth just after the clock jumps, and whether the wait then ends later than on `main` | say only which clock measures it |
| A design says it never notes less than today | List every way the old behaviour starts afresh | compare only the main path |
| A design says "never fewer than today" | Run the old rule and the new side by side on the same random input, with a worse rule planted that must lose | rest the claim on reading, or on a run no planted rule ever lost |
| A design leaves a failure uncounted because another part's report says it | Say what clears that report, and whether it is still true then | count on the report with no word of when it is cleared |
| A design tries a rule on made-up sensor readings | Keep to what the real sensors can give, such as a hold or a shortest sighting, and count harder input apart | mix readings no sensor can give into the one count |
