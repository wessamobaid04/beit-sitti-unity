# بيت ستّي — توليد قوام PBR شامية مخصصة (أرض الديار، الأبلق، حجر كلسي، بلاط البحرة)
# كل قوام: Albedo + Normal + MetallicSmoothness (A = نعومة) + AO
import os
import numpy as np
from PIL import Image

OUT = r"C:\BeitSitti\Assets\BeitSitti\Textures\Generated"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)

def C(*rgb):
    return np.array(rgb, np.float32) / 255.0

CREAM = C(236, 224, 200); CREAM2 = C(228, 212, 184)
TERRA = C(168, 72, 48); BASALT = C(52, 48, 46); OCHRE = C(204, 150, 70)
TEAL = C(46, 120, 128); GROUT = C(170, 156, 134); LIME = C(226, 212, 186)

def value_noise(h, w, cells, seed):
    r = np.random.default_rng(seed)
    g = r.random((cells + 1, cells + 1)).astype(np.float32)
    g[-1, :] = g[0, :]; g[:, -1] = g[:, 0]                      # يتكرر بلا فواصل
    y = np.linspace(0, cells, h, endpoint=False); x = np.linspace(0, cells, w, endpoint=False)
    yi = y.astype(int); xi = x.astype(int); fy = (y - yi)[:, None]; fx = (x - xi)[None, :]
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    a = g[yi][:, xi]; b = g[yi][:, xi + 1]; c = g[yi + 1][:, xi]; d = g[yi + 1][:, xi + 1]
    return a * (1 - fx) * (1 - fy) + b * fx * (1 - fy) + c * (1 - fx) * fy + d * fx * fy

def fbm(h, w, base, octaves, seed):
    out = np.zeros((h, w), np.float32); amp = 0.5; tot = 0
    for o in range(octaves):
        out += amp * value_noise(h, w, base * 2 ** o, seed + o); tot += amp; amp *= 0.5
    return out / tot

def marble_veins(h, w, seed, scale=3):
    n = fbm(h, w, 4, 5, seed)
    x = np.linspace(0, 1, w, endpoint=False)[None, :]
    v = np.abs(np.sin((x * scale + n * 2.5) * np.pi * 2))
    return 1 - np.power(1 - v, 14)          # 0 على العرق، 1 بعيد عنو

def save_set(name, albedo, height, smooth, ao, nstrength=4.0):
    a = np.clip(albedo, 0, 1)
    Image.fromarray((a * 255).astype(np.uint8), "RGB").save(f"{OUT}/{name}_Albedo.png")
    gy, gx = np.gradient(height * nstrength)
    nx, ny, nz = -gx, gy, np.ones_like(gx) * (1.0 / 1.0)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    nrm = np.stack([nx / l, ny / l, nz / l], -1) * 0.5 + 0.5
    Image.fromarray((nrm * 255).astype(np.uint8), "RGB").save(f"{OUT}/{name}_Normal.png")
    ms = np.zeros(smooth.shape + (4,), np.float32); ms[..., 3] = np.clip(smooth, 0, 1)
    Image.fromarray((ms * 255).astype(np.uint8), "RGBA").save(f"{OUT}/{name}_MetallicSmooth.png")
    Image.fromarray((np.clip(ao, 0, 1) * 255).astype(np.uint8), "L").save(f"{OUT}/{name}_AO.png")
    print("saved", name, flush=True)

