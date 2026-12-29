# بيت ستّي — طقم البيت الشامي بـ Blender (ستايل أفلام الأنيميشن: حواف مشطوفة وناعمة)
# تشغيل: blender -b -P blender_kit.py
# كل قطعة بتنحفظ FBX لحالها بـ Assets/BeitSitti/Meshes/Kit، الوحدة = متر، Y لفوق بـ Unity.
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT = r"C:\BeitSitti\Assets\BeitSitti\Meshes\Kit"
os.makedirs(OUT, exist_ok=True)

def reset():
    bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
    for c in (bpy.data.meshes, bpy.data.materials, bpy.data.curves):
        for b in list(c): c.remove(b)

def mat(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    return m

M = {}
def mats():
    M["Lime"] = mat("Kit_Limestone", (0.88, 0.82, 0.70))
    M["Basalt"] = mat("Kit_Basalt", (0.16, 0.15, 0.14))
    M["Ochre"] = mat("Kit_Ochre", (0.78, 0.60, 0.40))
    M["Terra"] = mat("Kit_Terracotta", (0.62, 0.27, 0.18))
    M["Wood"] = mat("Kit_Wood", (0.36, 0.21, 0.12))
    M["WoodDark"] = mat("Kit_WoodDark", (0.22, 0.13, 0.08))
    M["Iron"] = mat("Kit_Iron", (0.12, 0.11, 0.10))
    M["Brass"] = mat("Kit_Brass", (0.80, 0.58, 0.25))
    M["Marble"] = mat("Kit_Marble", (0.93, 0.90, 0.84))
    M["Tile"] = mat("Kit_FountainTile", (0.20, 0.47, 0.50))

def obj_from_bm(bm, name, material):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
    ob.data.materials.append(material)
    return ob

def bevel(ob, width=0.02, segs=3, angle=40):
    md = ob.modifiers.new("Bevel", "BEVEL"); md.width = width; md.segments = segs
    md.limit_method = "ANGLE"; md.angle_limit = math.radians(angle); md.harden_normals = True
    try:
        ob.data.use_auto_smooth = True
    except AttributeError:
        pass
    return md

def shade(ob):
    for p in ob.data.polygons: p.use_smooth = True
    try:
        ob.modifiers.new("Smooth", "SMOOTH_BY_ANGLE")
    except Exception:
        pass

def prism(name, pts2d, depth, material, z0=0.0):
    """بثق مضلع (X,Z) بعمق على محور Y — بيستخدم للصنج والواجهات"""
    bm = bmesh.new()
    vs0 = [bm.verts.new((x, z0, z)) for x, z in pts2d]
    vs1 = [bm.verts.new((x, z0 + depth, z)) for x, z in pts2d]
    bm.faces.new(vs0[::-1]); bm.faces.new(vs1)
    n = len(pts2d)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((vs0[i], vs0[j], vs1[j], vs1[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj_from_bm(bm, name, material)

def box(name, size, loc, material, bev=0.015):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    ob = bpy.context.active_object; ob.name = name; ob.scale = size
    bpy.ops.object.transform_apply(scale=True)
    ob.data.materials.append(material)
    if bev: bevel(ob, bev, 2)
    return ob

def export(name, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, mesh_smooth_type="FACE",
                             bake_space_transform=True, add_leaf_bones=False)
    print("EXPORTED", path, flush=True)

def uv_world(ob, size=1.0):
    """UV بالمتر الحقيقي (cube projection) مشان القوام تطلع بنفس الدقة بكل القطع"""
    bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.cube_project(cube_size=size, correct_aspect=False, clip_to_bounds=False, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")

def arc_pt(cx, cz, r, a):
    return (cx + r * math.cos(a), cz + r * math.sin(a))

# ───────────── ١. قوس الليوان: صنج أبلق (أبيض/بازلت) + أكتاف + إطار ─────────────
def iwan_arch():
    reset(); mats()
    half, spring, R, ring, D = 2.5, 3.6, 3.5, 0.55, 0.72
    cx = half - R                                    # مركز القوس اليميني (x سالب)
    apex_a = math.acos((0 - cx) / R)                 # زاوية القمة
    parts = []
    N = 8                                            # صنج بكل جهة
    for side in (1, -1):
        for i in range(N):
            a0 = apex_a * i / N; a1 = apex_a * (i + 1) / N
            if i == N - 1: a1 = apex_a * (N - 0.5) / N   # نترك مكان حجر المفتاح
            pts = []
            for k in range(5):
                a = a0 + (a1 - a0) * k / 4
                x, z = arc_pt(cx, spring, R, a); pts.append((x * side, z))
            for k in range(5):
                a = a1 - (a1 - a0) * k / 4
                x, z = arc_pt(cx, spring, R + ring, a); pts.append((x * side, z))
            if side < 0: pts = pts[::-1]
            col = M["Lime"] if i % 2 == 0 else M["Basalt"]
            ob = prism(f"Voussoir_{'R' if side > 0 else 'L'}_{i}", pts, D, col, -D / 2)
            bevel(ob, 0.018, 2); parts.append(ob)
    # حجر المفتاح (أكبر ولونو أصفر حجري)
    aK = apex_a * (N - 0.5) / N
    kin = [arc_pt(cx, spring, R, aK), (0, spring + math.sqrt(R * R - cx * cx))]
    xr, zr = arc_pt(cx, spring, R, aK); xo, zo = arc_pt(cx, spring, R + ring + 0.12, aK)
    apex = spring + math.sqrt(R * R - cx * cx)
    key = [(xr, zr), (0, apex), (-xr, zr), (-xo, zo + 0.05), (0, apex + ring + 0.2), (xo, zo + 0.05)]
    k = prism("Keystone", key, D + 0.06, M["Ochre"], -(D + 0.06) / 2); bevel(k, 0.02, 2); parts.append(k)
    # الأكتاف: مداميك متناوبة من الأرض لبداية القوس
    z = 0.0; i = 0; heights = [0.45, 0.25]
    while z < spring - 0.01:
        h = min(heights[i % 2], spring - z)
        for side in (1, -1):
            col = M["Lime"] if i % 2 == 0 else M["Basalt"]
            b = box(f"Jamb_{'R' if side > 0 else 'L'}_{i}", (ring, D, h - 0.008), (side * (half + ring / 2), 0, z + h / 2), col, 0.015)
            parts.append(b)
        z += h; i += 1
    # تاج الكتف (طنف صغير عند بداية القوس)
    for side in (1, -1):
        parts.append(box(f"Impost_{side}", (ring + 0.12, D + 0.08, 0.12), (side * (half + ring / 2), 0, spring - 0.06), M["Basalt"], 0.02))
    # إطار حجري رفيع حول القوس من برّا
    pts = []
    for k in range(25):
        a = apex_a * k / 24; x, zz = arc_pt(cx, spring, R + ring, a); pts.append((x, zz))
    for k in range(25):
        a = apex_a * (24 - k) / 24; x, zz = arc_pt(cx, spring, R + ring + 0.1, a); pts.append((x, zz))
    for side in (1, -1):
        p = [(x * side, zz) for x, zz in pts]
        if side < 0: p = p[::-1]
        o = prism(f"HoodMould_{side}", p, D + 0.1, M["Basalt"], -(D + 0.1) / 2); bevel(o, 0.01, 2); parts.append(o)
    # ورديتين قرميديتين بالكوشات (فوق جانبي القوس)
    for side in (1, -1):
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.42, depth=0.06, location=(side * 3.55, -D / 2 - 0.02, 6.4), rotation=(math.pi / 2, 0, 0))
        c = bpy.context.active_object; c.name = f"Spandrel_Rosette_{side}"; c.data.materials.append(M["Terra"]); bevel(c, 0.01, 2); parts.append(c)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.24, depth=0.08, location=(side * 3.55, -D / 2 - 0.03, 6.4), rotation=(math.pi / 2, 0, 0))
        c2 = bpy.context.active_object; c2.name = f"Spandrel_RosetteIn_{side}"; c2.data.materials.append(M["Lime"]); parts.append(c2)
    for o in parts: uv_world(o)
    export("Kit_IwanArch", parts)

# ───────────── ٢. مشربية: إطار + شبكة خشب مخروط (عصي وخرز) بطريقة "الميموني" ─────────────
def mashrabiya(W=1.0, H=1.5):
    reset(); mats()
    parts = []
    fr = 0.07; depth = 0.08
    parts += [box("Frame_T", (W, depth, fr), (0, 0, H / 2 - fr / 2), M["Wood"], 0.012),
              box("Frame_B", (W, depth, fr), (0, 0, -H / 2 + fr / 2), M["Wood"], 0.012),
              box("Frame_L", (fr, depth, H), (-W / 2 + fr / 2, 0, 0), M["Wood"], 0.012),
              box("Frame_R", (fr, depth, H), (W / 2 - fr / 2, 0, 0), M["Wood"], 0.012)]
    # خلية وحدة: خرزة بالنص + نص عصاية بكل اتجاه (أفقي وعمودي)
    pitch = 0.075
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.017)
    for rot in (Matrix.Rotation(math.pi / 2, 4, "Y"), Matrix.Identity(4)):
        r = bmesh.new()
        bmesh.ops.create_cone(r, cap_ends=True, segments=8, radius1=0.0065, radius2=0.0065, depth=pitch)
        bmesh.ops.transform(r, matrix=rot, verts=r.verts)
        tmp = bpy.data.meshes.new("tmp"); r.to_mesh(tmp); r.free(); bm.from_mesh(tmp); bpy.data.meshes.remove(tmp)
        # عقدة مخروطة صغيرة بنص العصاية (تفصيل الخراطة)
        for s in (-1, 1):
            k = bmesh.new()
            bmesh.ops.create_uvsphere(k, u_segments=8, v_segments=6, radius=0.0095)
            off = Vector((s * pitch / 2, 0, 0)) if rot != Matrix.Identity(4) else Vector((0, 0, s * pitch / 2))
            bmesh.ops.translate(k, vec=off, verts=k.verts)
            tmp = bpy.data.meshes.new("tmp"); k.to_mesh(tmp); k.free(); bm.from_mesh(tmp); bpy.data.meshes.remove(tmp)
    cell = obj_from_bm(bm, "Lattice", M["WoodDark"]); shade(cell)
    nx = int((W - 2 * fr) / pitch); nz = int((H - 2 * fr) / pitch)
    cell.location = (-(nx - 1) * pitch / 2, 0, -(nz - 1) * pitch / 2)
    a1 = cell.modifiers.new("ArrX", "ARRAY"); a1.count = nx; a1.use_relative_offset = False; a1.use_constant_offset = True; a1.constant_offset_displace = (pitch, 0, 0)
    a2 = cell.modifiers.new("ArrZ", "ARRAY"); a2.count = nz; a2.use_relative_offset = False; a2.use_constant_offset = True; a2.constant_offset_displace = (0, 0, pitch)
    bpy.context.view_layer.objects.active = cell
    for md in list(cell.modifiers): bpy.ops.object.modifier_apply(modifier=md.name)
    parts.append(cell)
    # عتبة وتاج صغير فوق المشربية
    parts.append(box("Sill", (W + 0.16, depth + 0.1, 0.06), (0, 0, -H / 2 - 0.03), M["Wood"], 0.015))
    parts.append(box("Cap", (W + 0.2, depth + 0.14, 0.08), (0, 0, H / 2 + 0.04), M["Wood"], 0.02))
    for o in parts: uv_world(o)
    export("Kit_Mashrabiya", parts)

# ───────────── ٣. باب البيت: خشب مسمّر بمسامير نحاس، أشرطة حديد، دقّاقة، وخوخة صغيرة ─────────────
def street_door(W=1.15, H=2.6, T=0.1):
    reset(); mats()
    parts = []
    n = 6; pw = W / n
    for i in range(n):
        parts.append(box(f"Plank_{i}", (pw - 0.006, T, H), (-W / 2 + pw * (i + 0.5), 0, H / 2), M["Wood"], 0.012))
    for z in (0.35, 1.3, 2.25):
        parts.append(box(f"Strap_{z}", (W - 0.04, 0.012, 0.07), (0, -T / 2 - 0.006, z), M["Iron"], 0.004))
    # مسامير نحاس مدوّرة (رؤوس قبّة) على الأشرطة وعلى الإطار
    bm = bmesh.new()
    def stud(x, z):
        s = bmesh.new(); bmesh.ops.create_uvsphere(s, u_segments=10, v_segments=6, radius=0.017)
        bmesh.ops.scale(s, vec=(1, 0.55, 1), verts=s.verts)
        bmesh.ops.translate(s, vec=(x, -T / 2 - 0.014, z), verts=s.verts)
        tmp = bpy.data.meshes.new("t"); s.to_mesh(tmp); s.free(); bm.from_mesh(tmp); bpy.data.meshes.remove(tmp)
    for z in (0.35, 1.3, 2.25):
        for k in range(9): stud(-W / 2 + 0.08 + k * (W - 0.16) / 8, z)
    for k in range(12):
        z = 0.12 + k * (H - 0.24) / 11
        stud(-W / 2 + 0.05, z); stud(W / 2 - 0.05, z)
    studs = obj_from_bm(bm, "Studs", M["Brass"]); shade(studs); parts.append(studs)
    # الخوخة (باب صغير جوّا الباب الكبير)
    parts.append(box("Wicket_Frame", (0.62, 0.02, 1.55), (0.12, -T / 2 - 0.01, 0.92), M["WoodDark"], 0.006))
    parts.append(box("Wicket_Panel", (0.54, 0.024, 1.47), (0.12, -T / 2 - 0.012, 0.92), M["Wood"], 0.008))
    # الدقّاقة: حلقة نحاس على قاعدة
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.05, depth=0.02, location=(0.3, -T / 2 - 0.03, 1.55), rotation=(math.pi / 2, 0, 0))
    base = bpy.context.active_object; base.name = "Knocker_Base"; base.data.materials.append(M["Brass"]); parts.append(base)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.07, minor_radius=0.012, location=(0.3, -T / 2 - 0.045, 1.49), rotation=(math.pi / 2, 0, 0))
    ring = bpy.context.active_object; ring.name = "Knocker_Ring"; ring.data.materials.append(M["Brass"]); shade(ring); parts.append(ring)
    for o in parts: uv_world(o)
    export("Kit_StreetDoor", parts)

