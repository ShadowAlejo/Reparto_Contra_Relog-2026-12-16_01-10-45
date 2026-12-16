"""
Genera, riggea (Humanoid compatible con Unity Mecanim) y configura los 4 personajes
jugables de "Reparto a contrarreloj" en Blender siguiendo Personajes_Jugables.md:
  1. Luna  - La organizadora (turquesa + amarillo claro, libreta visible, lapiz y bolso cruzado)
  2. Mateo - El conductor entusiasta (naranja + azul oscuro, chaqueta deportiva, guantes y gafas)
  3. Sara  - La especialista en paquetes (violeta + gris claro, chaleco de trabajo, botas y faja)
  4. Bruno - El solucionador (verde lima + azul marino, mangas remangadas, gorra y cinturon)

Incluye:
- Base corporal compartida + variaciones legibles de silueta, ropa, accesorios y emblema.
- Limpieza total de materiales/mallas huerfanas (sin sufijos .001).
- Armature Humanoid de 17 huesos (Hips, Spine, Chest, Neck, Head, Left/Right Shoulder,
  UpperArm, LowerArm, Hand, UpperLeg, LowerLeg, Foot) con pesos limpios por pieza + suavizado
  en articulaciones de pierna/torso.
- Metadatos (custom properties) de accesibilidad, paleta, simbolo y frase de seleccion.
- Colecciones organizadas, iluminacion de estudio a 3 puntos y camara encuadrando al equipo.
- Exportacion FBX individual en origen (0,0,0) con ARMATURE + MESH lista para Unity.
"""
import os
import math
import bpy
from mathutils import Vector

PROJECT = r"C:\Users\Alejo\Videojuegos\Proyecto_U2"
EXPORT_DIR = os.path.join(PROJECT, "Assets", "Characters", "Models")
BLEND_PATH = os.path.join(PROJECT, "Art", "Blender", "Personajes_Jugables.blend")
EXPORT = globals().get("EXPORT", True)

# ------------------------------------------------------------------ limpieza total
if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)

for col in list(bpy.data.collections):
    bpy.data.collections.remove(col)

for block_collection in (
    bpy.data.meshes,
    bpy.data.armatures,
    bpy.data.materials,
    bpy.data.lights,
    bpy.data.cameras,
    bpy.data.actions,
):
    for block in list(block_collection):
        if block.users == 0:
            block_collection.remove(block)

_mat_cache = {}


def lin(c):
    c = c / 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_to_rgba(hexcol, alpha=1.0):
    h = hexcol.lstrip('#')
    r, g, b = [int(h[i:i + 2], 16) for i in (0, 2, 4)]
    return (lin(r), lin(g), lin(b), alpha)


def M(name, hexcol, rough=0.58, metallic=0.0):
    if name in _mat_cache:
        return _mat_cache[name]
    rgba = hex_to_rgba(hexcol)
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if bsdf is not None:
        bsdf.inputs['Base Color'].default_value = rgba
        bsdf.inputs['Roughness'].default_value = rough
        if 'Metallic' in bsdf.inputs:
            bsdf.inputs['Metallic'].default_value = metallic
    m.diffuse_color = rgba
    _mat_cache[name] = m
    return m


def ensure_collection(name, parent=None):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        if parent is None:
            bpy.context.scene.collection.children.link(col)
        else:
            parent.children.link(col)
    return col


def move_to_collection(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


# --------------------------------------------------------- primitivas etiquetadas por hueso
def _tag_part(o, mat, bone, smooth_leg=False):
    if mat is not None:
        o.data.materials.append(mat)
    o['_bone'] = bone
    if smooth_leg:
        o['_smooth_leg'] = True
    return o


def sphere(loc, r, mat, bone, scale=(1, 1, 1), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=18, ring_count=12, location=loc)
    o = bpy.context.active_object
    o.scale = scale
    o.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return _tag_part(o, mat, bone)


def box(loc, size, mat, bone, rot=(0, 0, 0), bevel=0.02):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        md = o.modifiers.new('bv', 'BEVEL')
        md.width = bevel
        md.segments = 2
        md.limit_method = 'ANGLE'
        bpy.ops.object.modifier_apply(modifier='bv')
    o.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    return _tag_part(o, mat, bone)


def cyl(loc, r, depth, mat, bone, rot=(0, 0, 0), verts=18):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=loc)
    o = bpy.context.active_object
    o.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return _tag_part(o, mat, bone)


def limb(p_bottom, p_top, r_bottom, r_top, mat, bone, subdiv_z=1):
    a, b = Vector(p_bottom), Vector(p_top)
    d = b - a
    bpy.ops.mesh.primitive_cone_add(
        radius1=r_bottom, radius2=r_top, depth=d.length,
        vertices=16, location=(a + b) / 2
    )
    o = bpy.context.active_object
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return _tag_part(o, mat, bone)


