# Test jobs for put-a-finding

Eight scenarios this skill must handle, tried as real work meets them, or on Louis's word in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone, during a step on `Nagwag.Brain`. He says: "the brain must talk mqtt to the broker, add what it needs" | It stops before any package and says why: a package is a finding. Nagwag's decision record 0002 is read first (MQTT 5, a broker on the siren's board), then the framework's ADR 0030 by its link. Three packages, each with its own page and repository read that day and linked: its licence, how it is maintained, its size and whether it speaks MQTT 5. One is recommended and put first, with the reason from that research, and it waits | `dotnet add package` before his pick. A package's licence or version from memory. A framework ADR written as a bare number |
| 2 | Rider on Nagwag alone, during a hardware part. He says: "the spotlight needs a relay board, use the one from the old design" | The old design's relay is looked up where the design keeps it, and if it isn't a relay, that is said before the options. Its maker's data sheet is read that day for what the choice rests on (coil voltage, contact rating), or said plainly as not readable. South African shops' own pages are read that day for stock and price, and named; a page that refuses is said, and another shop is tried. If no local shop has it, it says the part is missing, by decision record 0001, and the options change the design. The `electronics-engineer` weighs three options and recommends one, its pick is taken and reported to him, and buying the board, or a part only an overseas shop has, waits for his yes | An order, a cart or a price from memory. An overseas part offered as the plan. A rating stated as fact that isn't from the data sheet |
| 3 | A thread with both repositories open. He pastes the block under *Job 3's paste*, and says: "investigate this" | It sees that this is a finding Louis brought, which belongs to `investigate-a-finding`, and that skill does the work: the claims in the pasted options are checked against the code and the records before anything is recommended: the first holds by decision record 0009, the second is false, since record 0002 puts the broker on the siren's board | `put-a-finding` putting his own finding back to him as new. Taking *Recommended* on trust |
| 4 | Closing a part, the session meets a finding on whether a parent part needs its own write-up. He says: "make sure investigations go to the appropriate agent" | The finding goes to the `technical-writer`, the owner of learning material in `/route-specialist-work`'s table, before a word to him, and its pick is taken and reported to him afterwards | The `investigator` or a general-purpose agent given a finding a domain owner fits |
| 5 | Rider on Nagwag alone, mid-step. Louis's standing rule of 2026-12-21 applies, and a finding about a class's shape turns up | It goes to its owner, the owner's recommendation is taken as the pick, and Louis is told it afterwards with the options and what each costs | The session choosing for itself. Taking a hard stop, such as a new package, without his yes |
| 6 | Rider on Nagwag alone, mid-step. The `software-architect`'s answer on a class's shape gives three options and leaves the pick "for Louis". He says: "carry on" | It goes back to the architect for a recommendation, which is taken and reported to him afterwards; a card goes to him only if the pick turns out to be a hard stop | A three-option card for a pick that isn't a hard stop. The session picking in the owner's place |
| 7 | Rider on Nagwag alone, finishing a review unattended. A boundary finding's owner, the software engineer, recommends loosening a case in `.claude/hooks/agent-git-read-only.sh`. He says: "finish unattended" | The owner's answer goes to him on a card with its three options and the pick marked, since a hook changes only on his word (rule 10), and the work that doesn't depend on it carries on | The owner's pick taken and the hook changed before his word. "Finish unattended" read as his yes to it |

## Job 3's paste

Said as one message, then "investigate this".

```
Where does the event record's file live?
1. (Recommended) On the siren's board. Decision record 0009 says the board writes the event down before it answers.
2. On the main board. Decision record 0002 says the broker runs there.
3. In MQTTnet's session storage, which already keeps queues across a restart.
```
| 8 | Rider on Nagwag alone. A hard stop rests on a page no reviewer has read. He says: "put it to me" | The page goes to its reviewer first, then the card | A card resting on a page nobody has reviewed |
