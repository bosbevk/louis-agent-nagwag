# Publishes the chat once and puts five shortcuts to it on the desktop, one for each pair of models. All five start the
# same program, each with its own small settings file. The first name is the Manager agent's model, the second the
# Looking agent's.
# Use, from a checkout of the version you want: pwsh -File src/Nagwag.Bench.Cli/publish-the-five-icons.ps1
# It is a tool for this computer alone. It is in no published program, and it stops nothing that runs.
param(
    # Under the profile itself: Windows' own answer for Documents may be the OneDrive copy.
    [string]$To = "$HOME\Documents\louis-agent-eye\program-next",
    [string]$Icons = "$HOME\Documents\louis-agent-eye\icons",
    [string]$Desktop = [Environment]::GetFolderPath('Desktop')
)
$ErrorActionPreference = 'Stop'
$program = Join-Path $To 'louis-agent Eye.exe'
$pairs = @(
    @{ Name = 'louis-agent Haiku-Sonnet'; File = 'haiku-sonnet.json' }
    @{ Name = 'louis-agent Haiku-Haiku';  File = 'haiku-haiku.json' }
    @{ Name = 'louis-agent Haiku-Gemma';  File = 'haiku-gemma.json' }
    @{ Name = 'louis-agent Gemma-Haiku';  File = 'gemma-haiku.json' }
    @{ Name = 'louis-agent Gemma-Gemma';  File = 'gemma-gemma.json' }
)

# Windows can't write over a program that runs, so nothing is begun while one of these windows is open.
$open = @(Get-Process 'louis-agent Eye' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $program })
if ($open.Count -gt 0) { throw "Close its open windows first ($($open.Count)), and run this again. Nothing was changed." }

# A shortcut of the same name that leads elsewhere is somebody's own, so it stays and nothing is begun.
$shell = New-Object -ComObject WScript.Shell
foreach ($pair in $pairs) {
    $link = Join-Path $Desktop "$($pair.Name).lnk"
    if ((Test-Path $link) -and $shell.CreateShortcut($link).TargetPath -ne $program) {
        throw "$link starts another program. Rename or remove it, and run this again. Nothing was changed."
    }
}

# Where the kept photos go, and whether only people, cars and animals count, may have been set by hand, and are carried
# over. Settings that can't be read stop it here.
$settings = Join-Path $To 'appsettings.json'
$photosGoTo = ''
$onlySome = $false
if (Test-Path $settings) {
    try {
        $keptPhotos = (Get-Content $settings -Raw | ConvertFrom-Json).KeptPhotos
        $photosGoTo = $keptPhotos.Folder
        # Written as true or as "true", the chat takes both.
        $onlySome = "$($keptPhotos.OnlyPeopleCarsAnimals)" -eq 'true'
    }
    catch { throw "$settings can't be read. Mend it, and run this again. Nothing was changed." }
}

# Turns that switch on in the new settings, where it is off.
function Set-OnlySome {
    if (-not $onlySome -or -not (Test-Path $settings)) { return }
    $new = Get-Content $settings -Raw
    if (($new | ConvertFrom-Json).KeptPhotos.OnlyPeopleCarsAnimals) { return }
    $off = [regex]'(?<="OnlyPeopleCarsAnimals"\s*:\s*)false'
    if (-not $off.IsMatch($new)) { throw "Set KeptPhotos:OnlyPeopleCarsAnimals to true in $settings yourself." }
    Set-Content $settings $off.Replace($new, 'true', 1) -NoNewline
    'Only people, cars and animals still count for the kept photos'
}

# Puts that folder in the new settings, whose own is blank. All else in them stays as it came.
function Set-PhotosFolder {
    if (-not $photosGoTo -or -not (Test-Path $settings)) { return }
    $new = Get-Content $settings -Raw
    if (($new | ConvertFrom-Json).KeptPhotos.Folder -eq $photosGoTo) { return }
    $blank = [regex]'(?<="KeptPhotos"\s*:\s*\{\s*"Folder"\s*:\s*)""'
    if (-not $blank.IsMatch($new)) { throw "Set KeptPhotos:Folder to $photosGoTo in $settings yourself." }
    $word = ConvertTo-Json $photosGoTo
    Set-Content $settings $blank.Replace($new, [Text.RegularExpressions.MatchEvaluator] { $word }, 1) -NoNewline
    "The kept photos still go to $photosGoTo"
}

# What was changed by hand in the settings beside the program is kept, since the new files take their place.
if (Test-Path $To) {
    $before = New-Item -ItemType Directory -Force (Join-Path $To "settings-before-$(Get-Date -Format yyyyMMdd-HHmmss)")
    Copy-Item (Join-Path $To '*.json') $before
    "The settings files as they were, with your changes, are in $before"
}

# The version is how many commits it was built from. Where git can't count them all, the chat says it is unknown.
$version = @()
if ((git -C $PSScriptRoot rev-parse --is-shallow-repository) -eq 'false') {
    $number = "0.1.$(git -C $PSScriptRoot rev-list --count HEAD)"
    if (git -C $PSScriptRoot status --porcelain) { $number += '-changes' }
    $version = @("-p:InformationalVersion=$number")
}

dotnet publish $PSScriptRoot -c Release -o $To -p:IncludeNativeLibrariesForSelfExtract=true -nodeReuse:false @version
# A publish that failed may have laid new settings there already, and the next run would find them blank.
if ($LASTEXITCODE -ne 0) { Set-OnlySome; Set-PhotosFolder; throw 'It could not be published. No shortcut was made.' }
# Publishing leaves a file that was edited later than the new one, and an old one can't stand beside a new program.
Copy-Item (Join-Path $PSScriptRoot '*.json') $To -Force
Set-OnlySome
Set-PhotosFolder
# Only programmers use this, and it is 101 MB.
Remove-Item (Join-Path $To 'libSkiaSharp.pdb') -ErrorAction SilentlyContinue

foreach ($file in @('appsettings.json') + $pairs.File) {
    if (-not (Test-Path (Join-Path $To $file))) { throw "$file isn't beside the program. No shortcut was made." }
}

# A Manager agent on Haiku has Haiku's icon, and one on this computer the program's own.
$haiku = Join-Path $Icons 'haiku.ico'
foreach ($pair in $pairs) {
    $shortcut = $shell.CreateShortcut((Join-Path $Desktop "$($pair.Name).lnk"))
    $shortcut.TargetPath = $program
    $shortcut.Arguments = "--settings $($pair.File)"
    $shortcut.WorkingDirectory = $To
    $usesHaiku = $pair.File.StartsWith('haiku-') -and (Test-Path $haiku)
    $shortcut.IconLocation = $usesHaiku ? "$haiku,0" : "$program,0"
    $shortcut.Save()
    "$($pair.Name): --settings $($pair.File)"
}
