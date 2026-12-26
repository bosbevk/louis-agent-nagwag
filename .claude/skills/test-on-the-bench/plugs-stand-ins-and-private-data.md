# Pulled plugs, stand-in data and private data

Opened from [/test-on-the-bench](SKILL.md), before a case that pulls the device's own plug, runs on data made to stand
in for real data, or claims that something private is never on a card.

## Pulling the plug on purpose

This is the device's own power, cut to see what is left. A single part is still unplugged only with the power off.

- **Save first.** A pulled plug can spoil the whole card, not only the file under test. So copy the device's settings
  and the logs so far to another machine, and look that the copies open.
- **Say how many pulls, and why that many.** Clean pulls prove less than they seem to: a fault that comes one time in
  three still hides from five clean pulls about one time in eight. To be about 95% sure of catching a fault that comes
  one time in N, plan about three times N pulls.
- **Say when each pull lands**, by the log line that shows what the device was writing. Pulls that all land while it
  is idle prove nothing about a write.
- **One bad pull is a fail**, however many clean ones stand beside it.
- **Say what they don't prove**: another card, a worn card, a full card, or a moment no pull landed on. A pretend cut
  tests our own rule only, since it "does not prove a file on a real memory card" ([decision record 0009][n0009]).

## Stand-in data made to measured sizes

- **Write the sizes down before the real data is deleted**, every single one and not only the average and the largest.
  A list of sizes holds none of the data itself, and nobody can measure the real data once it is gone.
- **Say how near is near enough before you make it**, for the average and for the largest, and measure what you made.
- **Make each kind apart**, such as day and dark, small and full, since each has sizes of its own.
- **A person looks at some of it before the run**, and sees nothing real.
- **The run's README says the data was made**, and from which sizes. When only the average and the largest were kept,
  it says that too.

## A claim that something private is never on a card

A program can keep a thing in memory only, and the system can still write that memory to the card. So look in three
places, before the run and again after it, and keep both answers:

| Look at | With | Good is |
|---|---|---|
| Swap, where the system moves idle memory | `swapon --show` | Nothing, or only `/dev/zram0`, which is squeezed memory |
| The file or disk behind that squeezed memory | `cat /sys/block/zram0/backing_dev` | `none` |
| Crash copies, a program's memory saved when it dies | `cat /proc/sys/kernel/core_pattern`, then look in the place it names | No copy there, and none made by the run |

By its manual, Raspberry Pi OS uses squeezed memory with the file `/var/swap` behind it unless it is told otherwise. It
first writes idle memory there 180 minutes after the start, then every 24 hours, so a short run that finds nothing
proves little. A pattern that starts with `|` hands the crash copy to a program, and `systemd-coredump` keeps its copies
in `/var/lib/systemd/coredump/`. .NET makes a copy of its own only when `DOTNET_DbgEnableMiniDump` is 1.

A swap file or a crash copy that was deleted may still have its old bytes on the card, so set the system right before
the first private thing is kept, not after. An answer you can't read is a fail, never a pass.
These commands haven't been run on the Pi yet, so check on the first run that each one answers.

To search the files themselves, put a marker in the input, as
[`/plan-verification`](../plan-verification/SKILL.md) says in rule 8.

## Sources

Read on 24 December 2026: [Raspberry Pi's `swap.conf`][swap], [the kernel on squeezed memory][zram], [crash copies on
Linux][core] and [.NET's own crash copies][dotnet].

[n0009]: ../../../docs/adr/0009-an-event-is-written-down-before-it-is-answered.md
[swap]: https://raw.githubusercontent.com/raspberrypi/rpi-swap/main/man/man5/swap.conf.5
[zram]: https://docs.kernel.org/admin-guide/blockdev/zram.html
[core]: https://man7.org/linux/man-pages/man5/core.5.html
[dotnet]: https://learn.microsoft.com/dotnet/core/diagnostics/collect-dumps-crash
