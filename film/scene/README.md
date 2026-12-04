# The yard scene

This folder holds the 3D scene the Nagwag film is shot in: a South African driveway gate at night, with the Nagwag
main unit (the flat dark disc) and the spotlight unit on the right-hand pillar, and a man who walks up to the gate.
`yard-night-test.blend` is the scene itself, and the three PNGs are stills rendered from it.

## What opens it

The scene was made in **Blender 5.3** with two add-ons:

- **MCP for Blender**, which let Claude build the scene in a running Blender. It is not needed to open the file or
  to render it.
- **MPFB** 2.0.18 (MakeHuman Plugin For Blender), from extensions.blender.org, which made the man's body and rig.
  Blender opens the file without it; the man is ordinary mesh and armature data once made.

The stills and the film frames are rendered with Cycles on the GPU at 1920 by 1080: 128 samples for a still, 64 for
a film frame, both denoised, with the AgX view.

## The stills

- `yard-night-wide.png`: the wide shot from inside the yard, the man at the gate, the halo amber.
- `yard-night-feed.png`: what the unit's own lens sees, looking down at the man through the gate.
- `yard-night-close.png`: the unit and the spotlight close up on the pillar.

## The six shots

All six shots are on one timeline at 24 frames a second. A marker at the start of each shot switches the camera,
so pressing Space in Blender plays the whole cut.

| Shot | Frames | Camera | What happens |
|---|---|---|---|
| 1 | 1 to 96 | Cam_Close | A slow push in on the unit; the halo goes from violet (thinking) to amber (someone there), the spotlight turns and switches on. |
| 2 | 101 to 196 | Cam_Wide | The man walks along the street to the gate and stops; the halo turns amber as he stops. |
| 3 | 201 to 272 | Cam_Feed | The same moment through the unit's lens; he looks up. |
| 4 | 301 to 396 | Cam_Spot | From the side, the spotlight ball turns and tilts towards him and the beam switches on. |
| 5 | 401 to 496 | Cam_Wide | The beam is on his face, the halo goes red (danger), and he turns and walks away. |
| 6 | 501 to 596 | Cam_Close | A slow pull back from the unit; the halo goes back to violet and the yard is quiet. |

Each shot, once rendered, is in `shots/` as `shotN.mp4` (H.264, 24 frames a second) with one still from it,
`shotN.png`, and the whole cut is `nagwag-3d-cut.mp4`. The PNG frames themselves are not kept; they are made again
from this file. The textures the scene uses are in `textures/`, beside it, with relative paths, so the blend stays
small.

## Assets and licences

Everything the scene borrows comes from [Poly Haven](https://polyhaven.com), shared under
[CC0](https://creativecommons.org/publicdomain/zero/1.0/), so it may be used for anything without credit:

- the sky and trees: the HDRI *Narrow Moonlit Road*;
- the textures *Beige Wall 002* (walls, pillars and coping), *Brick Pavement 03* (driveway), *Leafy Grass* (yard
  and verge), *Asphalt 02* (road), *Rusty Metal 02* (the gate, darkened) and *Concrete Floor 01* (kerbs);
- the models *Pachira Aquatica 01* (four plants) and *Potted Plant 01*.

The man is made with MPFB from the MakeHuman community's asset packs, each fitted to his body and rigged by MPFB's
own loaders. Two of the pieces are shared under Creative Commons Attribution, so the film's credits must name their
authors:

| Asset | Author | Licence |
|---|---|---|
| Knitted Sweater 02 (`mindfront_knitted_sweater_02`, pack Shirts 02), tinted charcoal | Mindfront | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| Running Shoes 01 (`punkduck_running_shoes_01`, pack Shoes 02) | punkduck | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| Cargo Pants (`cortu_cargo_pants`, pack Pants 01), tinted dark | Cortu Johnstone | CC0 |
| The base body, the skin *young caucasian male*, the hair *short02* (darkened), *eyebrow001*, *eyelashes01* and the *high-poly* eyes with the brown iris | MakeHuman (Data Collection AB, Joel Palmius, Jonas Hauquier) | CC0 |

None of the packs has a beanie, so his knit beanie was modelled in the scene by `make_beanie.py`: a dome wrapped
onto his head just outside the hair. The two Nagwag units, the gate, the walls and the kerbs were modelled in the
scene itself too.

## The scripts

The scripts in `scripts/` are how the man and the film were made, run in Blender through MCP for Blender:
`build_human.py` (the body and rig), `dress_human.py` (the skin, eyes, hair and clothes; the dark tints, the matt cloth and the lowered
eyelids were set by hand afterwards), `make_beanie.py`, `animate_human.py` (the walk and the look-up, keyed by hand on the
rig), `render_gpu.py` (the GPU settings a background render uses) and `join_frames.py` (Blender's own video output
joining the rendered frames into the cut).

Two more shots were added for the edit. `shot7_climb.py` keys shot 7 (frames 601 to 696, camera `Cam_Climb`): the
man climbs over the gate at night, the halo goes red and the spotlight snaps onto him, with a darker sky and a thin
haze for this shot only. `shot8_explode.py` builds the scene `Explode`, separate from the yard: the main unit on a
dark studio background turning and coming apart into eight layers (back plate, Raspberry Pi, camera, radar,
infrared LEDs, speaker, halo ring, face), held apart from frame 72 to 120. The Pi, camera board, radar, LEDs and
speaker are simple shapes of the right size, not detailed models. `render_one.ps1` renders one shot and pushes it;
shot 8 is rendered with `-S Explode`.
