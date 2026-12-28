# NCL12 part one, the everyday numbers become settings

![NCL12 part one at a glance: each number keeps its default and gets a range and a refusal that names it, a sensor number is held where another value noticed less, numbers that lean on each other are not set apart, and the chat's limits on what it sends and takes are settings too](diagrams/NCL12-the-everyday-numbers-become-settings.svg)

The Eye and its chat go by many numbers, such as how long a photo is kept and how long to wait for an answer. Most of
them sat in the code. Now they stand in `appsettings.json`, each at the value it already had, so nothing behaves
differently until you change one. [The settings page](../guides/the-settings.md) lists them and says how. None of it
has run on the Pi.

It works on six skills of the [goal](../GOAL.md). They are tool design (4), cost and token economics (13) and
reliability (14), then safety (15), observability (17), and testing and shipping (18).

## A setting is a promise

A setting promises three things. Leave it alone and you get the *default*. Change it, and anything inside its *range*
works. Go outside, and the program doesn't start, and it says which setting is wrong and what it may be.

The chat and the Eye both name the setting and never repeat what you wrote there. .NET's own message quotes a value it
can't read, and that value could be a key pasted on the wrong line. The chat has a key among its settings today, and the
broker's key comes to the Eye's settings later.

That doesn't cover everything on the Eye. A damaged settings file and .NET's own log settings may still be quoted. A few
older checks, such as on a wait or a pin, still show the number they read.

The default is what most people run. The range is what guards you, since it is everything anybody can do to the program
later. So some ranges open one way only. The time before a new visit may be shorter than two minutes and never longer,
since longer would make the Eye notice less.

One number shows why a range has to be looked at as hard as the code. How often the sensors are read could be set to
0.3 seconds. Somebody who then came after ten full quiet seconds could get no event, because quiet is counted in whole
readings. Now only half a second is taken.

A misspelt group of settings is a different trap, since nothing reads it and nothing refuses it. So every start now
logs the names of the settings that aren't at their default, never their values. If yours is missing from that line,
you misspelt it.

## Measure before you make a number adjustable

It is tempting to make every number a setting and let the owner tune it. The presence driver's numbers were tried
first, on made-up nights with a failing sensor or wire. Those are a model of the driver, not a recording and not a real
door.

Other values of six of its seven numbers made the Eye notice less somewhere, even where they helped elsewhere. So those
six may only be what they are today, and the start says so. The seventh is how often an unreadable wire is noted in the
log, and it has a real range.

That is the idea to keep from AI work too. A knob whose effect you haven't measured isn't a feature. It is a way for
somebody to make your system worse without finding out.

Reaching the start check isn't enough either. The check and the driver each read the driver's limits for themselves, so
a setting could have passed the one and never reached the other. Now there is one object, checked and then handed to
the driver.

## Numbers that lean on each other

Some numbers only make sense beside another. Two sensor readings must still fit inside the time a sighting is held, or
a short movement slips between them. Quiet is counted in whole readings, so a reading period that doesn't divide the
quiet time evenly ends a visit later.

For numbers like these a range each isn't enough, since two good values can make a bad pair. The easy way out is to
hold them, and the sensor timings are held.

Where two can both move, the ranges can be made to meet and never cross. Claude can be told that a list may have 18
lines at most. The number past which an answer is thrown away is never below 18. No pair of allowed values gets that
backwards.

## The limits on the model are settings too

The chat sends a picture to Claude and takes an answer back. How long it waits, how big the picture may be and how long
the answer may be are now settings, under `PictureReading`. So are the limits on getting a photo and reading the Eye's
health.

In an AI system these are not housekeeping. The length of an answer is money, since you pay for every token. Too few
tokens, and an answer about a busy picture breaks off and isn't used. The picture's size has a ceiling because the
model has one. It takes 10 MB once the picture is written as text, which is about a third larger than the file.

One number was also hiding in words a model reads. The photo tool told the AI that a photo lasts ten minutes. A setting
decides that now, so the description names no time.

## Read a file once

The chat checked its settings as it started. But .NET kept watching the files, and the framework read its settings
again later. A file that turned wrong in between would have ended the chat in a stack trace, quoting what stood in the
file.

The fix is to read once. A changed file now counts from the next start. Check a value and use that same value, never a
second reading of it.

The Eye reads its files once too. It used to follow them while it ran. A wrong value saved then could make its own
stop fail before the lights were dark and the camera had stopped.

## A good refusal in the wrong place

Making the Eye's port a setting turned up a crash. A setting refused while the Eye was still being built ended the
program as a crash. The words were right, but the code that turns a failure into an ordinary end began only when the
Eye ran.

Now the building happens inside it, so a refused start ends with code 1 and its reason. The port itself only picks a
number on the Eye's own computer. The two addresses it answers on stay in code, so no setting can open it to the
network.

## What holds it

A test compares the settings page's tables with `appsettings.json` and the ranges in the code, so the page can't
drift. The random nights play again with the visit time drawn from its range. Another test hangs health checks back to
back, and they don't pile up. No eval measured these settings.

## What isn't there yet

Nothing has been tried on the Pi. The sensor numbers were judged on made-up nights only, and only the bench can say
what a real door does. No test holds that a port written into the file while the Eye runs changes nothing.

## For the framework

Three pieces aren't about Nagwag. `AllowedRange<T>`, in `src/Nagwag.Devices.Contract/Ranges/`, is a least and a most
that any program's setting could use. `SettingsSection` with `SettingRule`, in
`src/Nagwag.Bench.Cli/Starting/Sections/`, reads a group of settings strictly and never repeats a value. It is the
fuller of the two strict readers here, the other being the Eye's. `ChangedSettings`, in
`src/Nagwag.Devices.Service/Settings/Changed/`, names what isn't at its default.

## What to read

[Change the Eye's settings](../guides/the-settings.md) has every number and its range.
[The device service's page](../projects/Nagwag.Devices.Service.md#configuration) tells how the Eye checks them at its
start.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
