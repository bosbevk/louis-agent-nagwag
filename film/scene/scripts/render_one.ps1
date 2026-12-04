# Renders one shot on the GPU from a copy of the scene, joins it into an MP4 in the repository with one still, then
# pulls and pushes the branch. Frames already on disk are not rendered again.
param([int]$n, [int]$s, [int]$e, [int]$still, [string]$what, [string]$sceneName = "")
$blender = "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
$dir = "C:\Users\louis\nagwag-render\scenes"
$repo = "C:\Users\louis\nagwag-render\louis-agent-nagwag"
$out = "$repo\film\scene\shots"
$log = "$dir\render_shots.log"
$frames = "$dir\frames\shot$n"
New-Item -ItemType Directory -Force $frames | Out-Null
Copy-Item "$dir\yard-night-test.blend" "$dir\shot$n.render.blend" -Force
$pick = if ($sceneName) { @("-S", $sceneName) } else { @() }
$start = Get-Date
& $blender -b "$dir\shot$n.render.blend" @pick --python "$dir\render_gpu.py" --python-expr "import bpy; bpy.context.scene.render.use_overwrite = False" -o "$frames\shot${n}_####" -F PNG -s $s -e $e -a *> "$dir\shot$n.render.log"
$code = $LASTEXITCODE
$count = (Get-ChildItem $frames -Filter *.png).Count
"shot$n frames=$count/$($e - $s + 1) seconds=$([math]::Round(((Get-Date) - $start).TotalSeconds)) exit=$code" | Add-Content $log
if ($count -lt ($e - $s + 1)) { "stopped: shot$n is missing frames" | Add-Content $log; exit 1 }
& $blender -b --factory-startup --python "$dir\join_frames.py" -- "$out\shot$n.mp4" $frames *> "$dir\shot$n.join.log"
Copy-Item ("$frames\shot${n}_{0:D4}.png" -f $still) "$out\shot$n.png" -Force
$who = @("-c", "user.name=Louis Marais", "-c", "user.email=84603591+bosbevk@users.noreply.github.com")
git -C $repo add film/scene/shots
git -C $repo @who commit -q -m "film: shot $n rendered" -m "Shot $n is $what`: shots/shot$n.mp4, with one still from it." -m "Co-Authored-By: Claude <noreply@anthropic.com>"
git -C $repo @who pull -q --no-rebase --no-edit origin film/yard-scene 2>&1 | Add-Content $log
git -C $repo push -q origin film/yard-scene 2>&1 | Add-Content $log
"pushed shot$n $(git -C $repo rev-parse --short HEAD) $(Get-Date -Format s)" | Add-Content $log
