# Hero brass oil lamp: Damascene engraved brass (8-point star band + arabesque vine + hammered surface)
# UV layout (lathe): u = around (0..1), v = along the profile (0 = foot, 1 = finial)
import numpy as np, os
from PIL import Image
OUT = r"C:\BeitSitti\Assets\BeitSitti\Textures\Lamp"
os.makedirs(OUT, exist_ok=True)
W, H = 4096, 1024

def vnoise(h, w, cy, cx, seed):
    r = np.random.default_rng(seed).random((cy + 2, cx + 2)); r[:, cx] = r[:, 0]
    y = np.linspace(0, cy, h, endpoint=False); x = np.linspace(0, cx, w, endpoint=False)
    yi = y.astype(int); xi = x.astype(int); fy = (y - yi)[:, None]; fx = (x - xi)[None, :]
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    a = r[yi][:, xi]; b = r[yi][:, xi + 1]; c = r[yi + 1][:, xi]; d = r[yi + 1][:, xi + 1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy

v, u = np.mgrid[0:H, 0:W].astype(np.float32)
u /= W; v = 1 - v / H
groove = np.zeros((H, W), np.float32)     # 1 = engraved line (cut into the metal)

def line(mask_dist, width):
    return np.clip(1 - np.abs(mask_dist) / width, 0, 1) ** 0.7

def band(v0, v1):
    return ((v >= v0) & (v <= v1)).astype(np.float32)

# --- borders (double lines) around the star band and the vine band
for vv in (0.355, 0.365, 0.585, 0.595, 0.64, 0.648, 0.78, 0.788, 0.12, 0.128):
    groove = np.maximum(groove, line((v - vv) * H, 1.6))

# --- 8-point star band (khatam) on the belly: v 0.37..0.58, 18 stars around
N = 18
bh = 0.58 - 0.37
cx = (u * N) % 1.0 - 0.5                        # -0.5..0.5 per tile
cy = (v - 0.475) / bh                           # -0.5..0.5 inside the band
# the band is taller in v than a tile in u is wide on screen; keep stars round:
asp = (1.0 / N) / bh * 2.6                      # ~tile aspect after the lathe stretches u
x = cx; y = cy / asp * 1.0
sq = np.maximum(np.abs(x), np.abs(y)) - 0.30
rq = (np.abs(x) + np.abs(y)) / np.sqrt(2) - 0.30
star = np.minimum(sq, rq)
inner = np.minimum(np.maximum(np.abs(x), np.abs(y)) - 0.15, (np.abs(x) + np.abs(y)) / np.sqrt(2) - 0.15)
ring = np.sqrt(x * x + y * y) - 0.065
inBand = band(0.37, 0.58)
px = W / N    # pixels per tile
groove = np.maximum(groove, inBand * line(star * px, 2.2))
groove = np.maximum(groove, inBand * line(inner * px, 1.6))
groove = np.maximum(groove, inBand * line(ring * px, 1.4))
# connecting lattice between stars (the polygonal grid of Damascene work)
diag = np.minimum(np.abs(x - y), np.abs(x + y)) / np.sqrt(2)
lattice = (np.maximum(np.abs(x), np.abs(y)) > 0.36) * line(diag * px, 1.4)
groove = np.maximum(groove, inBand * lattice)
# punched dots filling the background (traditional ground)
dots_u = (u * N * 7) % 1.0 - 0.5; dots_v = ((v - 0.37) / bh * 6) % 1.0 - 0.5
dots = np.sqrt((dots_u * 1.0) ** 2 + (dots_v * 0.55) ** 2)
outside_star = (star > 0.03).astype(np.float32) * (np.maximum(np.abs(x), np.abs(y)) < 0.36)
groove = np.maximum(groove, inBand * outside_star * np.clip(1 - dots / 0.12, 0, 1) * 0.8)

# --- arabesque vine on the shoulder: v 0.65..0.78
vb = band(0.652, 0.776)
t = u * 2 * np.pi * 12
mid = 0.714 + 0.04 * np.sin(t)
stem = line((v - mid) * H, 1.8)
# curls (leaves) alternating above/below the stem
k = (u * 24) % 1.0
side = np.where(((u * 24).astype(int) % 2) == 0, 1.0, -1.0)
leaf_cx = 0.5; leaf_cv = mid + side * 0.028
dl = np.sqrt(((k - leaf_cx) * (W / 24) / 1.0) ** 2 + ((v - leaf_cv) * H * 1.3) ** 2)
leaf = line(dl - 9.0, 1.6) * (np.abs(v - leaf_cv) * H < 12)
groove = np.maximum(groove, vb * np.maximum(stem, leaf))

# --- scalloped (lotus) rim near the foot v 0.13..0.2
sc = band(0.13, 0.2)
lob = (u * 36) % 1.0
arc = 0.13 + 0.06 * np.sqrt(np.clip(1 - (2 * lob - 1) ** 2, 0, 1))
groove = np.maximum(groove, sc * line((v - arc) * H, 1.6))

# --- hammered surface (soft dents everywhere) + fine polishing scratches
hammer = vnoise(H, W, 40, 160, 4) * 0.6 + vnoise(H, W, 90, 360, 5) * 0.4
scratches = vnoise(H, W, 400, 8, 6)            # long horizontal scratches (polished around)
height = 0.55 + 0.12 * hammer + 0.03 * scratches - 0.5 * groove

def normal(hgt, s):
    gy, gx = np.gradient(hgt)
    n = np.dstack([-gx * s, gy * s, np.ones_like(hgt)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5

brass = np.array([0.80, 0.58, 0.26])
tarnish = np.array([0.42, 0.28, 0.12])
inlay = np.array([0.06, 0.045, 0.035])         # black paste in the cuts (classic Damascene)
wear = vnoise(H, W, 12, 48, 7)
alb = brass[None, None] * (0.9 + 0.12 * hammer[..., None])
tw = np.clip((wear - 0.45) / 0.4, 0, 1)[..., None] ** 2 * 0.28     # soft, subtle tarnish (no blotches)
alb = alb * (1 - tw) + tarnish[None, None] * tw
alb = alb * (1 - groove[..., None]) + inlay[None, None] * groove[..., None]
smooth = 0.8 + 0.1 * scratches - 0.5 * groove - 0.18 * tw[..., 0] / 0.28
ms = np.dstack([1 - 0.9 * groove, np.zeros_like(groove), np.zeros_like(groove), np.clip(smooth, 0, 1)])
ao = np.clip(1 - 0.55 * groove, 0, 1)

def save(a, n, mode="RGB"):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), mode).save(os.path.join(OUT, n))
save(alb, "Lamp_Brass_Albedo.png")
save(normal(height, 6.0), "Lamp_Brass_Normal.png")
save(ms, "Lamp_Brass_MS.png", "RGBA")
save(np.dstack([ao] * 3), "Lamp_Brass_AO.png")

# --- dust: soft grey fluffy layer (alpha = thickness), with fibres
D = 1024
dn = vnoise(D, D, 30, 30, 11) * 0.5 + vnoise(D, D, 120, 120, 12) * 0.3 + vnoise(D, D, 400, 400, 13) * 0.2
fib = (vnoise(D, D, 600, 40, 14) > 0.8) * 0.3
dust = np.dstack([0.55 + 0.1 * dn, 0.53 + 0.1 * dn, 0.5 + 0.1 * dn, np.clip(0.55 + 0.5 * dn + fib, 0, 1)])
save(dust, "Lamp_Dust.png", "RGBA")
print("LAMP TEXTURES OK")
