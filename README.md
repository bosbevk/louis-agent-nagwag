# Nagwag

Nagwag is a night watcher for a gate or a wall: a camera that understands what it sees and speaks to whoever is there. It is the first product built on [louis-agent](https://github.com/bosbevk/louis-agent), where software meets hardware. The plan also gives the camera one ordinary white light in its moving ball to see by in the dark, and a strong light on top of its body, added last. Neither light is built yet.

Every part is printed at home or bought in South Africa.

> **The design has moved on.** The picture and the build guide below show an earlier design with two units. The design approved on 5 December 2026 is a disc on a wall indoors that holds the agent and the siren, with separate cameras outside. There is no separate spotlight unit: part 8 is dropped, and the camera carries its own light. Read [the plan](docs/plans/nagwag-plan.md), [the architecture](docs/architecture/README.md) and [the decisions](docs/adr/README.md) for what is being built. The first parts are built: the drawing tool, the device service with its pretend devices and the infrared lights' driver, which the ball's white light will reuse under a new name, and the durable state storage; the rest waits for its part.

![The flat dark disc with the spotlight unit above it, from the earlier design](hardware/pictures/nagwag-flat-disc-states.jpg)

## Where things are

- [docs/plans/](docs/plans/nagwag-plan.md), [docs/architecture/](docs/architecture/README.md) and [docs/adr/](docs/adr/README.md): the approved plan, the design section by section, and the decisions.
- `Nagwag.slnx` and `src/`: the solution and its projects. Which of them hold code today is in [the repository's map](.claude/rules/repo-map.md) and [the projects](docs/projects/README.md); the others wait, empty, for their part.
- [docs/build.md](docs/build.md): the parts with their prices and links, what is printed, what is made, what goes where, how to build one, how to make the dome at home, and what to sell it for.
- `hardware/pictures/`: the concept pictures and the measured layout.
- `hardware/scripts/`: the Python scripts from before decision record 0001: two drew the concept pictures (Blender's Python package) and the measured layout (matplotlib), and `housing.py` generated the first housing's print files and its preview. By [decision record 0001](docs/adr/0001-three-standing-rules.md) they are a historical record: nothing runs them, they are not the current design, and they make no exception to the rule that our code is C#.
- `hardware/print/`: the first housing's print files, from before the ball form was picked. Kept as a record, not the current design.
- `film/`: the product film's script, its pages and the scripts that record and cut it. The rendered films themselves are not in the repository.
