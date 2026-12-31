using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Agents;
using Nagwag.Bench.Cli.Messages.Holes.Models;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Messages.Holes.Servers;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>
/// What the program says to the person at the terminal when a setting of theirs keeps it from starting, and how to
/// mend it.
/// </summary>
public enum SettingUserText
{
    [Description("""
        There is no appsettings.json in {Folder}, beside this program, so it has none of its settings.

        Publish it again, with the publish command on the chat's page.
        """)]
    [Holes(typeof(NoSettingsFileHoles))]
    NoSettingsFile,

    [Description("Write the name of one settings file after --settings, such as --settings haiku-sonnet.json.")]
    SettingsFileNotNamed,

    [Description("""
        There is no settings file {File}.

        After --settings goes the name of a file in this program's folder, or a whole path.
        """)]
    [Holes(typeof(SettingsFileNotThereHoles))]
    SettingsFileNotThere,

    [Description("""
        {Key} stands in the settings file named after --settings, and a key never goes in such a file.
        Take it out there. If you need it, keep it in your user secrets, from the chat's project folder:
          dotnet user-secrets set "{Key}" "<your key>"
        """)]
    [Holes(typeof(SettingKeyHoles))]
    SecretInSettingsFile,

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
        {Key} leaves no room for what {Other} asks: with that it has to be at least {Least}. Make {Key} larger or
        {Other} smaller, wherever you set them.
        """)]
    [Holes(typeof(SettingRoomHoles))]
    SettingLeavesNoRoom,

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
        There is no key for the model {Model}: the setting {Setting} is missing or blank.

        Keep the key in your user secrets, outside the repository.
        From the chat's project folder, in PowerShell 7.1 or newer:
          dotnet user-secrets set "{Setting}" (Read-Host "Paste your key" -MaskInput)
        It asks for the key and shows only asterisks, so the key never stands on your screen.
        """)]
    [Holes(typeof(NoModelKeyHoles))]
    NoModelKey,

    [Description("This program can't talk to {Provider}. It can talk to {Known}.")]
    [Holes(typeof(UnknownProviderHoles))]
    UnknownProvider,

    [Description("""
        {Key} names no model I know. It may be {Known}, or blank for the one Llm:Profile names.
        Mend it, wherever you set it.
        """)]
    [Holes(typeof(UnknownProfileHoles))]
    UnknownProfile,

    [Description("""
        {Key} names a model that can't see photos, and the Looking agent reads them. Name one that can,
        or leave it blank for the one Llm:Profile names.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    LookingAgentCantSee,

    [Description("""
        {Key} keeps your photos on this PC, but the Looking agent runs on {Profile}, which isn't a model on this PC.
        So I haven't started, and no photo went anywhere.

        Set Agents:LookingAgent:Profile to a model on this PC, or mend the address of that profile.
        If your photos may leave this PC, set {Key} to false.
        """)]
    [Holes(typeof(LookingElsewhereHoles))]
    LookingAgentElsewhere,

    [Description("""
        The model {Model} isn't running: nothing answers at {Address} on this computer.

        Start it in a window of its own, wait until it is loaded, and then start me again:
          {Command}
        """)]
    [Holes(typeof(ModelServerSilentHoles))]
    ModelServerSilent,

    [Description("""
        The server at {Address} runs {Running}, and these settings ask for {Model}.

        Stop that server, start the right one in a window of its own, wait until it is loaded, and then start me again:
          {Command}
        """)]
    [Holes(typeof(ModelServerRunsAnotherHoles))]
    ModelServerRunsAnother,

    [Description("""
        Something answers at {Address}, but it doesn't say that it runs {Model}. It may still be loading.

        Try again in a minute. If it stays so, stop what runs there and start this in a window of its own:
          {Command}
        """)]
    [Holes(typeof(ModelServerSilentHoles))]
    ModelServerUnread,

    [Description("{Key} is missing or blank: a model that speaks OpenAI's way needs its address.")]
    [Holes(typeof(SettingKeyHoles))]
    NoModelAddress,

    [Description("""
        {Key} has to start with https://, since a key goes to it and it isn't this computer. Mend it, wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    ModelAddressNeedsHttps,

    [Description("""
        {Key} can't be read. It is a whole address that starts with https:// or http://. Mend it, wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    ModelAddressUnread,

    [Description("""
        {Key} holds a user name or a password, and an address may hold neither. Take them out, wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    ModelAddressWithUser,

    [Description("""
        {Key} can't be read. It is yes, no or untried. Mend it, or take it away, wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    SightUnread,

    [Description("""
        {Key} can't be read. It is pixels, thousandths or none. Mend it, or take it away, wherever you set it.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    PlacesUnread,

    [Description("""
        {Key} can't be read. It is a list of one to three of text, json and svg, each once. Mend it, or take it away.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    SceneFormsUnread,

    [Description("""
        {Key} is a list in two places, and the one that counts is shorter, so the end of the longer one would stay in
        it. Make them the same length, or take one of them away.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    SceneFormsLeftOver,

    [Description("""
        The file {Key} names can't be used: it isn't there, is too large or isn't a plain SVG drawing. Mend it, or leave
        the setting blank.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    BackgroundNotUsed,

    [Description("""
        {Key} can't be read. A model that gives places in pixels needs a whole number above 0 there. Mend it, or set
        Places beside it to none.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    SeenSizeUnread,

    [Description("""
        {Key} isn't a plain name. Use letters, digits, dots, hyphens and underscores, with no hyphen first.
        Mend it, or take it away, wherever you set it. Left blank, the program opens no line to the Eye.
        """)]
    [Holes(typeof(SettingKeyHoles))]
    SettingNotAName
}
