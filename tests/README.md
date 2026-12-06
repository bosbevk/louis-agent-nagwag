# The tests

One test project for each project in `src/`, named for it with `.Tests` at the end, or `.IntegrationTests` when a test leaves its own process.

The first is `Nagwag.Devices.Contract.Tests`. It holds that every device tool travels by a name an MCP client and
every model provider accept, so a tool is checked the moment it is named. Its tests run offline, on NUnit, with
`dotnet test tests/Nagwag.Devices.Contract.Tests`. The other projects get theirs as their parts fill them.
