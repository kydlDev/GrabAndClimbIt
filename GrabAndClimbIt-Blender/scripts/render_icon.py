"""Renders the mod icon's subject (GrabAndClimbIt-Blender/GrabAndClimbIt.blend, run after author_climb_blocking.py has baked GrabClimb):
the climber hanging from the ledge proxy, palms on the edge, side view, as flat KydlCore-palette shapes on a transparent background.
blender -b GrabAndClimbIt.blend --python scripts/render_icon.py -- <out.png> [frame]
The 256x256 icon.png is composed from this render (frame + plate) by _agent/lab/anim/compose_icon.ps1. Nothing is saved into the .blend."""
import sys
import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = args[0] if args else "//icon_subject.png"
FRAME = int(args[1]) if len(args) > 1 else 20


def srgb(hex_colour):
    c = [int(hex_colour[i:i + 2], 16) / 255.0 for i in (1, 3, 5)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c) + (1.0,)


GOLD, LEDGE = srgb("#DAA520"), srgb("#73542B")
scene = bpy.context.scene
scene.frame_set(FRAME)
# two passes with one flat colour each: the player body comes from the reference library, whose object colour cannot be set
PASSES = (("body", GOLD, lambda ob: not ob.name.startswith("LedgeProxy")), ("ledge", LEDGE, lambda ob: ob.name.startswith("LedgeProxy")))
for col in bpy.data.collections:
    if not col.library:
        col.hide_render = False  # the player sits in 'Reference', which is off for renders (the .blend is not saved)
for ob in scene.objects:
    if ob.type in ("LIGHT", "CAMERA"):
        ob.hide_render = True

cam_data = bpy.data.cameras.new("IconCam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 2.6
cam = bpy.data.objects.new("IconCam", cam_data)
scene.collection.objects.link(cam)
target = Vector((0.0, -0.45, 1.38))
cam.location = target + Vector((4.0, 1.0, 1.5))
cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.camera = cam

scene.render.engine = "BLENDER_WORKBENCH"
shading = scene.display.shading
shading.light = "STUDIO"
shading.color_type = "SINGLE"
shading.show_specular_highlight = False
shading.show_cavity = False
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = 768
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
for name, colour, shown in PASSES:
    for ob in scene.objects:
        if ob.type == "MESH":
            ob.hide_render = not shown(ob)
    shading.single_color = colour[:3]
    scene.render.filepath = OUT.replace(".png", f"-{name}.png")
    bpy.ops.render.render(write_still=True)
    print(f"ICON subject pass {name} frame={FRAME} -> {scene.render.filepath}")