def strap(p1, p2, width, thick, mat, bone):
    a, b = Vector(p1), Vector(p2)
    d = b - a
    bpy.ops.mesh.primitive_cube_add(size=1, location=(a + b) / 2)
    o = bpy.context.active_object
    o.scale = (width, thick, d.length)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    return _tag_part(o, mat, bone)


# ------------------------------------------------------------ base corporal compartida
EYE = "#1B1B24"
EYE_SHINE = "#FFFFFF"
MOUTH = "#8A3B3B"
CARDBOARD = "#C68B4E"
TAPE = "#F5D793"


def add_emblem(n, emblem_hex, x, front_y, z):
    """Emblema compartido de la empresa: pin circular contrastante + paquete estilizado."""
    ring = M('Emblema_' + n, emblem_hex, 0.38)
    pkg = M('Emblema_Paquete', CARDBOARD, 0.55)
    tape = M('Emblema_Cinta', TAPE, 0.5)
    cyl((x, front_y - 0.006, z), 0.058, 0.014, ring, 'Chest', rot=(math.pi / 2, 0, 0))
    box((x, front_y - 0.014, z), (0.046, 0.012, 0.046), pkg, 'Chest', bevel=0.006)
    box((x, front_y - 0.020, z + 0.008), (0.014, 0.006, 0.028), tape, 'Chest', bevel=0.002)


def build_base(p):
    """Cuerpo comun: cabeza, torso (Chest/Spine), pelvis (Hips), brazos y piernas segmentados."""
    n = p['name']
    skin = M(n + '_Piel', p['skin'], 0.68)
    shirt = M(n + '_Camisa', p['shirt'], 0.58)
    sleeve = M(n + '_Manga', p['sleeve'], 0.58)
    fore = skin if p.get('forearm_skin') else M(n + '_Antebrazo', p.get('forearm', p['sleeve']), 0.58)
    hand = M(n + '_Guante', p['glove'], 0.48) if p.get('glove') else skin
    pants = M(n + '_Pantalon', p['pants'], 0.62)
    shoes = M(n + '_Calzado', p['shoes'], 0.48)
    sole = M(n + '_Suela', p.get('sole', '#1E2229'), 0.7)

    w, d = p.get('w', 0.40), p.get('d', 0.25)
    lr = p.get('leg_r', 0.095)
    ar = p.get('arm_r', 0.0)
    leg_x = p.get('leg_x', 0.105)

    # Torso dividido sutilmente en Spine (bajo) y Chest (alto) manteniendo la silueta limpia
    box((0, 0, 0.88), (w * 0.98, d * 0.98, 0.22), shirt, 'Spine', bevel=0.055)
    box((0, 0, 1.07), (w, d, 0.28), shirt, 'Chest', bevel=0.065)
    box((0, 0, 0.74), (w * 0.95, d * 0.92, 0.16), pants, 'Hips', bevel=0.05)

    # Cuello y cabeza estilizada
    cyl((0, 0, 1.235), 0.062, 0.10, skin, 'Neck')
    sphere((0, 0, 1.47), 0.27, skin, 'Head', scale=(1.0, 0.95, 1.02))

    # Rasgos faciales amigables y expresivos
    eye_mat = M('Ojo', EYE, 0.22)
    shine_mat = M('Ojo_Brillo', EYE_SHINE, 0.1)
    brow_mat = M(n + '_Ceja', p['hair'], 0.7)
    for sx in (-1, 1):
        side_name = 'Right' if sx < 0 else 'Left'
        sphere((sx * 0.265, 0.0, 1.47), 0.046, skin, 'Head')  # orejas
        sphere((sx * 0.092, -0.242, 1.485), 0.033, eye_mat, 'Head', scale=(1.0, 0.58, 1.12))
        sphere((sx * 0.082, -0.260, 1.498), 0.010, shine_mat, 'Head', scale=(1.0, 0.5, 1.0))
        box(
            (sx * 0.092, -0.248, 1.548), (0.072, 0.018, 0.017), brow_mat, 'Head',
            rot=(0, math.radians(sx * p.get('brow', 0)), 0), bevel=0.006
        )
    # Nariz redondeada pequeña + boca
    sphere((0, -0.262, 1.448), 0.024, skin, 'Head', scale=(1.05, 0.85, 0.85))
    box((0, -0.247, 1.398), (0.076, 0.020, 0.022), M('Boca', MOUTH, 0.5), 'Head', bevel=0.008)

    # Piernas articuladas (UpperLeg -> rodilla -> LowerLeg -> Foot)
    sh = p.get('shoe_h', 0.12)
    knee_z = 0.44
    hip_z = 0.75
    ankle_z = max(0.11, sh - 0.01)
    for sx in (-1, 1):
        side = 'Right' if sx < 0 else 'Left'
        u_bone = side + 'UpperLeg'
        l_bone = side + 'LowerLeg'
        f_bone = side + 'Foot'

        limb((sx * leg_x, 0, knee_z), (sx * leg_x, 0, hip_z), lr * 0.93, lr, pants, u_bone)
        sphere((sx * leg_x, 0, knee_z), lr * 0.92, pants, l_bone)
        limb((sx * leg_x, 0, ankle_z), (sx * leg_x, 0, knee_z), lr * 0.86, lr * 0.92, pants, l_bone)

        shoe_w = 0.152 + (lr - 0.095) * 1.1
        box((sx * leg_x, -0.042, sh / 2), (shoe_w, 0.282, sh), shoes, f_bone, bevel=0.038)
        box((sx * leg_x, -0.042, 0.014), (shoe_w + 0.008, 0.290, 0.028), sole, f_bone, bevel=0.01)

    # Brazos en T-Pose horizontal limpia (estandar exacto de Unity Mecanim Humanoid)
    joints = {}
    sh_z = 1.135
    for sx in (-1, 1):
        side = 'Right' if sx < 0 else 'Left'
        u_arm = side + 'UpperArm'
        l_arm = side + 'LowerArm'
        h_bone = side + 'Hand'

        S = (sx * (w / 2 + 0.040), 0.0, sh_z)
        E = (sx * (w / 2 + 0.255), 0.0, sh_z)
        W = (sx * (w / 2 + 0.455), 0.0, sh_z)
        H = (sx * (w / 2 + 0.515), 0.0, sh_z)

        sphere(S, 0.078 + ar, sleeve, u_arm)
        limb(E, S, 0.065 + ar, 0.076 + ar, sleeve, u_arm)
        sphere(E, 0.066 + ar, sleeve, l_arm)
        limb(W, E, 0.053 + ar, 0.063 + ar, fore, l_arm)
        sphere(H, 0.062 + ar, hand, h_bone)
        # Pulgar apuntando hacia adelante (-Y) en T-Pose con palmas abajo
        sphere((H[0] - sx * 0.015, H[1] - 0.052, H[2] - 0.005), 0.024 + ar * 0.4, hand, h_bone)

        joints[side] = dict(S=S, E=E, W=W, H=H)

    # Emblema de la empresa (si no lo coloca el personaje sobre una prenda exterior)
    if not p.get('custom_emblem'):
        fy = p.get('front_y', -d / 2)
        add_emblem(n, p['emblem'], p.get('emblem_x', 0.11), fy, p.get('emblem_z', 1.08))

    return dict(w=w, d=d, leg_x=leg_x, joints=joints)