def lathe(name, profile, material, segs=48):
    """دوران بروفايل (r, z) حوالين محور Z — للبحرة واللمبة"""
    bm = bmesh.new()
    rings = []
    for s in range(segs):
        a = 2 * math.pi * s / segs
        rings.append([bm.verts.new((r * math.cos(a), r * math.sin(a), z)) for r, z in profile])
    for s in range(segs):
        A = rings[s]; B = rings[(s + 1) % segs]
        for i in range(len(profile) - 1):
            bm.faces.new((A[i], B[i], B[i + 1], A[i + 1]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = obj_from_bm(bm, name, material); shade(ob)
    return ob

# ───────────── ٤. البحرة: ثمانية، جدران بلاط، حفّة رخام بطنف، ونافورة مخروطة بالنص ─────────────
def fountain():
    reset(); mats()
    parts = []
    ap = 1.5; H = 0.5
    rr = ap / math.cos(math.radians(22.5))
    def oct_ring(r_out, r_in, z0, z1, name, m, bev=0.02):
        bm = bmesh.new()
        def ring(r, z):
            return [bm.verts.new((r * math.cos(math.radians(22.5 + 45 * i)), r * math.sin(math.radians(22.5 + 45 * i)), z)) for i in range(8)]
        o0, o1, i0, i1 = ring(r_out, z0), ring(r_out, z1), ring(r_in, z0), ring(r_in, z1)
        for k in range(8):
            j = (k + 1) % 8
            bm.faces.new((o0[k], o0[j], o1[j], o1[k])); bm.faces.new((i0[j], i0[k], i1[k], i1[j]))
            bm.faces.new((o1[k], o1[j], i1[j], i1[k])); bm.faces.new((o0[j], o0[k], i0[k], i0[j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        ob = obj_from_bm(bm, name, m); bevel(ob, bev, 3, 30); return ob
    parts.append(oct_ring(rr, rr - 0.26, 0.0, H, "Basin_Walls", M["Tile"], 0.01))
    parts.append(oct_ring(rr + 0.09, rr - 0.33, H, H + 0.09, "Basin_Rim", M["Marble"], 0.035))
    parts.append(oct_ring(rr + 0.05, rr + 0.0, 0.0, 0.08, "Basin_Plinth", M["Basalt"], 0.01))
    # نافورة النص: قاعدة، ساق مخروطة، صحن، وزهرة صغيرة فوق
    prof = [(0.0, 0.0), (0.28, 0.0), (0.28, 0.08), (0.2, 0.12), (0.14, 0.18), (0.11, 0.35), (0.13, 0.42),
            (0.1, 0.5), (0.09, 0.7), (0.12, 0.78), (0.42, 0.86), (0.47, 0.9), (0.46, 0.94), (0.38, 0.92),
            (0.12, 0.9), (0.08, 0.95), (0.1, 1.02), (0.07, 1.08), (0.04, 1.16), (0.0, 1.18)]
    jet = lathe("Jet", prof, M["Marble"]); parts.append(jet)
    for o in parts: uv_world(o, 0.5)
    export("Kit_Fountain", parts)

# ───────────── ٥. السراج: لمبة زيت نحاس شامية (بطن، بزبوز، مقبض، غطا) ─────────────
def oil_lamp():
    reset(); mats()
    parts = []
    body = [(0.0, 0.0), (0.045, 0.0), (0.05, 0.01), (0.04, 0.02), (0.07, 0.035), (0.085, 0.06),
            (0.08, 0.085), (0.055, 0.1), (0.03, 0.11), (0.035, 0.125), (0.025, 0.14), (0.012, 0.16), (0.0, 0.165)]
    parts.append(lathe("Lamp_Body", body, M["Brass"]))
    # البزبوز: أنبوب مخروطي طالع لقدّام
    bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.028, radius2=0.012, depth=0.13, location=(0.115, 0, 0.085), rotation=(0, math.radians(70), 0))
    sp = bpy.context.active_object; sp.name = "Lamp_Spout"; sp.data.materials.append(M["Brass"]); shade(sp); parts.append(sp)
    # مقبض
    bpy.ops.mesh.primitive_torus_add(major_radius=0.04, minor_radius=0.007, location=(-0.095, 0, 0.08), rotation=(math.pi / 2, 0, 0))
    hd = bpy.context.active_object; hd.name = "Lamp_Handle"; hd.data.materials.append(M["Brass"]); shade(hd); parts.append(hd)
    for o in parts: uv_world(o, 0.2)
    export("Kit_OilLamp", parts)

import random

def tube(name, pts, radii, material, segs=10):
    """أنبوب ناعم على مسار نقاط (للجذع والفروع والسيقان)"""
    cu = bpy.data.curves.new(name, "CURVE"); cu.dimensions = "3D"
    cu.bevel_depth = 1.0; cu.bevel_resolution = 3; cu.use_fill_caps = True
    sp = cu.splines.new("POLY"); sp.points.add(len(pts) - 1)
    for p, (co, r) in zip(sp.points, zip(pts, radii)):
        p.co = (*co, 1); p.radius = r
    ob = bpy.data.objects.new(name, cu); bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.convert(target="MESH")
    ob = bpy.context.active_object; ob.data.materials.clear(); ob.data.materials.append(material); shade(ob)
    return ob

def add_leaf(bm, pos, normal, length, width, rnd, bend=0.25):
    """ورقة: معيّن ممطوط بعرق بالنص ومنحني شوي، باتجاه السطح"""
    n = Vector(normal).normalized()
    t = n.cross(Vector((0, 0, 1)))
    if t.length < 1e-3: t = Vector((1, 0, 0))
    t.normalize(); t.rotate(Matrix.Rotation(rnd.uniform(0, 2 * math.pi), 3, n))
    side = n.cross(t).normalized()
    p0 = Vector(pos); tip = p0 + t * length + n * (bend * length)
    mid = p0 + t * (length * 0.45) + n * (bend * 0.3 * length)
    v = [bm.verts.new(p0), bm.verts.new(mid + side * width / 2), bm.verts.new(tip),
         bm.verts.new(mid - side * width / 2), bm.verts.new(mid + n * 0.004)]
    bm.faces.new((v[0], v[1], v[4])); bm.faces.new((v[1], v[2], v[4]))
    bm.faces.new((v[2], v[3], v[4])); bm.faces.new((v[3], v[0], v[4]))

# ───────────── ٦. الليمونة: جذع وفروع، كتل ورق منفوخة (ستايل أفلام)، أوراق حقيقية، وليمونات ─────────────
def lemon_tree():
    reset(); mats()
    M["Bark"] = mat("Kit_Bark", (0.30, 0.22, 0.15)); M["Leaf"] = mat("Kit_LemonLeaf", (0.16, 0.38, 0.14))
    M["Canopy"] = mat("Kit_LemonCanopy", (0.20, 0.45, 0.17))
    M["Lemon"] = mat("Kit_Lemon", (1.0, 0.82, 0.15))
    rnd = random.Random(5); parts = []
    trunk_pts = [(0, 0, 0.0), (0.03, 0.02, 0.6), (-0.04, 0.05, 1.2), (0.02, 0.0, 1.75), (0.05, -0.03, 2.1)]
    parts.append(tube("Trunk", trunk_pts, [0.13, 0.11, 0.09, 0.075, 0.06], M["Bark"]))
    tips = []
    for i in range(6):
        a = i * math.pi / 3 + rnd.uniform(-0.3, 0.3)
        base = Vector((0.02, 0.0, 1.5 + rnd.uniform(0, 0.5)))
        mid = base + Vector((math.cos(a) * 0.45, math.sin(a) * 0.45, 0.45))
        tip = base + Vector((math.cos(a) * 0.85, math.sin(a) * 0.85, 0.95 + rnd.uniform(-0.15, 0.25)))
        parts.append(tube(f"Branch_{i}", [base, mid, tip], [0.05, 0.035, 0.015], M["Bark"]))
        tips.append(tip)
    # كتل الورق: كور منفوخة بضجيج (الشكل العام المدوّر)
    bm_all = bmesh.new()
    clumps = [(Vector((0, 0, 2.9)), 0.85)] + [(t + Vector((0, 0, 0.1)), rnd.uniform(0.5, 0.7)) for t in tips]
    for c, r in clumps:
        b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=3, radius=r)
        for v in b.verts:
            d = v.co.normalized(); n = 0.12 * math.sin(d.x * 7 + c.x * 3) * math.cos(d.y * 6) + 0.08 * math.sin(d.z * 9)
            v.co = v.co * (1 + n) + c
            v.co.z -= max(0, -(v.co.z - c.z)) * 0.25        # مسطّحة شوي من تحت
        tmp = bpy.data.meshes.new("t"); b.to_mesh(tmp); b.free(); bm_all.from_mesh(tmp); bpy.data.meshes.remove(tmp)
    canopy_bm = bm_all.copy()
    canopy_bm.normal_update()
    for v in canopy_bm.verts:       # الكتلة الداخلية أصغر شوي مشان الورق يغطّيها
        v.co -= v.normal * 0.06
    canopy = obj_from_bm(canopy_bm, "Canopy", M["Canopy"]); shade(canopy); parts.append(canopy)
    # أوراق حقيقية مزروعة على سطح الكتل (تفاصيل من قريب)
    bm_all.faces.ensure_lookup_table()
    leaves = bmesh.new()
    faces = list(bm_all.faces)
    for _ in range(5200):
        f = rnd.choice(faces)
        add_leaf(leaves, f.calc_center_median() + f.normal * rnd.uniform(-0.02, 0.05), f.normal, rnd.uniform(0.11, 0.15), rnd.uniform(0.05, 0.065), rnd)
    bm_all.free()
    lv = obj_from_bm(leaves, "Leaves", M["Leaf"]); parts.append(lv)
    # ليمونات
    lb = bmesh.new()
    for _ in range(26):
        c, r = rnd.choice(clumps)
        d = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.9, 0.4))).normalized()
        p = c + d * r * 1.02
        s = bmesh.new(); bmesh.ops.create_uvsphere(s, u_segments=14, v_segments=10, radius=0.05)
        bmesh.ops.scale(s, vec=(1, 1, 1.25), verts=s.verts); bmesh.ops.translate(s, vec=p, verts=s.verts)
        tmp = bpy.data.meshes.new("t"); s.to_mesh(tmp); s.free(); lb.from_mesh(tmp); bpy.data.meshes.remove(tmp)
    lm = obj_from_bm(lb, "Lemons", M["Lemon"]); shade(lm); parts.append(lm)
    for o in parts: uv_world(o, 0.5)
    export("Kit_LemonTree", parts)

