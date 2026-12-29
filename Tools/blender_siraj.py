# -*- coding: utf-8 -*-
# شعلة سراج — موديل الشخصية (جسم النار بالّولب، عيون فحم، حواجب، تم بأشكال، شال بـ 8 قطب، إيدين ورجلين جمر)
# تشغيل: blender -b --factory-startup -P blender_siraj.py
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT = r"C:\BeitSitti\Assets\BeitSitti\Meshes\Characters"
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
SC = bpy.context.scene

def mat(name, col):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*col, 1)
    return m

M_BODY = mat("M_FlameBody", (1, .55, .1))
M_COAL = mat("M_Coal", (.03, .02, .02))
M_CATCH = mat("M_Catch", (1, 1, 1))
M_MOUTH = mat("M_Mouth", (.12, .02, .01))
M_KNIT = mat("M_Knit", (.55, .05, .06))
M_STITCH = mat("M_Stitch", (1, .85, .5))
M_EMBER = mat("M_Ember", (1, .4, .1))
M_BROW = mat("M_Brow", (.05, .03, .02))

def obj(name, bm, m, loc=(0, 0, 0), smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = smooth
    me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    ob.location = loc
    SC.collection.objects.link(ob)
    return ob

# ---------------- الجسم ----------------
BOT, RB, STRAIGHT, R0, R1 = 0.07, 0.13, 0.30, 0.058, 0.042
TH_END = 1.3 * math.pi
C = Vector((0, 0, BOT + RB))          # مركز البصلة (الراس)

def spine_samples():
    out = []
    for i in range(1, 21):                       # نص الكرة تحت: عيّنات بالزاوية
        ph = (math.pi / 2) * i / 20
        out.append(("s", RB * (1 - math.cos(ph))))
    for i in range(1, 46):
        out.append(("s", RB + (STRAIGHT - RB) * i / 45))
    for j in range(1, 91):
        out.append(("c", TH_END * j / 90))
    return out

def spine_point(kind, v):
    if kind == "s":
        return Vector((0, 0, BOT + v)), Vector((0, 0, 1))
    th = v
    R = R0 * (1 - 0.5 * th / TH_END)
    dR = -0.5 * R0 / TH_END
    c = Vector((-R0, 0, BOT + STRAIGHT))
    # لفّة خفيفة لورا (helix) مشان الّولب يبين حلو من الجنب كمان، مش بس من قدّام
    p = c + Vector((R * math.cos(th), 0.022 * math.sin(math.pi * th / TH_END) ** 1.2, R * math.sin(th)))
    t = Vector((dR * math.cos(th) - R * math.sin(th), 0, dR * math.sin(th) + R * math.cos(th))).normalized()
    return p, t

samples = spine_samples()
pts = [spine_point(k, v) for k, v in samples]
# طول القوس
ds = [samples[0][1]]
for i in range(1, len(pts)):
    ds.append(ds[-1] + (pts[i][0] - pts[i - 1][0]).length)
L = ds[-1]

def radius(d):
    if d <= RB:
        return math.sqrt(max(0.0, RB * RB - (RB - d) ** 2))
    if d <= STRAIGHT:
        t = (d - RB) / (STRAIGHT - RB)
        return R1 + (RB - R1) * (0.5 + 0.5 * math.cos(math.pi * t))
    t2 = min(1.0, (d - STRAIGHT) / (L - STRAIGHT))
    return R1 * (1 - t2) ** 0.7 + 0.0025

M = 40
bm = bmesh.new()
uv0 = bm.loops.layers.uv.new("UVMap")
uv1 = bm.loops.layers.uv.new("Spine")
B = Vector((0, 1, 0))
rings, ringd = [], []
for (p, t), d in zip(pts, ds):
    N = B.cross(t).normalized()
    r = radius(d)
    ring = []
    for a in range(M):
        ang = 2 * math.pi * a / M
        ring.append(bm.verts.new(p + r * (math.cos(ang) * N + math.sin(ang) * B)))
    rings.append(ring); ringd.append(d)
bot = bm.verts.new(Vector((0, 0, BOT)))
tip_p, tip_t = pts[-1]
top = bm.verts.new(tip_p + tip_t * 0.004)

def setuv(f, coords):
    for lp, (a, b, c, e) in zip(f.loops, coords):
        lp[uv0].uv = (a, b); lp[uv1].uv = (c, e)

for i in range(len(rings) - 1):
    for a in range(M):
        a2 = (a + 1) % M
        f = bm.faces.new((rings[i][a], rings[i][a2], rings[i + 1][a2], rings[i + 1][a]))
        u1, u2 = a / M, (a + 1) / M
        s1, s2 = ringd[i] / L, ringd[i + 1] / L
        setuv(f, [(u1, s1 * 3, s1, u1), (u2, s1 * 3, s1, u2), (u2, s2 * 3, s2, u2), (u1, s2 * 3, s2, u1)])
for a in range(M):
    a2 = (a + 1) % M
    f = bm.faces.new((bot, rings[0][a2], rings[0][a]))
    s0 = ringd[0] / L
    setuv(f, [((a + .5) / M, 0, 0, (a + .5) / M), ((a + 1) / M, s0 * 3, s0, (a + 1) / M), (a / M, s0 * 3, s0, a / M)])
    f = bm.faces.new((rings[-1][a], rings[-1][a2], top))
    setuv(f, [(a / M, 3, 1, a / M), ((a + 1) / M, 3, 1, (a + 1) / M), ((a + .5) / M, 3, 1, (a + .5) / M)])
bm.normal_update()
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
body = obj("Siraj_Body", bm, M_BODY)

# ---------------- مساعدات الوجه ----------------
def sph_dir(az_deg, el_deg):
    az, el = math.radians(az_deg), math.radians(el_deg)
    return Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))