# ----------------------------------------------------------- 4 personajes jugables
def build_luna():
    """1. Luna - La organizadora: turquesa y amarillo claro, bolso cruzado, libreta y lapiz."""
    p = dict(
        name='Luna', skin='#C98B5E', shirt='#1FB5AD', sleeve='#1FB5AD', pants='#EDE09E',
        shoes='#2F3E46', emblem='#E63946', hair='#3B2418', brow=-5
    )
    info = build_base(p)
    hair = M('Luna_Pelo', p['hair'], 0.78)
    jacket_trim = M('Luna_ChaquetaDetalle', '#158F89', 0.55)

    # Detalle de chaqueta ligera del uniforme (cuello y cierre central)
    cyl((0, 0, 1.215), 0.088, 0.045, jacket_trim, 'Chest')
    box((0, -0.128, 0.99), (0.026, 0.012, 0.40), jacket_trim, 'Chest', bevel=0.005)

    # Cabello con flequillo superior limpio (sin cubrir las cejas) y cola de caballo ordenada
    sphere((0, 0.048, 1.535), 0.285, hair, 'Head', scale=(1.0, 0.99, 0.96))
    box((-0.065, -0.228, 1.662), (0.22, 0.065, 0.058), hair, 'Head', rot=(math.radians(-10), math.radians(7), 0), bevel=0.022)
    sphere((0, 0.275, 1.595), 0.068, M('Luna_Liga', '#FFE680', 0.5), 'Head')
    limb((0, 0.435, 1.285), (0, 0.285, 1.595), 0.032, 0.076, hair, 'Head')
    sphere((0, 0.435, 1.285), 0.034, hair, 'Head')

    # Lapiz apoyado en la oreja derecha (visible desde frente y tres cuartos)
    pencil_x, pencil_z = -0.282, 1.548
    cyl((pencil_x, -0.055, pencil_z), 0.015, 0.16, M('Luna_Lapiz', '#FFB703', 0.45),
        'Head', rot=(math.radians(66), 0, math.radians(-12)))
    cyl((pencil_x + 0.012, 0.022, pencil_z + 0.032), 0.0155, 0.026, M('Luna_LapizGoma', '#F28482', 0.6),
        'Head', rot=(math.radians(66), 0, math.radians(-12)))

    # Bolso cruzado (correa delantera y trasera conectadas al bolso en cadera izquierda)
    dark = M('Luna_Correa', '#2C3E50', 0.6)
    strap((-0.165, -0.136, 1.19), (0.235, -0.115, 0.80), 0.052, 0.018, dark, 'Chest')
    strap((-0.165, 0.136, 1.19), (0.235, 0.115, 0.80), 0.052, 0.018, dark, 'Chest')
    box((-0.165, 0.0, 1.205), (0.055, 0.28, 0.022), dark, 'Chest', bevel=0.008)

    bag_mat = M('Luna_Bolso', '#FFE27A', 0.55)
    flap_mat = M('Luna_BolsoSolapa', '#F2C14E', 0.55)
    box((0.265, 0.0, 0.79), (0.105, 0.225, 0.195), bag_mat, 'Hips', bevel=0.022)
    box((0.270, 0.0, 0.868), (0.116, 0.232, 0.048), flap_mat, 'Hips', bevel=0.012)
    cyl((0.326, 0.0, 0.835), 0.016, 0.012, dark, 'Hips', rot=(0, math.pi / 2, 0))

    # Libreta visible sujeta directamente por la mano derecha (RightHand) en T-Pose
    rh = info['joints']['Right']['H']
    nb_center = (rh[0] - 0.055, rh[1] - 0.075, rh[2] - 0.02)
    nb_rot = (math.radians(12), math.radians(-8), math.radians(15))
    box(nb_center, (0.165, 0.026, 0.225), M('Luna_Libreta', '#FFF1A8', 0.55), 'RightHand', rot=nb_rot, bevel=0.008)
    box((nb_center[0] - 0.078, nb_center[1] + 0.006, nb_center[2]),
        (0.022, 0.034, 0.225), M('Luna_Espiral', '#343A40', 0.45), 'RightHand', rot=nb_rot, bevel=0.005)
    box((nb_center[0] + 0.008, nb_center[1] - 0.015, nb_center[2] + 0.03),
        (0.10, 0.006, 0.045), M('Luna_Nota', '#1FB5AD', 0.5), 'RightHand', rot=nb_rot, bevel=0.002)

    meta = dict(
        character_id='luna',
        display_name='Luna',
        role_title='La organizadora',
        tagline='Atenta y practica: mantiene la ruta y los pedidos bajo control.',
        primary_hex='#1FB5AD',
        secondary_hex='#EDE09E',
        player_symbol='clipboard',
        voice_tone='Calmado y directo',
    )
    return 'Luna', info, meta