# ───────────── ٧. دالية الياسمين: سيقان طالعة عالحيط، ورق صغير، وزهر أبيض خماسي ─────────────
def jasmine(W=5.4, H=3.3):
    reset(); mats()
    M["Stem"] = mat("Kit_JasmineStem", (0.28, 0.24, 0.14)); M["JLeaf"] = mat("Kit_JasmineLeaf", (0.18, 0.40, 0.16))
    M["Flower"] = mat("Kit_JasmineFlower", (0.98, 0.97, 0.93))
    rnd = random.Random(9); parts = []; points = []
    for s in range(7):
        x = -W / 2 + 0.3 + s * (W - 0.6) / 6 + rnd.uniform(-0.2, 0.2)
        pts = [Vector((x, 0.03, 0.0))]
        drift = rnd.uniform(-0.08, 0.08)
        for k in range(10):
            drift = drift * 0.6 + rnd.uniform(-0.1, 0.1)
            p = pts[-1] + Vector((drift, 0, H / 10 * rnd.uniform(0.8, 1.1)))
            p.x = max(-W / 2, min(W / 2, p.x)); p.y = 0.03 + rnd.uniform(0, 0.03)
            pts.append(p)
        for _ in range(2):                     # تنعيم Chaikin: ساق منحنية بدل الزيكزاك
            sm = [pts[0]]
            for a, b in zip(pts[:-1], pts[1:]):
                sm += [a.lerp(b, 0.25), a.lerp(b, 0.75)]
            sm.append(pts[-1]); pts = sm
        parts.append(tube(f"Stem_{s}", pts, [0.02 * (1 - i / (len(pts) + 2)) + 0.004 for i in range(len(pts))], M["Stem"], 6))
        points += pts
        # فروع جانبية صغيرة
        for _ in range(5):
            a = rnd.choice(pts[4:]); d = rnd.choice((-1, 1))
            br = [a, a + Vector((d * 0.18, 0.02, 0.12)), a + Vector((d * 0.34, 0.03, 0.18))]
            parts.append(tube(f"Twig_{s}_{len(parts)}", br, [0.008, 0.006, 0.003], M["Stem"], 5))
            points += br
    lf = bmesh.new(); fl = bmesh.new()
    for _ in range(3400):
        a = rnd.choice(points)
        base = a + Vector((rnd.uniform(-0.22, 0.22), 0, rnd.uniform(-0.12, 0.12)))
        base.y = 0.04 + rnd.uniform(0, 0.12)
        n = Vector((rnd.uniform(-0.6, 0.6), -1, rnd.uniform(-0.3, 0.6)))
        add_leaf(lf, base, n, rnd.uniform(0.07, 0.1), rnd.uniform(0.035, 0.045), rnd, 0.15)
    for _ in range(700):
        a = rnd.choice(points[len(points) // 4:])
        c = a + Vector((rnd.uniform(-0.25, 0.25), 0, rnd.uniform(-0.08, 0.18))); c.y = 0.15 + rnd.uniform(0, 0.06)
        ctr = fl.verts.new(c + Vector((0, -0.006, 0)))
        rot = rnd.uniform(0, 2 * math.pi)
        for k in range(5):
            a0 = rot + k * 2 * math.pi / 5
            p1 = c + Vector((math.cos(a0 - 0.32) * 0.016, 0, math.sin(a0 - 0.32) * 0.016))
            p2 = c + Vector((math.cos(a0) * 0.034, -0.004, math.sin(a0) * 0.034))
            p3 = c + Vector((math.cos(a0 + 0.32) * 0.016, 0, math.sin(a0 + 0.32) * 0.016))
            v1, v2, v3 = fl.verts.new(p1), fl.verts.new(p2), fl.verts.new(p3)
            fl.faces.new((ctr, v1, v2)); fl.faces.new((ctr, v2, v3))
    parts.append(obj_from_bm(lf, "Leaves", M["JLeaf"]))
    parts.append(obj_from_bm(fl, "Flowers", M["Flower"]))
    for o in parts: uv_world(o, 0.3)
    export("Kit_Jasmine", parts)

if __name__ == "__main__":
    import sys
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for fn in (iwan_arch, mashrabiya, street_door, fountain, oil_lamp, lemon_tree, jasmine):
        if not only or fn.__name__ in only:
            fn()
    print("KIT DONE", flush=True)
