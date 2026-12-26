# When a log counts

Opened from [/test-on-the-bench](SKILL.md): whenever a case passes because a line is **not** in a log.

A log can lose lines. The Eye's service drops them when its queue is full, so that a slow reader never holds a
sensor's loop. The Pi's own log, journald, drops them when one service writes too many at once: by default 10,000 in
30 s, more where the disk has room. So "it isn't in the log" shows that nothing happened only when the log is whole.
This is how you know, for the Eye's service:

| Look for | It must | Why |
| --- | --- | --- |
| The start's own line, "is starting with these parts pretend" or "with no part pretend" | Be there | The log's beginning wasn't lost |
| Another line of the service's own, after the stretch you judge | Be there. After a normal stop it is "Application is shutting down..." | Both programs say that they dropped something only when a later line gets through |
| "message(s) dropped because of queue size limit" | Not be there | .NET's own count. It goes to the error output, so a log saved with `tee` needs `2>&1` |
| "Suppressed … messages from …", with our unit or `init.scope` behind it | Not be there after the start | journald's own count. `init.scope` is systemd, which writes the lines about a stop |
| "Journal stopped" or "Journal started" | Not be there after the start | While journald is away, the lines are lost and nobody counts them |

The bench runner has no queue. Its log is whole when `total:` is there with the right number, and journald's two
lines, the last two rows of the table, aren't there for it.

**A log the Eye's service writes straight to a file, with `>`, proves nothing by a missing line.** Its queue drops lines
only until one write fails, such as on a full card. From then on each line is written by the thread that logs it, which
it can hold, and a line lost that way is never counted.

**Judge in this order.** A bad line that is there makes the case `Failed`, whole log or not. If the log isn't whole, the
case is `Inconclusive`. Only then may a missing line help it pass, and only after the moment that line would have been
written.

**A stop is never judged by missing lines.** "Application is shutting down..." is written as the stop begins, so a driver
whose stop fails writes after it. systemd says how it ended: "Deactivated successfully." is a clean end, and "Failed with
result '…'" is `Failed`. With neither of the two, the case is `Inconclusive`. "Killing process … with signal SIGKILL"
says that something was left over, and that is `Failed` too.

Where the case can be judged by something that must be there, such as a health answer, a count or a film, use that, and
let the log only support it.

This prints all of it for one start. Take the start's time with `date +%s` just before you start it, and give it with
`@` in front. Our unit's lines come first, then journald's own for the whole boot, where the boot's "Journal started"
shows that the search works. Compare the times in the square brackets:

```bash
whole() {   # whole <unit> <the start's time, as @seconds>
  sudo journalctl -b -u "${1:?}" --since "${2:?}" -o short-monotonic |
    grep -E 'is starting with|Application is shutting down|message\(s\) dropped because|Deactivated successfully|Failed with result|Killing process'
  echo "journald's own lines, this boot:"
  sudo journalctl -b -t systemd-journald -o short-monotonic |
    grep -E 'Journal (started|stopped)|Suppressed [0-9]+ messages from'
}
```

Save only these lines of journald's, never all of them, since one of the others may hold the machine's own id. A search
by `_SYSTEMD_INVOCATION_ID=` never shows "Suppressed", because journald writes that line itself.

Read 24 December 2026: [journald.conf](https://www.freedesktop.org/software/systemd/man/latest/journald.conf.html) and
.NET 11.0.0's
[console queue](https://github.com/dotnet/runtime/blob/v11.0.0/src/libraries/Microsoft.Extensions.Logging.Console/src/ConsoleLoggerProcessor.cs).
