# Nagwag's documentation

Read them in this order, or jump to the part you need. Nothing of Nagwag is built yet, so most of these say what
is designed and planned, and each one says so.

## 1. What Nagwag is

| Doc | Type | Read it to… |
|---|---|---|
| [Project README](../README.md) | Tutorial | Get the overview: what Nagwag is, and where things are in the repository |
| [The goal](GOAL.md) | Explanation | See what Nagwag is for, which skills it teaches and in which parts, and when a part is done |
| [The plan](plans/nagwag-plan.md) | Explanation | See what is being built and in what order: the system, the device tools, the brand, the market and the rules, and the fifteen parts |
| [How it is built](plans/nagwag-implementation.md) | Reference | See each device's boards, wiring, printed parts and assembly |
| [The earlier build guide](build.md) | Reference | The first design with two units, superseded, kept as the record of its prices |

## 2. How it is designed

| Doc | Type | Read it to… |
|---|---|---|
| [Architecture](architecture/README.md) | Explanation | Know how the pieces fit and why, in arc42's twelve sections, each marked as designed and not built |
| [How the parts talk](architecture/how-the-parts-talk.md) | Explanation | Follow what travels between the boards, the devices and the app |
| [Decisions](adr/README.md) | Explanation | See why each lasting choice was made and what it costs, one record each, from 0001 |

## 3. How we work on it

| Doc | Type | Read it to… |
|---|---|---|
| [Development guide](CLAUDE.md) | How-to | Work with Louis step by step: the rules, the loop of a step, the hard stops, and the skill for each job |
| [Claude's instructions](../.claude/README.md) | Reference | See how what Claude Code reads is laid out: what loads always, what loads for a job, and the hooks |
| [The work log](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag) | Reference | See what is next and what is done, every part, fix and cleanup |
| [The way of working](plans/nagwag-way-of-working.md) | Explanation | See how the framework's way of working comes over to Nagwag, in six children |
| [Plans](https://github.com/bosbevk/louis-planning/tree/main/nagwag/docs) | Explanation | Read the plan of the work in progress |

## 4. What is written as it is built

| Doc | Type | Read it to… |
|---|---|---|
| [Projects](projects/README.md) | Explanation | Know how each C# project works, once it has code |
| [Guides](guides/README.md) | How-to | Do one thing, such as enrol a device, once it can be done |
| [Fixes](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag+label%3Afix) | Reference | See what broke, why, and the test that now holds it |
| [Write-ups](learning/README.md) | Explanation | Read what each finished part built and taught |

---
[Project README](../README.md) · Next: [The plan](plans/nagwag-plan.md)
