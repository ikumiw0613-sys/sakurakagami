# 桜の社で使う画像をすべて数式と描画で自作する: python Tools/make_textures.py
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Game', 'Textures'); os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7); random.seed(7)

def spectral(n, beta, ax=1.0, ay=1.0, lo=1, hi=999):
    """継ぎ目のないノイズ(周波数 1/f^beta)"""
    fx = np.fft.fftfreq(n) * n; X, Y = np.meshgrid(fx * ax, fx * ay); r = np.hypot(X, Y); r[0, 0] = 1
    a = r ** -beta; a[(r < lo) | (r > hi)] = 0; a[0, 0] = 0
    f = np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) * a).real
    lo_, hi_ = np.percentile(f, [1, 99]); return np.clip((f - lo_) / (hi_ - lo_), 0, 1)

def worley(n, cells):
    p = rng.random((cells, cells, 2)); g = np.arange(n) / n * cells; X, Y = np.meshgrid(g, g); cx, cy = X.astype(int), Y.astype(int)
    d = np.full((2, n, n), 9.0)
    for j in range(-1, 2):
        for i in range(-1, 2):
            q = p[(cy + j) % cells, (cx + i) % cells]; e = np.hypot(cx + i + q[..., 0] - X, cy + j + q[..., 1] - Y)
            d1 = np.minimum(d[0], e); d[1] = np.where(e < d[0], d[0], np.minimum(d[1], e)); d[0] = d1
    return np.clip((d[1] - d[0]) * 1.6, 0, 1)

def save(a, name): Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name)); print(name)

N = 512
save(np.dstack([spectral(N, 1.6), spectral(N, 1.0, lo=6), worley(N, 7), spectral(N, 1.0, ax=1, ay=14, lo=5)]), 'noise.png')
h = spectral(N, 1.5, lo=3, hi=60); k = 9.0
nx, ny = (np.roll(h, 1, 1) - np.roll(h, -1, 1)) * k, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * k
l = np.sqrt(nx**2 + ny**2 + 1); save(np.dstack([nx / l * .5 + .5, ny / l * .5 + .5, 1 / l]), 'water_normal.png')

def finish(im, size, name, fill):
    """透明部分の色を埋めてから縮小(縁の黒ずみ防止)"""
    a = np.asarray(im).astype(np.float32); al = a[..., 3:] / 255; f = im.size[0] // size[0]; box = lambda q: q.reshape(size[1], f, size[0], f, -1).mean((1, 3)); pm, al = box(a[..., :3] * al), box(al)
    def blur(q):
        for ax in (0, 1): q = sum(np.roll(q, s, ax) for s in range(-6, 7)) / 13
        return q
    b, w = blur(pm), blur(al); rgb = np.where(al > .02, pm / np.maximum(al, 1e-3), np.where(w > .004, b / np.maximum(w, 1e-3), np.array(fill))); Image.fromarray(np.dstack([rgb, al[..., 0] * 255]).clip(0, 255).astype(np.uint8)).save(os.path.join(OUT, name)); print(name)

def petal_pts(cx, cy, r, ang, sq=1.0, tilt=0.0, notch=.16):
    P = []
    for i in range(25):
        t = i / 24 * 2 - 1                      # -1..1 で花弁の輪郭を一周
        w = .43 * (1 - abs(t) ** 2.6); y = .12 + .88 * (1 - abs(t) ** 1.7)
        x = math.copysign(1, t) * w if False else math.sin(t * math.pi * .5) * .0
        P.append((t, y))
    pts = [(0, .06), (-.20, .30), (-.36, .58), (-.34, .84), (-.18, 1.0), (0, 1.0 - notch), (.18, 1.0), (.34, .84), (.36, .58), (.20, .30)]
    out = []; n = len(pts)                       # なめらかな閉曲線(Catmull-Rom)
    for i in range(n):
        p0, p1, p2, p3 = pts[i - 1], pts[i], pts[(i + 1) % n], pts[(i + 2) % n]
        for s in range(5):
            t = s / 5; q = [.5 * (2 * p1[a] + (p2[a] - p0[a]) * t + (2 * p0[a] - 5 * p1[a] + 4 * p2[a] - p3[a]) * t * t + (3 * p1[a] - p0[a] - 3 * p2[a] + p3[a]) * t**3) for a in (0, 1)]
            x, y = q; X = (x * math.cos(ang) - y * math.sin(ang)) * r; Y = (x * math.sin(ang) + y * math.cos(ang)) * r
            Y *= sq; out.append((cx + X * math.cos(tilt) - Y * math.sin(tilt), cy + X * math.sin(tilt) + Y * math.cos(tilt)))
    return out

