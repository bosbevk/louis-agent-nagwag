# What a plan's Design holds

Detail for [`/plan-a-feature`](SKILL.md), *What it holds*, item 2. Read it before you write or review a plan's
*Design*. It says what changes and why, and it always has these:

- **An overview, and the pictures that fit** (Louis's pick, 2026-11-30), with JSON in the branch diagram folder, drawn by
  Nagwag's own tool, as `docs.md` says. Use [`/draw-a-diagram`](../draw-a-diagram/SKILL.md) for how. No doc holds
  Mermaid. A picture too big to read is split in two. The overview is always drawn. Each of the other four is drawn when
  the plan changes what it shows, and one left out is named in a line that says why, so he can ask for it.
  - *Overview*, a `cards` picture under the plan's opening line, as every doc opens: what the plan builds and its main
    parts.
  - *Interface design*, a `classes` picture: the interfaces and records the change uses or adds, every implementation
    behind them, old and new, each new one marked with the step that builds it, and who creates, reads and calls whom.
    Drawn when the plan adds, moves or changes a type.
  - *Architecture*, a `flow` picture: the boards, programs and services, and which step builds or changes each. Drawn
    when the plan adds or changes one of those, or what one references.
  - *Communication*, a `sequence` picture: who calls whom, in order, for the main case, with what each call carries.
    Drawn when who calls whom, or what a call carries, changes.
  - *Objects*, a `flow` picture: the instances the main case holds in memory, and which holds which. Drawn when what is
    held in memory, or who holds it, changes.
- **A namespace map**: a table of every type the plan adds, moves or changes, with its folder, its namespace and the
  step that does it. Tests are in it too.
- **Folder trees**, when the plan adds or splits projects or folders: the tree today and the tree after. A folder table
  lists every type a step adds, with the expected size of its main file. A step that names a new file gives the count of
  the folder it lands in, each subfolder counted on its own, test folders, message folders and their `Holes/` folders
  too. When a pick adds a type, count its folder against six again, and name the new folder in the plan when it needs
  one.
- **What the words and the calls carry.** For each tool a model calls, its name as the model sees it, which is the C#
  method's name for a pack's tool and the wire name in `DeviceTool` for a device's. Then every argument's description,
  who reads the argument and how the tool gets that reading, and what the answer tells the model when the change has no
  effect. For each text with a hole that holds a list or a set, the type that writes it. For a method only tests call,
  what it takes and which rows go through it.
- **Who writes the words an AI reads.** A step that adds a tool, or any other text an AI reads, names who writes its
  words, by the owners in [`/route-specialist-work`](../route-specialist-work/SKILL.md). They are written before that
  step starts.
- **The numbers it rests on.** The designer works out again each number the design rests on, one from a brief or an
  earlier draft too, and names those that came out different.
- **What is reused.** For each piece, the existing component or the package it uses. Look up each package, each planned
  test's too, in `Directory.Packages.props`. One that isn't there is new, and is put to Louis first, with
  [`/put-a-finding`](../put-a-finding/SKILL.md), and asked for with every package it brings that we don't have yet.

---
[The skill](SKILL.md)
