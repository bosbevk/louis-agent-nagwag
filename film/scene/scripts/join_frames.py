"""Joins PNG frame folders into one H.264 MP4 with Blender's own video sequencer.

Run: blender -b --factory-startup --python join_frames.py -- out.mp4 folder1 [folder2 ...]
"""
import os
import sys

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
output_path, folders = args[0], args[1:]

scene = bpy.context.scene
scene.render.resolution_x = 1920
scene.render.resolution_y = 1080
scene.render.resolution_percentage = 100
scene.render.fps = 24
scene.render.fps_base = 1
editor = scene.sequence_editor_create()
strips = editor.strips if hasattr(editor, "strips") else editor.sequences

frame = 1
for index, folder in enumerate(folders):
    files = sorted(name for name in os.listdir(folder) if name.lower().endswith(".png"))
    strip = strips.new_image(name=f"part{index}", filepath=os.path.join(folder, files[0]), channel=1, frame_start=frame)
    for name in files[1:]:
        strip.elements.append(name)
    frame += len(files)

scene.frame_start = 1
scene.frame_end = frame - 1
if hasattr(scene.render.image_settings, "media_type"):
    scene.render.image_settings.media_type = "VIDEO"
scene.render.image_settings.file_format = "FFMPEG"
scene.render.ffmpeg.format = "MPEG4"
scene.render.ffmpeg.codec = "H264"
scene.render.ffmpeg.constant_rate_factor = "HIGH"
scene.render.filepath = output_path
scene.render.use_file_extension = False
bpy.ops.render.render(animation=True)
print("joined", frame - 1, "frames into", output_path)
