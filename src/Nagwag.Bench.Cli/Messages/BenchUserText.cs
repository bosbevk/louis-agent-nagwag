using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Models;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Bench.Cli.Messages.Holes.Reaching;
using Nagwag.Bench.Cli.Messages.Holes.Recording;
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

    [Description("Start a test chat with --record-eye-test followed by an existing absolute local folder path.")]
    TestRecordingUsage,

    [Description("Eye test recording is on for this chat. Photos and readings will be kept in {Folder}.")]
    [Holes(typeof(TestRecordingOnHoles))]
    TestRecordingOn,

    [Description("The Eye couldn't open a folder for this test recording. Watching can continue.")]
    TestRecordingUnavailable,

    [Description("A security camera you can talk to. Still being built.")]
    ChatPurpose,

    [Description("Camera")] CameraRow,

    [Description("real")] RealPart,

    [Description("pretend")] PretendPart,

    [Description("I'm watching. Your Eye is on.")]
    Watching,

    [Description("I'm not watching by myself. Your Eye is on.")]
    NotWatching,

    [Description("I can't look until you turn on Pictures:GoToTheAi. Your Eye is on.")]
    CantLookYet,

    [Description("{Model} can't see pictures, so I can't look. Your Eye is on.")]
    [Holes(typeof(ModelHoles))]
    CantSee,

    [Description("I can't count what {Model} costs, since nobody gave its price.")]
    [Holes(typeof(ModelHoles))]
    PriceUnknown,

    [Description("The Eye is in fault.")] InFault,

    [Description("This is a pretend Eye.")]
    PretendEye,

    [Description("Photos go to {Model} {Place}.")]
    [Holes(typeof(WakingHoles))]
    PhotosGoTo,

    [Description("Photos stay on this PC.")]
    PhotosStay,

    [Description("""
        Pictures:StayHere is on in a settings file, but your user secrets, a variable, an argument or another file
        turns it off. So nothing keeps your photos on this PC.
        """)]
    PhotosNoLongerStay,

    [Description("""
        Pictures:GoToClaude has a new name: Pictures:GoToTheAi. Only the new one counts, so take the old one away.
        """)]
    OldPictureName,

    [Description("""
        Pictures:GoToClaude is called Pictures:GoToTheAi now, and yours doesn't say true, so I haven't started.
        Photos go to the AI unless the new one says false. To keep them from it, from the chat's project folder:
          dotnet user-secrets set "Pictures:GoToTheAi" false
        Then take the old one away, wherever you set it. If that is your user secrets:
          dotnet user-secrets remove "Pictures:GoToClaude"
        """)]
    OldPictureNameSaysNo,

    [Description("No longer a limit: {Keys}. What the AI may cost is limited on your API account.")]
    [Holes(typeof(OldLimitsHoles))]
    OldLimits,

    [Description("Your Eye isn't on yet. I'll keep trying.")]
    EyeNotOnYet,

    [Description("Your Eye is already open in another window, and that one keeps watch. " +
                 "Use that window, or close it and start me again.")]
    OpenInAnotherWindow,

    [Description("Your Eye isn't on. Switch it on and start me again.")]
    EyeNotOn,

    [Description("Your Eye answered with something I don't understand, so I haven't started. " +
                 "Update the Eye or this program, and start me again.")]
    EyeNotUnderstood,

    [Description("I can't notice anybody: this Eye has no working sensors. Your Eye is on.")]
    CantNotice,

    [Description("Its {Sensor} is pretend.")]
    [Holes(typeof(PretendSensorHoles))]
    PretendSensor,

    [Description("Something went wrong, and I had to stop. What happened is in the log, in {Folder}.")]
    [Holes(typeof(CrashLogHoles))]
    Crashed,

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

    [Description("The photo is on your screen.")]
    PhotoOnScreen,

    [Description("This screen has no colour, so what I notice by myself shows only once you press Enter.")]
    LinesWaitForEnter,

    [Description("This photo is from the Eye, but has no strip: the Eye couldn't put it on.")]
    StripNotPutOn,

    [Description("This photo is from the Eye, but has no strip. The Eye didn't say why.")]
    StripNotExplained,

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

    [Description("Couldn't open the line to the Eye: something else holds its port here, so close that and " +
                 "start me again.")]
    LinePortTaken,

    [Description("Press any key to close this window.")]
    PressAKey
}
