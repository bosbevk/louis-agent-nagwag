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

The rendered frames are not kept in the repository; they are made again from this file.

## Assets and licences

Everything the scene borrows comes from [Poly Haven](https://polyhaven.com), shared under
[CC0](https://creativecommons.org/publicdomain/zero/1.0/), so it may be used for anything without credit:

- the sky and trees: the HDRI *Narrow Moonlit Road*;
- the textures *Beige Wall 002* (walls, pillars and coping), *Brick Pavement 03* (driveway), *Leafy Grass* (yard
  and verge), *Asphalt 02* (road), *Rusty Metal 02* (the gate, darkened) and *Concrete Floor 01* (kerbs);
- the models *Pachira Aquatica 01* (four plants) and *Potted Plant 01*.

The man's body comes from MPFB, whose base mesh MakeHuman shares under CC0. The two Nagwag units, the gate, the
walls and the kerbs were modelled in the scene itself.
