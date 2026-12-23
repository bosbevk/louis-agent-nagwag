# 0001. Three standing rules: C#, home-made or South African, and a pretend twin

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick of 5 December 2026, "Nagwag's three standing rules") · **Amended:** 2026-12-19, 2026-12-20, 2026-12-21, 2026-12-23 (the spotlight leaves the rule, a shop may be on `.net.za` or `.org.za` or be Takealot, and RS South Africa is allowed for a part that ships from South Africa)

![0001 at a glance: Nagwag's three rules on one line each: all our code is C#, every part is printed at home or bought in South Africa, and every device tool has a pretend twin](diagrams/0001-three-standing-rules.svg)

## Context

Nagwag is hardware and software built on the louis-agent framework. Three rules were in place before any design was drawn, and every later choice has to fit them. They came up one at a time while the product was being shaped, and each one has already turned a design around. The spotlight lost its ESP32 because that board would have needed code in C. And the plan was laid out so that a whole night can be replayed on a laptop before one real sensor is bought.

A rule that lives only in a conversation gets lost. So the three are written down once, here, as the first record.

## Decision

- **All the code we write is C#.** The agent, the device service on a camera, the siren's board, the relay, the app and the tools that draw the docs are all C# on .NET. A device from another maker that speaks its own language sits behind a C# service of ours, which [record 0003](0003-other-makers-devices-behind-a-csharp-gateway.md) says in full. Louis confirmed this wording on 5 December 2026.
- **Historical design artifacts are a record, not an exception.** Louis, 5 December 2026: "Scripts used to produce early illustrative images or prototype print files may remain in the repository as historical records. They are not authoritative design sources, must not be run by current product or development workflows, and do not establish an exception to the C# rule. Any replacement design must follow the applicable language and design decisions for its part." The Python scripts in `hardware/scripts/` are such a record, `housing.py` among them, which generated the first housing's print files. CAD source for an active design, such as OpenSCAD, is not covered by this line: if a part picks it, whether it is allowed beside the C# rule is decided then, on its own. *Amended 2026-12-19 (Louis, NCL6's plan, choice 10):* OpenSCAD `.scad` files are CAD source for printed parts. They live under `hardware/<device>/`, are written by the mechanical engineer, and are never run by Nagwag's software. Every tool that draws the docs stays C#.
- **Development tooling is the one exception.** Louis, 5 December 2026: "Shell scripts may be used for repository-level development automation and safeguards. They must not become part of the Nagwag product, runtime or deployed device software." The line he drew is product code against the automation of how we work. The two Claude Code hooks and git's own commit-msg hook in `.githooks/` are the first such scripts. They are extra safeguards and not where a rule lives: `docs/CLAUDE.md` holds the rule, because a hook does not run in a cloud thread or for a commit made in the IDE's own window.
- **Every part is printed at home or bought in South Africa.** Louis, 4 December 2026: everything designed must be 3D-printed at home or sourced in South Africa. A housing, a bracket and a mount are printed. A board, a sensor and a cable are bought at a South African shop, priced on its own page on the day. A part no local shop has is said to be missing, and the design is changed before an order goes overseas. *Amended 2026-12-20 (Louis: "no RS only .co.za domains", "no DigiKey", "yes add it to both"):* a bought part comes from a South African shop whose site is on a `.co.za` domain. A `.co.za` site that ships from overseas, such as DigiKey South Africa, is out. RS South Africa (za.rs-online.com) was out too, until the amendment of 2026-12-21 below. A part no such shop stocks is missing, and the design changes. *Amended 2026-12-21 (Louis, asked about Make Electronics in Durban, make.net.za: ".net.za is fine"):* a South African shop's site may be on `.co.za` or `.net.za`. *Also 2026-12-21 (Louis: "takealot is also fine I see they have"):* Takealot (takealot.com) is allowed by name, though its domain is neither. Nothing else in the rule changes: the part still ships from stock in South Africa, and DigiKey stays out (RS is replaced by the next amendment). *Also 2026-12-21 (Louis: "we can also look for parts at za.rs", then, asked whether the shop rule in this record and the buying skill may say RS South Africa is allowed when the part ships from South Africa, "yes to both, finish unattended"):* RS South Africa (za.rs-online.com) is allowed by name, only for a part that ships from stock in South Africa. This replaces the "no RS" of 2026-12-20. DigiKey stays out. *Amended 2026-12-23 (Louis, of Micro Robotics, robotics.org.za: "we should add this site as one of our suppliers"; then, asked about allowing that one shop by name, he picked "Allow every .org.za shop", described as "The rule gets a third domain, so any South African shop on .org.za counts, as long as the part ships from stock here."):* a South African shop's site may be on `.co.za`, `.net.za` or `.org.za`. Nothing else in the rule changes. The part still ships from stock in South Africa, Takealot and RS South Africa stay allowed by name, and DigiKey stays out.
- **Every device tool has a pretend twin.** A tool that a real device offers is also offered by a pretend device, on one shared contract, and the same tests run against both. The pretend one is built first. So the agent, its rules and a full night are proved before hardware is bought, and every difference the bench then shows between the two is written down. Louis confirmed this wording on 5 December 2026.

*Amended 2026-12-21 (Louis, 21 December 2026, "yes to all five", the record words as one set):* the spotlight leaves this rule, and no device service of ours runs on a spotlight. The Eye's white light is a proposal and is not built. The ESP32 sentence in the context above is history and stays as written.

## What it costs

The rule on C# costs us boards that only run C or MicroPython, such as the ESP32, and some ready-made drivers. A sensor with no .NET driver needs one written. It buys one language to read, test and review, and the same device service on every device of ours.

The rule on parts costs choice and sometimes money, since a local shop's range is smaller. It buys a product that can be built and repaired here, and a parts list a farmer could order from.

The pretend twin costs a second thing to build for every device. It buys tests that run in the pull request's checks with no hardware, and a night that can be replayed for free.

## Links

- [Record 0003, other makers' devices behind a C# gateway](0003-other-makers-devices-behind-a-csharp-gateway.md)
- [The plan, *The device tools and their emulators*](../plans/nagwag-plan.md#the-device-tools-and-their-emulators)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
