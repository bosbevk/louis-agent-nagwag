using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Bench.Cli.Messages.Holes.Reaching;
using Nagwag.Bench.Cli.Messages.Holes.Sections;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>
/// What the program itself says to the person at the terminal: why it can't open a chat, which Eye the chat is with,
/// that no photo opens by itself, why something they typed didn't count, and that a photo doesn't show whether anybody
/// is in it.
/// </summary>
public enum BenchUserText
{
    [Description("louis-agent Eye")] ChatName,

    [Description("A security camera you can talk to. Still being built.")]
    ChatPurpose,

    [Description("Camera")] CameraRow,

    [Description("real")] RealPart,

    [Description("pretend")] PretendPart,

    [Description("I'm watching. Your Eye is on.")]
    Watching,

    [Description("I'm not watching by myself. Your Eye is on.")]
    NotWatching,

    [Description("I can't look until you turn on Pictures:GoToClaude. Your Eye is on.")]
    CantLookYet,

    [Description("I don't look by myself with this camera yet. Your Eye is on.")]
    RealCameraUnasked,

    [Description("The Eye is in fault.")] InFault,

    [Description("Pretend, so nothing real happens there: {Parts}.")]
    [Holes(typeof(PretendNamesHoles))]
    PretendNames,

    [Description("Photos go to {Model}.")]
    [Holes(typeof(WakingHoles))]
    PhotosGoTo,

    [Description("""
        The Eye didn't answer when I asked how it is ({Failure}), so I haven't started.
        Check that it's on, or that the tunnel to it is open, and start me again.
        The pretend Eye, from the repository's root:
          dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard
        The tunnel to the Eye on the bench:
          ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local
        How to do both is in docs/guides/ask-the-eye-from-a-terminal.md.
        """)]
    [Holes(typeof(PretendPartsUnreadHoles))]
    NoAnswerAtStart,

    [Description("Photos don't open by themselves here: that switch is off.")]
    EventPhotosOff,

    [Description("Photos don't open by themselves here: that takes the motion sensor and the radar.")]
    EventPhotosTakeBothSensors,

