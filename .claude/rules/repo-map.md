# Where things are in Nagwag's repository

Loaded in every session, with `docs/CLAUDE.md`. In a thread that also has louis-agent open, the framework's map
loads beside this one and describes the framework's own tree; this one describes only Nagwag's.

Every project in `src/` is named for its namespace. All but `Nagwag.Bench.Cli`, `Nagwag.DocDiagrams`,
`Nagwag.Packs.Watch`, `Nagwag.Storage` and the four `Nagwag.Devices.*` projects are empty today. Each is filled by the part of [the plan](../../docs/plans/nagwag-plan.md) named after it below, and its tests go in `tests/` under its own name with `.Tests` at the end. The parts and their order are in
[the work log](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag), and what each project is for is in [the building block view](../../docs/architecture/05-building-block-view.md).

```
CLAUDE.md                      # one line that brings in docs/CLAUDE.md
AGENTS.md                      # Codex's pointer to docs/CLAUDE.md, the map and the design rules
Nagwag.slnx                    # the solution: the projects of src/ and tests/, the docs and Claude's files
Directory.Build.props          # the build defaults every project shares (.NET 11)
Directory.Packages.props       # the one list of every package at its version; a project names a package
                               # with none, and a new line is a new package (record 0019)
src/Nagwag.Devices.Contract    # the device tools' names, their records, and an event's shape (part 2); today seven tools'
                               # names in DeviceTool, and the resources' names, a camera's picture, a device's health and
                               # the lights' reading, in DeviceResource, both in Tools/; in Aim/, a mount aimed in one
                               # call, IAimMount, at an AimAngles within its Reach, an AimReach of two AngleRanges, and
                               # AimAxis, the two axes; in Camera/, a camera on one, ICamera, each a CameraFrame with its
                               # PictureReading, or a CameraBusyException, or a CameraHeldBackException (HeldBack/), as a
                               # PictureRequest asks within PictureLimits (Pictures/, with Settings/, Reported/), and
                               # judges its SceneLight; Presence/, Thermal/, Speech/ (SpeechSound, one finished sound) and
                               # Lights/, each part's interface and, for the two sensors, its readings, which refuse a
                               # number that isn't finite, and for the lights their values, LightsOutput, LightsReading and
                               # LightsSample, with LightsReply in Lights/Reporting/; Measuring/, Measurement, a number or
                               # none, with MeasurementReply; Health/, each part's health, and in Health/Reporting/ the
                               # device's whole HealthReply, with its Readiness, its HeldWork, whose WorkFailure is a code,
                               # its Monitoring, each a MonitoringFault, its PretendParts, SwitchState, in Switches/,
                               # NoticedEvent, the newest event, in Noticed/, and WarmthReply, how warm the Eye is, in
                               # Temperatures/; State/, the camera's nine OperatingStates and DrivingStates, those an event
                               # can drive it in; Events/, the board's event flow, IEventFlow, opened before it is read, of
                               # FlowInput, on two ids, DeviceEventId and AlertRequestId, that never mix, and in
                               # Events/Failures/ FlowLostException, which a reader tries again; Qualification/,
                               # IQualifies, a proof at the start, IProvesAgain, a failed part's trial; Stopping/IStops, a
                               # driver with work the stop ends; and Time/UtcTimeConverter, for every time, written Z
src/Nagwag.Devices.Emulators   # the same tools with no hardware (part 2); today the pretend camera, PretendCamera, which
                               # aims at once, refuses past its reach of -35 to 35 on each axis, and takes the picture a
                               # test shows from Camera/Pictures, ten night pictures with their manifest, and answers the
                               # scene's light a test sets; the pretend sensors and speaker, in their own folders, the
                               # speaker keeping each SpeechSound as a PlayedSound, with HeldSound; in Presence/
                               # PretendRadarPort and PretendRadarConnection, the radar's frames as bytes,
                               # PretendRadarFrames, PretendSensorLine and PretendSensorLines, which fill the presence
                               # driver's ports; Events/PretendEventFlow, the board's word as a test sends it, with a
                               # connection a test can drop or hold down; Lights/PretendLightsHardware, which fills the
                               # lights' driver's port, any call held or failed by a test; Camera/PretendCameraHardware
                               # with HeldCapture, which fill the camera driver's port, PretendLens, what both pretend
                               # cameras say of the focus, and PretendCameraFeedPort with PretendCameraFeed, a camera kept
                               # open that a test paces, breaks or stops; Head/, the pretend motors, their shaft,
                               # temperature probe and PretendSupplySwitch; Health/PretendHealth; and Board/,
                               # PretendDeviceTree, which fills the port for the kernel's list of the board, and
                               # PretendPiThermometer, the one in the Pi's chip; and Camera/Heat/, PretendCameraPower
src/Nagwag.Devices.Drivers     # the drivers that protect a device's hardware, each over a small port, referencing the
                               # contract and Nagwag.Storage (N2.2.1.2.3); today Presence/, the presence sensors' drivers:
                               # PresenceSensorDriver, LinesLoop, PartOnset, HeatSensor/, Radar/ (its watch, Loop/,
                               # Reports/), Notes/ (the journal and its notes), and Hardware/, the ports ISensorLine,
                               # ISensorLines, IRadarConnection and IRadarSerialPort with PresenceLimits, and in Serial/
                               # SerialRadarPort and its connection, over System.IO.Ports; Gpio/, the one owner of the
                               # board's pins over System.Device.Gpio: GpioLines, GpioSensorLine, LinePull, and the two
                               # wires of the motors' switch, GpioHeartbeatLine and GpioSupplySense; Stopping/,
                               # BoundedRelease, a letting go waited for at most 2 s; Camera/, the camera's driver
                               # CameraDriver (CameraModuleState, CameraStanding, PictureStamps, Notes/), MeasuredStills,
                               # Searching/ (another program at the camera); Camera/Hardware/, port ICameraHardware, one
                               # CameraStill a call, its proof and its closing, with CameraCause, CaptureFailedException,
                               # CameraLoss, SeenProgram, and in Rpicam/ the adapter RpicamCameraHardware, one child of
                               # rpicam-still for each still, its metadata after it, bounded, ended or kept by ChildReaper,
                               # Running/ (CameraPrograms, VacancyCheck, ProgramWatch), with RpicamLimits, StillSettings,
                               # Arguments/StillArguments and the child's port IStillChild over ProcessStillChild, and in
                               # Output/ StderrTail, StillOutput, which splits it at the JPEG's last end marker, and
                               # StillMetadata, which reads the time, lens, focus, its score and the heat; Camera/Feed/, on
                               # pretend hardware alone: FedCameraHardware, one still at rest, else one program, checking
                               # itself every second, and one FeedReader, a caller given the first picture after its call
                               # or told it is busy; Camera/Hardware/Feed/, its port ICameraFeedPort, ICameraFeed,
                               # FeedPicture and FeedLimits; Camera/Heat/, how warm it may get, one photo in 10 s slowed,
                               # 10 min stopped: CameraHeat, HeatRule, HeatLimits, Allowing/, Watch/ (HeatWatch, a look
                               # every 10 s, which CameraDriver starts and ends), Power/ and SysfsCameraPower;
                               # InfraredLights/Hardware/, ILightsHardware, LightsLimits; its driver, InfraredLightsDriver
                               # (only a proposal for the Eye, though still in the code), with History/ (sealed), Notes/,
                               # Loop/ (its safety loop and watchdog), Time/, Protection/ (its trips) and Commissioning/;
                               # Motors/, the head's driver, HeadDriver, run on pretend motors only: Loop/ (Angles/ reads
                               # them, Supply/ proves the motors' switch, SupplyProof), Notes/ (HeadFault), Protection/ (the
                               # stall watch), Temperature/ (the probes' reader, WarmthPair), PulsePair, and Hardware/, its
                               # ports, with Pwm/, OneWire/ (OneWireTemperatureProbe, a real probe read from the kernel's
                               # file), Temperature/ and Supply/ (IHeartbeatLine, ISupplySense); Adc/, the bounded voltage
                               # input and in I2c/ the ADS1115; Faults/, FaultWindow; and Board/, what the board says of
                               # itself: SpiChipSelects, the pins SPI holds, with SpiUnread, why they can't be read;
                               # BenchBoard, whether this board is the one a mark names; UsablePins, the pins a part may be
                               # wired to; and Hardware/, the port IDeviceTree, with Proc/ ProcDeviceTree over the kernel's
                               # list; and in Board/Heat/, PiTemperatureReader, how warm the Pi's chip is, one read for all
                               # who ask, with PiTemperature and PiTemperatureLimits, over the port IPiThermometer in
                               # Hardware/, with Sysfs/ SysfsPiThermometer over the kernel's file
src/Nagwag.Packs.Watch         # the agent's own tools (part 2): WatchPack, with ShowPhoto (the AI never gets it),
                               # DescribeView and ReadEyeTemperatures; today Connection/, EyeConnection, to one Eye, a
                               # reply capped; Health/, EyeHealthReader, HealthRead; Warmth/, WarmthTools, which asks anew
                               # each time; Photos/, EyePhotographer, which takes one picture and fetches that same one as
                               # an EyePhoto, within PhotoLimits, with Failures/, Showing/ (PhotoTools) and Describing/
                               # (ViewTools); Reading/, PictureReader, one model call with no tools; Outside/, outside
                               # words made screen-safe; Speaking/, voices not used yet: SpokenLanguage, Voices/
                               # (IVoiceProvider, StandInVoice, Profiles/, Failures/, Azure/, Pretend/ and Piper/);
                               # Messages/, the models' words: PhotoTool/, ViewTool/, WarmthTool/, Reader/
src/Nagwag.Identities.Watcher  # who the agent is at night: its sessions, prompts and rules (parts 3 and 5)
src/Nagwag.Evals               # the nights replayed, as eval files beside the identity (part 3)
src/Nagwag.Brain               # program: the agent, the token server, the link to the broker (parts 2, 4)
src/Nagwag.SirenBoard          # program: broker, filter, event record, armed state, keypad, siren (parts 4, 6, 13, 15)
src/Nagwag.Devices.Service     # program: the same tools on a real camera or wall disc (parts 2, 7 and 13; part 8, the
                               # spotlight unit, is dropped); today a web program serving the camera's tools over MCP at
                               # /mcp, on loopback only, with its composition (Hosting/), whose Composition:Camera and
                               # Composition:Presence each pick the real or pretend driver (Hosting/Composition/:
                               # DriverSource, CompositionOptions, FittedComposition and OwnSettings, which refuses a null
                               # or unknown key through Guards/), each part's fitting, the container's real drivers,
                               # CallGates, RealCameraDeadlinesValidator and MovementPhotoValidator (Hosting/Fitting/, the
                               # thermometer in Warmth/), with the start's qualification (Hosting/Qualification/), the
                               # orderly stop, ending each StoppingDriver, an IStops, the real CameraDriver too, side by
                               # side, once the lights are held dark, and listening for a closed window
                               # (Hosting/Stopping/), guards (Guards/), settings (Settings/, the real camera's Stills/, the
                               # bench's Bench/), health (Health/, with NewestEvent in Noticed/, and EyeWarmth, in
                               # Reporting/), state (State/), controller (Control/), with its own lights (Control/Lights/),
                               # one camera job at a time (Camera/, CameraPictures, the real driver's CameraInputs and
                               # CameraLog, and CameraTrials, a failed or too hot camera's trials in Trials/), gate (Gate/)
                               # with what a call does and each state allows (Gate/Actions/), the lights' tool (Tools/),
                               # their fitting, log, inhibit and one turn (Lights/), their reading at nagwag://infrared
                               # (Lights/Reporting/); the presence driver's PresenceLog in Presence/, words in
                               # Messages/Presence/, and each presence change's line, with HalfEvidence, what each half
                               # said, and Sighting in Control/Presence/; the speaker's limits and turn (Speech/), the
                               # pictures kept and served by reference (Frames/) and a failure's word for the log
                               # (Diagnostics/); each type: the Structure of docs/projects/Nagwag.Devices.Service.md
src/Nagwag.Relay               # program: lets the app reach a farm from away (parts 6.4 and 10)
src/Nagwag.Adapter             # program: the outside disc, another maker's camera, detector or lamp as tools (part 14)
src/Nagwag.Storage             # durable state storage, a library that references nothing of ours (N2.2.1.2.2); today the
                               # internal port in Platform/, IStoragePlatform opening an IStorageFolder, locked, and its
                               # Linux side, LinuxPlatform and LinuxFolder, every name relative to the folder's handle,
                               # over Platform/LibC, the checked Linux calls, each failure thrown with its errno, and
                               # Platform/FolderHandle; and FolderFileSystem, the folder's file system with its journal
                               # read from journal_task; and DurableWriter.Replace, given by DurableWriter.Create on Linux
                               # on x64 or arm64 alone, over the port, each failure a Failures/ReplaceFailedException
                               # naming its ReplaceStage, refusing a folder SupportedFileSystems doesn't allow (xfs, btrfs,
                               # ext with a journal) and a target not a full path or ending in TemporarySuffix, ".saving";
                               # Closing/, PrivateFolder, a folder closed to others on the computer, over WindowsRights
src/Nagwag.DocDiagrams         # the tool that draws the docs' pictures from their JSON (N0.4) or, given --docs <folder>,
                               # that folder's, as a plan's in the planning repository; its .Tests, the folder it draws
src/Nagwag.Bench.Cli           # the bench's console tool: order the Eye in plain words (N1.1); its agent
                               # (BenchComposition, BenchIdentity) has three reads, a photo, what it shows, how warm the
                               # Eye is, and pan, tilt and speech that wait for a yes each time, by its own list
                               # (Approvals/); Starting/ reads settings and PictureConsent, Opening/ says which Eye, the
                               # look, Typing/ ends the chat when it changes; Photos/ keeps its photos private, Viewing/
                               # opens one in Windows; words (Messages/), voice, evals and judge's trial (agents/bench/)
tests/                         # one test project per project in src/ (.IntegrationTests for a process or a socket), and
                               # Nagwag.Rules.Tests, the rules that read the whole repository, run whole on every step,
                               # over RepositoryFiles' walk from Nagwag.slnx, past bin, obj and any folder with .git; the
                               # shared libraries Nagwag.Storage.Testing, Nagwag.Testing (golden files, the climb to the
                               # root, test clocks in Clocks/), Nagwag.Bench.Testing (Eye/, Chat/, Model/, Evals/, Messages/,
                               # Photos/, Pictures/, Warmth/, Stops/, a person's Ctrl+C, BenchProgram) and
                               # Nagwag.Devices.Contract.Testing (camera and presence contracts); the tests' programs
                               # FailingHost, ScriptedRpicamStill, Nagwag.Bench.AlertEye, a pretend Eye held in an alert
                               # until Ctrl+C, and Nagwag.Bench.Checks, run by hand, paid but for a replay (Evals/ with
                               # Records/, Stops/, Replay/, Judging/ with Marks/, Trial/ and Runs/, Kept/, which reads a
                               # run back, Typed/, Pretend/); the bench runner Nagwag.Devices.Drivers.IntegrationTests run
                               # as a program, its cases' shared parts in Bench/, the camera's rig in Camera/Bench/ and the
                               # presence rigs in Presence/Bench/, which references the device service; Clocks/ holds test
                               # clocks. More is in tests/README.md, the walls on hardware in rules/tests.md
docs/                          # CLAUDE.md, GOAL.md, work-log.md, build.md, fixes/, and, each with a diagrams/ folder,
                               # adr/ (Nagwag's records), architecture/, plans/, projects/, guides/ and learning/
hardware/                      # a folder for each device, eye/ today, a pipe 124 mm round and 360 high with a ball up to
                               # 128 mm: housing.md (the housing's reference), pipe.scad (its source, which draws the pipe
                               # with and without brass inserts) with ball/ (the ball's sources, likewise) and b7/ (the
                               # ball's exported solids, which the pipe imports), cut/ (each piece's STL with its .src
                               # stamp), no-insert/ (the pieces that differ without inserts), runs/ (the checker's runs,
                               # each with the copy of the source it read), history/ (each draft's copy that went to
                               # review) and tools/ (the checker and the export scripts); pictures/ (the renders), guides/
                               # (its how-tos), bench/ (one folder for each bench or live run, yyyy-MM-dd-slug, with its
                               # index README), electronics/ (its wiring guide, pins, order list, pictures and review, and
                               # records/, the data sheets listed, the decisions, the reviews and the history), parts.md
                               # (its mechanical parts) and archive/infrared-prototype/, the infrared prototype's sources,
                               # drawings, cut files, docs and assembly guide kept as a record; and, beside eye/, pictures/
                               # (concepts of earlier designs and the measured layout), print/ and scripts/, the first
                               # housing's files and the old Python, kept only as a record, written by nobody. eye/ also
                               # holds motor-bench-holder/, motor-probe-clip/, screw-test-piece/ (screw trial), camera-stand/ (front half's stand) and electronics/motor-switch/
film/                          # the product film's script, its pages and the scripts that record and cut it
.claude/                       # rules/ (this map), skills/, agents/ (builders: software, mechanical and electronics
                               # engineers, technical writer; reviewers: mechanical, electronics, code, boundary, plan;
                               # investigator; graphic designer; read-only specialists: product manager, two architects,
                               # AI, test, embedded and field engineers), hooks/ (the commit, read-only, git and path
                               # guards, each with its cases), settings.json and README.md
.agents/skills/, .codex/agents/ # Codex's pointers to .claude/'s skills (name and description) and agents, the source
.githooks/                     # git's own commit-msg hook, which checks every commit's author and message
.github/workflows/ci.yml       # the check on GitHub, on each pull request and on main: the cases of the read-only, commit,
                               # git and path guards, no file tracked under bin/ or obj/, restore, build, the unit tests
                               # and the service's and drivers' integration tests
```

The phone app's project is not made yet: it needs the MAUI workload, and it comes with part 6.

Five of the projects are programs that start on a machine: `Nagwag.Brain`, `Nagwag.SirenBoard`,
`Nagwag.Devices.Service`, `Nagwag.Relay` and `Nagwag.Adapter`. The rules for a program's texts, settings and secrets
are in `hosts.md`, and load by those five folders' names, so a program missing there gets none of them and nothing says
so. So a step that adds, removes or renames a program changes `hosts.md`'s paths in the same commit (Louis, 5 December
2026: "make updating hosts.md a required step whenever a host program is added, removed or renamed"). `ProgramsTests`
checks that every program's folder is named there, that every folder named there exists, and that only two others in
`src/`, both console tools, start as one: `Nagwag.DocDiagrams` and `Nagwag.Bench.Cli`.
