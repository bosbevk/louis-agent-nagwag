---
name: draw-a-diagram
description: Draws, changes or fixes a picture in Nagwag's docs, as a JSON file that Nagwag's own tool, src/Nagwag.DocDiagrams, draws as an SVG. Use when a doc in Nagwag needs a picture, such as "add the overview diagram" or "draw the communication picture", or when a diagram's JSON under a diagrams folder in Nagwag is added or edited. Holds the four steps, the commands that draw and check, the kinds with their shapes and tones, and which pictures each kind of doc shows.
---

# Draw a diagram

A picture in Nagwag's docs is a JSON file in a `diagrams/` folder beside its doc, and the SVG beside the JSON is what
Nagwag's own tool draws from it. Four stops come first.

1. **Never edit an SVG by hand.** The next draw undoes it, and `--check` fails on it. Change the JSON.
2. **Never put a Mermaid block in a doc** ([the framework's ADR 0118][f0118]). A picture is a JSON file our tool
   draws.
3. **Never commit one without the other.** The JSON and its SVG go in the same commit, after `--check` passes.
4. **A picture that draws wrong is never patched here.** The drawing is the framework's released packages, so a
   fault in it is fixed in louis-agent and released as a new version, and that version is taken here
   ([decision record 0015][n0015]). Send it to its owner with `/put-a-finding`.

## The four steps

The framework's guide [Draw a diagram][guide] has every field and a whole example of each kind. Read its part for
a kind you have not written in this session.

1. **Write the JSON** in the `diagrams/` folder beside the doc, named for what it shows. First look in that folder
   and the doc for a picture of the same thing: one that is there is changed, never drawn a second time. When a rule's
   wording changes, search every picture's JSON for the old words too. Every file has a `kind`, a `title`, a `caption`
   and the kind's own part. Nagwag draws four kinds:
   - `cards`: the overview every doc opens with, and a decision record's or a write-up's.
   - `flow`: boxes and arrows. It also says its `type`, straight after its `kind`: `component` for parts, `activity` for
     the steps of a procedure, `object` for things in memory, `package` for sets of projects, `deployment` for what runs
     on which board, and `communication` for who talks to whom. The guide's [*Say the type*][type] has all eight.
   - `sequence`: who calls whom, in order.
   - `classes`: the types of a project and how they relate.
2. **Draw it.** `dotnet run --project src/Nagwag.DocDiagrams`, from anywhere in the repository. It draws every
   picture under `docs/` whose SVG differs from its JSON, names each one it writes, and names a JSON it can't
   read with the reason. A plan's pictures sit in the private planning repository instead, beside the plan in its
   `nagwag/docs/diagrams/`, and are drawn there from Nagwag's checkout with `-- --docs ../louis-planning/nagwag/docs`,
   which draws only the folders named `diagrams` in the folder it is given; `--check` works after it the same way. While another agent changes other
   pictures, draw only your folder's, as with `-- --docs docs/architecture`. Never link a live plan's picture at a fixed old commit: it lives beside the
   plan. An agent that may not run the tool hands its JSON to the session, which draws it, checks it and looks at it.
   A brief that forbids a build, or another session that has the build slot, still lets you draw. Build nothing: run the
   copy already built, `src/Nagwag.DocDiagrams/bin/Debug/net11.0/Nagwag.DocDiagrams.exe`, or a copy of it from your own
   folder, started in the repository with the same arguments. Where `dotnet` is allowed, `dotnet run --no-build --project src/Nagwag.DocDiagrams`
   does it too. Windows' Smart App Control can block the tool in its own build folder (Code Integrity events 3033 and 3077).
   Then run the copy in `tests/Nagwag.Rules.Tests/bin/<configuration>/<framework>/`. If a rebuild is blocked there too, put it to Louis.
3. **Link it** in the doc as a markdown image whose alt text says what the picture shows, not what it is.
4. **Check it.** Whoever draws it opens the render and reads every name before handing back; an agent that can't render
   it says it has not been looked at. To render one on Louis's Windows machine, give Edge a headless screenshot with
   both paths in full. Make the window as large as the SVG's own `width` and `height`, since a smaller one cuts the
   picture off. An agent writes the PNG in its own scratchpad folder, made by the Write tool since `mkdir` is refused,
   never beside the SVG, its path in full and never in a variable, since the path guard refuses one it can't place:
   `"/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless --disable-gpu --window-size=<width>,<height> --screenshot=C:/…/picture.png file:///C:/…/picture.svg`.
   To see it as a phone does, 390 px wide, write a small page in your own folder that holds
   `<img src="file:///C:/…/picture.svg" width="390">`, and take that page's screenshot the same way with
   `--window-size=600,900 --force-device-scale-factor=3`. At 390 px the layout must hold and nothing may be cut off;
   small text may need zooming in. For a tall picture that can't be read whole, look at a second screenshot of a small
   page that shows only the changed part.
   An arrow's word on a trunk that several arrows share reads as every one's, so look where each word sits.
   Then run `dotnet run --project src/Nagwag.DocDiagrams -- --check`, which writes nothing and exits 1 naming any SVG
   that isn't what its JSON draws. It never says that a picture can be read. It runs before every commit that touches a
   picture, and in every review of one. No test runs it, so this run by hand is the check.

## A picture in `hardware/`

A doc in `hardware/**` follows [the docs rules](../../rules/docs.md), so its pictures come from a source too. A
doc picture, such as a guide's overview or its steps, is our JSON in a `diagrams/` folder beside the doc, drawn from
the repository with `dotnet run --project src/Nagwag.DocDiagrams -- --docs hardware`, which draws every `diagrams/`
folder under `hardware/`, and checked with the same arguments and `--check`. A circuit's picture is its KiCad
schematic, checked by `kicad-cli sch erc`, never a hand-drawn image. A photo or a measured drawing stays what it is.
The pictures that have no source today are redrawn from one only when their doc is next touched, never in a sweep.

A `cards` row holds at most four cards, since the picture's width is fixed. A name wraps at its spaces, and a single
word never does, so count the letters of the longest word in any name of the row. Five cards are fine when none passes
15 letters. Three are the most when a word passes about 22 letters, or a whole title about 20 characters. Never start a
row of six, whose text is down to about 15 letters a line: give the rest a row of their own. An older picture with five
or six that reads well stays as it is until its doc is next touched. `--check` passes a title that runs off its card, as
one of more than about 18 letters has in a row of four, so look at the drawn picture as an image. Keep a card's text to
file names, not paths, since a long path is one unbroken word and spills past its card.

## The names an icon and a tone take

The tool reads `icon` and `tone` as enums, so a name it doesn't hold stops the picture from being drawn ("can't be
drawn: The diagram's file can't be read: The JSON value could not be converted to …DiagramIcon"). Pick from these, never from memory: `lock`, `orange`, `tool`,
`eye`, `check` and `list` look right and are refused.

| Field | The names |
|---|---|
| `icon` (37) | `chip`, `user`, `users`, `box`, `server`, `database`, `world`, `message`, `shield`, `code`, `folder`, `file`, `browser`, `checks`, `chart`, `cloud`, `settings`, `branch`, `mail`, `search`, `book`, `terminal`, `stack`, `info`, `calendar`, `clock`, `phone`, `home`, `tag`, `paw`, `bed`, `dining`, `scales`, `exchange`, `chevron-left`, `chevron-right`, `play` |
| `tone` (7) | `plain`, `blue` (who starts it, such as the app or a person), `green` (Nagwag's own parts: the brain, the siren's board, a device), `violet` (the framework), `teal` (contracts and data), `amber` (files, records, logs), `red` (what runs outside, such as the model or the relay) |

They are the `[WireName]`s of `DiagramIcon` and `DiagramTone` in the `LouisAgent.Diagrams` package Nagwag takes.
When a new version of the package changes them, the package is right and this table is fixed.

## A shape on a flow's box

A box of a `flow` names a `shape` only where the shape means something, and most name none.

- `data`, a slanted box: a file, a folder, a log, a record or a store.
- `decision`, a box with pointed ends: a box that asks a question, each arrow out an outcome. List its "yes" box before
  its "no" box, since boxes that tie in a row keep their order in the JSON.
- `terminal`, a pill: a person. In a picture that tells steps in order, also what sets it off and what it ends in.

## The overview's shape

The overview is a `cards` picture in one shape. What the doc is about is the `highlight` card, alone in the first
row. Its main parts are in the row under it, each linked from it, so they hang from its rail. What else it has goes
in a further row with no links, and is drawn quiet. A link runs only from a card to one in the row just above or just
under it. The tool refuses any other ("doesn't join two neighbouring rows"), so when a row is split in two, a card in
the lower one is linked from a card in the row above it, or from none. An overview whose parts are an ordered list over
several rows takes no links at all. In every kind of picture, a caption is bold up to its first colon, so put one there
only when the words before it are a heading.

## A sequence's tones

A `sequence` shows a tone on a participant's badge and nowhere else: every call is the look's violet running to blue, and
every answer is grey. So give each participant the tone that says what it is, and don't count on a call's colour to say
who sent it. The picture writes its own title and its own key, and the key gives each tone used these words: `blue`
starts it, `green` this project, `violet` the framework, `teal` contracts and state, `red` outside the process, `amber`
files and data. So read the key in the render, and ask whether each participant really is what it says.

## A class chart's kinds

In a `classes` picture a type's badge shows a letter read from its `kind`: write `interface`, `record`, `enum`,
`abstract` or `static` in it, or the badge shows C for a class. A relation's `kind` decides its line: `holds`,
`inherits` and `implements` are the violet structure, `creates` is blue and `uses` is thin grey. Choose `holds`
for what a type is built of and `uses` for what it only calls.

A line in `members` takes one `+`, at its start: `"+Name, Provider, Voice"`. The tool leaves out only the pluses a line
starts with, so one before a later name is drawn as it stands.

## Which pictures each kind of doc shows

Every doc opens with the overview, straight under its opening line (Louis, 2026-11-19). The rest depend on its
kind, as `/write-the-docs` lists them under *The pictures*; the two tables are the same, and a change to one
changes the other. Each picture stands beside the part of the doc it explains, and a rewrite keeps every picture
the doc had.

| Kind | After the overview |
|---|---|
| Tutorial | An `activity` flow of the lesson's steps, start to the result |
| How-to | An `activity` flow of its steps, beside them; none when it has no steps, such as a table of fixes |
| Reference | A `classes` or `package` picture of what it lists, where it lists types or projects |
| Explanation | The story's pictures, each beside its part: a `component` flow, a `sequence`, an `object` flow |
| Project doc | A `classes` picture, and by its kind: a library its main path as an `activity` flow and a `sequence`; a program, such as the siren's board's, a `sequence` and a `deployment` picture of the board it runs on; a console tool its `activity` flow; a contracts library nothing more |
| Decision record, write-up | The overview; a story picture beside its part where the story has one |
| Plan | Those of its four pictures that fit (`/plan-a-feature`) |

## Checks

- Every `icon` and `tone` is in the table above, and every box and arrow is one the code, the decision record or
  the plan it shows has.
- The JSON and its SVG are both in the commit, and `-- --check` ends "0 stale, 0 that can't be drawn".
- No line crosses another. The check catches a line through a box or a word on a line, never two lines crossing,
  so look. Boxes that tie in a row keep their order in the JSON, so a crossing is usually fixed by swapping two
  nodes there (N2.2.1.2.4's golden guide, 2026-12-13, whose fix loop crossed the line into commit).
- The doc links the SVG with alt text, beside the part it explains, and no picture it had was lost.

## Handing it over

Show Louis the JSON, the SVG looked at, and the `--check` line, with the step that changed it. A picture that draws
wrong, or a kind or a field the tool refuses, goes to its owner as a finding (`/put-a-finding`), never worked round.

## An example

Decision record 0015 opens with its overview, `docs/adr/diagrams/0015-the-framework-only-as-released-packages.json`:
the record is the `highlight` card alone in the first row, and its three rules hang from it in the row under it.
Drawn with the tool, it was linked under the record's opening line, and `--check` passed.

```json
{
  "kind": "cards",
  "title": "0015 at a glance",
  "caption": "Nagwag takes the framework only as released packages, and a fault in the framework is fixed in louis-agent and released as a new version.",
  "cards": {
    "rows": [
      { "cards": [ { "id": "top", "icon": "book", "title": "The framework only as released packages", "look": "highlight", "text": "Accepted, 6 December 2026." } ] },
      { "cards": [
        { "id": "c0", "icon": "box", "title": "Packages, never source", "text": "No copied file and no project reference." },
        { "id": "c1", "icon": "code", "title": "Fixed where it lives", "text": "A framework fault is fixed in louis-agent." },
        { "id": "c2", "icon": "tag", "title": "A new version, then here", "text": "Tagged, published, then referenced." }
      ] }
    ],
    "links": [ { "from": "top", "to": "c0" }, { "from": "top", "to": "c1" }, { "from": "top", "to": "c2" } ]
  }
}
```

## References

- The framework's [Draw a diagram][guide], with every field and a whole example of each kind
- [The framework's ADR 0118][f0118], why a picture is our own JSON and never Mermaid
- [Decision record 0015][n0015], the framework only as released packages, so a drawing fault is fixed there
- `src/Nagwag.DocDiagrams`, the tool, and `/write-the-docs`, *The pictures*
- The framework's [draw-a-diagram](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/draw-a-diagram/SKILL.md),
  at `d4f13bda`, rewritten here

[f0118]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0118-a-diagram-is-data-our-renderer-draws.md
[n0015]: ../../../docs/adr/0015-the-framework-only-as-released-packages.md
[guide]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/draw-a-diagram.md
[type]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/draw-a-diagram.md#say-the-type
