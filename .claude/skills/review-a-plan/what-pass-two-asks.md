# What pass two asks

Detail for [`/review-a-plan`](SKILL.md), step 4. Read it before you start pass two: it holds the main case, the
concerns that cross every plan, and the pre-mortem, in the order you do them. The sources it names are in the skill's
*References*.

## The main case, as the person

Follow one real user from the first thing they do to the result, step by step, and at each step ask what they see and
what the system holds. A gap shows up as a step the plan has no part for: the alarm nobody hears, the input the reader
can't read, the case the farmer meets on night one.

## The concerns that cross every plan

Google's design docs always weigh security, privacy and observability, and count *Alternatives considered* among the
most important sections. The rest of this table is this repo's own rules. For each row, the plan either answers it or
says why it doesn't apply.

| Concern | The question |
|---|---|
| Failure | What happens when each outside service, the model, the network or a board fails or is slow? |
| Security and privacy | What does it trust, what does it store, who can see it, and how is it deleted? |
| Cost | What does one use cost, who pays, and where is the cap ([the framework's ADR 0007][f0007])? |
| Limits | Which limits of a platform, a tool or a part does it rest on, and were they read in its docs or data sheet? |
| Observability | How will we know it works on the farm, and see when it doesn't? |
| Measurement | What proves it is better, before and after ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 7)? |
| What Louis does by hand | Accounts, approvals, parts bought, documents and keys outside the code, and how long they take |
| Questions to Louis | For each, can it wait until something rests on it? |
| A wait for another plan's step | Does that step reach `main` by itself, or only with its plan's whole merge? Has that plan found something new since this one was written? |
| The alternatives | Did the plan say why not the obvious other way, with sources? Is a pick a stopgap for something an approved plan already chose? |
| A way back | Is each way back the plan keeps whole, saved in the repository, and reviewed? |
| A part before its time | Does a step or its test use a type or a part that only a later step, a later step's package or another repository brings? What stands in until then, and what does Louis read meanwhile? |
| Conditions | On which conditions did an earlier review close a finding, and which step holds each? |
| Reuse | Does the repo or a maintained package already hold a part it builds ([the framework's ADR 0030][f0030])? Does another plan already hold this work? |
| The pretend device | Can it do what each child promises, or does a step first have to teach it? |
| New refusals | For each one, list every caller the records name. Does it stop one that must get through? |
| Too much | Does a part solve a problem no one has now? Google's reviewers watch for over-engineering ([the framework's ADR 0055][f0055]) |
| Tests | Would each step's test actually fail if the step were broken? |
| Timers | Add up each bench case's waits. Can any timer in the code act by itself before the case ends? For a bound over a repeating read, is the worst case written as the gap plus the read? |
| Dead parts and stop rules | For each "it counts only if", what would a dead part show? For each stop rule, who or what sees its sign, stage by stage? |
| Files on a device | For each file, which plan publishes there, and to which folder? |

## The pre-mortem

Imagine the part shipped and failed six months later. Write down every reason it could have failed, then keep those the
plan doesn't already guard against. This is Gary Klein's pre-mortem: assume the project has just failed and give the
plausible reasons for it. Starting from the failure makes it safe to name the doubts a plan's author would rather not
hear.

[f0007]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md
[f0030]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0030-build-or-adopt.md
[f0055]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0055-keep-it-simple.md
