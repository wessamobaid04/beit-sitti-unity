# -*- coding: utf-8 -*-
# السراج البطل: لمبة زيت نحاس دمشقية محفورة (Hero prop لأقرب لقطة باللعبة)
# جسم مخروط بدقة عالية (128 قطعة) + UV حقيقي للحفر، بزبوز منحني، غطا مع رمّانة، مقبض حلزوني، فتيل قطن
import bpy, bmesh, math, os
from mathutils import Vector
OUT = r"C:\BeitSitti\Assets\BeitSitti\Meshes\Kit"
bpy.ops.wm.read_factory_settings(use_empty=True)
SC = bpy.context.scene

def mat(n, c):
    m = bpy.data.materials.new(n); m.diffuse_color = (*c, 1); return m
M_BRASS = mat("Hero_Brass", (0.8, 0.58, 0.26)); M_WICK = mat("Hero_Wick", (0.9, 0.86, 0.78))

def obj(name, bm, m):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    me.materials.append(m)
    o = bpy.data.objects.new(name, me); SC.collection.objects.link(o); return o

def catmull(pts, per=6):
    out = []
    for i in range(len(pts) - 1):
        p0 = pts[max(i - 1, 0)]; p1 = pts[i]; p2 = pts[i + 1]; p3 = pts[min(i + 2, len(pts) - 1)]
        for k in range(per):
            t = k / per; t2 = t * t; t3 = t2 * t
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in range(2)))
    out.append(pts[-1]); return out

# (r, z) بالمتر
PROFILE = [(0.0, 0.0), (0.052, 0.0), (0.057, 0.005), (0.054, 0.011), (0.034, 0.02), (0.027, 0.033),
           (0.032, 0.041), (0.06, 0.054), (0.093, 0.075), (0.112, 0.1), (0.114, 0.112), (0.105, 0.133),
           (0.082, 0.152), (0.052, 0.165), (0.044, 0.172), (0.052, 0.177), (0.05, 0.186), (0.036, 0.197),
           (0.016, 0.21), (0.0085, 0.226), (0.015, 0.236), (0.011, 0.248), (0.0, 0.253)]

def lathe(name, prof, seg, m):
    prof = catmull(prof, 6)
    L = [0.0]
    for i in range(1, len(prof)):
        L.append(L[-1] + math.hypot(prof[i][0] - prof[i - 1][0], prof[i][1] - prof[i - 1][1]))
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    rings = []
    for (r, z) in prof:
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * a / seg), r * math.sin(2 * math.pi * a / seg), z)) for a in range(seg)])
    for i in range(len(prof) - 1):
        for a in range(seg):
            a2 = (a + 1) % seg
            f = bm.faces.new((rings[i][a], rings[i][a2], rings[i + 1][a2], rings[i + 1][a]))
            v0, v1 = L[i] / L[-1], L[i + 1] / L[-1]
            for lp, uv in zip(f.loops, [(a / seg, v0), ((a + 1) / seg, v0), ((a + 1) / seg, v1), (a / seg, v1)]):
                lp[uvl].uv = uv
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj(name, bm, m)

