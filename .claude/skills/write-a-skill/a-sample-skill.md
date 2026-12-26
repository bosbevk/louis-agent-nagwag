# A sample skill

Detail for [`/write-a-skill`](SKILL.md): a small skill, whole, in this repository's shape, for a job done here: redrawing
the docs' pictures. It is an example only, not a skill here, since [`/draw-a-diagram`](../draw-a-diagram/SKILL.md) holds
that job. Read it before you write a new skill's text.

````markdown
---
name: redraw-a-picture
description: Redraws a picture in Nagwag's docs from its JSON with Nagwag's own tool, src/Nagwag.DocDiagrams. Use
  when a diagrams/*.json file in Nagwag changed and its SVG must match it again. Holds the command, the check, and
  what is committed.
---
# Redraw a picture

A picture in the docs is a JSON file, and the SVG beside it is what Nagwag's own tool draws from it.

1. **Never edit an SVG by hand.** The next redraw would undo it. Change the JSON.
2. **Never commit the JSON without its SVG.** The check fails on a picture that isn't what its JSON draws.

## Steps

1. Change the JSON in the `diagrams/` folder beside the doc.
2. Run `dotnet run --project src/Nagwag.DocDiagrams` anywhere in the repository.
3. Run `dotnet run --project src/Nagwag.DocDiagrams -- --check`, which must end "0 stale".
4. Look at the SVG yourself, and show it with the step.

## An example

When the tool came, every picture was drawn again with it: "0 written, 40 unchanged", and the check exited 0, so
nothing in `docs/` changed.

## References

- `src/Nagwag.DocDiagrams`, the tool, and decision record 0015, why it draws with the framework's packages
````

What makes it good, by Anthropic's guide:

- **The description says what and when**, in the third person, names Nagwag, and uses the words a person uses
  for the job. A bad one is "Helps with pictures". It doesn't say which, or when to load it.
- **The stops come first**, two of them, each with its reason.
- **The steps are short and exact.** The command is written out in full, because it must run one way.
- **Only what Claude doesn't know, and short.** No word on what an SVG is; our paths and the two traps. Under 200.
