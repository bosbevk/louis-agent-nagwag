# 0012. The siren's board restarts itself in three layers

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 16 of 5 December 2026, after an investigation)

![0012 at a glance: Three layers, each on top of the one before: the service manager restarts a service, a silent service is ended and started again, and the chip's own timer restarts the board](diagrams/0012-the-sirens-board-restarts-itself-in-three-layers.svg)

## Context

The siren's board is the part that must keep working. Software stops in different ways: a program crashes, a program hangs without crashing, or the whole of Linux stops answering. One kind of guard does not catch all three.

## Decision

- **Linux's service manager, systemd, restarts a service that stopped.** Its limit of five starts in ten seconds is switched off and a short wait is set between tries, so it never gives up.
- **Each service reports that it is alive, from its real work.** The report is sent only when the service's work went round, never from a timer that would keep ticking in a service that hangs. A service that falls silent is ended and started again.
- **The chip's own timer restarts the whole board.** When Linux stops answering, the board restarts within 15 seconds at most on this board.
- **A dead board is noticed, not revived.** None of the three brings back a board that is dead. The main board notices when the broker is gone and shows a fault on the screen and the app.

## What it costs

While a service restarts, the siren is deaf. So the waits are kept short, and a camera that hears nothing sounds its own alarm, by record 0009.

The small message that reports "alive" is a few lines of ours or a package, and a package comes to Louis first.

The settings are checked against the version of systemd on the board's own Linux when part 6 is planned.

## Links

- [systemd, the service unit](https://www.freedesktop.org/software/systemd/man/latest/systemd.service.html)
- [systemd, sd_notify](https://www.freedesktop.org/software/systemd/man/latest/sd_notify.html)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
