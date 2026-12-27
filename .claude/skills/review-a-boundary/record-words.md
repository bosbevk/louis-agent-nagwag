# Checking proposed record words, and a design with nothing built yet

Detail for [`/review-a-boundary`](SKILL.md). Read it before you check a record's new words, a claim that no record
changes, or a design no code exists for. The design is at the end.

A session may ask for a check of a record's new words before they are pushed, often two owners' drafts merged. It
checks words, not a push: nothing is run, and the report says so. It opens with a *Verdict*: whether the words close
the review's findings, and with how many changes. Then *Finding by finding*, each earlier finding closed, closed with
a change, or open. Then *New paths and seams*, each with its guard, its scenario, the change that closes it and its
test, where two drafts were joined read first, since a merge can bring back what one draft closed. Then *Clashes
looked for*, a line for each record the words touch. Then *The merged words I would accept*, each change marked
beside it (`[C1]`), the rest the drafts' own words, and *Could not check*. The words stay Louis's to approve.
Words with no code yet are ranked by what they would allow once built. For a switch, ask what in code proves the place
it is meant for, who sets it, what missing and unreadable mean, what shows it is on, what a restart with it left on
does, and which commit takes it out (record 0017's bench switch, whose draft said "on the bench" and had only a
condition that is always true). When the claim is that no record changes, answer each record yes or no with its
sentence, read whole in the record and never from the pick's quotes, and name the condition in the design that keeps the
answer true.

For a switch, ask too what was changed while it was on, whether that is saved, and whether it is still used once the
switch is off. For an exception to a rule about a kind of thing, list every thing of that kind in the records and plans,
and name the ones it covers. When a strict check is loosened, list every value of the enum it asks about, and look
for the pretend twin's own copy of the check. When words carve a thing out of a rule ("an X isn't a Y"), ask whether
one thing can be both, and which rule then holds. Before words go to Louis, search every draft not yet in a record for
words on the same record, so he never approves two that clash, and check that the plan he reads beside them already
carries the picks they rest on.

When words give a time, ask what counts it, from which moment, and everything that can make it longer. Words that lean
on another exception name no end date of their own. For each question to Louis, ask whether a safe default makes it
needless, or whether it can wait for a later part. Give each block of words the one question it waits for, and never one
block for two. A table on the page says which block goes in when.

When a record neither allows nor forbids a thing, call it arguable, give the sentences on both sides and the exact
words, and leave it to Louis.

Save the words you propose in a file of their own, beside the report and named in it. A later look replaces the report,
and words that stand only there are lost with it.

## A design with nothing built yet

The layers, the lifecycle and the severity scale hold as they are, and four things change.

- **What was reviewed** is each design page by its version and time, beside the commit of the code it stands on. The
  report says that it is a look on paper, that nothing ran, and that the review of the code still comes.
- **Evidence** is a sentence of the design, or a source read at a named version: a package's or .NET's code, a standard,
  a maker's page. What depends on how the thing gets built is a hypothesis. Rank each finding by what it would allow
  once built.
- **A finding closes on paper** by words in the design. Give those words, the owner who puts them in, and the step whose
  test will hold them. Check that the test pages say what the newest design says. Name apart each finding that only a
  release nobody has written yet would close, and say for each part of that release what happens when it is missing.
- **What was read and not tried** goes under *Could not check*, with the step that will show it.
