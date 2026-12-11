import bpy
import math
import random

# 1. Clear scene
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)

# 2. Materials Helper
def make_material(name, color, alpha=1.0, emission=0.0, metallic=0.0, roughness=0.35):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Alpha"].default_value = alpha
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if alpha < 1.0:
        mat.blend_method = 'BLEND' if hasattr(mat, 'blend_method') else None
    if emission > 0:
        bsdf.inputs["Emission Color"].default_value = (*color, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission
    return mat

# Solid & Transparent Section Materials (Alpha = 0.25 for front half)
sections_info = {
    "Green":  ((0.28, 0.72, 0.32)),
    "Blue":   ((0.42, 0.62, 0.78)),
    "Orange": ((0.95, 0.62, 0.18)),
    "Purple": ((0.52, 0.32, 0.68)),
    "Red":    ((0.82, 0.22, 0.26)),
}
mats_solid = {k: make_material(f"{k}_Solid", c, alpha=1.0) for k, c in sections_info.items()}
mats_glass = {k: make_material(f"{k}_Transparent", c, alpha=0.25, roughness=0.1) for k, c in sections_info.items()}

# Hardware & Particle Materials
mat_grey = make_material("GreyMetal", (0.55, 0.56, 0.60), metallic=0.4)
mat_darkgrey = make_material("DarkGrey", (0.22, 0.23, 0.26), metallic=0.3)
mat_wafer = make_material("SiliconWafer", (0.15, 0.45, 0.85), metallic=0.8, roughness=0.15)
mat_filament = make_material("Filament_Glow", (1.0, 0.65, 0.10), emission=4.0)

# Gas, Electrons & Ion Materials
mat_boron_gas = make_material("Boron_Neutral_Gas", (0.35, 0.85, 0.90), alpha=0.85, emission=0.6)
mat_electron = make_material("Electron_Spark", (0.20, 0.55, 1.0), emission=8.0)
mat_ion = make_material("Boron_Ion_Plus", (1.0, 0.92, 0.20), emission=6.0)

# Markers
mat_mag_n = make_material("Magnet_North_Red", (0.90, 0.12, 0.12), emission=0.5)
mat_mag_s = make_material("Magnet_South_Blue", (0.12, 0.35, 0.95), emission=0.5)
mat_efield = make_material("EField_Cyan", (0.10, 0.90, 1.0), emission=3.5)
mat_label = make_material("Label_White", (1.0, 1.0, 1.0), emission=1.5)

# Helper: Make Front Half (Y < 0) Transparent
def apply_half_transparency(obj, solid_mat, glass_mat, add_solidify=True):
    if add_solidify:
        sol = obj.modifiers.new(name="WallThickness", type='SOLIDIFY')
        sol.thickness = 0.06
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier="WallThickness")
        
    obj.data.materials.clear()
    obj.data.materials.append(solid_mat) # Slot 0: Back solid half
    obj.data.materials.append(glass_mat) # Slot 1: Front transparent half
    
    # Assign faces with center Y < -0.01 to Transparent Slot 1
    for poly in obj.data.polygons:
        world_center = obj.matrix_world @ poly.center
        if world_center.y < -0.01:
            poly.material_index = 1
        else:
            poly.material_index = 0

def create_arrow(name, location, rotation_deg, length, radius, material):
    bpy.ops.mesh.primitive_cylinder_add(radius=radius, depth=length * 0.75, location=(0, 0, length * 0.375))
    shaft = bpy.context.active_object
    bpy.ops.mesh.primitive_cone_add(radius1=radius * 2.4, radius2=0, depth=length * 0.25, location=(0, 0, length * 0.875))
    tip = bpy.context.active_object
    bpy.ops.object.select_all(action='DESELECT')
    shaft.select_set(True)
    tip.select_set(True)
    bpy.context.view_layer.objects.active = shaft
    bpy.ops.object.join()
    arrow = bpy.context.active_object
    arrow.name = name
    arrow.location = location
    arrow.rotation_euler = tuple(math.radians(a) for a in rotation_deg)
    arrow.data.materials.append(material)
    return arrow