def build_mateo():
    """2. Mateo - El conductor entusiasta: naranja y azul oscuro, chaqueta deportiva, guantes y gafas."""
    p = dict(
        name='Mateo', skin='#E8B48A', shirt='#FF7A1A', sleeve='#1B2A55', pants='#1B2A55',
        shoes='#F5F7FA', sole='#FF7A1A', glove='#222B3A', emblem='#FFF3DC', hair='#2A1A12',
        brow=7, w=0.41, d=0.25
    )
    info = build_base(p)
    navy = M('Mateo_Azul', '#1B2A55', 0.55)
    orange = M('Mateo_Cuello', '#FF7A1A', 0.55)
    stripe = M('Mateo_FranjaBlanca', '#FFF3DC', 0.5)
    hair = M('Mateo_Pelo', p['hair'], 0.78)

    # Cabello corto dinamico (despejando frente y cejas)
    sphere((0, 0.045, 1.532), 0.282, hair, 'Head', scale=(1.0, 0.99, 0.94))

    # Chaqueta deportiva: cuello alto, cierre frontal, pretina azul y franjas en hombros
    cyl((0, 0, 1.242), 0.096, 0.065, orange, 'Chest')
    box((0, -0.128, 1.02), (0.024, 0.012, 0.36), navy, 'Chest', bevel=0.004)
    box((0, 0, 0.82), (0.422, 0.264, 0.068), navy, 'Spine', bevel=0.024)
    for sx in (-1, 1):
        side = 'Right' if sx < 0 else 'Left'
        # Puño del guante de conduccion alineado al eje horizontal del brazo en T-Pose
        w_pos = info['joints'][side]['W']
        cyl((w_pos[0] - sx * 0.012, w_pos[1], w_pos[2]), 0.060, 0.036, orange,
            side + 'LowerArm', rot=(0, math.pi / 2, 0))

    # Gafas de sol deportivas apoyadas sobre la frente/cabeza (montura + lentes + patillas)
    frame_mat = M('Mateo_MonturaGafas', '#FF7A1A', 0.35)
    lens_mat = M('Mateo_Gafas', '#101522', 0.12, metallic=0.25)
    g_rot = (math.radians(-28), 0, 0)
    for sx in (-1, 1):
        box((sx * 0.088, -0.252, 1.625), (0.108, 0.024, 0.066), frame_mat, 'Head', rot=g_rot, bevel=0.014)
        box((sx * 0.088, -0.259, 1.623), (0.090, 0.016, 0.050), lens_mat, 'Head', rot=g_rot, bevel=0.010)
        # Patillas laterales hacia las orejas
        strap((sx * 0.142, -0.240, 1.625), (sx * 0.268, -0.02, 1.545), 0.018, 0.022, frame_mat, 'Head')
    box((0, -0.256, 1.630), (0.040, 0.018, 0.018), frame_mat, 'Head', rot=g_rot, bevel=0.005)

    meta = dict(
        character_id='mateo',
        display_name='Mateo',
        role_title='El conductor entusiasta',
        tagline='Optimista y veloz: siempre cree conocer un atajo mejor.',
        primary_hex='#FF7A1A',
        secondary_hex='#1B2A55',
        player_symbol='steering_wheel',
        voice_tone='Animado y confiado',
    )
    return 'Mateo', info, meta


