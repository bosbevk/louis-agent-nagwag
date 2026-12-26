# NCL11 and NFX12, every setting in its place (27 December 2026)

![NCL11 and NFX12 at a glance: the chat's settings file that now lists every setting but a secret, a spy that writes down each key the chat asks for, a copied default that must not hold back a newer one, and a settings file of its own for the bench runner, so the Eye starts](diagrams/NFX12-every-setting-in-its-place.svg)

Two small changes about the same question: where does a setting live? NCL11 answers it for the chat, and NFX12 for two
programs on the Pi. They work on three skills of the [goal](../GOAL.md): reliability (14), safety and security (15), and
testing and shipping (18).

**Nothing ran on the Pi, and the settings file there wasn't opened.**

## One place to see the chat's settings

The chat now lists every setting it can take in its `appsettings.json`, except the secrets. That added 78 settings and
changed none. The values the program binds from them, 227 in all, were compared before and after.

Before, many settings lived only inside the code, or inside the framework. You can't turn a knob you can't see. A setting
you left at nothing is in the file as `""`, `[]` or `{}`, and the chat reads it as if it weren't there.

## A spy that records questions

A list like this goes stale the day somebody adds a setting. So a test, `EverySettingTests`, puts the chat together with
one extra settings source on top. That source holds nothing. It only writes down each key it is asked for.

.NET asks the newest source first, so every question passes the spy, and the spy answers none of them. The chat behaves
as before. Then the test compares the questions with the file, both ways. A missing setting turns it red. So does a key
that nothing asks for, such as a misspelt one.

In testing, a stand-in that records its calls is called a **spy**. It finds the framework's settings too, because it
watches what the program does, not what somebody remembered. It can't see a setting that is read only once the chat is
running, or one that `Program.cs` reads by itself.

## A default you copy can hold back a better one

Writing a default into your own file has a catch. Say the framework waits 30 seconds today, and your file says 30. Next
month the framework finds 60 works better. Your file still says 30, and your file wins. Nobody chose 30, and nobody
notices.

So the test keeps a list of the values that are really our choice. It takes out each other value, one at a time, and
checks that the chat ends up with the same settings. If it doesn't, the file holds something that isn't the default. You
then put it back, or say on the list that you chose it.

## Which one is wrong?

Filling in the file made an old error message much less useful. The chat found a wrong setting by the value the error
quotes. It shows the name, never the value, which may be a key. Now many settings are blank, or hold one same word such
as `off`. So the value alone points at all of them.

The chat now first uses what the error says about *which* setting it means. Only when it says none does the chat name
every setting that holds the quoted value. The tests try this on the real file, full of look-alikes.

## The mark in the wrong file

The bench runner's gate wants a mark: the Pi's own serial number, in the setting `Composition__BenchBoard`. Its guide
told you to put it in `/etc/nagwag/eye.env`, the file whose settings you load before you start the Eye.

The Eye reads that group of settings strictly. A name under `Composition` that it has no setting for stops the start, and
`BenchBoard` is one. So following one guide could stop the program in another.

Refusing is still right. Say you misspell `Composition__Presence`, the setting that picks real sensors. A lenient program
ignores the line and runs on **pretend twins**, the stand-ins we test with. Those see nobody, and you think you're being
watched over. A start that stops is noticed at once. So the Eye stays strict, and the mark moved.

It now lives in `/etc/nagwag/bench-runner.env`. **One file, one program.** When two programs share a settings file, each
has to accept names it doesn't know, or one of them breaks. When the real motors are wired in, the Eye will need the mark
too, and its own file will then hold a copy.

If your `eye.env` still has the mark,
[the runner's guide](../../hardware/eye/guides/run-the-bench-runner.md#the-word-and-the-boards-mark) has one line that
moves it without showing the number. A window that already loaded the old file still remembers the mark, so close it.

This was found by reading the code. One test holds that the Eye refuses the mark, naming the key and never the number. A
rule test reads the guides, so that none puts another program's setting in `eye.env`. It only sees a line that names both
the file and the setting.

## The lesson to keep

This matters for an AI agent too. An agent that sets something up for you follows your guides to the letter. If two
guides quietly disagree, it does both.

## What to read

[The chat's configuration](../projects/Nagwag.Bench.Cli.md#configuration) says what is in its file and what stays out.
[A red test, a missing line and an empty setting](NFX7-a-red-test-a-missing-line-and-an-empty-setting.md) tells of
another way a setting can be quietly wrong.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
