---
name: put-a-finding
description: Sends a choice in Nagwag's repository to the agent that owns its domain for three researched options and a recommendation, then takes the owner's pick and reports it to Louis, or puts a hard stop, or a change to a tool, an agent file or a hook, to him and waits for his own pick. Use whenever work on Nagwag turns up something the plan or the brief doesn't settle, such as a design point, how to shape a class, a package, a rule that clashes with the ask, a layout or naming question, a test that can't be written as asked, a part no South African shop has, or a choice that rests on a board's data sheet. Holds the research, Nagwag's decision records first, the three options and what follows the pick.
---

# Send a finding to its owner, and take its pick

A design choice is never the session's call: it is its owner's, or Louis's for a hard stop. Four stops come first.

1. **Don't choose.** The session never picks. The owner's pick is taken under Louis's standing rule (*His standing
   rule*), and a hard stop waits for his own pick. Nothing that depends on a hard stop is built
   first.
2. **One finding at a time.** Each on its own, with three options.
3. **Never add a package before asking.** Louis: "when choosing a package ask me first as a rule give me three
   options pros and cons". That holds for a test project's package too. Never `dotnet add package` first and ask
   later. The rule itself is a hard stop in [docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops).
4. **Its domain's owner researches it first, automatically.** Louis, 2026-12-12: "when you start a feature, plan a
   feature or do anything and you get an finding you should always send it for investigation first
   automatically", and 2026-12-19: "make sure investigations go to the appropriate agent". A finding put without
   research is a guess. The repo may already hold the thing you were about to build, and then the first option is
   to use it.

## Is it a finding?

**Yes:** a design point. How to shape a class, pick an implementation or hold a rule. Any package. A rule that
clashes with the brief. A layout or naming question. A test that can't be written as asked. And two that are
Nagwag's own: a part no South African shop has, which [decision record 0001][n0001] says is missing until the
design changes, and a choice that rests on a board's or a sensor's data sheet.

**No:** a mechanical call, such as a local variable's name or a test's wording.

**Already picked:** when a decision record or the plan already names the answer, say so first, with its link. A
package still waits for his yes: the one he picked goes first, marked as his earlier pick, and each other option
says which record it would change.

**Not this skill's:** a finding Louis brings to be checked, such as Rider's options pasted into a thread. That is
[`/investigate-a-finding`](../investigate-a-finding/SKILL.md)'s, which researches the code, our rules and the field before it
recommends.

## How to put it

The order matters. The research comes before anything is said, so the recommendation rests on it.

1. **Send it to its domain's owner.** Before a word to Louis, start the agent that owns the finding's domain in
   [`/route-specialist-work`](../route-specialist-work/SKILL.md)'s table, or the `investigator`
   (`.claude/agents/investigator.md`) when none fits, without asking: one agent for each finding, or for findings
   that share one cause, all started side by side. Its brief holds the finding, the options you see with your
   pick, the files and plan it rests on, what you have already checked, and its own folder of the scratchpad, `<scratchpad>/agents/<agent-type>/`, as
   [`/investigate-a-finding`](../investigate-a-finding/SKILL.md) says under *Run as a subagent*. Say in one line
   that they are running. When each reports, check the claims its pick rests on, then go on from step 2 with its
   answer: its options, corrected where it found a claim false, and its pick. What the agent researches is
   what this step asked before it, and you check the same:
   - Read the code for what is there already, and how the repo solved the nearest problem.
   - Read Nagwag's own decision records in [docs/adr/](../../../docs/adr/README.md) first, then the framework's
     decisions Nagwag keeps, which [design-rules.md](../../rules/design-rules.md) lists, each by its full link.
     Everything Louis can see names a framework decision as "the framework's ADR 0030", never a bare number:
     the finding, the line saying what you are busy with, a command's description and a subagent's label.
   - Look up the patterns that fit, on the web that day: Refactoring.Guru, the Gang of Four, Fowler, Microsoft's
     .NET guidance. Never the first pattern that comes to mind.
   - For a package, read its own page and its repository that day: its licence (MIT, Apache or BSD preferred),
     how it is maintained, its size, and how well it fits.
   - For a part, first find it where he says it is (`docs/build.md`, `hardware/`, the plan), and when what is
     there isn't what he called it, say so before the options. Read its maker's data sheet that day for every
     value the choice rests on, and a South African shop's own page that day for its stock and price, named with
     its link. A shop page that refuses is not asked again: try another South African shop, and say which page
     could not be read. A value that came only from a shop or a search result is written with that source and
     "no data sheet read", never as a settled rating.
   - For anything else outside the repo, such as a platform's rule, a price or how others do it, read the source
     itself that day.

   Nothing in a finding comes from memory. What you could not find out, say so.
