import bpy

prefs = bpy.context.preferences.addons["cycles"].preferences
prefs.compute_device_type = "HIP"
prefs.get_devices()
for device in prefs.devices:
    device.use = device.type == "HIP"
scene = bpy.context.scene
scene.cycles.device = "GPU"
scene.cycles.samples = 64
scene.cycles.use_denoising = True
print("devices:", [(d.name, d.use) for d in prefs.devices])
