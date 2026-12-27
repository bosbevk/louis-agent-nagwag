# NFX11, a setting the Eye doesn't understand stops the start

> **Explanation.** What happens to a misspelt setting on the Eye, and what that teaches. **Elsewhere:** the Eye's
> settings are in [the device service's page](../projects/Nagwag.Devices.Service.md#configuration).

![NFX11 at a glance: .NET drops a misspelt key without a word, so the Eye checks its own sections key by key before it builds anything, and a refusal names the key and never the value](diagrams/NFX11-a-misspelt-setting-stops-the-start.svg)

This fix works on three skills of the [goal](../GOAL.md): reliability (14), safety and security (15), and testing and
shipping (18).

## A typo that says nothing

Say you write `Health:RefreshPeriud` where you meant `Health:RefreshPeriod`. .NET fills your settings by matching each
key to a property. A key that no property has is simply dropped. The default stays in force, nothing is said, and you
believe your number holds.

## Try the strict switch before you trust it

.NET has a switch for this, `ErrorOnUnknownConfiguration`, and four of the Eye's sections already used it. It isn't
enough on its own.

When it refuses, it names only the last part of the wrong key. For a stray `Camera:Pan:Bogus` you hear about `Bogus`,
and have to hunt for where it stands. It also lets one kind of stray key through. Say a file gives
`Health:CheckDeadline` as text, and another source writes `Health:CheckDeadline:Seconds`. .NET reads the text, never
looks under it, and says nothing.

## So the Eye walks the keys itself

Before anything is built, the Eye goes through each of its own sections, key by key. It holds each key against the
options that section fills. That covers a part this Eye doesn't have too, so a typo under `Lights` stops an Eye with no
lights.

The refusal names the whole key and never its value, since a value may be something private:

```text
No setting takes Health:RefreshPeriud, so the device service did not start: what is written there would change
nothing and say nothing. Check its name and where it stands, or take it out.
```

A time written as an object is refused the same way. One value written where a whole group of settings belongs is
refused too, but in words of its own, since the name may well be right. Another program's `DEVICE` in your shell is
enough to do that.

## A test that finds the settings by itself

A hand-written list of settings goes stale. So the test reads the settings from the options types themselves, and puts a
stray key in each place it finds. A new setting is covered without anyone adding it to a list. A new section does have
to join the list in `OwnSettings`, and the test goes red until it does.

## What it still doesn't see

A misspelt section name, such as `Helth:`, is nobody's section. Nothing reads it, and nothing says so. An empty `[]` or
`""` where a whole section or a group belongs counts as left out.

The bench's switch for a photo is treated differently, by
[decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md). A value it can't read doesn't stop the
start: the switch is off.

## The lesson to keep

**Check input against the list of what you know.** Anything that isn't on the list gets refused out loud. And when a
library offers a "strict" mode, try it with wrong input and see what it really catches.

The same holds for an AI agent. The arguments a model gives a tool are input too, and a misspelt one that's quietly
dropped leaves the model believing it was heard.

## What to read

[The Eye's settings](../projects/Nagwag.Devices.Service.md#configuration) says what each does. The walk is
`UnknownSettingGuard`, and .NET's own switch is in
[its configuration binder](https://github.com/dotnet/runtime/blob/main/src/libraries/Microsoft.Extensions.Configuration.Binder/src/ConfigurationBinder.cs).
[Every setting in its place](NFX12-every-setting-in-its-place.md) tells how the chat's own settings are held to one list.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
