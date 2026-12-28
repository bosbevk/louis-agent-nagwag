# The design rules Nagwag keeps

Loaded in every session, with `docs/CLAUDE.md`. In a thread that also has louis-agent open, the framework's own
design rules load beside this file, so this one never restates them: it names each framework decision Nagwag keeps,
in a line of its own words, and links the decision for its reasons. Where Nagwag differs on purpose, the line says
where the difference holds. Nagwag's own decisions follow, and the how of each kind of file loads with that file.

The framework's web decisions ([ADR 0084][f0084], [0085][f0085], [0124][f0124], [0125][f0125] and [0132][f0132])
join this list when Louis picks what the app and the wall display show.

## The framework's decisions Nagwag keeps

**The engine and its parts**
- The model is reached through Microsoft's chat client at the Messages API tier, and the tool loop is the
  framework's own: [the framework's ADR 0002][f0002].
- A difference between model providers is a strategy picked once, never a check of the provider's name in the code:
  [the framework's ADR 0003][f0003].
- The engine knows no product; who the agent is lives in an identity and what it can do in a pack, and a pack leans
  on no other pack. In this repository they are `Nagwag.Identities.Watcher` and `Nagwag.Packs.Watch`:
  [the framework's ADR 0027][f0027].
- A pack's tools can always be served over MCP, which hands out tools, never a model: [the framework's ADR 0028][f0028].
- Use what exists, the framework's parts and maintained open packages, before building anything new:
  [the framework's ADR 0030][f0030].
- Pick the plainest design that does what the step needs, and build nothing for a future that no plan asks for:
  [the framework's ADR 0055][f0055].
- A folder says what it ships. In this repository `src/` holds only Nagwag's own projects, and the framework stays
  in louis-agent: [the framework's ADR 0074][f0074].
- A program puts its agent together through the framework's one builder, and an agent arrives as one package:
  [the framework's ADR 0137][f0137].

**Safety and measurement**
- A tool's arguments are data and never pass through a shell: [the framework's ADR 0004][f0004].
- Context is guarded: a result too big is summarised and a cut-off call is never run: [the framework's ADR 0005][f0005].
- Every request to a model is counted and priced, and an unknown cost is unknown, never zero:
  [the framework's ADR 0007][f0007].
- What was said in a conversation is never edited afterwards, only added to: [the framework's ADR 0008][f0008].
- Until something is sold, what our own parts save or pass to each other carries no backward compatibility: it is
  deleted and made again instead: [the framework's ADR 0049][f0049].
- An eval keeps its conversations together in a single file, each run is recorded so a replay is free, and a live
  run needs Louis's go first: [the framework's ADR 0134][f0134].
- A call that needs a person waits, and the answer counts only for that exact call: [the framework's ADR 0138][f0138].

**The code**
- A message's text is never written inline in C#, and logs go through the logger: [the framework's ADR 0009][f0009].
- Folders are split by concern, a namespace follows its folder, a file holds one top-level type and at most 200 lines of
  code, a test file 400. In this repository `FileSizeTests`, in `tests/Nagwag.Rules.Tests`, holds the file's limit:
  [the framework's ADR 0010][f0010] and [ADR 0044][f0044].
- Tests come first, seen failing ([ADR 0014][f0014]). Few, but all where safety or noticing people needs it (`tests.md`).
- While coding, run the tests of what was touched, then the whole suite once built: [the framework's ADR 0075][f0075].
- A choice, and a name used more than once, is an enum, never a loose string: [the framework's ADR 0024][f0024] and
  [ADR 0043][f0043].
- A value is a record and a thing with a life of its own is a class: [the framework's ADR 0040][f0040].
- JSON is read and written through records, built by hand only if the bytes need it: [the framework's ADR 0041][f0041].
- A time is kept, logged and sent in UTC, and only a screen turns it into the reader's time. In this repository a
  time on a wire is written with `Z`, never `+00:00`, which the framework allows: [the framework's ADR 0046][f0046].
- Each class and each method carries a short summary a person could have written: [the framework's ADR 0050][f0050].
- Conditions are not nested, and an endpoint is a method with a name: [the framework's ADR 0051][f0051].
- Code changes only by editing it, layout only through the formatter, and Rider's own tools come first:
  [the framework's ADR 0052][f0052].
- Knowledge about a thing sits on a type named for it, and the code asks that type instead of working it out:
  [the framework's ADR 0123][f0123].
- A name shows its kind: a type is named for what it is, a method for what it does: [the framework's ADR 0126][f0126].
- A project carries its namespace as its name. In this repository every project's name starts `Nagwag.`, and
  `ProjectNameTests`, in `tests/Nagwag.Rules.Tests`, holds it: [the framework's ADR 0129][f0129].
- A program's settings are options with their defaults in `appsettings.json`, and a secret is never in the
  repository: [the framework's ADR 0139][f0139].

**The docs**
- Each doc is one kind of doc, true to the code, and decisions are kept as records. In this repository the docs are
  in `docs/`, and the ids are N, NFX and NCL: [the framework's ADR 0013][f0013].
- A picture in a doc is a JSON file the docs' tool draws. In this repository `Nagwag.DocDiagrams` draws them, on
  the framework's released drawing packages: [the framework's ADR 0118][f0118].

## Nagwag's own decisions

- All our code is C#, every part is printed at home or bought in South Africa, and every device tool has a pretend
  twin built first; OpenSCAD `.scad` files are CAD source for printed parts, written by the mechanical engineer and
  never run by our software, and every tool that draws the docs stays C#: [record 0001][n0001].
- Tools travel over MCP and events over MQTT 5, through a broker of ours on the siren's board: [record 0002][n0002].
- Our devices run one C# service, the camera first; another maker's sits behind our C# gateway: [record 0003][n0003].
- A device enforces its own limits in its own code, whatever the model asks, and every call to its driver is bounded;
  the service holds the operational limits, and a part's driver, with its hardware, protects it from heat and current
  whoever asked and whether or not the service runs; the Eye's light goes dark a set time after it was last asked for,
  and a working number may be a setting inside a limit in code, a protection only a stricter one; before N2.2.1.8, a
  real driver is wired in only on the Pi bench, by eight exceptions, each with its own conditions: [record 0004][n0004].
- A filter in code, by the camera's own wake rule, runs before the agent judges, and with no model every event that
  passed wakes the house: [record 0005][n0005].
- The agent first only looks, turning the camera and lighting its own light included, gives a verdict code checks and
  acts in a second turn; "too dark to tell" counts as "cannot judge" and sounds the siren in an armed area, a setting on
  by default; it and a change that makes the Eye notice less are Louis's alone, never while armed or in an event; too
  warm, for that one reason, which no caller or AI can ask for, the camera itself, even armed and in an event, takes
  fewer pictures (about one in 10 s at slowest), keeps pointing where its radar last saw someone, tells Louis and stops
  at its limit as a fault, never taking an unread temperature for cool, after a part's protection: a motor too warm or
  unreadable holds until a reading shows it cool, then turns only for a new request; none means nobody is there; sensors
  wake the house, never keep it asleep; radar and PIR show only movement: "nothing" never leaves an armed area asleep,
  and "an animal" only if the radar works and counts, gives directions, noticed something and was never full, each place
  it pointed and the PIR's whole field as fitted, once the PIR noticed or while it can't be counted, is in two clear
  pictures a few seconds apart, every picture the camera reported in the event is read alone, each clear, none a person,
  the animal in two, and no working thermal sensor (in the ball, never the PIR) sees a person, which only adds reasons
  to wake; the board checks every term in code, what each reading says too, plus the pictures' camera, event, bounded
  gap and light, from the camera's report, never the brain's word, and only looking at a picture is a model's; movement
  after the last picture is a new event; only Louis changes the PIR's field; a board setting, on once his set-up writes
  it, off and said while missing or unreadable, set-up and changes his alone too: [record 0006][n0006].
- Every tool call to a device carries a short-lived token from the brain's token server, saying whether Louis or the AI
  calls, but for two exceptions, on loopback only, until N2.4: [record 0007][n0007].
- A device proves itself to the broker by its own name and key; no key is ever in the repository: [record 0008][n0008].
- An event is written down before it is answered, finished after a restart; in doubt, siren again: [record 0009][n0009].
- Only the siren's board owns the armed state, by area; unreadable is a fault that acts as armed: [record 0010][n0010].
- Arming and disarming never need the main board: keypad and app reach the siren's board directly: [record 0011][n0011].
- The siren's board restarts itself in three layers, service manager, service reports, chip timer: [record 0012][n0012].
- No port is opened on a farm: the boards and the app meet at our own relay: [record 0013][n0013].
- The brain orders the house siren and only the siren's board switches it, within its limits, never refusing an order
  because its own sensors disagree; in an armed area, for an event the filter passed, the board starts it itself when
  the brain can't judge or says "nothing" or "an animal" record 0006 doesn't accept, and neither stops the other; an
  event keeps the board's settings, any that could wake the house less taking its waking value while missing or
  unreadable; "too dark to tell" is the one way of not judging with a setting, on by default; off, it sends Louis a
  message, not the siren, and changes nothing else: [record 0014][n0014].
- The framework is taken only as released packages, never its source, and fixed in louis-agent: [record 0015][n0015].
- A camera's capture answers a `nagwag://` reference, never the picture; the bytes are read through `resources/read`,
  checked like a tool call, and the address grants nothing; on the bench, when Louis asks what the camera sees, that one
  new picture goes to Claude in a call with no tools, and the chat's AI gets only the answer, while a setting he alone
  turns on is on: off if missing or unreadable, changed by no tool of ours, and said at the start: [record 0016][n0016].
- The camera keeps its own nine operating states and the siren's board the farm's safety state; a caller asks through
  one `Allows(state, action)` the controller's own actions never widen, and the fail-safe alarm is decided per event
  from its stamp, a board in Fault stamped assumed armed; a presence reading counts only while its sensor is healthy and
  its health check can see it; the camera has its own wake rule, an event keeps its settings, and the Eye's light goes
  dark on entering Watching, and on Recovery and Fault as settings; it may turn itself to keep a person in its picture,
  a direction saying where to look and never who is there, and once a picture has found a person only a picture ends the
  visit, never a quiet sensor, and too dark, no answer or a camera that can't turn is not out of sight; on the Pi bench,
  with a pretend event flow, a switch only Louis sets lets a caller turn, take a picture, speak and light in Watching
  too, until N2.4; only a picture's own switch is built, on by default, off with a real motor: [record 0017][n0017].
- Raw audio never leaves the camera by default: bounded windows the device owns, only events and transcripts out, and
  a physical mute over every request: [record 0018][n0018].
- Every package Nagwag uses is one line of `Directory.Packages.props`, a new line waits for Louis's yes, and
  `LouisAgent.*` from the framework's feed alone, the rest and the SDK's packs from nuget.org: [record 0019][n0019].
- Each craft builds its own files, another craft reviews them read-only, no agent commits or pushes, a guard holds
  each builder to its paths, and the orchestrator never writes the work: [record 0020][n0020].
- Speech is made on the main computer and sent as finished sound to its player, which holds its own limits; no camera
  has a voice key; Louis, never the AI, chooses voices and stand-ins; an alarm sound isn't speech: [record 0021][n0021].

[f0002]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0002-messages-api-tier-with-our-own-loop.md
[f0003]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0003-provider-strategies.md
[f0004]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md
[f0005]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0005-guard-the-context.md
[f0007]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md
[f0008]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0008-history-is-append-only.md
[f0009]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md
[f0010]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0010-folders-by-concern.md
[f0013]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0013-documentation-structure.md
[f0014]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0014-test-first.md
[f0024]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md
[f0027]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md
[f0028]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0028-packs-stay-convertible-to-mcp.md
[f0030]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0030-build-or-adopt.md
[f0040]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md
[f0041]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md
[f0043]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md
[f0044]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0044-the-size-limit-counts-code.md
[f0046]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md
[f0049]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0049-nothing-is-compatible-before-a-sale.md
[f0050]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0050-summaries-like-a-person.md
[f0051]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0051-flat-conditionals-and-named-endpoints.md
[f0052]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0052-edit-never-script.md
[f0055]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0055-keep-it-simple.md
[f0074]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0074-the-folders-say-what-ships.md
[f0075]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0075-test-what-you-touch.md
[f0084]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0084-every-site-is-built-on-the-frameworks-web.md
[f0085]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0085-styles-are-written-in-sass.md
[f0118]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0118-a-diagram-is-data-our-renderer-draws.md
[f0123]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md
[f0124]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0124-a-sites-look-is-a-theme-and-a-style.md
[f0125]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0125-a-site-is-configured-framework-components.md
[f0126]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0126-a-name-says-what-it-is-by-its-kind.md
[f0129]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0129-a-project-is-named-for-its-namespace.md
[f0132]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0132-words-come-from-a-dictionary-factory.md
[f0134]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md
[f0137]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md
[f0138]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0138-a-call-waits-for-a-person-bound-to-its-answer.md
[f0139]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md
[n0001]: ../../docs/adr/0001-three-standing-rules.md
[n0002]: ../../docs/adr/0002-tools-over-mcp-events-over-mqtt.md
[n0003]: ../../docs/adr/0003-other-makers-devices-behind-a-csharp-gateway.md
[n0004]: ../../docs/adr/0004-a-devices-limits-live-in-the-device.md
[n0005]: ../../docs/adr/0005-a-filter-in-code-then-the-agent-judges.md
[n0006]: ../../docs/adr/0006-what-nagwag-may-do-alone.md
[n0007]: ../../docs/adr/0007-a-tool-call-carries-a-short-lived-token.md
[n0008]: ../../docs/adr/0008-a-device-proves-itself-with-its-own-name-and-key.md
[n0009]: ../../docs/adr/0009-an-event-is-written-down-before-it-is-answered.md
[n0010]: ../../docs/adr/0010-the-sirens-board-owns-the-armed-state.md
[n0011]: ../../docs/adr/0011-arming-never-needs-the-main-board.md
[n0012]: ../../docs/adr/0012-the-sirens-board-restarts-itself-in-three-layers.md
[n0013]: ../../docs/adr/0013-no-port-is-opened-on-a-farm.md
[n0014]: ../../docs/adr/0014-only-the-sirens-board-switches-the-house-siren.md
[n0015]: ../../docs/adr/0015-the-framework-only-as-released-packages.md
[n0016]: ../../docs/adr/0016-camera-captures-are-returned-by-reference.md
[n0017]: ../../docs/adr/0017-the-camera-keeps-its-own-operating-state.md
[n0018]: ../../docs/adr/0018-raw-audio-never-leaves-the-camera-by-default.md
[n0019]: ../../docs/adr/0019-one-package-list-its-sources-mapped.md
[n0020]: ../../docs/adr/0020-each-craft-builds-its-own-files.md
[n0021]: ../../docs/adr/0021-speech-is-made-on-the-main-computer.md
