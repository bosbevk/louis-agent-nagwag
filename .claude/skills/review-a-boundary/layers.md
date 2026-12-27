# The layers, in order

Part of [`/review-a-boundary`](SKILL.md), step 3. Follow the change down this table, and put each layer in *Checked*.

| Layer | What to ask |
|---|---|
| Untrusted input | What reaches the model from outside (a camera's picture, an event, a person on the app), and is it framed as data? |
| The agent | What can the model now ask for that it couldn't before, and does it stay a verdict code checks (0006)? |
| A tool | Does it take its arguments as data ([the framework's ADR 0004][f0004]), and does the device hold its limit (0004)? |
| A client of ours that uses another program's tools, such as the bench's command line | Who decides that a tool needs no yes: a list in our own code, or what the other program says of its own tools? Does a remembered yes outlive the thing it was given for, such as the device behind an address? |
| The device service | Is the token checked before the tool runs (0007), and the limit checked whoever asks (0004)? |
| The broker and its topics | Who may write and read each topic, and does that follow from who the device proved to be (0008)? |
| The token server | Who gets a token, how long it lasts, and what a backup unit needs (0007)? |
| The siren's board and the armed state | Is every change one at a time, by a proven caller with the right, and saved whole (0010)? Do the keypad and the app still arm and disarm with the main board down, with nothing on their path through it (0011)? |
| The siren and the relays | Does anything but the board's own checked code switch them (0014)? Is each output's limit held there (0004)? |
| A device's key | Is a key or its check value anywhere in the repository, a log or a message (0008)? |
| A file that holds a secret or a right | Is the file itself closed to others, or only its folder? What comes back when an old copy is put back, such as an old password or a right taken away? |
| A secret shown once on a screen | Who else reads that screen? A shell that an AI runs is one |
| The relay to the app | Does it only pass messages on, and does a farm open no port ([record 0013][n0013])? |
| A web call we make ourselves | What does .NET's connection add by itself, such as tracing headers, seen by a real socket and not by a fake? Who in the program is handed the request, its key included? Is what comes back bounded in bytes and in time? |
| A web door a person signs in at | What answers before the check, such as an address with .NET's [short-circuit mark][short]? What answers without being on the program's list? Who on the same machine can make himself that person? |
| The browser at that door | Which other ports and names get the cookie, which [no port keeps apart][cookie]? What does the browser hand over by itself before he types, and to whom when our program isn't there? |
| A signal sent only once | Every path that can swallow it: a cancel, a timeout, a failed read, a dropped link, a catch. Is it settled inside the call, so no path loses it? |
| A wall that moved inward | When a check moves from an outer part to an inner one, who may call the new chokepoint, and what holds that list: a wall test of its callers, or a check inside it? (N2.2.1.2.4's lights turn, whose callers nothing held) |
| A circuit's wire to a Pi pin | For each wire that meets a pin, which reading proves its row and its voltage before power can reach it? |
| A check made once, or one that passes | Is it still true when the thing it guards is used, and can an answer land on another question? What does a pass look like with the part unplugged or refused? (A presence check passed over a sensor nobody could read) |
| A file that holds answers or yeses | Which of the framework's choices can it name, and does each still go through the check before a yes? |
| The process and the host | What a program runs as, its environment, its settings and their defaults (`hosts.md`), and what a container mounts, where one runs |
| A program's log | What holds a writer when nobody reads it: the queue, a failed write, and .NET's own last words as the program ends? |
| An agent guard | For a change to `.claude/hooks/`: what may an agent now run or write, and where; what later runs what it wrote; does it still pass only what [record 0020][n0020] lets that agent do? A file in `.githooks/`, `.claude/hooks/` or `.claude/settings*.json` is run later by git or Claude Code, so a path an agent can write that reaches one is a finding. Which of the agent's allowed programs read a file as a script or a config (`sed -f`, `awk -f`, `curl -K`, `jq -f`, a `.gitconfig`)? There a write into a scratchpad folder turns into code running |

[short]: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/routing?view=aspnetcore-10.0
[cookie]: https://www.rfc-editor.org/rfc/rfc6265.html#section-8.5
[n0013]: ../../../docs/adr/0013-no-port-is-opened-on-a-farm.md
[n0020]: ../../../docs/adr/0020-each-craft-builds-its-own-files.md
[f0004]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md