    [Description("""
        Photos don't open by themselves here: I can't read that switch, {Key}.
        Only the word true turns it on.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    EventPhotosUnread,

    [Description("""
        Put your whole question inside quotes. Without them only its first word would be asked, so nothing was:
          dotnet run -- "Do you notice anything?"

        For a chat, start it with nothing after it:
          dotnet run
        """)]
    QuestionNotQuoted,

    [Description("""
        There is no appsettings.json in {Folder}, beside this program, so it has none of its settings.

        Publish it again, with the publish command on the chat's page.
        """)]
    [Holes(typeof(NoSettingsFileHoles))]
    NoSettingsFile,

    [Description("""
        {Failure}
        {Reason}

        What stands in that file isn't shown here, since it may hold your keys.
        Open it and mend it: look for a value that lost a quote, or a setting that stands there twice.
        If it is secrets.json you may delete it instead. That takes the hash of the Eye's tools away too.

        Mend or delete it before you run dotnet user-secrets, which shows what stands in a file it can't read.
        From then on set a key with that command and never by hand. From the chat's project folder, in PowerShell 7.1
        or newer:
          dotnet user-secrets set "<the setting>" (Read-Host "Paste your key" -MaskInput)
        """)]
    [Holes(typeof(DamagedSettingsHoles))]
    DamagedSettings,

    [Description("""
        A setting holds something it doesn't take. Look at:
          {Settings}

        What it holds isn't shown here, since it may be a key that was kept under the wrong name.
        Take it away, wherever you set it. If that is your user secrets, from the chat's project folder:
          dotnet user-secrets remove "<the setting>"
        """)]
    [Holes(typeof(WrongSettingHoles))]
    WrongSetting,

    [Description("one under Agent, Llm or Limits, I can't tell which")]
    UnknownSetting,

    [Description("""
        {Key} is outside its range: it may be from {Least} to {Most}. Mend it, or take it away, wherever you set it.
        """)]
    [Holes(typeof(SettingRangeHoles))]
    SettingOutsideRange,

    [Description("""
        {Key} can't be read. It may be from {Least} to {Most}. Mend it, or take it away, wherever you set it.
        """)]
    [Holes(typeof(SettingRangeHoles))]
    SettingUnread,

    [Description("No setting takes {Key}. Take it away, wherever you set it.")]
    [Holes(typeof(SettingKeyHoles))]
    SettingNotTaken,

    [Description("{Key} holds no group of settings. Take it away, wherever you set it.")]
    [Holes(typeof(SettingKeyHoles))]
    SettingsGroupUnread,

    [Description("""
        {Key} can't be read. It is true or false. Mend it, or take it away, wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    EyePartUnread,

    [Description("""
        No model is chosen: the setting Llm:Profile is blank.

        Take that blank away, wherever you set it, and the program uses the one in appsettings.json.
        Or set it to the name of a profile of your own.
        """)]
    NoModelChosen,

    [Description("""
        There is no Anthropic key: the setting {Setting} is missing or blank.

        Keep the key in your user secrets, outside the repository.
        From the chat's project folder, in PowerShell 7.1 or newer:
          dotnet user-secrets set "{Setting}" (Read-Host "Paste your key" -MaskInput)
        It asks for the key and shows only asterisks, so the key never stands on your screen.
        """)]
    [Holes(typeof(NoModelKeyHoles))]
    NoModelKey,

    [Description("""
        {Reason}.

        If the Eye didn't answer, start it, and then start this program again.
        For trying without one, the chat's page says how to start the pretend Eye.
        The program opens the line to the Eye on the bench itself. By hand it is:
          ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local
        If you set another port, change it there: the first 5100 is the one in this program's address for the Eye,
        the second is the Eye's own.

        If it asks for the hash, first read what the Eye says of its tools, in the lines above.{OtherName}
        Then, from the chat's project folder:
          dotnet user-secrets set "{HashSetting}" "<the hash>"

        How to do both is in docs/guides/ask-the-eye-from-a-terminal.md.
        """)]
    [Holes(typeof(EyeNotReadyHoles))]
    EyeNotReady,

    [Description("This program doesn't know this Eye's version, so it won't use it until one of the two is updated.")]
    UnknownEye,

    [Description("This Eye has no motors, so use the name below: those lines still show the other one.")]
    OtherHashName,

    [Description("""
        Pretend, so nothing real happens there: {Parts}.
        The Eye is in {State}.
        """)]
    [Holes(typeof(PretendPartsHoles))]
    PretendParts,

    [Description("""
        This Eye says none of its parts is pretend.
        It is in {State}.
        """)]
    [Holes(typeof(NoPretendPartsHoles))]
    NoPretendParts,

    [Description("This Eye has no motors, so it can't turn.")]
    NoMotors,

    [Description("Not here yet: {Parts}.")]
    [Holes(typeof(NotHereYetHoles))]
    NotHereYet,

    [Description("motion sensor")] MotionSensorPart,

    [Description("radar")] RadarPart,

    [Description("heat camera")] HeatCameraPart,

    [Description("speaker")] SpeakerPart,

    [Description("Its photo switch is on, so you can ask for a photo while it watches.")]
    PhotosWhileWatching,

    [Description("Something is wrong with: {Parts}.")]
    [Holes(typeof(PartsNotOkHoles))]
    PartsNotOk,

    [Description("""
        I couldn't read which parts of this Eye are pretend ({Failure}).
        Don't count its answers as the bench's.
        """)]
    [Holes(typeof(PretendPartsUnreadHoles))]
    PretendPartsUnread,

    [Description("Couldn't tell whether anybody is in this photo.")]
    PeopleUnknown,

    [Description("""
        This chat is over: the Eye no longer answers as it did when the chat opened.
        It was closed, or another one took its place. What you just typed was not run.
        Start the program again, and it says which Eye you have.
        """)]
    AnotherEye,

    [Description("Reached the Eye at {Host}. This program opened the line, and closes it when it ends.")]
    [Holes(typeof(EyeHostHoles))]
    LineOpened,

    [Description("Couldn't reach the Eye: ssh wasn't found. Add OpenSSH Client to Windows' optional features.")]
    LineNoSsh,

    [Description("""
        Couldn't reach the Eye: it didn't accept your key. Try it by hand: ssh {Account}@{Host}
        It has to get in without asking you for a password.
        """)]
    [Holes(typeof(EyeLoginHoles))]
    LineKeyRefused,

    [Description("""
        Couldn't reach the Eye: this computer doesn't know the Eye's key, or the key has changed.
        Connect once by hand and read what ssh says: ssh {Account}@{Host}
        """)]
    [Holes(typeof(EyeLoginHoles))]
    LineHostKeyUnknown,

    [Description("Couldn't open the line to the Eye: something else holds its port on this computer.")]
    LinePortTaken,

    [Description("Couldn't reach the Eye at {Host}. Is it on, and on your network?")]
    [Holes(typeof(EyeHostHoles))]
    LineNotReached,

    [Description("""
        {Key} isn't a plain name. Use letters, digits, dots, hyphens and underscores, with no hyphen first.
        Mend it, or take it away, wherever you set it. Left blank, the program opens no line to the Eye.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    SettingNotAName,

    [Description("Press any key to close this window.")]
    PressAKey
}