def frame(out):
    up = Vector((0, 0, 1)); up = (up - out * up.dot(out)).normalized()
    right = up.cross(out).normalized()
    return right, out, up

def ellipsoid(name, center, out, sx, sy, sz, m, seg=24, rings_=16):
    right, o, up = frame(out)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings_, radius=1.0)
    R = Matrix((right, o, up)).transposed()
    for v in bm.verts:
        q = Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
        v.co = R @ q
    # المصفوفة (right, out, up) معكوسة (det=-1) فالوجوه كانت مقلوبة لجوّا -> العيون ما كانت تبين
    if R.determinant() < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.normal_update()
    return obj(name, bm, m, loc=center)

# ---------------- العيون (فحم) + لمعة ----------------
EYE_AZ, EYE_EL = 22.5, 7.5
for side, sgn in (("L", -1), ("R", 1)):
    d = sph_dir(sgn * EYE_AZ, EYE_EL)
    depth = 0.013
    ctr = C + d * (RB - depth * 0.15)
    ellipsoid("Eye_" + side, ctr, d, 0.0215, depth, 0.0305, M_COAL, 32, 20)
    right, o, up = frame(d)
    bmc = bmesh.new()
    for off, r in (((0.0072, 0.0118), 0.0066), ((-0.0068, -0.0105), 0.0031)):
        p = o * (depth * 0.9) + Vector((off[0], 0, 0)) + up * off[1]
        tmp = bmesh.new()
        bmesh.ops.create_uvsphere(tmp, u_segments=12, v_segments=8, radius=r)
        for v in tmp.verts: v.co = v.co * Vector((1, 0.5, 1)) if False else v.co
        bmesh.ops.translate(tmp, verts=tmp.verts, vec=p)
        me = bpy.data.meshes.new("tmp"); tmp.to_mesh(me); tmp.free()
        bmc.from_mesh(me); bpy.data.meshes.remove(me)
    obj("Catch_" + side, bmc, M_CATCH, loc=ctr)

# ---------------- الحواجب ----------------
def tube_mesh(points, radii, seg=10):
    bm = bmesh.new(); rings_ = []
    for i, p in enumerate(points):
        t = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        a = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
        n = t.cross(a).normalized(); b = t.cross(n)
        rings_.append([bm.verts.new(p + radii[i] * (math.cos(2 * math.pi * k / seg) * n + math.sin(2 * math.pi * k / seg) * b)) for k in range(seg)])
    for i in range(len(rings_) - 1):
        for k in range(seg):
            bm.faces.new((rings_[i][k], rings_[i][(k + 1) % seg], rings_[i + 1][(k + 1) % seg], rings_[i + 1][k]))
    c0 = bm.verts.new(points[0]); c1 = bm.verts.new(points[-1])
    for k in range(seg):
        bm.faces.new((c0, rings_[0][(k + 1) % seg], rings_[0][k]))
        bm.faces.new((rings_[-1][k], rings_[-1][(k + 1) % seg], c1))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

for side, sgn in (("L", -1), ("R", 1)):
    pts_b = []
    n = 9
    for i in range(n):
        u = i / (n - 1)
        az = sgn * (EYE_AZ - 9 + 18 * u)
        el = 27.5 + 1.8 * math.sin(math.pi * u)
        pts_b.append(C + sph_dir(az, el) * (RB + 0.0035))
    ctr = sum(pts_b, Vector()) / n
    rad = [0.0035 * (0.55 + 0.45 * math.sin(math.pi * (i / (n - 1)))) + 0.0012 for i in range(n)]
    bmb = tube_mesh([p - ctr for p in pts_b], rad)
    obj("Brow_" + side, bmb, M_BROW, loc=ctr)

