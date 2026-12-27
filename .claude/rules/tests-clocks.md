---
paths: ["tests/**"]
---

# Tests: clocks, races and held calls

Loaded with [the tests' rules](tests.md), on a file under `tests/`. It holds how a test moves a clock, waits for other
work, holds a call or lets it go, and hears a stop key. A test that gets one of these wrong fails now and then, though
the code is right.

## Moving a clock

- **A test that jumps the time of day uses its clock's `Jump`, never `AdjustTime`,** which moves the steady time too.
- **A blocking fake in a timed loop blocks the thread that moves the clock.** `PeriodicTimer` runs the loop's
  continuation on the thread that fires the timer, and under `FakeTimeProvider` that is the thread calling `Advance`.
  So a fake that blocks inside the loop blocks that `Advance`. Run it inside `Task.Run`; a second `Advance` from
  another thread still moves time and returns.
- **A race test shows that its two sides really met**, by counting which came first.
- **A test judges a jump of the clock by the clock's time**, since one `Advance` over many periods gives a
  `PeriodicTimer` loop only a few passes. A test that moves a fake clock waits for the code's whole round to end.
- **A test that moves the clock of a whole device waits for its health checks too**, before each next move. A test can
  move a clock faster than the machine does the work, so it overtakes any deadline on that clock. The device then takes
  a check that had only just begun for a late one. `DeadlineClock`, in `tests/Nagwag.Testing/Clocks/`, knows which
  deadlines are still kept: wait until `Runs(…)`, given the device's own `CheckDeadline`, says no. It knows a deadline
  by its length alone. So a pause of the same length, or a call the test holds on purpose, looks the same to it, and
  the wait then never ends by itself.
- **A test that moves the clock over reads that should finish uses `ControllerRig`'s `ReadOnceAsync` or `ReadForAsync`,
  never `PassTimeAsync`,** which can overtake a slow read and make a sensor fault nobody planted. `CameraScenario` has
  neither, and its clock is a `DeadlineClock`: before each move, wait until it keeps no `ReadDeadline`.
- **A test that moves `ControllerRig`'s clock over many readings in Watching or Recovery waits for the head too**, since
  the camera turns it there by itself. Before each move, wait until no `AimDeadline` or `ReadDeadline` is still kept,
  with `Task.Yield`, never short sleeps, as `SensorOutDrive` does.
- **A fake that reads the clock and then starts a timer is made while the clock stands still**, under a lock the mover
  shares, or all it sends is stamped one step early. A loop that moves a clock over a reader moves it only once all that
  was sent has been read, never after a short real wait.
- **To wait for a loop's next pause, count the deadlines set.** `DeadlineClock.CountSet` says how often a deadline of
  one length was set, those let go included, so a test moves the clock only once the next one is there.
- **A watch judges the time that passed with its last known input before it takes the new one.** A test that
  crosses a bound says what the last input was.
- **A wait too short for the test's clock is tested on the real one**, with "at least" asserted for every repeat and
  "at most" only for the middle one of many. A wait that happens once in a test gets many fresh tries.

## Holding a call, and letting it go

- **A fake that holds a call holds it far longer than any wait in the test**, so nothing passes because the hold ran
  out. A fake of a chip also does what the sheet says of a call at the wrong moment, or it hides that fault. After a
  test lets a held call go, it waits for a sign that comes after the last thing the code does with it, never for a fixed
  time.
- **A class whose held calls read the hold from a field takes an instance for each test**
  (`[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]`), since a call can begin after its test has ended, and then reads
  the next test's hold.
- **Nothing hangs the run.** A shared contract test bounds each call it awaits in real time, and a planted mistake
  that would hang is swapped for one with the same effect that ends, which the report says.
- **Where the right outcome is that nothing ends**, such as a call still held, a short real wait is allowed, and the
  test says what would have ended.

## Waiting for what the code did

- **A test helper that waits uses `ConfigureAwait(false)` on every await**, held by a test with a counting
  `SynchronizationContext`, since `Assert.ThrowsAsync` blocks its caller's thread.
- **A log line written after the act is waited for itself, with a bound.** A test that reads a line the code writes
  a moment after the act it triggers waits for that line, up to a bound, and never reads the log straight after.
- **A test that asserts a line is absent first waits for the work that would write it to end**, on that work's own
  task, and its wait changes nothing the work reads.
- **A test that reads what a change of state does waits for that effect**, since the state is set first.
- **`ControllerRig.ReadOnceAsync` returns once the reading has taken its value, before the sampler has stamped it**,
  so let the reading be stamped before the test jumps the clock, or it can pass on broken code. With no jump too, a
  test never rests on the order of two changes half a second apart, since a late stamp can bring both to one reading.
- **A helper of its own that moves a fake clock once and waits calls `ControllerRig.UntilTimersRanAsync` first.** A
  periodic timer whose callback still runs on another thread gets no tick from that move, and the wait never ends.
- **A test that leaves a program's output unread takes its signs from a file**, since on Linux .NET writes both outputs
  under one lock.

## Hearing a stop key

- **A stop key reaches every host and listener in the program, the last one started first**, and disposing a listener
  waits for no key already on its way. So a program of the tests' own has one listener, `PersonsStop`, and a late key
  breaks nothing in it, which `PersonsStopTests` holds.
- **A pretend Eye's host hears no key.** `KeylessLifetime` sees to that, held by `ItsHost_LeavesTheStopKeyToTheProgram`
  in `PretendEyeTests`. The agent's own host, in an eval, still hears one while a play runs.

---
[Docs index](../../docs/README.md) · Related: [the tests' rules](tests.md),
[the list checked by hand](tests-by-hand.md)
