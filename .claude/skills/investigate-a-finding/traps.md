# Traps earlier findings fell into

Read at step 5 of [the skill](SKILL.md), when you check each option's claims. Each line is a mistake to look for.

- A part that only shows a value, taken for one that acts on it.
- "A test can't show that", with no fake named that it was tried against. Name the fake, or say it wasn't tried.
- A state a test has seen change, taken to mean that the old state's work is already told to stop.
  `CameraStates.TryChange` sets the new state first and cancels the old state's token after.
- A start path read out of order. Trace it as the program runs it.
- A new member's name never checked against [csharp-names.md](../../rules/csharp-names.md).
- Two parts with no written arrow between them, assumed free of a dependency cycle, when only a check proves it.
- A test of a process-wide event that counts any instance, when it must filter by the one it caused.
- A package's symbols that Rider can't find. The package's nuspec, its manifest, names the commit whose source to read.
- A documentation page that says nothing about a thing, taken for a no. Read the source of the version we use, and name
  that version.
- An opcode's operand kind guessed from its name, not read in the .NET runtime's `opcode.def`.
- A MemberRef or a TypeRef, a metadata row in compiled code, counted as a use, when one row serves every use of a
  member.
- A test that accepts either of two answers, where one accepted text can never occur. Check that each can really
  occur.
- A message's words changed, and a test that asserts the old words are absent left as it was. Nothing can write them any
  more, so it goes on passing for nothing. Search the tests for the old words, each `Does.Not.Contain` among them.
- A switch named in a tool's docs, taken to work in the build we have. The docs can describe another build, so check the
  switch against the one that is installed.
