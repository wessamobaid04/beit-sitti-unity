# قوام شعلة سراج: فحم بشقوق جمر، صوف محبوك (V)، نقطة جمرة للشرار
import numpy as np, os
from PIL import Image
OUT = r"C:\BeitSitti\Assets\BeitSitti\Textures\Siraj"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(11)

def save(a, name, mode="RGB"):
    a = np.clip(a, 0, 1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), mode).save(os.path.join(OUT, name))

def normal_from_height(h, strength):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-gx, gy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5

def tile_noise(n, octaves=5, base=8):
    out = np.zeros((n, n)); amp = 1; tot = 0
    for o in range(octaves):
        f = base * 2 ** o
        g = rng.random((f, f))
        img = Image.fromarray((g * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
        # تكرار سلس: نعمل wrap بإعادة العيّنة على شبكة دورية
        gg = np.tile(g, (3, 3))
        img = Image.fromarray((gg * 255).astype(np.uint8)).resize((n * 3, n * 3), Image.BICUBIC)
        a = np.asarray(img, dtype=np.float64)[n:2 * n, n:2 * n] / 255
        out += a * amp; tot += amp; amp *= 0.5
    return out / tot

# ---------- فحم ----------
N = 512
yy, xx = np.mgrid[0:N, 0:N] / N
pts = rng.random((46, 2))
F1 = np.full((N, N), 9.0); F2 = np.full((N, N), 9.0)
for p in pts:
    dx = np.abs(xx - p[0]); dx = np.minimum(dx, 1 - dx)
    dy = np.abs(yy - p[1]); dy = np.minimum(dy, 1 - dy)
    d = np.sqrt(dx * dx + dy * dy)
    F2 = np.where(d < F1, F1, np.minimum(F2, d)); F1 = np.minimum(F1, d)
edge = F2 - F1
nz = tile_noise(N, 5, 6)
cracks = 1 - np.clip(edge / (0.010 + 0.012 * nz), 0, 1)
cracks = cracks ** 2.2
glow = cracks * (0.55 + 0.45 * tile_noise(N, 3, 4))
alb = 0.035 + 0.05 * nz + 0.03 * (F1 / F1.max())
save(np.dstack([alb * 1.05, alb * 0.95, alb * 0.9]), "Coal_Albedo.png")
save(np.dstack([glow] * 3), "Coal_Emission.png")
eg = np.clip(0.22 + 0.25 * nz + glow * 1.2, 0, 1)
save(np.dstack([eg] * 3), "Ember_Emission.png")
h = (F1 / F1.max()) ** 0.6 * 0.6 - cracks * 0.6 + nz * 0.25
save(normal_from_height(h, 5.0), "Coal_Normal.png")

# ---------- صوف محبوك ----------
N = 512
COLS, ROWS = 8, 9
yy, xx = np.mgrid[0:N, 0:N].astype(np.float64)
u = xx / N * COLS; v = yy / N * ROWS
cx, cy = u % 1.0, v % 1.0
def lean(px, py, ang):
    ca, sa = np.cos(ang), np.sin(ang)
    x, y = cx - px, cy - py
    xr, yr = x * ca - y * sa, x * sa + y * ca
    d = (xr / 0.21) ** 2 + (yr / 0.5) ** 2
    return np.sqrt(np.clip(1 - d, 0, 1))
hk = np.maximum(lean(0.29, 0.52, np.radians(-32)), lean(0.71, 0.52, np.radians(32)))
fib = tile_noise(N, 4, 32)
hk = hk * (0.85 + 0.15 * fib)
row = np.floor(v).astype(int)
red = np.array([0.56, 0.045, 0.055]); cream = np.array([0.86, 0.79, 0.64])
col = np.where(((row == 0) | (row == ROWS - 1))[..., None], cream, red)
var = 0.92 + 0.08 * tile_noise(N, 3, 6)[..., None]
shade = (0.45 + 0.55 * hk)[..., None] * var
save(col * shade, "Knit_Albedo.png")
save(normal_from_height(hk * 0.9 + fib * 0.1, 6.0), "Knit_Normal.png")

# ---------- جمرة (شرار) ----------
n = 64
yy, xx = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
r = np.sqrt(xx * xx + yy * yy)
dot = np.exp(-(r / 0.32) ** 2) + 0.35 * np.exp(-(r / 0.75) ** 2)
dot = np.clip(dot / dot.max(), 0, 1)
Image.fromarray((np.dstack([np.ones_like(dot), np.ones_like(dot), np.ones_like(dot), dot]) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "Ember_Dot.png"))
print("TEXTURES OK")