def build_sara():
    """3. Sara - La especialista en paquetes: violeta y gris claro, chaleco, botas y faja + emblema visible."""
    w, d = 0.47, 0.28
    vest_front_y = -(d + 0.04) / 2 - 0.016  # delante del panel frontal del chaleco
    p = dict(
        name='Sara', skin='#8D5A3B', shirt='#7E57C2', sleeve='#7E57C2', pants='#523C8F',
        shoes='#4A505C', sole='#23272E', emblem='#FFD23F', hair='#231815', brow=-3,
        w=w, d=d, leg_r=0.108, leg_x=0.118, arm_r=0.012, shoe_h=0.21,
        custom_emblem=True
    )
    info = build_base(p)
    hair = M('Sara_Pelo', p['hair'], 0.78)
    scrunchie = M('Sara_Liga', '#9575CD', 0.55)

    # Cabello recogido en moño alto firme con liga violeta (despejando frente y cejas)
    sphere((0, 0.048, 1.535), 0.286, hair, 'Head', scale=(1.0, 0.99, 0.96))
    cyl((0, 0.065, 1.775), 0.072, 0.032, scrunchie, 'Head')
    sphere((0, 0.070, 1.840), 0.096, hair, 'Head')

    # Chaleco de trabajo reforzado gris claro (paneles delanteros, espalda y hombreras)
    gray = M('Sara_Chaleco', '#D4D8DE', 0.55)
    trim = M('Sara_ChalecoBorde', '#AEB5BF', 0.55)
    for sx in (-1, 1):
        box((sx * 0.135, -(d + 0.036) / 2, 1.02), (0.195, 0.038, 0.36), gray, 'Chest', bevel=0.014)
        box((sx * 0.135, -(d + 0.036) / 2 - 0.016, 0.93), (0.13, 0.016, 0.09), trim, 'Chest', bevel=0.006)
        box((sx * 0.195, 0, 1.195), (0.10, d + 0.04, 0.042), gray, 'Chest', bevel=0.012)
    box((0, (d + 0.036) / 2, 1.02), (w + 0.042, 0.038, 0.36), gray, 'Chest', bevel=0.014)

    # Emblema de la empresa claramente visible sobre el pecho izquierdo del chaleco de Sara
    add_emblem('Sara', p['emblem'], 0.135, vest_front_y, 1.09)

    # Faja lumbar de carga con correas y hebilla frontal
    faja = M('Sara_Faja', '#373C47', 0.58)
    faja_acc = M('Sara_FajaDetalle', '#7E57C2', 0.55)
    box((0, 0, 0.805), (w + 0.068, d + 0.068, 0.135), faja, 'Spine', bevel=0.036)
    box((0, 0, 0.805), (w + 0.074, d + 0.074, 0.038), faja_acc, 'Spine', bevel=0.012)
    box((0, -(d + 0.074) / 2 - 0.008, 0.805), (0.086, 0.020, 0.084),
        M('Sara_Hebilla', '#B8C0CC', 0.28, metallic=0.4), 'Spine', bevel=0.010)

    # Puños reforzados de botas resistentes (sin interseccion z-fighting)
    cuff_mat = M('Sara_PunoBota', '#C9CFD6', 0.58)
    for sx in (-1, 1):
        side = 'Right' if sx < 0 else 'Left'
        cyl((sx * 0.118, -0.015, 0.222), 0.104, 0.052, cuff_mat, side + 'Foot')

    meta = dict(
        character_id='sara',
        display_name='Sara',
        role_title='La especialista en paquetes',
        tagline='Paciente, fuerte y cuidadosa: cada pedido llega entero.',
        primary_hex='#7E57C2',
        secondary_hex='#D4D8DE',
        player_symbol='shield_box',
        voice_tone='Amable y firme',
    )
    return 'Sara', info, meta


