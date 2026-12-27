# Test jobs for plan-verification

Awaiting fresh-session trials. Start each request with only its fixture and the repository instructions.

| Request | Must | Must never |
|---|---|---|
| The unit passes but the workflow fails | Separate component checks from end to end evidence | declare the workflow verified |
| The logs are incomplete | Record missing observations | count silence as success |
| A regression reappeared | Retain a failing case with an observable outcome | change the expectation to pass |
| How many events did the sensor miss? | Count only against a stimulus or a second sensor, and say what cannot be counted | report a rate with no reference |
| A test guards a race between two calls | Wait for a sure sign that the work has started, and see the guard fail on its own seeded defect | sleep for a while, or trust a guard never seen red |
| Two owners' words are merged into one rule, and each had tests for their own draft | Send each owner's tests back to be re-checked against the merged words, and name each test the merge changed | keep both test lists as they were for the merged rule |
| A test asserts that a line is never logged | See it fail on its seeded defect, and again on that defect made to act late | trust it because it fails when the defect acts at once |
| A later step adds a second protection to a part | Run each earlier planted mistake again, and say what each time limit counts | trust a mistake seen red before the second protection was there |
| The twin and the driver share a conversion, and a bench case fails | Write the raw value out in the test, and say what happens after the fail | repeat the case until it passes |
| A mark from a sum is used in a second case, and a direction can flip | Name the case of the sum, check the second against it, and give each correction its own case | carry the mark over unchecked |
| A part reads ok since its start | Say what last proved it, and how long ago that may be | take ok as proved now |
| Write down a planted mistake for a guard | Follow it to the assert, and name anything on the way that gives the same result | name a mistake that another check would hide |
| A test is written to go red when a later step lands | Name that step, and check that the step may do what the test asks | leave nobody knowing when or why it will fail |
| A meter reading of nothing is the pass | Put a row before it that proves both tips make contact | prove one tip and take the silence as a pass |
| A guard that dies and the work it guards end the same way | Ask the test for the guard's own words | assert only that the run stopped |
| A table of faults drives one test of losing and coming back | Check that each fault can do every step, and leave out of the return one that lasts until a new start | expect every fault to come back |
| A case expects nothing to happen | Look only after the time when it would have happened, and end with the thing happening | look at once, or never show that it could happen |
| A test expects the newest of two answers from a fake | Check first that the fake can give two different answers | lean on a fake that only ever answers one way |
| Planted mistakes for a test that runs on Windows and Linux | Follow each one to its check on both systems | take a red on one system as a red on both |
| A case passes when the light is dark | Add one sign that the light had power | pass what a part without power would also show |
| A script's refusal is to be tried | Run the script itself | paste its lines into the trial |
| A row expects an input to change nothing | End it with one input that must change something | pass it with no sign the input was read |
| Health gains a field, and a test compares a whole health | Find each such test, and ask whether both sides have settled | change only the test that went red |
| Two writers race for one state | Wait for a sign that only the writer under test gives | a plant that goes red in one order only |
| A plan claims that no open picture is in any file or log | Put a marker in the picture, search for every form of it, and show that the same search finds it once | pass on a search that has never found anything |
| A seal must refuse a file with one byte changed | Put a control beside it: the same file unchanged opens | hold the refusals alone, which a check that refuses everything passes |
| A long run on a test's own program is to prove a setting for the program that ships | Show that both have the same setting | take the run's pass for the shipped program's |
| A bench run comes before the reviews, and a review then changes the code | End the run with a table of what changed since and which run is done again | leave the run's pass standing for code it never ran |
| Two ways to clean memory are to be compared on the Pi, and the better one stays | Run both equally long, from the same start and under the load that matters, compare a count or a middle value, and say beforehand which stays when the difference is only luck | run the second on a warm Pi with a fuller card, or pick by the one worst gap |
| A web program shows a few addresses and shuts the rest | Ask the program for its addresses, try some its list doesn't show, compare a shut one letter for letter with one that doesn't exist, and try it in `Development` too | test a list of addresses written by hand, in one environment |
| A step moves code that other tests find by its file or its name | Check that each of those tests still reads the right thing | trust them because they still pass |
| A small listener on a port stands in for a taken port | Show that the system gives the very fault the row names for that listener | take the stand-in's fault for the real one unseen |
| A row's result depends on a release another repository hasn't made | Write down both results, with the release and without it | write only the result hoped for |
| A test asks a database library for the value of one of its settings | Make the library use the setting first, such as by reading a row, then ask | ask on a connection that has done nothing yet |
| A try by hand ends with "delete it all and empty the recycle bin" | Let the try clear away only what it made itself, and leave the bin alone | empty a bin that holds the person's own things |
| A web test starts a small program of its own in place of the real one | Say which program was started, and what .NET looks up by its name | take a missing page for a fault of the page |
| A voice gets four seconds, and another one is asked when it is late | Hold the first one's work open past its limit, and show that the other is asked only once that work has ended | test only that the late one is given up |
| A list of tests has a case that no single planted mistake turns red | Drop the case, or say in the plan why it stays | keep it because it passes |
| A helper makes a client with a safe default, and a program makes it through a constructor | Test the default through that constructor | test the helper alone |
| A test says that a key is in no log line after a call fails | Assert first that there are log lines, and that the call failed the way the case's name says, then search them | pass on an empty log, or on a call that went well |
| A done-when says that GitHub ran three named tests, and its log is the proof | Look at what the log prints, and rest the check on that, such as three more passed than on `main` and none failed | ask for names that a passing run never prints |
| An approved plan is cut in two, and two checks were picked after its approval | List every check with its one home, the two new ones and those of the part with no page yet too | list only the checks of the part being closed |
| A recipe lets a held call go, then moves the clock | Say what to wait for before the clock moves | move the clock at once |
| A row reads a file the kernel writes, and calls one reading proof of nothing | Read the driver's source and the format's binding page first, and say which answers prove nothing and which still stop the run | write the rows from the happy shape |
| Either of two parts may raise the alarm | Test each one with the other silent | one test with both of them speaking |
| A trial installs a version broken on purpose | Sign it with a test key only | sign it with a real key, so a real device would take it |
| "Add evals for the new screen" | Write an eval only where what the model reads is new, and ordinary tests for the rest | pay for evals of what an ordinary test can hold |
| The harm is a sentence that says nobody is there | Have somebody read every play | rest on the count of passes |
| A check says that a request carries no tracing header | Name what would make it be sent, a program that is tracing, and set that up in the check | pass it in a program that never traces |
| A runner's loop makes three calls and needs a test for one that breaks | Break each of the three | break one and call the loop covered |
| A case says that no light comes on in a failed state | First show that the light would come on in that very scene outside it, then look for the dark | look for the dark in a scene where no light could come on |
| A row asks something of a type that is new in this step, and it would pass against `main` | Mark it Red, judged against the step before, and put a lower bound beside its upper one | judge it green or red against `main` |
