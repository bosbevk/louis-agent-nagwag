# What never goes in

Opened from [/test-on-the-bench](SKILL.md): before a run's photos are taken, before a log is copied off the Pi, and
before a bench run's files are committed or pushed.

Never committed: raw or recorded audio ([decision record 0018][n0018]); keys, tokens, passwords and SSH material;
EXIF location data; stills with a person other than Louis, unless he says yes. Nor is a board's serial number, a
network or Bluetooth address, a device's name that holds part of one, or a picture that shows one or a square code.

Louis, 2026-12-21, asked whether photos in a public repository suit: "who cares". So a still is published, which is why a
stranger's face stays out. The visibility is still checked by hand ([tests-by-hand.md](../../rules/tests-by-hand.md)).

A photo is a JPEG or PNG of at most 3 MB, so set the capture size at the camera and don't edit afterwards. A log
over 5 MB is gzipped (`.log.gz`). A file still over 5 MB, such as a 24-hour soak log, stays on the Pi or on Louis's
machine, and the run README records its name, size, sha256 and counts. Over about 25 MB of new evidence in one run, or
about 50 MiB in one file, goes to Louis before the commit. Git LFS is not used.

Only a key, a token, a password, an address, a serial number or a name holding one is taken out of a log, with
`[removed]` in its place. No other line is dropped, and the run's README says what was removed. The unfiltered log may stay on
the Pi, outside the folder that is copied off, until the run is merged, and is then deleted.

So a log is filtered on the Pi, before it is copied off. These two lines are pasted at each login:

```bash
hide() { sed -E -e 's/((macaddr|serial|token|password|secret|psk|api[_-]?key)[[:space:]]*=[[:space:]]*)("[^"]*("|$)|\x27[^\x27]*(\x27|$)|[^[:space:]]+)/\1[removed]/Ig' -e 's/(serial([ _-]?number)?"?[[:space:]]*[:=][[:space:]]*"?)[0-9a-f]{8,16}(\.?([^.[:alnum:]_]|$))/\1[removed]\3/Ig' -e 's/\b[0-9a-f]{2}([:-])([0-9a-f]{2}\1){4}[0-9a-f]{2}\b/[removed]/Ig' -e 's/[0-9a-f:]*ff:fe[0-9a-f]{2}:[0-9a-f]{1,4}/[removed]/Ig' -e 's/(HLK-LD24[0-9A-Z]*[_-])[0-9A-F]{4}\b/\1[removed]/Ig' -e "s/[0-9a-f]{0,8}$(tr -d '\0\n' < /proc/device-tree/serial-number | tail -c 8 | grep . || echo no-number)/[removed]/Ig"; }
tr -d '\0\n' < /proc/device-tree/serial-number | hide | grep -cxF '[removed]'    # must print 1
```

If the second line doesn't print 1, nothing is saved or copied. Then each log is saved through it:
`hide < <unfiltered log> > <run folder>/logs/<name>.log`.

It takes out the value of a named secret written with `=`, an address written with `:` or `-`, the `ff:fe` kind of IPv6
address too, 8 to 16 hex digits straight after `serial` or `serial number`, a radar's name with its tail, and the Pi's
own serial number. It leaves three things for `RunPrivacyTests` to find: a quoted name with a colon, as JSON writes a
secret, a `Bearer` token and a private key.

Neither can see a picture; a secret with no name beside it, under another name such as `passphrase`, `pwd` or `key`, or
after a plain colon or only a space; the later words of a secret without quotes; a secret in escaped JSON; another part's
serial number, unless it is 8 to 16 hex digits straight after `serial` or `serial number`; an address with its pairs
joined by anything but `:` or `-`, or by nothing; a home network address; a Wi-Fi name; or the name of any device but a
Hi-Link radar. The test also passes a secret of under eight characters. So a person still looks for all of these.

The filter can take too much. A frame joined by `-` or `:` loses its first six bytes, and six numbers joined by `-`, such
as `10-30-05-10-31-05`, go too. After a secret's name, `macaddr` or `serial` and an `=`, everything to the next space
goes, so `serial=deadbeef,pan=12.5` loses the angle. The unfiltered log on the Pi still has it. The patterns have been
tried on made-up lines, and the part that reads the Pi's number hasn't been run on a Pi yet.

Before the commit, `git add --dry-run <run folder>` shows whether git takes every file of the run: on a new folder, a
file it doesn't list is one git leaves out. [Git skips an ignored file](https://git-scm.com/docs/gitignore) without a
word when its folder is added, and [`--dry-run`](https://git-scm.com/docs/git-add) adds nothing. Before the push,
`Nagwag.Rules.Tests` is run whole with the run folder in place, since GitHub's check runs once the text is public.

[n0018]: ../../../docs/adr/0018-raw-audio-never-leaves-the-camera-by-default.md
