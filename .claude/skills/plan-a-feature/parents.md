# A parent's plan, and what a plan says about hardware and open points

Detail for [`/plan-a-feature`](SKILL.md): the parts of a plan that only a parent, a hardware part or an open design
question needs. The skill says what every plan holds; this file says how these extra parts are written.

## Changing a draft that isn't yours

An unapproved draft another session wrote, or a parent that is a work record in the import format, is added to and
never rewritten. Mark each addition with its date and who made it, keep the record's own lines word for word, and
never touch its timing or status; they are the main session's and Louis's to move.

## A parent's children table

A parent's plan lists its children in a table, and the table has a *State* column with one of four words:

| State | It means |
|---|---|
| draft | The child's plan is written, and Louis hasn't approved it, so nothing is built from it |
| active | The child is being built now |
| parked | The child is not being built now, and its plan stays as drafted |
| waiting for hardware | The child starts once its hardware is on the bench |

A draft that is set aside is parked, so the column always holds one word. A parked child's plan opens with one banner, always worded the same way, so a search finds every parked plan:
`> **Parked.** This child is not being built now. It starts once <what it waits for>, and its plan stays as drafted.`

A dependency between children says what the child waits for. One kind is **starts once its hardware is on the
bench**: it names the part or the board, never a date, and the child's *State* is *waiting for hardware* until the
bench step that proves the part is done.

For each child, name what it uses from the others, and check that its *Waits for* lists them.

A parent whose bench moves into a child closes when that child's bench passes, and may merge earlier on Louis's word.

A plan that spans two parents goes in nagwag/docs under a plain name, linked from both parents.

## When a plan is cut before Louis approves it

His page stays on the parent, with every question the children share, so he answers each one once. Each child opens with
a short page of its own: what he gets from it, what it costs and when. It links the parent's questions, and asks only
what is the child's alone. The parent keeps what the children share, and each child has its own steps, tests and
done-when.

When a design turns out to be a parent with children, its overview picture opens the parent, and the product manager
writes the JSON of a new overview for each child.

## When an approved plan is cut

Its text stays as he approved it, and one dated line under *Approved during the build* holds the cut. The test engineer
gives every check its one home ([`/plan-verification`](../plan-verification/SKILL.md), step 41). The plan also says
which review round his yes already covers, and for which of the merges.

## Exceptions in a record name the hardware

A decision record's exception, such as a bench run that may differ from the pretend twin, names the part or the
hardware it applies to. A child's id may say when the exception ends or which work it covers, as decision records
[0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md) and
[0007](../../../docs/adr/0007-a-tool-call-carries-a-short-lived-token.md) do, but never stands in for the hardware:
ids are renumbered when a parent is cut again, and a part is still what it was. When a part is split, look for every
record that ends at that part's number, and ask whether the split moves that end.

## Long runs on hardware

A plan with a run that takes hours or nights holds one short paragraph, headed *Long runs on hardware*, that says who
starts the run, where its logs live, how long it runs and what counts as a pass, and how a miss is counted against a
reference: a stimulus the test caused or a second sensor that saw the same thing
([`/plan-verification`](../plan-verification/SKILL.md)). Where nothing can be counted against, the paragraph says so.

A child's bench comes before its closing step, so the run's folder, and a last setting the run decides, are reviewed too.

## Where a decision's work goes

When a decision touches several children, its work goes in the earliest child where its hazard first appears, and
both plans say so: the earlier one names the work it takes, and each later one says it was done there and links it.

## A power and its lock land together

A step that gives a caller a new power, such as a tool that changes a setting, never lands before the lock that
guards it. Both are in the same step, or the lock lands first and shut, and whatever opens it lands with the power. The
plan lists every action that can reach the power and says what the lock does to each: a change, a read, a restart, and "back to defaults", which can move the very value the lock protects,
so the plan must answer what the lock does to it.

## A step that waits on another part

A step that can't start until another part's work lands, a record's words, a package or an owner's answer, is cut out
as a child of its own, with that wait in its *Waits for* cell. Left inside its parent, it holds the whole parent open
(N2.6's tenth step became N2.6.1). Waiting for a step of another plan means waiting for that plan's merge, and a child is
cut where the waiting changes.

## Open points for an architect

A question for an architect, such as where a boundary falls, is not something Louis must answer before step 1. It goes
in its own section, *Open points for an architect*, kept apart from *Waiting for you* so his list holds only what is
his. Each point names its owner, the architect it goes to, and what the plan does until it is answered.

## A hardware adapter's design stub

The design stub for an adapter over a hardware library, such as a serial port or a pin, asks three things together:
where it lives, when it opens and who releases it. A plan that settles only the first leaves the owner of the
resource unsaid.

## Evidence that stays on Louis's machine

*Sources* may list evidence that is not in any repository, such as a photo, a meter reading or a log kept on his
machine. Give it one line saying what it is and that it stays there, so the plan never links a path no one else can
open.

## Step numbers a child already uses

Before a step is inserted in a plan, search the records and the other plans for the step numbers of every child, since
a child may already carry the number and an inserted step then shifts what a record names (`grep -rn "step 6" docs/adr
docs/work-log.md`, and the same in the planning repository).

When a plan is cut into children, its step numbers go on across them: the first holds 1 to 7, and the next starts at 8.
So a design, a test page or a record that names a step still names the right one. Each child says so above its steps.

## A long plan, and a long Verification

A plan of any length opens with a "read this first" line that says what it settles and where its open points are. A
*Verification* section that grows past a screen or two becomes a page of its own, linked from the plan, with the
done-when kept in the plan itself. Two children may share one *Verification* page.

## When a plan removes or postpones a part

Ask first whether the part's replacement needs the same code, since then it is changed, not removed. Count what goes
from the code, never from memory. Find who else uses its helpers, so a shared one stays. Name the records, golden
files and docs that mention it, and search approved plans, records and promises made outside for the part. Check
whether it overturns an earlier pick of Louis's. Order the steps from the callers inwards, each leaving the build green.
When a part is removed or only postponed, also ask what it was quietly correcting, which safety rules lean on it, and
what each parent's *Done when* says about it.

## A check a later part takes out, and a move

A check that a later part takes out gets a second test that pins why it is there, so the later part turns it red. When
a pick takes a case out in a later step, name the test that holds its planted mistake from then on. A
move that touches more than a few files is a commit of its own, and is counted in the number of steps Louis approves.

## A step that lets a caller change a setting

It is Opus high, locked or not, since it sets a range, a fallback and the gate's answer.

## A list of text changes

A list of text changes to approved docs names what it waits for, and is checked against today's plan before it is
applied, since the plan may have moved.
