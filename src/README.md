# The code

Nagwag's C# projects, side by side, each in a folder named for its namespace, such as `Nagwag.Devices.Contract`.

Fourteen projects are here. Seven are built: `Nagwag.DocDiagrams`, the small program that draws the docs' pictures from their JSON; the first device tool's three, `Nagwag.Devices.Contract`, `Nagwag.Devices.Emulators` and `Nagwag.Devices.Service`; `Nagwag.Devices.Drivers`, the drivers that protect a device's hardware over a small port; `Nagwag.Storage`, the durable state storage; and `Nagwag.Bench.Cli`, the bench's command line, through which you ask and order the Eye in plain words. The other seven are empty, and each is filled by its part of [the plan](../docs/plans/nagwag-plan.md), and its first comment says which. They build on .NET 11 with the defaults in `Directory.Build.props` at the root. What each is for is listed in [the building block view](../docs/architecture/05-building-block-view.md).
