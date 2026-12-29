# Teta's glowing footprints: slipper sole (stylized glowing outline + soft fill) and cane tip dot.
import numpy as np, os
from PIL import Image
OUT = r"C:\BeitSitti\Assets\BeitSitti\Textures\Memory"
os.makedirs(OUT, exist_ok=True)

def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)

def ell(x, y, cx, cy, rx, ry):
    return (np.sqrt(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2) - 1.0) * min(rx, ry)

rng = np.random.default_rng(3)
def noise(h, w, cells, seed):
    r = np.random.default_rng(seed).random((cells + 2, cells + 2))
    y = np.linspace(0, cells, h); x = np.linspace(0, cells, w)
    yi = y.astype(int); xi = x.astype(int); fy = (y - yi)[:, None]; fx = (x - xi)[None, :]
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    a = r[yi][:, xi]; b = r[yi][:, xi + 1]; c = r[yi + 1][:, xi]; d = r[yi + 1][:, xi + 1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy

# --- slipper sole: right foot, toes at top (v=1), inner side at +u ---
W, H = 160, 384
v, u = np.mgrid[0:H, 0:W]
u = u / (W - 1); v = 1 - v / (H - 1)
x = u * 0.42; y = v                    # aspect: 0.42 wide : 1 long
fore = ell(x, y, 0.235, 0.68, 0.165, 0.27)     # wider forefoot, shifted to the inner side
heel = ell(x, y, 0.205, 0.2, 0.125, 0.17)
sdf = smin(fore, heel, 0.09)
wob = (noise(H, W, 7, 5) - 0.5) * 0.012          # hand-drawn wobble
sdf = sdf + wob
edge_w = 0.016
rim = np.exp(-((sdf + edge_w * 0.6) / edge_w) ** 2)          # glowing outline just inside the edge
fill = np.clip(-sdf / 0.05, 0, 1) ** 0.8 * 0.38
fade_toe = 0.75 + 0.25 * np.clip((v - 0.1) / 0.6, 0, 1)    # weight on the forefoot (shuffling step)
spark = (noise(H, W, 40, 9) > 0.86) * 0.35 * np.clip(-sdf / 0.02, 0, 1)
a = np.clip((rim + fill + spark) * fade_toe, 0, 1)
a *= np.clip(1 - sdf / 0.004, 0, 1)                          # crisp outside
img = np.dstack([np.ones_like(a)] * 3 + [a])
Image.fromarray((img * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "Footprint_Slipper.png"))

# --- cane tip: small round mark with a bright ring ---
S = 96
yy, xx = np.mgrid[0:S, 0:S] / (S - 1) * 2 - 1
r = np.hypot(xx, yy) + (noise(S, S, 5, 2) - 0.5) * 0.06
ring = np.exp(-((r - 0.62) / 0.12) ** 2)
core = np.clip(1 - r / 0.55, 0, 1) ** 1.5 * 0.55
a = np.clip(ring + core, 0, 1) * np.clip((0.85 - r) / 0.08, 0, 1)
img = np.dstack([np.ones_like(a)] * 3 + [a])
Image.fromarray((img * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "Cane_Dot.png"))
print("MEMORY TEXTURES OK")
