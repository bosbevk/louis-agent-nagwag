# Fixes

> Historical snapshot through f76ba6d. Use [GitHub Issues](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag+label%3Afix) for all updates.

| Id | Fix | Status | Symptom | Cause | Tests | Commit(s) |
|---|---|---|---|---|---|---|
| NFX1 | Only this machine, and only once it is checked: the four findings of N2.1's boundary review | done | A `Kestrel:Endpoints` entry written into `appsettings.json` while the service ran was bound: the probe printed `after the edit: http://127.0.0.1:5191, http://127.0.0.2:5192` and `connect to 127.0.0.2:5192: True`. A request with a foreign `Host` and `Origin` was answered 200, and the pretend pan was set. A request that arrived between Kestrel binding and the check of its addresses was served. The check on GitHub pinned its actions by tag, kept checkout's credentials, and gave the feed's token to every step. | `WebApplication.CreateBuilder` hands Kestrel its `Kestrel` settings with `reloadOnChange: true`, and Kestrel binds a new endpoint on a reload. No `AllowedHosts` was set, so the host filter allowed every host, and the MCP SDK 2.4.1 checks neither `Host` nor `Origin`. `DeviceService.StartAsync` checked the addresses only after Kestrel had started serving. The workflow was written with the common defaults. | `ReloadTests`, `HostFilterTests`, `OriginGuardTests`, `StartupGateTests` | `28d4455`, `5a69eac`, `d489ba0`, `4dd324e`, `fca70c4`, `a54e164` |

When a fix is done, its page's lasting parts move to the project's design doc, its row keeps what broke and why, and
its page is deleted.

---
[Docs index](../README.md) · Related: [the work log](../work-log.md)