def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))
def flower(d, x, y, r, shade):
    sq, tilt, a0 = random.uniform(.62, 1), random.uniform(0, 6.28), random.uniform(0, 6.28)
    deep, pale, line = mix((214, 92, 150), (236, 122, 172), shade), mix((240, 150, 190), (255, 222, 236), shade), mix((176, 62, 120), (214, 104, 154), shade)
    for i in range(5):
        a = a0 + i * math.tau / 5
        d.polygon(petal_pts(x, y, r, a, sq, tilt), fill=pale + (255,), outline=line + (255,), width=max(2, int(r * .035)))
        for s, t in ((.74, .30), (.55, .55), (.38, .85)): d.polygon(petal_pts(x, y, r * s, a, sq, tilt, .05), fill=mix(pale, deep, t) + (255,))
    for i in range(9):
        a = i * math.tau / 9 + a0; q = r * random.uniform(.24, .38); ex, ey = x + math.cos(a) * q, y + math.sin(a) * q * sq
        d.line((x, y, ex, ey), fill=(255, 214, 226, 255), width=max(2, int(r * .03))); d.ellipse((ex - r * .035, ey - r * .035, ex + r * .035, ey + r * .035), fill=(255, 226, 130, 255))

S = 2048; C = S // 2; im = Image.new('RGBA', (S, S)); d = ImageDraw.Draw(im)
for cy in range(2):
    for cx in range(2):
        lay = Image.new('RGBA', (C, C)); q = ImageDraw.Draw(lay); L = []
        for i in range(74):
            a, rr = random.uniform(0, 6.28), math.sqrt(random.random()) * C * .37; L.append((math.cos(a) * rr * random.uniform(.8, 1.08), math.sin(a) * rr * random.uniform(.8, 1.08)))
        for i, (x, y) in enumerate(L):
            s = min(1, i / 60 * .85 + (-y / C) * .5 + .12); flower(q, C / 2 + x, C / 2 + y, random.uniform(56, 88) * (1.05 if i > 40 else .9), max(0, s))
        im.paste(lay, (cx * C, cy * C))
finish(im, (1024, 1024), 'blossom.png', (238, 150, 190))

im = Image.new('RGBA', (512, 512)); d = ImageDraw.Draw(im); P = petal_pts(256, 26, 470, 0)
d.polygon(P, fill=(255, 206, 226, 255)); 
for s, t in ((.8, .2), (.6, .45), (.4, .8)): d.polygon(petal_pts(256, 26, 470 * s, 0, notch=.05), fill=mix((255, 206, 226), (240, 128, 176), t) + (255,))
finish(im, (128, 128), 'petal.png', (250, 180, 210))

# 葉: 左上=杉の枝、右上=低木、左下=草、右下=笹
im = Image.new('RGBA', (S, S))
def cell(cx, cy, f):
    lay = Image.new('RGBA', (C, C)); f(ImageDraw.Draw(lay)); im.paste(lay, (cx * C, cy * C))
def leaf(d, x, y, a, L, w, c):
    ux, uy = math.cos(a), math.sin(a); p = [(x, y)]
    for t, k_ in ((.25, .7), (.5, 1), (.75, .7)): p.append((x + ux * L * t - uy * w * k_, y + uy * L * t + ux * w * k_))
    p.append((x + ux * L, y + uy * L))
    for t, k_ in ((.75, .7), (.5, 1), (.25, .7)): p.append((x + ux * L * t + uy * w * k_, y + uy * L * t - ux * w * k_))
    d.polygon(p, fill=c + (255,)); d.line((x, y, x + ux * L * .9, y + uy * L * .9), fill=mix(c, (20, 50, 50), .35) + (255,), width=3)
def cedar(d):
    for b in range(9):
        a0 = -math.pi / 2 + (b - 4) * .27; ln = C * (.86 - abs(b - 4) * .07); x0, y0 = C / 2, C * .97
        for i in range(46):
            t = .12 + .88 * i / 46; x, y = x0 + math.cos(a0) * ln * t, y0 + math.sin(a0) * ln * t
            for s in (-1, 1): leaf(d, x, y, a0 + s * random.uniform(.45, .85), 86 * (1.15 - t * .7), 9, mix((38, 78, 66), (112, 156, 104), min(1, t * .7 + random.random() * .35)))
