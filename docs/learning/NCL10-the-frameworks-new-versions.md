# NCL10, the framework's new versions

> **Explanation.** What changed for the person at the terminal when the Eye's chat moved to the framework's new
> versions, and why a yes there counts for one call only. **Elsewhere:** how the question works is in
> [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md), and how to answer it in
> [Ask the Eye from a terminal](../guides/ask-the-eye-from-a-terminal.md).

![NCL10 at a glance: the chat runs on the framework's newest packages, its question offers a yes and a no only, and a yes counts for one call](diagrams/NCL10-the-frameworks-new-versions.svg)

The Eye's chat is built on louis-agent, the framework, which Nagwag takes as packages. This cleanup took their newest
versions, in two steps. It works on skill 16, human in the loop, of the [goal](../GOAL.md): a person stays in charge of
what the AI does.

## What you notice

The first step moved the packages, and the chat's opening now says it runs on louis-agent 0.6.0.

The second step is the one you feel. Before the Eye turns or speaks, the chat still shows you the call and waits. The
line under it now reads `[y] yes, [n] no:`. It used to offer `[a] yes for this chat` as well. This program never took
that yes. Typing `a` got you two lines saying so, and nothing ran. So the screen offered a choice that wasn't there.

Type `a` now and it is a no, like any other wrong key. One small thing differs at the `You:` prompt. An `a` typed there
is a line like any other, so it goes to the model and costs one short turn.

## Why a yes counts for one call only

When you say yes, you have read one call: this tool, this angle. That is all you agreed to. A yes for the whole chat
would cover calls you haven't seen yet, with angles and sentences the model hasn't made up yet. On a camera that turns
and speaks, that is no longer you deciding. So every act asks again, even the very same one twice. The framework's
[ADR 0138](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0138-a-call-waits-for-a-person-bound-to-its-answer.md)
puts it as a call that waits for a person, whose answer counts for that call alone.

The design is one word. The program's rule, `AskBeforeActing`, tells the framework to ask about such a call every time.
The framework then leaves the whole-chat yes off the question, reads a typed `a` as a no, and refuses such a yes in its
engine, the part that runs the calls. Before, the program caught the letter itself on its way in. That code is gone.

## How it was proved

The tests type at the framework's real chat over a pretend Eye, and count what reaches its head, never what the screen
says. They try the whole-chat yes in all three spellings, `a`, `A` and `ForThisChat`, and the head stood still at each
one. Another test orders the same turn twice, and you are asked twice. A third goes past the typed question, straight
to the engine, for a pan, a tilt and a sentence. A yes for the whole chat is not taken, the call keeps waiting, and the
call's own yes runs it once.

A test is worth something only if it can fail. With the program's rule put back to plain asking, 23 of 30 tests failed.
That rule is one word, and this is the word to look at.

No chat with the real model was run, since that costs money. Nobody has yet looked at the new question in a live chat
in a coloured terminal either.

## What to read

The project page's part on the question, in [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md). Then
[decision record 0015](../adr/0015-the-framework-only-as-released-packages.md), on why the framework comes only as
released packages.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