def create_label(name, text_str, location, size=0.28):
    bpy.ops.object.text_add(location=location)
    txt = bpy.context.active_object
    txt.name = name
    txt.data.body = text_str
    txt.data.size = size
    txt.data.extrude = 0.015
    txt.data.align_x = 'CENTER'
    txt.rotation_euler = (math.radians(90), 0, 0)
    txt.data.materials.append(mat_label)
    return txt

# ─── 1. ION SOURCE CHAMBER & BORON GAS INLET (Green) ───
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0))
ion_source = bpy.context.active_object
ion_source.name = "IonSource"
ion_source.scale = (1.6, 1.3, 2.0)
bpy.ops.object.transform_apply(scale=True)

bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.1))
cavity = bpy.context.active_object
cavity.scale = (1.2, 0.95, 1.65)
bpy.ops.object.transform_apply(scale=True)
mod = ion_source.modifiers.new(name="Hollow", type='BOOLEAN')
mod.operation = 'DIFFERENCE'
mod.object = cavity
bpy.context.view_layer.objects.active = ion_source
bpy.ops.object.modifier_apply(modifier="Hollow")
bpy.data.objects.remove(cavity, do_unlink=True)
apply_half_transparency(ion_source, mats_solid["Green"], mats_glass["Green"], add_solidify=False)

# Filament
bpy.ops.mesh.primitive_torus_add(location=(0, 0, -0.35), major_radius=0.18, minor_radius=0.035)
filament = bpy.context.active_object
filament.name = "Filament"
filament.data.materials.append(mat_filament)

# Boron Gas Inlet Pipe at bottom-left
bpy.ops.mesh.primitive_cylinder_add(radius=0.14, depth=1.6, location=(-1.4, 0, -0.65))
gas_inlet = bpy.context.active_object
gas_inlet.name = "BoronGasInlet"
gas_inlet.rotation_euler = (0, math.radians(90), 0)
apply_half_transparency(gas_inlet, mats_solid["Green"], mats_glass["Green"], add_solidify=True)

create_label("Label_Gas", "Doping Element Gas (B) Inlet", (-1.8, 0, -1.1), size=0.24)
create_label("Label_Ionize", "Electron Impact Ionisation", (-1.7, 0, 0.4), size=0.22)

# Green Exit Tube
bpy.ops.mesh.primitive_cylinder_add(radius=0.45, depth=1.25, location=(0, 0, 1.625))
green_sec = bpy.context.active_object
green_sec.name = "GreenSection"
apply_half_transparency(green_sec, mats_solid["Green"], mats_glass["Green"], add_solidify=True)

# ─── 2. ION SELECTOR & MAGNETS (Blue) ───
bpy.ops.curve.primitive_bezier_curve_add(location=(0, 0, 0))
blue_curve = bpy.context.active_object
blue_curve.name = "BlueArc"
s = blue_curve.data.splines[0]
s.bezier_points[0].co = (0, 0, 2.25)
s.bezier_points[0].handle_left_type = 'FREE'
s.bezier_points[0].handle_right_type = 'FREE'
s.bezier_points[0].handle_right = (0, 0, 4.32)
s.bezier_points[1].co = (3.75, 0, 6.0)
s.bezier_points[1].handle_left_type = 'FREE'
s.bezier_points[1].handle_right_type = 'FREE'
s.bezier_points[1].handle_left = (1.68, 0, 6.0)

blue_curve.data.bevel_depth = 0.45
blue_curve.data.bevel_resolution = 16
blue_curve.data.fill_mode = 'FULL'
bpy.ops.object.convert(target='MESH')
blue_mesh = bpy.context.active_object
apply_half_transparency(blue_mesh, mats_solid["Blue"], mats_glass["Blue"], add_solidify=True)

