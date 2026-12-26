# How an answer is made up

Detail for [`/investigate-a-finding`](SKILL.md): how an owner's answer is shaped, several findings at once, what the
answer names it read, and how a PDF and a long draft are handled.

## Several findings at once

From one review or one brief, they are answered one by one, each under its own heading with its own claims checked, its
three options, its pick and its own paste block, so the session that asked can act on one and leave another. Two that
share a cause say so, and each still gets its pick. In a thread each pick is reported on its own, and a hard stop gets
its own card, one at a time, as [`/put-a-finding`](../put-a-finding/SKILL.md) holds.

A finding whose premise depends on another finding's pick is answered after that pick, and its answer says so:
"answered after <the other finding>'s pick", with what the premise is. Until then it is listed, not answered.

## A second gap found on the way

One the finding's answer exposes in another step or file is not folded into the pick. It goes under its own heading at
the end, *Found on the way*, with what was seen and its file and line, and no pick: the session that asked sends it to
be investigated as a finding of its own (N2.2.1.2.4's B3, which exposed `ToolGate.Settle`'s answer to a late *off*).

## A pick that changes another owner's pick

A pick that changes one another owner already gave, and the session took, names that pick and its owner. It is sent to
that owner before the build step that needs it, never built on while the two stand side by side.

## An owner gives three options and a pick

A domain owner's answer holds three options and a pick. When it can't give them, it says why, and what research would
let it: a data sheet it could not read, a probe only the session can run, a source behind a login. It never gives a
pick with fewer options because the rest were hard to find, and never gives one it could not support. It never leaves
the pick "for Louis" either: his standing rule of 2026-12-21 takes the owner's pick, so only a hard stop is his, and
the answer says which hard stop it is.

## A finding whose tests can't exist yet

When the parts a pick rests on aren't built, its tests can't be written now. The answer still gives them, as a table
for the later steps: each test by what it asserts, the pretend device or fixture it runs on, and the part or step that
builds it, so the plan that builds the part carries them in.

A table of planted mistakes written without a run is marked as unproved, since a row of it can turn out wrong: the
building session runs each plant before it counts.

## What the answer names it read

- **The paste block names the commit it read**, so the building session sees whether the code moved since.
- **A field read names its tag or its commit**: a package's or a repository's own source is read at a named version,
  never "the latest".
- **A standard read only through a summary is marked that way.** When the standard's own text could not be read, say
  "read through a summary, not the text", with the summary's source, and leave any clause number it gave unconfirmed.

## A PDF

WebFetch returns a PDF only as binary. Download it with `curl` into your own folder of the scratchpad, then read it
with `pdftotext <file>.pdf -`. A summary of a PDF is never the source.

## A long draft

Claude Code on Windows refuses a Bash command somewhere past about 10 KB, a heredoc's body included. Keep each
command under it: a longer draft goes in the report itself, or in several files each well under it.