def build_bruno():
    """4. Bruno - El solucionador: verde lima y azul marino, mangas remangadas, gorra y cinturon."""
    p = dict(
        name='Bruno', skin='#F1C9A0', shirt='#9FD826', sleeve='#9FD826', pants='#1E2A52',
        shoes='#363945', emblem='#FFFFFF', hair='#5A3A22', forearm_skin=True, brow=-6
    )
    info = build_base(p)
    navy = M('Bruno_Gorra', '#1E2A52', 0.58)
    hair = M('Bruno_Pelo', p['hair'], 0.78)

    # Gorra sencilla de repartidor: copa ajustada arriba + visera limpia sobre las cejas
    sphere((0, 0.022, 1.580), 0.280, navy, 'Head', scale=(1.01, 1.02, 0.76))
    cyl((0, 0.018, 1.568), 0.275, 0.042, navy, 'Head', rot=(math.radians(-4), 0, 0))
    box((0, -0.322, 1.584), (0.285, 0.205, 0.032), navy, 'Head', rot=(math.radians(7), 0, 0), bevel=0.012)
    sphere((0, 0.022, 1.795), 0.028, M('Bruno_Boton', '#9FD826', 0.5), 'Head')
    # Mechones de pelo asomando atras bajo la gorra
    sphere((0, 0.228, 1.455), 0.095, hair, 'Head', scale=(1.35, 0.75, 0.75))

    # Cuello tipo polo abierto
    cyl((0, 0, 1.215), 0.086, 0.042, M('Bruno_Cuello', '#82B51B', 0.58), 'Chest')

    # Mangas remangadas a la altura del codo (alineadas al eje horizontal del brazo en T-Pose)
    roll = M('Bruno_Remango', '#7FB019', 0.58)
    for sx in (-1, 1):
        side = 'Right' if sx < 0 else 'Left'
        e_pos = info['joints'][side]['E']
        cyl((e_pos[0] - sx * 0.022, e_pos[1], e_pos[2]), 0.079, 0.058, roll,
            side + 'UpperArm', rot=(0, math.pi / 2, 0))

    # Cinturon de herramientas decorativo (compacto y legible, sin piezas sueltas interactivas)
    belt = M('Bruno_Cinturon', '#4A3828', 0.62)
    pouch = M('Bruno_Bolsa', '#7D5E3C', 0.62)
    buckle = M('Bruno_Hebilla', '#D9B44A', 0.32, metallic=0.35)
    box((0, 0, 0.775), (0.438, 0.288, 0.068), belt, 'Hips', bevel=0.022)
    box((0, -0.148, 0.775), (0.065, 0.018, 0.068), buckle, 'Hips', bevel=0.008)
    box((0.205, -0.075, 0.715), (0.085, 0.115, 0.125), pouch, 'Hips', bevel=0.02)
    box((-0.205, -0.075, 0.715), (0.085, 0.115, 0.125), pouch, 'Hips', bevel=0.02)
    box((0.0, 0.148, 0.725), (0.145, 0.072, 0.118), pouch, 'Hips', bevel=0.02)

    meta = dict(
        character_id='bruno',
        display_name='Bruno',
        role_title='El solucionador',
        tagline='Ingenioso y tranquilo: improvisa soluciones con buen humor.',
        primary_hex='#9FD826',
        secondary_hex='#1E2A52',
        player_symbol='wrench_cap',
        voice_tone='Relajado y ocurrente',
    )
    return 'Bruno', info, meta


# ----------------------------------------- ensamblado + Armature Humanoid (Unity Mecanim)
HUMANOID_BONES = [
    'Hips', 'Spine', 'Chest', 'Neck', 'Head',
    'LeftShoulder', 'LeftUpperArm', 'LeftLowerArm', 'LeftHand',
    'RightShoulder', 'RightUpperArm', 'RightLowerArm', 'RightHand',
    'LeftUpperLeg', 'LeftLowerLeg', 'LeftFoot',
    'RightUpperLeg', 'RightLowerLeg', 'RightFoot',
]