def bush(d):
    for i in range(330):
        a, r = random.uniform(0, 6.28), math.sqrt(random.random()) * C * .39; leaf(d, C / 2 + math.cos(a) * r, C / 2 + math.sin(a) * r, random.uniform(0, 6.28), random.uniform(60, 98), 20, mix((36, 74, 58), (128, 168, 96), min(1, i / 330 * .8 + random.random() * .25)))
def grass(d):
    for i in range(84):
        x = C * random.uniform(.22, .78); lean = random.uniform(-.55, .55) + (x / C - .5) * .8; hgt = C * random.uniform(.45, .95); c = mix((40, 84, 60), (150, 186, 96), random.random()); p, q = [], []
        for s in range(9): t = s / 8; w = 11 * (1 - t) + 1; X, Y = x + lean * hgt * t * t * .6, C - hgt * t; p.append((X - w, Y)); q.append((X + w, Y))
        d.polygon(p + q[::-1], fill=c + (255,))
def sasa(d):
    for i in range(62): a = random.uniform(.15, math.pi - .15); leaf(d, C / 2 + random.uniform(-.3, .3) * C, C * random.uniform(.08, .5), a, random.uniform(230, 380), 24, mix((56, 104, 70), (164, 196, 104), i / 62))
cell(0, 0, cedar); cell(1, 0, bush); cell(0, 1, grass); cell(1, 1, sasa); finish(im, (1024, 1024), 'leaves.png', (70, 110, 80))

# 妖狐の面(左右対称。上=額、下=鼻先。Aチャンネルに金模様マスクを書き出す)
M = 2048; half = Image.new('RGB', (M // 2, M), (176, 24, 34)); d = ImageDraw.Draw(half)     # x=0 が中心線
gmask = Image.new('L', (M // 2, M), 0); gd = ImageDraw.Draw(gmask)
g, w, k_ = (238, 190, 92), (252, 240, 232), (60, 8, 18)
def curve(P, c, wd):
    pts = []
    for i in range(len(P) - 1):
        p0, p1, p2, p3 = P[max(0, i - 1)], P[i], P[i + 1], P[min(len(P) - 1, i + 2)]
        for s in range(24): t = s / 24; pts.append(tuple(.5 * (2 * p1[a] + (p2[a] - p0[a]) * t + (2 * p0[a] - 5 * p1[a] + 4 * p2[a] - p3[a]) * t * t + (3 * p1[a] - p0[a] - 3 * p2[a] + p3[a]) * t**3) for a in (0, 1)))
    n = len(pts); mv = 255 if c == g else 0
    for i, (x, y) in enumerate(pts): r = wd * (.25 + .75 * math.sin(math.pi * min(1, i / n * .92 + .08))); d.ellipse((x - r, y - r, x + r, y + r), fill=c); gd.ellipse((x - r, y - r, x + r, y + r), fill=mv)
curve([(0, 300), (90, 420), (110, 560), (0, 700)], g, 16); curve([(0, 360), (46, 450), (50, 540), (0, 620)], w, 20)
curve([(150, 330), (330, 420), (520, 380), (700, 230)], w, 34); curve([(180, 440), (360, 520), (560, 490), (760, 330)], g, 15)
curve([(170, 900), (330, 830), (520, 780), (760, 640)], k_, 62); curve([(170, 960), (360, 960), (560, 880), (780, 690)], g, 16)
curve([(60, 780), (90, 1000), (80, 1250), (150, 1440)], w, 24); curve([(230, 1080), (420, 1080), (560, 1010), (700, 890)], w, 26); curve([(230, 1180), (380, 1190), (500, 1140), (600, 1060)], g, 12)
curve([(0, 1560), (90, 1600), (170, 1700)], g, 14)
full = Image.new('RGB', (M, M)); full.paste(half, (M // 2, 0)); full.paste(half.transpose(Image.FLIP_LEFT_RIGHT), (0, 0))
gfull = Image.new('L', (M, M)); gfull.paste(gmask, (M // 2, 0)); gfull.paste(gmask.transpose(Image.FLIP_LEFT_RIGHT), (0, 0))
a = np.asarray(full.resize((1024, 1024), Image.LANCZOS)).astype(float) / 255; e = np.kron(spectral(512, 1.4), np.ones((2, 2)))[..., None]
ga = np.asarray(gfull.resize((1024, 1024), Image.LANCZOS)).astype(float) / 255
save(np.dstack([np.clip(a * (.80 + .28 * e), 0, 1), ga]), 'fox_mask.png')