# ---------------- التم مع shape keys ----------------
MOUTH_EL = -15.0
NU, NV = 17, 5
HW = 0.021
def mouth_shape(kind):
    pts_m = []
    for j in range(NV):
        v = -1 + 2 * j / (NV - 1)
        for i in range(NU):
            u = -1 + 2 * i / (NU - 1)
            w = HW
            if kind == "base":   yc, ht = 0.0055 * u * u, 0.0024 * math.sqrt(max(0, 1 - u * u)) + 0.0010
            if kind == "smile":  yc, ht, w = 0.0105 * u * u - 0.001, 0.0042 * math.sqrt(max(0, 1 - u * u)) + 0.0010, HW * 1.18
            if kind == "frown":  yc, ht, w = -0.0085 * u * u + 0.003, 0.0022 * math.sqrt(max(0, 1 - u * u)) + 0.0010, HW * 0.92
            if kind == "open":   yc, ht, w = -0.002, 0.0105 * math.sqrt(max(0, 1 - u * u)) + 0.0008, HW * 0.55
            x, y = u * w, yc + v * ht
            az = math.degrees(x / RB); el = MOUTH_EL + math.degrees(y / RB)
            pts_m.append(C + sph_dir(az, el) * (RB + 0.0016))
    return pts_m

base = mouth_shape("base")
mctr = sum(base, Vector()) / len(base)
bm = bmesh.new()
vs = [bm.verts.new(p - mctr) for p in base]
for j in range(NV - 1):
    for i in range(NU - 1):
        a = j * NU + i
        bm.faces.new((vs[a], vs[a + NU], vs[a + NU + 1], vs[a + 1]))