# Magnets (North & South)
for idx, angle_deg in enumerate([25, 45, 65]):
    rad = math.radians(angle_deg)
    ox, oz = 3.75 - 4.45 * math.cos(rad), 2.25 + 4.45 * math.sin(rad)
    bpy.ops.mesh.primitive_cube_add(size=1, location=(ox, 0.25, oz))
    mag_n = bpy.context.active_object
    mag_n.scale = (0.45, 0.7, 0.55)
    mag_n.rotation_euler = (0, rad, 0)
    mag_n.data.materials.append(mat_mag_n)
    
    ix, iz = 3.75 - 3.05 * math.cos(rad), 2.25 + 3.05 * math.sin(rad)
    bpy.ops.mesh.primitive_cube_add(size=1, location=(ix, 0.25, iz))
    mag_s = bpy.context.active_object
    mag_s.scale = (0.45, 0.7, 0.55)
    mag_s.rotation_euler = (0, rad, 0)
    mag_s.data.materials.append(mat_mag_s)

create_label("Label_MagnetN", "N (Magnet)", (0.4, 0.2, 5.8))
create_label("Label_MagnetS", "S (Magnet)", (2.2, 0.2, 3.8))

# ─── 3. ACCELERATING TUBE & E-FIELD (Orange) ───
bpy.ops.mesh.primitive_cylinder_add(radius=0.45, depth=4.25, location=(5.875, 0, 6))
orange_sec = bpy.context.active_object
orange_sec.name = "OrangeSection"
orange_sec.rotation_euler = (0, math.radians(90), 0)
apply_half_transparency(orange_sec, mats_solid["Orange"], mats_glass["Orange"], add_solidify=True)

for i in range(5):
    bpy.ops.mesh.primitive_torus_add(location=(4.3 + i*0.8, 0, 6), major_radius=0.35, minor_radius=0.045)
    coil = bpy.context.active_object
    coil.rotation_euler = (0, math.radians(90), 0)
    coil.data.materials.append(mat_grey)
    if i < 4:
        create_arrow(f"EField_{i}", (4.4 + i*0.8, 0.15, 6.22), (0, 90, 0), length=0.6, radius=0.025, material=mat_efield)

create_label("Label_EField", "Electric Field (E-Field)", (5.875, 0, 6.8))

# ─── 4. FOCAL SYSTEM + SCANNER (Purple) ───
bpy.ops.mesh.primitive_cylinder_add(radius=0.45, depth=2.0, location=(9.0, 0, 6))
purple_sec = bpy.context.active_object
purple_sec.name = "PurpleSection"
purple_sec.rotation_euler = (0, math.radians(90), 0)
apply_half_transparency(purple_sec, mats_solid["Purple"], mats_glass["Purple"], add_solidify=True)

bpy.ops.mesh.primitive_cube_add(size=1, location=(9.5, 0, 6))
scanner = bpy.context.active_object
scanner.scale = (0.7, 0.75, 0.75)
bpy.ops.object.transform_apply(scale=True)
scanner.data.materials.append(mat_grey)

# ─── 5. PROCESS CHAMBER & WAFER (Red) ───
bpy.ops.mesh.primitive_cylinder_add(radius=1.25, depth=1.6, location=(10.8, 0, 6))
chamber = bpy.context.active_object
chamber.name = "ProcessChamber"
chamber.rotation_euler = (0, math.radians(90), 0)

bpy.ops.mesh.primitive_cylinder_add(radius=1.02, depth=1.25, location=(10.8, 0, 6))
chamber_inner = bpy.context.active_object
chamber_inner.rotation_euler = (0, math.radians(90), 0)
mod = chamber.modifiers.new(name="HollowChamber", type='BOOLEAN')
mod.operation = 'DIFFERENCE'
mod.object = chamber_inner
bpy.context.view_layer.objects.active = chamber
bpy.ops.object.modifier_apply(modifier="HollowChamber")
bpy.data.objects.remove(chamber_inner, do_unlink=True)
apply_half_transparency(chamber, mats_solid["Red"], mats_glass["Red"], add_solidify=False)