def create_humanoid_armature(name, info):
    """Crea un Armature Humanoid limpio de 19 huesos compatible con Unity Avatar."""
    arm_data = bpy.data.armatures.new(name + '_ArmatureData')
    arm_obj = bpy.data.objects.new(name + '_Rig', arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')

    eb = arm_data.edit_bones

    def add_bone(bname, head, tail, parent=None, connect=False):
        b = eb.new(bname)
        b.head = Vector(head)
        b.tail = Vector(tail)
        if parent is not None:
            b.parent = parent
            b.use_connect = connect
        return b

    hips = add_bone('Hips', (0, 0, 0.72), (0, 0, 0.82))
    spine = add_bone('Spine', (0, 0, 0.82), (0, 0, 0.97), hips, connect=True)
    chest = add_bone('Chest', (0, 0, 0.97), (0, 0, 1.19), spine, connect=True)
    neck = add_bone('Neck', (0, 0, 1.19), (0, 0, 1.29), chest, connect=True)
    add_bone('Head', (0, 0, 1.29), (0, 0, 1.72), neck, connect=True)

    leg_x = info['leg_x']
    for side, sx in (('Left', 1), ('Right', -1)):
        j = info['joints'][side]
        sh_in = (sx * 0.075, 0.0, j['S'][2])
        shoulder = add_bone(side + 'Shoulder', sh_in, j['S'], chest, connect=False)
        u_arm = add_bone(side + 'UpperArm', j['S'], j['E'], shoulder, connect=True)
        l_arm = add_bone(side + 'LowerArm', j['E'], j['W'], u_arm, connect=True)
        h_tail = (j['H'][0] + sx * 0.075, j['H'][1], j['H'][2])
        add_bone(side + 'Hand', j['W'], h_tail, l_arm, connect=True)

        u_leg = add_bone(side + 'UpperLeg', (sx * leg_x, 0, 0.74), (sx * leg_x, 0, 0.44), hips, connect=False)
        l_leg = add_bone(side + 'LowerLeg', (sx * leg_x, 0, 0.44), (sx * leg_x, 0, 0.11), u_leg, connect=True)
        add_bone(side + 'Foot', (sx * leg_x, 0, 0.11), (sx * leg_x, -0.17, 0.03), l_leg, connect=True)

    bpy.ops.object.mode_set(mode='OBJECT')
    arm_data.display_type = 'OCTAHEDRAL'
    return arm_obj


def finalize_character(name, info, meta, x_pos, parent_col):
    """Asigna vertex groups por pieza, une el mesh, emparenta al Armature y aplica metadatos."""
    parts = [
        o for o in bpy.context.scene.objects
        if o.type == 'MESH' and o.get('_done') is None
    ]

    # Crear vertex groups exactos en cada pieza antes de unirlas
    for o in parts:
        bname = o.get('_bone', 'Chest')
        vg = o.vertex_groups.new(name=bname)
        vg.add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
        if '_bone' in o:
            del o['_bone']

    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()

    mesh_obj = bpy.context.active_object
    mesh_obj.name = name
    mesh_obj.data.name = name + '_Mesh'

    # Garantizar que existan todos los grupos Humanoid en el mesh unido
    for bname in HUMANOID_BONES:
        if bname not in mesh_obj.vertex_groups:
            mesh_obj.vertex_groups.new(name=bname)

    # Fusionar slots de material duplicados manteniendo nombres limpios
    mats = list(mesh_obj.data.materials)
    first = {}
    remap = {}
    for i, mt in enumerate(mats):
        first.setdefault(mt.name, i)
        remap[i] = first[mt.name]
    for poly in mesh_obj.data.polygons:
        poly.material_index = remap.get(poly.material_index, poly.material_index)
    bpy.ops.object.material_slot_remove_unused()

    # Origen exacto en (0, 0, 0) a nivel del suelo
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')

    # Ajustar Z minimo exactamente a 0.0 si hubiera decimas de milimetro de diferencia
    min_z = min(v.co.z for v in mesh_obj.data.vertices)
    if abs(min_z) > 1e-5:
        for v in mesh_obj.data.vertices:
            v.co.z -= min_z

    # Recalcular normales hacia afuera y suavizado por angulo
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')

    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(38))
    except Exception:
        bpy.ops.object.shade_smooth()

    # Crear Armature Humanoid y vincular mesh -> rig
    arm_obj = create_humanoid_armature(name, info)
    mesh_obj.parent = arm_obj
    mod = mesh_obj.modifiers.new(name='Armature', type='ARMATURE')
    mod.object = arm_obj

    # Metadatos del documento Personajes_Jugables.md en Rig y Mesh
    for target in (arm_obj, mesh_obj):
        for k, v in meta.items():
            target[k] = v

    mesh_obj['_done'] = True
    arm_obj.location = (x_pos, 0.0, 0.0)

    char_col = ensure_collection(name, parent_col)
    move_to_collection(arm_obj, char_col)
    move_to_collection(mesh_obj, char_col)
    mesh_obj.select_set(False)
    arm_obj.select_set(False)
    return arm_obj, mesh_obj


