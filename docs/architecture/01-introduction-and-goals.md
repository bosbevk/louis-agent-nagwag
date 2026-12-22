# 1. Introduction and goals

![Nagwag watches, judges and acts within limits](diagrams/01-introduction-and-goals.svg)

> This page describes the design the plan approved on 5 December 2026. None of it is built yet. As each part is built, its page here is checked against the code and this note goes.

Nagwag is a night watcher for a home, a farm or a business. Cameras outside notice movement. An AI agent in a disc on a wall indoors looks at what a camera saw and decides what it is. A cat is written down. A person waiting at the gate gets a light, a spoken question, and a message to the owner. A person climbing over the gate gets the siren, and the house is woken.

It is built on the louis-agent framework, and it is the framework's first step onto hardware. So it has two goals, and Louis put them in one sentence on 5 December 2026: "Take the framework to hardware by building Nagwag, a night watcher a home, a farm or a business can trust, and learn what an AI agent needs before it may act in the real world."

## What matters most

Three things are asked of the design, in this order.

**First, waking the house never depends on the internet.** The model that judges is on the internet. When it cannot be reached, a rule in code wakes the house.

**Second, the brain can wake the house by its own judgement, and it can leave the house asleep only on terms that code checks.** Its order is carried out by a small program that limits how long and how often the siren sounds. In an armed area, "nothing" never leaves the house asleep. Movement alone never shows a person or an animal, so "an animal" does only when every place a sensor noticed something is in two clear pictures. Each picture is read on its own, and the siren's board checks the camera's own report of them in its own code. A model fooled on each of two pictures can still leave the house asleep, which is the cost [record 0006](../adr/0006-what-nagwag-may-do-alone.md) accepts.

**Third, a whole night can be proved with no hardware.** Every device has a pretend twin, so the agent and its rules are tested on a laptop first.

## Who it is for

Louis builds it and learns from it. The first household is his own. A pilot with farms is proposed to AfriForum, and nothing in this design depends on that answer.

---
[Architecture](README.md) · Previous: [Architecture](README.md) · Next: [Constraints](02-constraints.md)
