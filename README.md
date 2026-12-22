# Nagwag

Nagwag is a night watcher for a gate or a wall: a camera that understands what it sees and speaks to whoever is there. It is the first product built on [louis-agent](https://github.com/bosbevk/louis-agent), where software meets hardware.

Every part is printed at home or bought in South Africa.

![The Eye, a pipe 124 mm round and 360 mm high with a ball at its foot, from the front](hardware/eye/pictures/look-pipe8-front.png)

## The Eye

The camera is called the Eye, and it is shaped like a pipe with a ball on its end: the pipe is 124 mm round and 360 mm high. The ball is up to 128 mm across and holds the things that must look where the Eye looks: the camera (a standard Camera Module 3, 66° across), one ordinary white light to see by in the dark, and the thermal sensor. The radar and the PIR, the two sensors that notice movement, sit in the fixed body above it, and so they wake the Eye before anything is judged. Two motors will later turn and nod the ball, so the camera can follow a person. A strong light on top of the body is planned last. There is no infrared light any more: the first design used 850 nm infrared lights, and they were dropped for the white one.

The housing is a design in progress. [The Eye's folder](hardware/eye/) holds its drawings and sources. Its [mechanical parts list](hardware/eye/parts.md) and its [electrical order list](hardware/eye/electronics/order-list.md) say what goes into it. The infrared prototype is kept in [its own archive](hardware/eye/archive/infrared-prototype/) as a record.

## What is built

The product is a disc on a wall indoors that holds the agent and the siren, with separate cameras, the Eye among them, outside. Read [the plan](docs/plans/nagwag-plan.md), [the architecture](docs/architecture/README.md) and [the decisions](docs/adr/README.md) for what is being built. The first parts are built: the drawing tool, the device service with its pretend devices and the infrared lights' driver, which the ball's white light will reuse under a new name, and the durable state storage. The rest waits for its part.

## Where things are

- [docs/plans/](docs/plans/nagwag-plan.md), [docs/architecture/](docs/architecture/README.md) and [docs/adr/](docs/adr/README.md): the approved plan, the design section by section, and the decisions.
- `Nagwag.slnx` and `src/`: the solution and its projects. Which of them hold code today is in [the repository's map](.claude/rules/repo-map.md) and [the projects](docs/projects/README.md); the others wait, empty, for their part.
- [docs/build.md](docs/build.md): the earlier two-unit build guide, kept as a record and superseded; its parts and prices are not the current design.
- `hardware/eye/`: the Eye. Its OpenSCAD sources, `cut/` (the exported parts) and `pictures/` (the renders), `guides/` (its how-tos), `bench/` (one folder for each bench run), `electronics/` (its wiring, pins and order list) and `archive/infrared-prototype/` (the infrared prototype).
- `hardware/pictures/`: the concept pictures, among them the earlier flat disc with a spotlight unit above it, and the measured layout. They show earlier designs and are kept as a record.
- `hardware/scripts/`: the Python scripts from before decision record 0001: two drew the concept pictures (Blender's Python package) and the measured layout (matplotlib), and `housing.py` generated the first housing's print files and its preview. By [decision record 0001](docs/adr/0001-three-standing-rules.md) they are a historical record: nothing runs them, they are not the current design, and they make no exception to the rule that our code is C#.
- `hardware/print/`: the first housing's print files, from before the ball form was picked. Kept as a record, not the current design.
- `film/`: the product film's script, its pages and the scripts that record and cut it. The rendered films themselves are not in the repository.
