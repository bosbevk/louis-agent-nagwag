# The tests

One test project for each project in `src/`, named for it with `.Tests` at the end, or `.IntegrationTests` when a test leaves its own process.

The first is `Nagwag.Devices.Contract.Tests`. It holds that every device tool travels by a name an MCP client and
every model provider accept, so a tool is checked the moment it is named. Its tests run offline, on NUnit, with
`dotnet test tests/Nagwag.Devices.Contract.Tests`.

The second is `Nagwag.Devices.Emulators.Tests`. It holds that each pretend device does what its real twin would,
through the contract both keep: today, that the pretend camera starts straight ahead and faces the angle it was
turned to. Run them with
`dotnet test tests/Nagwag.Devices.Emulators.Tests`.

The third is `Nagwag.Devices.Service.Tests`. It lists and calls the device service's tools through a real MCP client
and a real MCP server, joined in memory by its `InMemoryMcp`, so a tool is tested as the brain will call it, with no
network. Today it holds that `camera_set_pan` is listed with its title, its four hints and its descriptions; that a
pan inside the camera's range turns the pretend camera and answers its angle; and that a pan past the range answers
an error naming the range, while the camera stays where it was. With `HeldCamera`, a camera the test keeps mid-turn,
it also holds one move at a time: a second pan while the camera turns answers an error naming the turn, and never
reaches the camera; a pan cancelled on the client reaches the camera's token, and the camera stops where it got to;
and once a pan ends, however it ends, the camera takes the next. Its `ProgramTests` starts the program itself, put
together as it runs, on ASP.NET Core's test server, and holds that it serves MCP at `/mcp` with `camera_set_pan` in
its list. The test server opens no socket, so it proves the route, not the address the program listens on. Run them
with
`dotnet test tests/Nagwag.Devices.Service.Tests`.

The other projects get theirs as their parts fill them.
