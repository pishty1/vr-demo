"""Run Blender 3.4 in background with -P Tools/bake-equipment.py -- path/to/glbs.
Sources and CC0 notices are listed in EQUIPMENT.md. No Blender dependency in the game.
"""
from pathlib import Path
import sys, struct
import bpy, bmesh, numpy as np

source = Path(sys.argv[sys.argv.index('--')+1]).resolve()
output = Path(__file__).resolve().parents[1]/'Assets/Resources/Warehouse'

def colours(obj):
    # Read the source palette before welding texture seams and simplifying.
    palette = []
    for m in obj.data.materials:
        shader = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        base = shader.inputs['Base Color']
        img = next((n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image.colorspace_settings.name=='sRGB'),None)
        if img:
            w,h = img.size
            tex = np.empty(w*h*4, np.float32)
            img.pixels.foreach_get(tex)
            palette.append(tex.reshape(h,w,4))
        else:
            palette.append(np.array(base.default_value).reshape(1,1,4))
    mesh = obj.data
    uv = mesh.uv_layers.active
    values = []
    for p in mesh.polygons:
        tex = palette[p.material_index]
        h,w = tex.shape[:2]
        x,y = uv.data[p.loop_start].uv if uv else (0,0)
        values.append(tex[int(y*h)%h,int(x*w)%w,:3])
    rgb = np.clip(np.array(values),0,1)
    # Convert the pastel source palette to the deeper high-visibility warehouse colours.
    return np.rint(255*np.clip(rgb**.92,0,1)).astype(np.uint8)

def components(bm):
    for vert in bm.verts:
        if vert.tag: continue
        group=[vert]
        vert.tag=True
        for v in group:
            for edge in v.link_edges:
                other=edge.other_vert(v)
                if not other.tag:
                    group.append(other)
                    other.tag=True
        xyz=np.array([v.co for v in group])
        yield group,xyz.min(0),xyz.max(0)

def bake(name, slug, ratio):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source/(slug+'.glb')))
    vertices={}
    indices=[]
    for obj in sorted(bpy.context.selected_objects,key=lambda o:o.name):
        if obj.type!='MESH' or 'upright_slots' in obj.name: continue
        rgb=colours(obj)
        bm=bmesh.new()
        bm.from_mesh(obj.data)
        bm.transform(obj.matrix_world)
        layer=bm.faces.layers.int.new('palette')
        for i,f in enumerate(bm.faces): f[layer]=i
        bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00001)
        remove=[]
        for vs,lo,hi in components(bm):
            if slug=='barcode-scanner':
                # Discard the loose coil and plug. Charging LEDs stay on the dock. Handle, lens and trigger move together.
                grip=hi[2]>.075
                if hi[1]>.065 or grip!=(name=='Reader'): remove.extend(vs)
            if slug=='conveyor-belt' and (lo[2]>.85 or (hi[2]>.96 and lo[2]>.79)):
                remove.extend(vs) # baked parcels and guide bars obstruct the moving job
        bmesh.ops.delete(bm,geom=remove,context='VERTS')
        if not bm.faces:
            bm.free()
            continue
        bm.to_mesh(obj.data)
        bm.free()
        if ratio<1:
            mod=obj.modifiers.new('Mobile','DECIMATE')
            mod.ratio=ratio
            mod.use_collapse_triangulate=True
        mesh=obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
        mesh.use_auto_smooth=True
        mesh.auto_smooth_angle=.65
        mesh.calc_normals_split()
        mesh.calc_loop_triangles()
        colors=mesh.attributes['palette'].data
        for tri in mesh.loop_triangles:
            col=rgb[colors[tri.polygon_index].value]
            for loop,i in zip(reversed(tri.loops),reversed(tri.vertices)):
                v=mesh.vertices[i]
                x,y,z=v.co
                a,b,c=mesh.loops[loop].normal
                pt=(-x,z,-y)
                if slug=='barcode-scanner': pt=(-x-.0484,z-(.128 if name=='Reader' else 0),-y-.022)
                data=struct.pack('<6f3B',*pt,-a,c,-b,*col)
                indices.append(vertices.setdefault(data,len(vertices)))
    assert 0<len(vertices)<65535
    with (output/(name+'.wmesh')).open('wb') as file:
        file.write(struct.pack('<II',len(vertices),len(indices)))
        file.writelines(vertices)
        file.write(struct.pack('<%dH'%len(indices),*indices))
    print('BAKED',name,len(vertices),len(indices)//3)

for args in [('Reader','barcode-scanner',1),('Cradle','barcode-scanner',.65),
             ('Forklift','forklift',.45),('PumpTruck','pallet-jack',.32),
             ('Conveyor','conveyor-belt',.52),('Reserve','pallet-rack',.26),
             ('Helmet','hard-hat',.065),('Cabinet','electrical-cabinet',.26)]:
    bake(*args)
