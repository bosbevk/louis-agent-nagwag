# When a pick lands, and before you hand a plan back

Detail for [`/plan-a-feature`](SKILL.md). Read it each time a pick or an answer changes a plan, and before you hand a
plan back.

## Follow the pick everywhere

Fold a pick into the step it changes, not only under *Approved during the build* or *Your answers*, then follow it
everywhere. Search the plan, its *Concepts*, its checks page, its family's drafts and every picture's JSON for the old
rule's words, and mend or report each place. A changed rule's paste list names every sentence and picture that states
the old one; a record's sentence beside it is read again word for word, and you say whether the new rule still does it.
A pick that changes how a call ends reaches every sum that uses the call's time.
A design that turns down a row of the plan changes that row in the same change.

A pick for a child that has no page yet goes under the parent's *Approved during the build*, by the step it belongs to,
and its check goes in the parent's Verification.

A step that moves to another plan takes its rows, files, docs and pictures with it, named in both plans.

Save a copy of a page before a pick replaces what the page stands on, so the way back is still there. A way back that the
plan names stands whole in the planning repository, never only in a scratchpad, which a cleanup can clear, and the plan
says whether it was reviewed.

For each question that moves off Louis's page, say which of its facts stay there. When a question falls away, search
every page for the old question numbers, since the ones after it move up. When a fact changes, carry it into any question
that is already with him, and tell him what changed.

## Count again

An added row (its cases counted), test or commit changes the step's size, which step is called the biggest and the
number Louis approved: tell him in the same reply, and say how a step past about ten is shown. Count both halves of a
cut step, recount to the next milestone when the order changes, and leave the other numbers as they are when a step
goes. A page that counts days is redone in the same change as the answer that alters its order.

## Louis's first page

A limit shortened for his page keeps each of its conditions. "Open it only while the program runs and its last line says
open" is not the same limit without "while the program runs".

Count the page without link addresses and list marks, up to its first `---`:

```bash
awk '/^---/{p=0} /^## /{p=0} /^## For Louis/{p=1;next} p{gsub(/\]\([^)]*\)/," "); sub(/^ *[-*] /,""); sub(/^ *[0-9]+\. /,""); n+=NF} END{print n}' <the plan's file>
```

## Before you hand back

List picks and reviews again, compare the page with planning's newest commit and name it. A later pick goes into the
next fold, unless it changes safety.

A run not in yet gets a marked table with what is expected and an empty result column, and the page isn't shown to
Louis until it is filled.
