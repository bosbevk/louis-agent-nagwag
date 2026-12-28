# NFX23, a failed log write never holds the Eye

![NFX23 at a glance: a failed write made .NET close its log queue, a reader that stalled later could then hang whoever logs, and now the failed write is kept from .NET so the queue stays](diagrams/NFX23-a-failed-log-write-never-holds-the-eye.svg)

One failed write could, later, have hung the Eye until a restart. It was found by reading .NET's source after NFX22,
and was never seen. None of this has run on the real Eye. It works on reliability (14) and testing and shipping (18)
of the [goal](../GOAL.md).

## One failure, and the queue is gone

.NET's console logger puts each line in a short queue that one thread writes out, and ours drops lines when it is
full. But at the first write that throws, .NET closes that queue for good and says nothing. From then on whoever logs
writes the line itself. If the log's reader later stalls, that thread hangs, and so does everybody who logs after it:
the gates, the controller, the health check.

It takes two faults in a row, a failed write and then a reader that stalls, so it is very rare. A closed reader isn't
the first of them, since .NET swallows that one itself.

## A writer that never fails

`UnfailingWriter` sits round the console's output and errors, put on before the service is built. It swallows a failed
write or flush, so .NET never hears of one and keeps its queue. That is the *Decorator* pattern. The text of the failed
write is lost. .NET sends a line on in pieces of 256 characters, so a long line may leave its beginning, and the next
line then follows on the same row. A second queue of our own, or `NoteQueue` at every place that logs, would have been
more work for less, since ASP.NET's own lines would stay outside the second.

`FailedLogWriteTests` runs the service with .NET's real console logger, over a console whose first write fails and
whose next one hangs, and checks that whoever logs isn't held. A test of the small writer alone would prove little.

The idea to keep: how a dependency behaves after its first failure is part of your design. A *bounded queue* protects
you only while it is still there, so read what the code does next.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