def tile_coords(S, tiles):
    t = S // tiles
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    ty = (yy // t).astype(int); tx = (xx // t).astype(int)
    ly = (yy % t) / t * 2 - 1; lx = (xx % t) / t * 2 - 1   # -1..1 داخل كل بلاطة
    return tx, ty, lx, ly

def medallion(lx, ly, r=0.58):
    """نجمة ثمانية (مربعين متداخلين) + وردة بالنص"""
    sq1 = np.maximum(np.abs(lx), np.abs(ly))
    sq2 = np.maximum(np.abs(lx + ly), np.abs(lx - ly)) / np.sqrt(2)
    star_d = np.minimum(sq1, sq2) - r          # <0 جوّا النجمة
    rr = np.sqrt(lx * lx + ly * ly); th = np.arctan2(ly, lx)
    petal = rr - 0.30 * (0.55 + 0.45 * np.abs(np.cos(4 * th)))
    return star_d, petal, rr

def floor_diyar(S=2048, tiles=4):
    """أرض الديار: 2×2 متر، بلاط 50 سم، بلاطة منقوشة وبلاطة سادة بالتناوب، ومعيّنات بازلت عند زوايا البلاط"""
    tx, ty, lx, ly = tile_coords(S, tiles)
    veins = marble_veins(S, S, 11)
    tone = fbm(S, S, 3, 3, 21)
    tile_tint = rng.uniform(-0.035, 0.035, (tiles, tiles)).astype(np.float32)[ty, tx]
    base = CREAM[None, None] * (0.97 + 0.06 * tone[..., None] + tile_tint[..., None])
    base = base * (0.93 + 0.07 * veins[..., None])
    alb = base.copy(); h = np.zeros((S, S), np.float32); sm = np.full((S, S), 0.62, np.float32)

    patterned = ((tx + ty) % 2 == 0)
    star_d, petal, rr = medallion(lx, ly, 0.56)
    edge = np.abs(star_d) < 0.035
    inside = (star_d < 0) & patterned
    inner_oct = (np.maximum(np.maximum(np.abs(lx), np.abs(ly)), np.maximum(np.abs(lx + ly), np.abs(lx - ly)) / np.sqrt(2)) < 0.36) & patterned
    m = inside & ~inner_oct;            alb[m] = TERRA * (0.94 + 0.08 * tone[m][:, None]); sm[m] = 0.45
    m = inner_oct;                      alb[m] = CREAM2;                                  sm[m] = 0.6
    m = inner_oct & (petal < 0);        alb[m] = OCHRE * (0.95 + 0.07 * tone[m][:, None]); sm[m] = 0.5
    m = inner_oct & (rr < 0.07);        alb[m] = TEAL
    m = edge & patterned;               alb[m] = BASALT; sm[m] = 0.55
    m = (np.abs(np.maximum(np.maximum(np.abs(lx), np.abs(ly)), np.maximum(np.abs(lx + ly), np.abs(lx - ly)) / np.sqrt(2)) - 0.36) < 0.02) & patterned
    alb[m] = BASALT
    # معيّن بازلت عند كل زاوية بلاطة (بيكمل مع البلاطات المجاورة)
    cx = 1 - np.abs(lx); cy = 1 - np.abs(ly)
    corner = (cx + cy) < 0.30
    alb[corner] = BASALT * (0.9 + 0.2 * tone[corner][:, None]); sm[corner] = 0.55
    ring = np.abs((cx + cy) - 0.30) < 0.025
    alb[ring] = TERRA
    # تخطيط: الفواصل (روبة) غاطسة شوي
    grout = (np.abs(lx) > 0.988) | (np.abs(ly) > 0.988)
    alb[grout] = GROUT; sm[grout] = 0.15; h[grout] = -1.0
    h[edge & patterned] -= 0.15
    # اهتراء: بقع أغمق خفيفة وغبرة جنب الفواصل
    wear = fbm(S, S, 6, 4, 33)
    alb *= (0.96 + 0.06 * wear[..., None])
    sm *= (0.85 + 0.25 * wear)
    dist_g = np.minimum(1 - np.abs(lx), 1 - np.abs(ly))
    ao = np.clip(0.75 + dist_g * 6, 0, 1) * (0.95 + 0.05 * wear)
    h += (veins - 1) * 0.05 + (wear - 0.5) * 0.08
    save_set("Floor_Diyar", alb, h, sm, ao, nstrength=6.0)

def fountain_tiles(S=1024, tiles=2):
    """بلاط جوانب البحرة: نجمة ثمانية بالفيروزي والقرميدي"""
    tx, ty, lx, ly = tile_coords(S, tiles)
    tone = fbm(S, S, 3, 3, 51)
    alb = np.ones((S, S, 3), np.float32) * C(238, 230, 212)[None, None] * (0.97 + 0.05 * tone[..., None])
    h = np.zeros((S, S), np.float32); sm = np.full((S, S), 0.7, np.float32)
    star_d, petal, rr = medallion(lx, ly, 0.6)
    alb[star_d < 0] = TEAL * 1.1
    alb[(star_d < 0) & (petal < 0)] = C(240, 236, 224)
    alb[(rr < 0.1)] = TERRA
    alb[np.abs(star_d) < 0.04] = C(30, 60, 70)
    frame = (np.abs(lx) > 0.9) | (np.abs(ly) > 0.9)
    alb[frame] = TERRA * 0.95
    grout = (np.abs(lx) > 0.985) | (np.abs(ly) > 0.985)
    alb[grout] = GROUT; h[grout] = -1; sm[grout] = 0.2
    ao = np.where(grout, 0.6, 1.0).astype(np.float32)
    save_set("Fountain_Tiles", alb, h, sm, ao, nstrength=3.0)

def stone_courses(S, courses, palette, seed, streaks=0.0, joint_px=5):
    """مداميك حجر: كل مدماك إلو ارتفاع ولون، وكل حجر عرضو عشوائي، مع حفّة مشطوفة"""
    r = np.random.default_rng(seed)
    alb = np.zeros((S, S, 3), np.float32); h = np.zeros((S, S), np.float32)
    sm = np.zeros((S, S), np.float32); ao = np.ones((S, S), np.float32)
    tone = fbm(S, S, 5, 4, seed + 1); grain = fbm(S, S, 40, 2, seed + 2)
    y0 = 0
    for ci, (frac, col) in enumerate(zip(courses, palette)):
        y1 = S if ci == len(courses) - 1 else y0 + int(round(frac * S))
        x = int(r.integers(0, S // 3))
        cuts = []
        while x < S + S:
            cuts.append(x); x += int(r.uniform(0.45, 0.75) * S / 1.0 * 0.5)
        cuts = [c % S for c in cuts]; cuts = sorted(set(cuts))
        band = slice(y0, y1)
        for i in range(len(cuts)):
            a = cuts[i]; b = cuts[(i + 1) % len(cuts)] + (S if i == len(cuts) - 1 else 0)
            tint = r.uniform(0.9, 1.06)
            for xx in range(a, b):
                X = xx % S
                alb[band, X] = col * tint
            # حفّة الحجر: مسافة عن الحواف
        y0 = y1
    # خطوط الفواصل من التدرّج بالألوان
    lum = alb.mean(-1)
    gy = np.abs(np.diff(lum, axis=0, prepend=lum[:1])); gx = np.abs(np.diff(lum, axis=1, prepend=lum[:, :1]))
    edges = ((gy > 0.004) | (gx > 0.004)).astype(np.float32)
    from scipy import ndimage  # noqa
    return alb, edges, tone, grain

def wall_set(name, S, courses, palette, seed, streak_amt):
    r = np.random.default_rng(seed)
    alb = np.zeros((S, S, 3), np.float32); joint = np.zeros((S, S), bool)
    y0 = 0
    for ci, (frac, col) in enumerate(zip(courses, palette)):
        y1 = S if ci == len(courses) - 1 else y0 + int(round(frac * S))
        x = int(r.integers(0, S // 2)); widths = []
        start = x
        while x < start + S:
            w = int(r.uniform(0.45, 0.8) * S) if col is not BASALT else int(r.uniform(0.3, 0.5) * S)
            widths.append((x, min(w, start + S - x))); x += w
        for (sx, w) in widths:
            tint = r.uniform(0.95, 1.04)
            idx = (np.arange(sx, sx + w) % S)
            alb[y0:y1, idx] = col * tint
            joint[y0:y1, idx[0]] = True
            joint[y0:y1, idx[min(1, len(idx) - 1)]] = True
        joint[y0:y0 + 2, :] = True
        y0 = y1
    tone = fbm(S, S, 6, 4, seed + 3); grain = fbm(S, S, 48, 2, seed + 4)
    alb *= (0.94 + 0.06 * tone[..., None]) * (0.985 + 0.025 * grain[..., None])
    # خطوط المطر/الرطوبة النازلة (عمر الحجر)
    streak = fbm(S, S, 1, 3, seed + 5)
    xs = value_noise(1, S, 10, seed + 6)[0]
    vert = np.clip((xs - 0.6) * 3, 0, 1)[None, :] * np.linspace(0.2, 1, S)[:, None]
    alb *= (1 - streak_amt * vert[..., None] * (0.6 + 0.4 * streak[..., None]))
    # فواصل أعرض شوي ومشطوفة
    from numpy.lib.stride_tricks import sliding_window_view  # noqa
    jd = joint.copy()
    for k in range(1, 4):
        jd |= np.roll(joint, k, 0) | np.roll(joint, k, 1)
    alb[jd] = alb[jd] * 0.55 + GROUT * 0.45
    h = np.where(jd, -1.0, 0.0).astype(np.float32) + (grain - 0.5) * 0.08 + (tone - 0.5) * 0.15
    sm = np.where(jd, 0.1, 0.22).astype(np.float32) + 0.06 * grain
    ao = np.where(jd, 0.55, 1.0).astype(np.float32) * (0.92 + 0.08 * tone)
    save_set(name, alb, h, sm, ao, nstrength=5.0)

if __name__ == "__main__":
    import sys
    if "walls" not in sys.argv:
        floor_diyar()
        fountain_tiles()
    # أبلق: متر واحد = 1024 بكسل (أبيض / بازلت / أبيض / حجر أصفر)
    wall_set("Wall_Ablaq", 1024, [0.42, 0.09, 0.40, 0.09], [LIME, BASALT, LIME, C(198, 162, 112)], 3, 0.10)
    # حجر كلسي للطابق الفوقاني: مداميك 33 سم مع خطوط مطر
    wall_set("Wall_Limestone", 1024, [0.333, 0.333, 0.334], [LIME, LIME * 0.98, LIME], 9, 0.16)
    print("ALL DONE")