def tube(name, pts, radii, seg, m, vband=(0.02, 0.1), flare_end=False):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap"); rings = []
    for i, p in enumerate(pts):
        t = (Vector(pts[min(i + 1, len(pts) - 1)]) - Vector(pts[max(i - 1, 0)])).normalized()
        a = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
        n = t.cross(a).normalized(); b = t.cross(n)
        rings.append([bm.verts.new(Vector(p) + radii[i] * (math.cos(2 * math.pi * k / seg) * n + math.sin(2 * math.pi * k / seg) * b)) for k in range(seg)])
    for i in range(len(rings) - 1):
        for k in range(seg):
            f = bm.faces.new((rings[i][k], rings[i][(k + 1) % seg], rings[i + 1][(k + 1) % seg], rings[i + 1][k]))
            v0 = vband[0] + (vband[1] - vband[0]) * i / (len(rings) - 1); v1 = vband[0] + (vband[1] - vband[0]) * (i + 1) / (len(rings) - 1)
            for lp, uv in zip(f.loops, [(k / seg, v0), ((k + 1) / seg, v0), ((k + 1) / seg, v1), (k / seg, v1)]):
                lp[uvl].uv = uv
    if flare_end:   # فتحة البزبوز: حافة ملفوفة لجوّا
        inner = [bm.verts.new(Vector(pts[-1]) + (rings[-1][k].co - Vector(pts[-1])) * 0.62) for k in range(seg)]
        for k in range(seg):
            bm.faces.new((rings[-1][k], rings[-1][(k + 1) % seg], inner[(k + 1) % seg], inner[k]))
    else:
        c = bm.verts.new(Vector(pts[-1]))
        for k in range(seg): bm.faces.new((rings[-1][k], rings[-1][(k + 1) % seg], c))
    c0 = bm.verts.new(Vector(pts[0]))
    for k in range(seg): bm.faces.new((rings[0][(k + 1) % seg], rings[0][k], c0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj(name, bm, m)

def curve_pts(ctrl, per=10):
    out = []
    for i in range(len(ctrl) - 1):
        p0 = Vector(ctrl[max(i - 1, 0)]); p1 = Vector(ctrl[i]); p2 = Vector(ctrl[i + 1]); p3 = Vector(ctrl[min(i + 2, len(ctrl) - 1)])
        for k in range(per):
            t = k / per; t2 = t * t; t3 = t2 * t
            out.append(tuple(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)))
    out.append(tuple(ctrl[-1])); return out

body = lathe("Lamp_Body", PROFILE, 128, M_BRASS)

# البزبوز: طالع من البطن لقدّام (+X) وبيرتفع، رفيع لحد الفتيل
sp_ctrl = [(0.085, 0, 0.105), (0.13, 0, 0.112), (0.18, 0, 0.125), (0.225, 0, 0.142), (0.252, 0, 0.152)]
sp = curve_pts(sp_ctrl, 10)
sr = [0.034 * (1 - i / len(sp)) ** 0.9 + 0.0105 for i in range(len(sp))]
spout = tube("Lamp_Spout", sp, sr, 40, M_BRASS, (0.02, 0.1), flare_end=True)

# المقبض: قوس من ضهر البطن لفوق، وبينتهي بلفّة (scroll) صغيرة
h_ctrl = [(-0.105, 0, 0.098), (-0.15, 0, 0.115), (-0.165, 0, 0.152), (-0.15, 0, 0.183), (-0.11, 0, 0.19),
          (-0.075, 0, 0.18), (-0.07, 0, 0.165), (-0.082, 0, 0.158), (-0.092, 0, 0.166)]
hp = curve_pts(h_ctrl, 10)
hr = [0.0062 - 0.0022 * (i / len(hp)) ** 2 for i in range(len(hp))]
handle = tube("Lamp_Handle", hp, hr, 18, M_BRASS, (0.02, 0.1))

# الفتيل: قطن مفتول طالع من فتحة البزبوز، راسو محروق شوي
tip = Vector(sp_ctrl[-1]); d = (Vector(sp_ctrl[-1]) - Vector(sp_ctrl[-2])).normalized()
wk = [tuple(tip - d * 0.01), tuple(tip + d * 0.004 + Vector((0, 0, 0.004))), tuple(tip + d * 0.008 + Vector((0, 0, 0.014)))]
wick = tube("Lamp_Wick", curve_pts(wk, 6), [0.0062, 0.0058, 0.005, 0.0045, 0.004, 0.0035, 0.003, 0.0026, 0.0022, 0.0018, 0.0014, 0.001, 0.0008], 12, M_WICK, (0.02, 0.98))
wt = bpy.data.objects.new("WickTip", None); wt.location = Vector(wk[-1]) + Vector((0, 0, 0.002)); SC.collection.objects.link(wt)

bpy.ops.object.select_all(action="SELECT")
path = os.path.join(OUT, "Hero_OilLamp.fbx")
bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", bake_space_transform=True,
                         add_leaf_bones=False, object_types={"MESH", "EMPTY"})
print("HERO LAMP verts", len(body.data.vertices) + len(spout.data.vertices) + len(handle.data.vertices), "->", path, flush=True)