bm.normal_update()
mouth = obj("Mouth", bm, M_MOUTH, loc=mctr)
# تأكد إنو الوجه لبرّا
mouth.data.update()
if mouth.data.polygons[NU // 2].normal.y > 0:
    mouth.data.flip_normals()
mouth.shape_key_add(name="Basis")
for kind, nm in (("smile", "Smile"), ("frown", "Frown"), ("open", "Open")):
    k = mouth.shape_key_add(name=nm)
    for idx, p in enumerate(mouth_shape(kind)):
        k.data[idx].co = p - mctr

# ---------------- الشال (طوق ملزّق عالبصلة) ----------------
TILT = math.radians(-9)
ZC, HH = -0.072, 0.0195
NA, NP = 96, 26
rot = Matrix.Rotation(TILT, 3, "X")
def band_point(alpha, h, off):
    z = ZC + h
    r = math.sqrt(max(0, RB * RB - z * z)) + off
    p = Vector((r * math.cos(alpha), r * math.sin(alpha), z))
    return C + rot @ p

prof = []
for i in range(NP // 2):                     # الوجه الخارجي
    t = -1 + 2 * i / (NP // 2 - 1)
    prof.append((t * HH, 0.0035 + 0.0125 * (1 - t ** 4) ** 0.5, 0.06 + 0.88 * (t + 1) / 2))
for i in range(NP // 2):                     # الوجه الداخلي
    t = 1 - 2 * i / (NP // 2 - 1)
    prof.append((t * HH * 0.98, 0.0012, 0.06 + 0.88 * (t + 1) / 2))
bm = bmesh.new(); uvk = bm.loops.layers.uv.new("UVMap")
grid = [[bm.verts.new(band_point(2 * math.pi * a / NA, h, o)) for (h, o, _) in prof] for a in range(NA)]
REP = 9.0
for a in range(NA):
    a2 = (a + 1) % NA
    for k in range(len(prof)):
        k2 = (k + 1) % len(prof)
        f = bm.faces.new((grid[a][k], grid[a][k2], grid[a2][k2], grid[a2][k]))
        u1, u2 = REP * a / NA, REP * (a + 1) / NA
        for lp, (uu, vv) in zip(f.loops, [(u1, prof[k][2]), (u1, prof[k2][2]), (u2, prof[k2][2]), (u2, prof[k][2])]):
            lp[uvk].uv = (uu, vv)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
obj("Scarf_Band", bm, M_KNIT)

FRONT = -math.pi / 2                          # اتجاه -Y
KNOT_A = FRONT - math.radians(84)
kp = band_point(KNOT_A, -0.002, 0.016)
kout = (kp - C); kout.z = 0; kout.normalize()
ellipsoid("Scarf_Knot", kp, kout, 0.017, 0.012, 0.016, M_KNIT, 16, 12)
anchor = bpy.data.objects.new("Scarf_TailAnchor", None)
anchor.location = band_point(KNOT_A, -0.012, 0.02)
SC.collection.objects.link(anchor)

# ---------------- القطب الـ 8 (X) ----------------
for i in range(8):
    al = FRONT + math.radians(22.5) - i * math.radians(45)   # من قدّام لعند الضهر
    if abs(((al - KNOT_A + math.pi) % (2 * math.pi)) - math.pi) < math.radians(12):
        al += math.radians(14)
    p = band_point(al, 0.0, 0.0165)
    out = (rot @ Vector((math.cos(al), math.sin(al), 0))).normalized()
    right, o, up = frame(out)
    bms = bmesh.new()
    for sg in (1, -1):
        dirv = (right * sg + up).normalized()
        seg = [dirv * (-0.0078 + 0.0156 * k / 6) + o * 0.0012 * math.sin(math.pi * k / 6) for k in range(7)]
        tb = tube_mesh(seg, [0.0019] * 7, 8)
        me = bpy.data.meshes.new("t"); tb.to_mesh(me); tb.free(); bms.from_mesh(me); bpy.data.meshes.remove(me)
    obj("Stitch_%d" % (i + 1), bms, M_STITCH, loc=p)

# ---------------- إيدين ورجلين جمر عايمين ----------------
import random
random.seed(7)
def ember(name, loc, r, sc):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=r)
    for v in bm.verts:
        n = v.co.normalized()
        v.co = v.co * (1 + 0.07 * math.sin(n.x * 9 + 1) * math.sin(n.y * 7) * math.cos(n.z * 8))
        v.co = Vector((v.co.x * sc[0], v.co.y * sc[1], v.co.z * sc[2]))
    return obj(name, bm, M_EMBER, loc=loc)

# الإيدين: شعلات صغيرة (دمعة نار بتميل لبرّا) — نفس شيدر الجسم، فبدها Spine UV
def flame_blob(name, loc, r, h, lean):
    bm = bmesh.new(); uvA = bm.loops.layers.uv.new("UVMap"); uvS = bm.loops.layers.uv.new("Spine")
    NR, NS = 18, 16
    rings_ = []; ss = []
    for j in range(1, NS):
        t = j / NS
        if t < 0.38: rr = r * math.sin(0.5 * math.pi * t / 0.38) ** 0.55
        else: rr = r * (1 - (t - 0.38) / 0.62) ** 1.35
        z = -0.38 * h + t * h
        cx = lean * h * max(0.0, t - 0.35) ** 2
        rings_.append([bm.verts.new((cx + rr * math.cos(2 * math.pi * a / NR), rr * math.sin(2 * math.pi * a / NR), z)) for a in range(NR)])
        ss.append(t)
    b0 = bm.verts.new((0, 0, -0.38 * h)); b1 = bm.verts.new((lean * h * 0.65 ** 2, 0, 0.62 * h))
    def uvset(f, vals):
        for lp, (a, s) in zip(f.loops, vals): lp[uvA].uv = (a, s); lp[uvS].uv = (s, a)
    for j in range(len(rings_) - 1):
        for a in range(NR):
            a2 = (a + 1) % NR
            f = bm.faces.new((rings_[j][a], rings_[j][a2], rings_[j + 1][a2], rings_[j + 1][a]))
            uvset(f, [(a / NR, ss[j]), ((a + 1) / NR, ss[j]), ((a + 1) / NR, ss[j + 1]), (a / NR, ss[j + 1])])
    for a in range(NR):
        a2 = (a + 1) % NR
        uvset(bm.faces.new((b0, rings_[0][a2], rings_[0][a])), [(a / NR, 0), ((a + 1) / NR, ss[0]), (a / NR, ss[0])])
        uvset(bm.faces.new((rings_[-1][a], rings_[-1][a2], b1)), [(a / NR, ss[-1]), ((a + 1) / NR, ss[-1]), (a / NR, 1)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj(name, bm, M_EMBER, loc=loc)

flame_blob("Hand_L", (-0.178, -0.012, 0.172), 0.019, 0.075, -0.9)
flame_blob("Hand_R", (0.178, -0.012, 0.172), 0.019, 0.075, 0.9)
ember("Foot_L", (-0.056, -0.012, 0.024), 0.024, (1.05, 1.35, 0.7))
ember("Foot_R", (0.056, -0.012, 0.024), 0.024, (1.05, 1.35, 0.7))

# ---------------- تصدير ----------------
bpy.ops.object.select_all(action="SELECT")
path = os.path.join(OUT, "Siraj_Flame.fbx")
bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, mesh_smooth_type="FACE",
                         bake_space_transform=True, add_leaf_bones=False, object_types={"MESH", "EMPTY"})
print("BODY_LEN", round(L, 4), "VERTS", len(body.data.vertices))
print("EXPORTED", path, flush=True)
