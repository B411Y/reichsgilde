# blender -b -P kuw_blender.py -- ein.png aus.png size uniformity sharpness eccentricity
import bpy, sys
ein, aus, size, uni, sharp, ecc = sys.argv[sys.argv.index("--")+1:][:6]
img = bpy.data.images.load(ein); img.colorspace_settings.name = 'Non-Color'
W, H = img.size
sc = bpy.context.scene
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W, H, 100
sc.view_settings.view_transform = 'Raw'; sc.view_settings.look = 'None'
sc.display_settings.display_device = 'sRGB'
sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGB'; sc.render.image_settings.color_depth = '16'
sc.render.filepath = aus
try: sc.render.compositor_device = 'CPU'
except Exception as e: print('dev',e)
ng = bpy.data.node_groups.new("c", 'CompositorNodeTree')
sc.compositing_node_group = ng
ng.interface.new_socket("Image", in_out='OUTPUT', socket_type='NodeSocketColor')
i = ng.nodes.new('CompositorNodeImage'); i.image = img
k = ng.nodes.new('CompositorNodeKuwahara')
k.inputs['Type'].default_value = 'Anisotropic'
k.inputs['Size'].default_value = float(size); k.inputs['Uniformity'].default_value = int(uni)
k.inputs['Sharpness'].default_value = float(sharp); k.inputs['Eccentricity'].default_value = float(ecc)
k.inputs['High Precision'].default_value = True
o = ng.nodes.new('NodeGroupOutput')
ng.links.new(i.outputs['Image'], k.inputs['Image']); ng.links.new(k.outputs[0], o.inputs[0])
bpy.ops.render.render(write_still=True)
print("FERTIG", aus)