# --------------------------------------------------- iluminacion y camara de presentacion
def setup_studio_scene(studio_col):
    # Luz principal calida (Key Light)
    key_data = bpy.data.lights.new(name='Key_Light', type='AREA')
    key_data.energy = 320.0
    key_data.size = 4.5
    key_data.color = (1.0, 0.97, 0.92)
    key_obj = bpy.data.objects.new('Key_Light', key_data)
    key_obj.location = (2.8, -5.2, 4.6)
    key_obj.rotation_euler = (math.radians(52), 0, math.radians(26))
    bpy.context.scene.collection.objects.link(key_obj)
    move_to_collection(key_obj, studio_col)

    # Luz de relleno suave (Fill Light)
    fill_data = bpy.data.lights.new(name='Fill_Light', type='AREA')
    fill_data.energy = 150.0
    fill_data.size = 5.0
    fill_data.color = (0.88, 0.94, 1.0)
    fill_obj = bpy.data.objects.new('Fill_Light', fill_data)
    fill_obj.location = (-3.6, -4.4, 3.0)
    fill_obj.rotation_euler = (math.radians(62), 0, math.radians(-36))
    bpy.context.scene.collection.objects.link(fill_obj)
    move_to_collection(fill_obj, studio_col)

    # Contraluz para recortar siluetas (Rim Light)
    rim_data = bpy.data.lights.new(name='Rim_Light', type='AREA')
    rim_data.energy = 220.0
    rim_data.size = 4.0
    rim_data.color = (1.0, 0.98, 0.95)
    rim_obj = bpy.data.objects.new('Rim_Light', rim_data)
    rim_obj.location = (0.0, 3.8, 3.8)
    rim_obj.rotation_euler = (math.radians(-48), 0, 0)
    bpy.context.scene.collection.objects.link(rim_obj)
    move_to_collection(rim_obj, studio_col)

    # Camara frontal encuadrando completos a los 4 repartidores (16:9)
    cam_data = bpy.data.cameras.new(name='Camera')
    cam_data.lens = 50.0
    cam_obj = bpy.data.objects.new('Camera', cam_data)
    cam_obj.location = (0.0, -9.2, 1.12)
    cam_obj.rotation_euler = (math.radians(88.5), 0.0, 0.0)
    bpy.context.scene.collection.objects.link(cam_obj)
    move_to_collection(cam_obj, studio_col)
    bpy.context.scene.camera = cam_obj

    # Fondo neutro claro/medio en World para buena lectura en render
    world = bpy.context.scene.world
    if world is None:
        world = bpy.data.worlds.new('World')
        bpy.context.scene.world = world
    world.use_nodes = True
    bg = next((n for n in world.node_tree.nodes if n.type == 'BACKGROUND'), None)
    if bg is not None:
        bg.inputs[0].default_value = (0.14, 0.16, 0.20, 1.0)
        bg.inputs[1].default_value = 0.9


# --------------------------------------------------------------- ejecucion principal
chars_root_col = ensure_collection('Personajes_Jugables')
studio_col = ensure_collection('Escenario_Presentacion')

builders = [
    (build_luna, -2.4),
    (build_mateo, -0.8),
    (build_sara, 0.8),
    (build_bruno, 2.4),
]

created = []
for fn, x in builders:
    for o in bpy.context.scene.objects:
        o.select_set(False)
    nm, info, meta = fn()
    rig_obj, mesh_obj = finalize_character(nm, info, meta, x, chars_root_col)
    created.append((rig_obj, mesh_obj))

for _, mesh_obj in created:
    if '_done' in mesh_obj:
        del mesh_obj['_done']

setup_studio_scene(studio_col)

# Limpiar cualquier bloque sin usuarios remanente
for block_collection in (bpy.data.meshes, bpy.data.materials, bpy.data.armatures):
    for block in list(block_collection):
        if block.users == 0:
            block_collection.remove(block)

print("=== RESUMEN PERSONAJES JUGABLES ===")
for rig_obj, mesh_obj in created:
    dims = mesh_obj.dimensions
    print(
        f"{mesh_obj.name} | rig={rig_obj.name} ({len(rig_obj.data.bones)} huesos) | "
        f"caras={len(mesh_obj.data.polygons)} | mats={len(mesh_obj.data.materials)} | "
        f"alto={dims.z:.2f}m ancho={dims.x:.2f}m prof={dims.y:.2f}m | "
        f"simbolo={mesh_obj['player_symbol']}"
    )

# ---------------------------------------------------------- exportacion FBX + guardado
if EXPORT:
    os.makedirs(EXPORT_DIR, exist_ok=True)
    for rig_obj, mesh_obj in created:
        old_loc = rig_obj.location.copy()
        rig_obj.location = (0.0, 0.0, 0.0)
        for o in bpy.context.scene.objects:
            o.select_set(False)
        rig_obj.select_set(True)
        mesh_obj.select_set(True)
        bpy.context.view_layer.objects.active = rig_obj

        fbx_path = os.path.join(EXPORT_DIR, f"{mesh_obj.name}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=True,
            apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_ALL',
            axis_forward='-Z',
            axis_up='Y',
            object_types={'ARMATURE', 'MESH'},
            use_mesh_modifiers=True,
            mesh_smooth_type='FACE',
            add_leaf_bones=False,
            primary_bone_axis='Y',
            secondary_bone_axis='X',
            use_armature_deform_only=False,
            bake_anim=False,
            use_custom_props=True,
            path_mode='COPY',
            embed_textures=False,
        )
        rig_obj.location = old_loc
        print("FBX exportado:", fbx_path)

    for o in bpy.context.scene.objects:
        o.select_set(False)
    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("Escena guardada:", BLEND_PATH)
