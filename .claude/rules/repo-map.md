# Where things are in Nagwag's repository

Loaded in every session, with `docs/CLAUDE.md`. In a thread that also has louis-agent open, the framework's map
loads beside this one and describes the framework's own tree; this one describes only Nagwag's.

Every project in `src/` is named for its namespace, and all but `Nagwag.DocDiagrams`, `Nagwag.Storage` and the three
device projects, `Nagwag.Devices.Contract`, `Nagwag.Devices.Emulators` and `Nagwag.Devices.Service`, are empty
today. Each is filled
by the part of
[the plan](../../docs/plans/nagwag-plan.md) named after it below, and its tests go in `tests/` under its own name
with `.Tests` at the end. The parts and their order are in [the work log](../../docs/work-log.md), and why each
project exists is in [the way of working](../../docs/plans/nagwag-way-of-working.md#the-solution-and-its-projects).

```
CLAUDE.md                      # one line that brings in docs/CLAUDE.md
Nagwag.slnx                    # the solution: the projects of src/ and tests/, the docs and Claude's files
Directory.Build.props          # the build defaults every project shares (.NET 11)
src/Nagwag.Devices.Contract    # the device tools' names, their records, and an event's shape (part 2);
                               # today six tools' names in DeviceTool, and the resources'
                               # names, a camera's picture and a device's health, in
                               # DeviceResource; in Aim/, a mount
                               # aimed on pan and tilt in one call, IAimMount, at an
                               # AimAngles within its Reach, an AimReach of two AngleRanges,
                               # and AimAxis, the two axes;
                               # a camera on one that takes pictures, ICamera, as a
                               # CameraFrame; and
                               # Presence/, Thermal/ and Speech/, each part's interface and,
                               # for the two sensors, its readings, which refuse a number
                               # that isn't finite; Health/, each part's health, and in
                               # Health/Reporting/ the device's whole HealthReply, with its
                               # Readiness, its HeldWork, whose WorkFailure is a code,
                               # and its Monitoring, each a MonitoringFault of a
                               # MonitoringKind and the parts it can't see;
                               # State/, the camera's nine OperatingStates; and Events/,
                               # the board's event flow, IEventFlow, opened before it is
                               # read, of FlowInput, on two ids, DeviceEventId and
                               # AlertRequestId, that never mix, and in Events/Failures/
                               # FlowLostException, the one loss a reader tries again
src/Nagwag.Devices.Emulators   # the pretend camera and spotlight, the same tools with no hardware (part 2);
                               # today the pretend camera, PretendCamera, which aims at once,
                               # refuses past its reach of -35 to 35 on each axis, and takes the picture a
                               # test shows from Camera/Pictures, ten night pictures with
                               # their manifest; the pretend presence sensor, thermal
                               # sensor and speaker, in their own folders; and
                               # Events/PretendEventFlow, the board's word as a test sends it,
                               # with a connection a test can drop or hold down
src/Nagwag.Packs.Watch         # the agent's own tools, such as a camera's picture read as a record (part 2)
src/Nagwag.Identities.Watcher  # who the agent is at night: its sessions, prompts and rules (parts 3 and 5)
src/Nagwag.Evals               # the nights replayed, as eval files beside the identity (part 3)
src/Nagwag.Brain               # program: the agent, the token server, the link to the broker (parts 2, 4)
src/Nagwag.SirenBoard          # program: the broker, the filter, the event record, the armed state, the
                               # keypad and the siren (parts 4, 6, 13 and 15)
src/Nagwag.Devices.Service     # program: the same tools on a real camera, spotlight or wall disc
                               # (parts 2, 7, 8 and 13); today a web program serving the
                               # camera's pan, tilt and picture tools, CameraTools, over MCP at
                               # /mcp, with a refusal past the limit and one job at a time
                               # (CameraWork), and its pictures kept in Frames/FrameStore,
                               # each with its Frames/FrameStamp, and read back through
                               # Frames/FrameResource; the two
                               # sensors' readings, SensorTools, each a typed record,
                               # presence leaving out a half the register holds not ok,
                               # or its health check can't see, or whose trust changed
                               # while it was read (Health/Trust/),
                               # by Presence/PresenceEvidence, which the controller's
                               # sampler reads presence through too;
                               # the speaker's audio_speak, SpeechTools, within
                               # Speech/SpeechLimits, one utterance at a time by
                               # Speech/SpeechTurn;
                               # put together once, in Hosting/CameraComposition, which
                               # the program and the failing host hand only their flow,
                               # by DeviceServiceBuilder from the parts a
                               # device has, each registered by Hosting/FittedParts,
                               # which pairs each driver with its parts, once,
                               # refusing one its Health/DeviceProfile needs,
                               # each part's health kept in Health/HealthRegister, each
                               # driver asked on its own, its answer taken whole or not at
                               # all, only its newest check counting by
                               # Health/Monitoring/MonitoringState, and logged by Health/HealthLines, read at
                               # nagwag://health through Health/Reporting/HealthResource,
                               # refreshed each Health:RefreshPeriod by HealthRefresher and
                               # read by .NET's health checks as RegisterHealthCheck, and a
                               # driver's fault marked down by Health/PartCalls, one for a
                               # part not in the call thrown as
                               # Health/Failures/MisnamedPartFaultException; on the loopback
                               # address only, with Kestrel given no settings to read
                               # and Guards/LoopbackGuard refusing an address setting,
                               # answering only this machine's names and, by
                               # Guards/OriginGuard, no page's Origin but its own,
                               # started by DeviceService, which opens
                               # Guards/StartupSignal once its addresses are checked,
                               # the signal Guards/StartupGate reads (Guards/ holds the
                               # service's fail-closed startup and request guards),
                               # with the camera's pan and tilt ranges an option from its
                               # settings, bound strictly (Settings/CameraOptions, each
                               # axis an AngleRangeOptions, checked by CameraOptionsValidator)
                               # and the device's id and its area another
                               # (Settings/DeviceOptions, DeviceOptionsValidator), every
                               # wait a setting names within Settings/WaitLimits;
                               # and State/TransitionTable, the rows that change the
                               # camera's state, each read from a StateInput, and
                               # State/CameraStates, the state now with its generation
                               # and lease, under whose gate CameraWork and SpeechTurn
                               # take their turn; and Control/Events/EventLedger, what the
                               # camera knows of its events and the alert's causes, with
                               # its records, AlertCauses and the ClosedRequests store,
                               # and Control/Events/FlowReader, which opens the flow again
                               # after each loss, one, two, then every four seconds;
                               # and Control/CameraController, which FittedParts registers
                               # for a camera given its event flow: once the signal opens,
                               # Boot's check, then one ControlQueue read one change at a
                               # time, fed by Control/Presence's sampler and edges, the
                               # flow and the register, by its own ControllerOptions;
                               # each state's own work in Control/Work: OngoingWork, the
                               # supervisor, rests a failed work by WorkRetries or holds
                               # it on the register with Failures/WorkFailures' code, and
                               # logs why as Diagnostics/DiagnosticText, the service's one
                               # log cleaner, makes it (Failures/ holds what a failure
                               # is); Watching's Sweep and
                               # Recovery's RecoveryReturn turn the head only through
                               # HeadTurns, which waits for a caller's job in CameraWork
                               # and throws Failures/HeadTurnFailedException for a
                               # driver's own failure; and
                               # Gate/ToolGate, MCP's filter on every tool call, which
                               # lets a call in only when Gate/CallPermissions says the
                               # camera's state allows it and the register says each
                               # need Gate/ToolNeeds names is met by a part that is ok,
                               # its StateTicket carried to the tool by Gate/AdmittedCall,
                               # and which settles a call that throws: the caller's
                               # cancellation as its own, before its tool began (which
                               # AdmittedCall marks first) the SDK's protocol error
                               # thrown on and any other "check its arguments", then a
                               # cut-off lease "ask again", and
                               # anything else logged and left as one fixed
                               # Gate/Failures/ToolFailedException;
                               # and Gate/ReadGate, the filter on every resource read,
                               # which reads a resource only by a rule for its contract
                               # name and answers the rest by Gate/ResourceNotFound
src/Nagwag.Relay               # program: lets the app reach a farm from away (parts 6.4 and 10)
src/Nagwag.Adapter             # program: the outside disc, another maker's camera, detector or lamp
                               # offered as tools (part 14)
src/Nagwag.Storage             # durable state storage, a library that references nothing of
                               # ours (N2.2.1.2.2); today the internal port in Platform/,
                               # IStoragePlatform opening an IStorageFolder, locked, and its
                               # Linux side, LinuxPlatform and LinuxFolder, every name relative
                               # to the folder's handle, over Platform/LibC, the checked Linux
                               # calls, each failure thrown with its errno, and
                               # Platform/FolderHandle; and FolderFileSystem, the folder's
                               # file system with its journal read from journal_task; and
                               # DurableWriter.Replace, given by DurableWriter.Create on
                               # Linux on x64 or arm64 alone, over the port, each failure a
                               # Failures/ReplaceFailedException naming its ReplaceStage,
                               # refusing a folder SupportedFileSystems doesn't allow (xfs,
                               # btrfs, ext with a journal) and a target that isn't a full
                               # path or ends in TemporarySuffix, ".saving"
src/Nagwag.DocDiagrams         # the tool that draws the docs' pictures from their JSON (N0.4)
tests/                         # one test project per project in src/; today the storage's
                               # .Tests, its Linux calls and folder against the kernel's own
                               # answers and the journal_task table, and each replace stage
                               # on the fake, Nagwag.Storage.Testing's FolderPlatform, a
                               # library that holds no tests,
                               # and the three device projects' .Tests: the contract's names, range,
                               # readings and event ids, the pretend devices, their event
                               # flow and the pictures' manifest, and the service's tools,
                               # guards, hosting over MCP, health, state table, ledger,
                               # controller and its own work, and the gate; and the service's
                               # .IntegrationTests, which start FailingHost, a test's own
                               # program, and read its exit code when its controller fails
docs/                          # CLAUDE.md, GOAL.md, work-log.md, build.md, adr/ (Nagwag's records),
                               # architecture/, plans/, projects/, guides/, learning/, fixes/;
                               # adr/, architecture/, plans/ and learning/ keep their pictures in
                               # diagrams/
hardware/                      # pictures/ (concepts, the measured layout); print/ and scripts/, the
                               # first housing's files and the old Python, kept only as a record
film/                          # the product film's script, its pages and the scripts that record and cut it
.claude/                       # rules/ (this map), skills/, agents/ (the code, boundary and plan
                               # reviewers, and the investigator), hooks/ and settings.json,
                               # README.md
.githooks/                     # git's own commit-msg hook, which checks every commit's author and message
.github/workflows/ci.yml       # the check on GitHub: the investigator hook's and the commit guard's cases,
                               # restore, build, the unit tests and the service's integration tests, on each
                               # pull request and on main
```

The phone app's project is not made yet: it needs the MAUI workload, and it comes with part 6.

Five of the projects are programs that start on a machine: `Nagwag.Brain`, `Nagwag.SirenBoard`,
`Nagwag.Devices.Service`, `Nagwag.Relay` and `Nagwag.Adapter`. The rules for a program's own texts, its settings and
its secrets are in `hosts.md`, and they load by those five folders' names, so a program missing from its list gets
none of them and nothing says so. That is why a step that adds, removes or renames
a program changes `hosts.md`'s paths in the same commit (Louis, 5 December 2026: "make updating hosts.md a required
step whenever a host program is added, removed or renamed"), and its review checks that every program's folder is
named there and every folder named there exists.