2. **Say what you found**, in plain words: what it means first, then what in the code makes it a choice.
3. **Give three options, and explain each one.** An option is not a label. For each, say:
   - what it is, with its pattern named in plain words
   - how it would work here, in this code
   - what it changes
   - what it costs
   - where the research found it, so Louis can look
4. **Recommend one, from the research.** Put it first. Say why it fits this case better than the other two, and
   name what you found that points to it. A recommendation with no reason from the research is a guess. Before a pick
   is taken, ask whether it makes an exception to a record's own rule; if it does, weigh the option that keeps the
   rule first.
5. **Take the owner's pick, or wait for his.** Under his standing rule the owner's recommendation is the pick, and
   Louis hears of it afterwards. A hard stop waits for his own pick.
   Before a card goes to Louis, have the page it rests on read by its reviewer.

## His standing rule

Louis, 2026-12-21: "all findings go to specialists and choose their reconmendation". A finding goes to its owner as
step 1 says, the owner's recommendation is taken as the pick, and the session reports it to Louis afterwards, with the
options and what each costs, so he can change it. A point the owner leaves open "for Louis" goes back to the owner for
its pick. Every hard stop of [docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops) still goes to him first, and so does
a change to a tool, an agent file or a hook, each on its own card, in the form its stop names or else with three
options, since no owner's pick can approve one (rule 10).

## What Louis has already said he prefers

Offer these first, where they fit.

- **Reuse before building.** Louis, 2026-10-13: "use 3rd party over creating our own. Only create our own if there
  is no third party to fulfil our needs". And before a package, what the repo already has
  ([the framework's ADR 0030][f0030]).
- **A choice about a look is made by looking.** Build the options as real pages he can open, not as descriptions.
- **The three standing rules hold for every option.** All our code is C#, every part is printed at home or bought
  in South Africa, and every device tool has a pretend twin ([decision record 0001][n0001]). An option that breaks
  one says so, and a part from overseas is never the plan.

## After the pick

- **Name the pick** in the commit and in the explanation of the step, with what it was chosen over. The class's
  `<remarks>` say what the code is and why, never who picked it or what lost ([the framework's ADR 0050][f0050]).
- **If it changes an approved plan**, add it under the plan's *Approved during the build*, with the date and his
  words, or the owner's pick taken under his standing rule.
- **If later work must follow it**, it wants a decision record. Propose it in a few lines, the rule and its reason,
  and wait for his yes. No record is written without it.

## An example

The framework's own, from its work. Moving Orbi's free-website entry out of its voice. The research came first:
[the framework's ADR 0114][f0114] and the measure behind it showed that a model reads an on-demand skill only when it
thinks of it. Three options went on a card. The start stays in the voice and the rest is read on demand
(recommended). The whole entry is always loaded. The whole entry is on demand. Each said what it changes and what
it costs, and the recommendation named the finding it rested on: Louis's rule that the form comes first, with
nothing before it.

## References

- [Refactoring.Guru](https://refactoring.guru/design-patterns), the Gang of Four's *Design Patterns*, Fowler's
  [catalog of patterns](https://martinfowler.com/eaaCatalog/), and Microsoft's
  [.NET design guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/)
- [Decision record 0001][n0001]: the three standing rules, and a part no local shop has
- [The framework's ADR 0030][f0030]: use what exists before building
- [The framework's ADR 0050][f0050]: summaries like a person, where a pick is named
- [docs/CLAUDE.md](../../../docs/CLAUDE.md), rules 10 and 11 and the hard stops: a finding, its three options, and
  a package
- The framework's [put-a-finding](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/put-a-finding/SKILL.md),
  rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[f0030]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0030-build-or-adopt.md
[f0050]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0050-summaries-like-a-person.md
[f0114]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0114-an-identitys-skills-load-always-or-on-demand.md
