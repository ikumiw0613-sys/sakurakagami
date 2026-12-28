# 灯野の里(序章)で使う画像を、数式と描画で自作する: python Tools/make_village_textures.py
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Game', 'Textures')
rng = np.random.default_rng(18); random.seed(55)

def spectral(n, beta, ax=1.0, ay=1.0, lo=1, hi=9999):
    """継ぎ目のないノイズ"""
    f = np.fft.fftfreq(n) * n; X, Y = np.meshgrid(f * ax, f * ay); r = np.hypot(X, Y); r[0, 0] = 1
    a = r ** -beta; a[(r < lo) | (r > hi)] = 0; a[0, 0] = 0
    q = np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) * a).real; l, h = np.percentile(q, [1, 99]); return np.clip((q - l) / (h - l), 0, 1)
def out(im, name): im.save(os.path.join(OUT, name)); print(name, im.size)
def arr(a, name): out(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)), name)
def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))
def ramp(t, *cs): t = np.clip(t, 0, 1)[..., None] * (len(cs) - 1); i = np.minimum(t.astype(int), len(cs) - 2)[..., 0]; c = np.array(cs, float) / 255; return c[i] + (c[i + 1] - c[i]) * (t - i[..., None])
def wrap(draw, S, box, f):
    """端をまたぐ絵を、反対側にも描く"""
    for ox in (-S, 0, S):
        for oy in (-S, 0, S):
            if box[2] + ox > 0 and box[0] + ox < S and box[3] + oy > 0 and box[1] + oy < S: f(ox, oy)

S = 1024
# 茅: 上下に流れる、細い藁の束
im = Image.new('RGB', (S, S), (96, 74, 44)); d = ImageDraw.Draw(im)
for i in range(9000):
    t = i / 9000; x, y = random.uniform(0, S), random.uniform(0, S); L = random.uniform(70, 230); a = random.gauss(0, .07); c = mix(mix((88, 66, 40), (150, 118, 70), t), (222, 188, 122), max(0, t - .35) * random.random() * 1.5)
    dx = math.sin(a) * L; w = random.choice((2, 2, 3, 4)); wrap(d, S, (x - 20, y, x + 20, y + L), lambda ox, oy: d.line((x + ox, y + oy, x + dx + ox, y + L + oy), fill=c, width=w))
a = np.asarray(im).astype(float) / 255; a *= (.80 + .34 * spectral(S, 1.3))[..., None]; arr(a, 'thatch.png')

# 木: u 方向に流れる木目。明るさだけを持ち、色は頂点から
g = spectral(S, 1.1, ax=26, ay=1, lo=6); h = spectral(S, 1.5, ax=9, ay=1, lo=2); k = spectral(S, .7, ax=60, ay=1, lo=40)
crack = np.clip((g - .80) * 7, 0, 1); v = .62 + .30 * h + .20 * k - .42 * crack; arr(np.dstack([v * 1.02, v, v * .97]), 'wood.png')

# 野の草: 上から見た、短い草の重なり
im = Image.new('RGB', (S, S), (74, 104, 40)); d = ImageDraw.Draw(im); tone = spectral(S, 1.7)
for i in range(26000):
    t = i / 26000; x, y = random.uniform(0, S), random.uniform(0, S); L = random.uniform(10, 30); a = random.uniform(0, 6.28); q = tone[int(y) % S, int(x) % S]
    c = mix(mix((66, 100, 38), (128, 160, 62), t), (186, 200, 98), max(0, q - .4) * t * 1.1); w = random.choice((1, 2, 2, 3))
    wrap(d, S, (x - L, y - L, x + L, y + L), lambda ox, oy: d.line((x + ox, y + oy, x + math.cos(a) * L + ox, y + math.sin(a) * L + oy), fill=c, width=w))
arr(np.asarray(im).astype(float) / 255, 'turf.png')

# 土の道: 踏み固めた土と小石
b = spectral(S, 1.5); f = spectral(S, .55, lo=30); a = ramp(b * .62 + f * .38, (140, 108, 82), (184, 148, 112), (214, 182, 144)); im = Image.fromarray((a * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
for i in range(900):
    x, y, r = random.uniform(0, S), random.uniform(0, S), random.uniform(1.5, 6) * random.random() + 1.5; c = random.uniform(.78, 1.12); q = tuple(int(min(255, z * c)) for z in (186, 164, 142)); e = random.uniform(.6, 1)
    wrap(d, S, (x - 9, y - 9, x + 9, y + 9), lambda ox, oy: (d.ellipse((x - r + ox + 1, y - r * e + oy + 2, x + r + ox + 1, y + r * e + oy + 2), fill=(112, 86, 68)), d.ellipse((x - r + ox, y - r * e + oy, x + r + ox, y + r * e + oy), fill=q)))
arr(np.asarray(im).astype(float) / 255, 'dirt.png')

# 地面に散った花びら(黒地に白=花びらの濃さ)。密度は地形が決める
im = Image.new('RGB', (S, S), (0, 0, 0)); d = ImageDraw.Draw(im)
for i in range(1500):
    x, y, r, a = random.uniform(0, S), random.uniform(0, S), random.uniform(8, 14), random.uniform(0, 6.28); lv = int(40 + 215 * (i / 1500)); tint = random.randint(150, 255); P = [(0, -.1), (.42, .35), (.36, .82), (.0, .72), (-.36, .82), (-.42, .35)]
    pts = [((px * math.cos(a) - (py - .4) * math.sin(a)) * r, (px * math.sin(a) + (py - .4) * math.cos(a)) * r) for px, py in P]
    wrap(d, S, (x - 16, y - 16, x + 16, y + 16), lambda ox, oy: d.polygon([(x + px + ox, y + py + oy) for px, py in pts], fill=(lv, tint, 255)))
arr(np.asarray(im).astype(float) / 255, 'litter.png')

# --- 透ける札 ---
B = 2048; C = B // 2
def finish(im, name, fill):
    """透明部分の色を埋めてから縮小する(縁の黒ずみ防止)"""
    a = np.asarray(im).astype(np.float32); al = a[..., 3:] / 255; f = 2; box = lambda q: q.reshape(B // f, f, B // f, f, -1).mean((1, 3)); pm, al = box(a[..., :3] * al), box(al)
    def blur(q):
        for ax in (0, 1): q = sum(np.roll(q, s, ax) for s in range(-6, 7)) / 13
        return q
    b, w = blur(pm), blur(al); rgb = np.where(al > .02, pm / np.maximum(al, 1e-3), np.where(w > .004, b / np.maximum(w, 1e-3), np.array(fill))); out(Image.fromarray(np.dstack([rgb, al[..., 0] * 255]).clip(0, 255).astype(np.uint8)), name)
def leaf(d, x, y, a, L, w, c, vein=.3):
    ux, uy = math.cos(a), math.sin(a); p = [(x, y)] + [(x + ux * L * t - uy * w * k_, y + uy * L * t + ux * w * k_) for t, k_ in ((.2, .65), (.45, 1), (.75, .7))] + [(x + ux * L, y + uy * L)] + [(x + ux * L * t + uy * w * k_, y + uy * L * t - ux * w * k_) for t, k_ in ((.75, .7), (.45, 1), (.2, .65))]
    d.polygon(p, fill=c + (255,)); d.line((x, y, x + ux * L * .92, y + uy * L * .92), fill=mix(c, (30, 56, 30), vein) + (255,), width=3)
def bloom(d, x, y, r, n, inner, outer, core, sq=1.0, w=.34, core_r=.24):
    a0 = random.uniform(0, 6.28)
    for i in range(n):
        a = a0 + i * math.tau / n; ex, ey = math.cos(a), math.sin(a) * sq; px, py = -ey, ex; P = [(x, y)]
        for t, k_ in ((.3, .6), (.65, 1), (.92, .7), (1, .2), (1, -.2), (.92, -.7), (.65, -1), (.3, -.6)): P.append((x + ex * r * t + px * r * w * k_, y + ey * r * t + py * r * w * k_))
        d.polygon(P, fill=mix(outer, inner, random.random() * .4) + (255,), outline=mix(outer, inner, .8) + (255,), width=2)
    q = r * core_r; d.ellipse((x - q, y - q * sq, x + q, y + q * sq), fill=core + (255,))
def blade(d, x, lean, h, w, c, base=C):
    p, q = [], []
    for s in range(9): t = s / 8; ww = w * (1 - t) ** .8 + 1; X, Y = x + lean * h * t * t * .7, base - h * t; p.append((X - ww, Y)); q.append((X + ww, Y))
    d.polygon(p + q[::-1], fill=c + (255,)); return x + lean * h * .7, base - h
def cell(im, cx, cy, f): lay = Image.new('RGBA', (C, C)); f(ImageDraw.Draw(lay)); im.paste(lay, (cx * C, cy * C))
G0, G1, G2 = (70, 112, 40), (134, 172, 62), (190, 208, 104)

def turf(d):
    for i in range(96): blade(d, C * random.uniform(.16, .84), random.uniform(-.6, .6), C * random.uniform(.35, .95), 11, mix(mix(G0, G1, random.random()), G2, max(0, i / 96 - .4) * random.random() * 1.6))
def broad(d):      # 欅などの、明るい若葉の枝先
    for i in range(420):
        a, r = random.uniform(0, 6.28), math.sqrt(random.random()) * C * .40; t = i / 420; leaf(d, C / 2 + math.cos(a) * r, C / 2 + math.sin(a) * r, random.uniform(0, 6.28), random.uniform(60, 92), 21, mix(mix((46, 82, 38), (106, 146, 54), t), (186, 200, 92), max(0, t - .55) * random.random() * 1.8))
def needles(d):    # 杉の、日を受けた枝先。細かい穂の重なり
    for b in range(120):
        t = b / 120; a, r = random.uniform(0, 6.28), math.sqrt(random.random()) * C * .30; x0, y0 = C / 2 + math.cos(a) * r, C / 2 + math.sin(a) * r; a0 = a + random.uniform(-.6, .6); ln = random.uniform(110, 190); c = mix(mix((34, 66, 40), (82, 118, 56), t), (156, 176, 84), max(0, t - .55) * random.random() * 1.6)
        for i in range(15):
            q = i / 15; x, y = x0 + math.cos(a0) * ln * q, y0 + math.sin(a0) * ln * q
            for s in (-1, 1): leaf(d, x, y, a0 + s * random.uniform(.5, .9), 46 * (1.1 - q * .6), 7, c, .2)
def azalea(d):
    for i in range(210): a, r = random.uniform(0, 6.28), math.sqrt(random.random()) * C * .39; leaf(d, C / 2 + math.cos(a) * r, C / 2 + math.sin(a) * r, random.uniform(0, 6.28), random.uniform(50, 80), 17, mix((52, 88, 42), (120, 152, 66), i / 210 * random.random()))
    for i in range(150): a, r = random.uniform(0, 6.28), math.sqrt(random.random()) * C * .38; t = i / 150; bloom(d, C / 2 + math.cos(a) * r, C / 2 + math.sin(a) * r, random.uniform(34, 48), 5, (206, 92, 150), mix((222, 118, 172), (250, 178, 214), t), (240, 150, 190), random.uniform(.65, 1), .40, .10)
im = Image.new('RGBA', (B, B)); cell(im, 0, 0, needles); cell(im, 1, 0, broad); cell(im, 0, 1, turf); cell(im, 1, 1, azalea); finish(im, 'spring.png', (112, 146, 60))

def stems(d, n, h0, h1, f, green=56):
    for i in range(green): blade(d, C * random.uniform(.14, .86), random.uniform(-.55, .55), C * random.uniform(.25, .62), 10, mix(G0, G1, random.random()))
    T = [blade(d, C * random.uniform(.24, .76), random.uniform(-.5, .5), C * random.uniform(h0, h1), 5, mix(G0, G1, .4 + .4 * random.random())) for _ in range(n)]
    for x, y in sorted(T, key=lambda p: p[1]): f(min(max(x, 90), C - 90), max(y, 90))
def daisy(d): stems(d, 15, .45, .88, lambda x, y: bloom(d, x, y, random.uniform(52, 72), 8, (226, 226, 236), (255, 255, 252), (246, 200, 70), random.uniform(.5, .95), .24))
def rape(d):
    def f(x, y):
        for i in range(15): bloom(d, x + random.gauss(0, 34), y + random.gauss(8, 34), random.uniform(20, 28), 4, (236, 190, 40), (255, 226, 74), (214, 168, 40), random.uniform(.7, 1), .42)
    stems(d, 12, .55, .88, f)
def pink(d): stems(d, 16, .35, .80, lambda x, y: bloom(d, x, y, random.uniform(44, 62), 5, (232, 140, 184), (255, 204, 226), (250, 226, 130), random.uniform(.5, .95), .40, .18))
def camellia(d):
    for i in range(130): a, r = random.uniform(0, 6.28), math.sqrt(random.random()) * C * .36; leaf(d, C / 2 + math.cos(a) * r, C / 2 + math.sin(a) * r, random.uniform(0, 6.28), random.uniform(110, 160), 38, mix((30, 66, 40), (92, 140, 62), i / 130 * (.4 + .6 * random.random())), .15)
    for i in range(5):
        a = i * 1.257 + random.uniform(-.3, .3); r = C * random.uniform(.12, .30); x, y = C / 2 + math.cos(a) * r, C / 2 + math.sin(a) * r; R = random.uniform(88, 116); bloom(d, x, y, R, 6, (196, 44, 58), (240, 104, 104), (250, 214, 96), .92, .52, .24); bloom(d, x, y, R * .66, 5, (206, 54, 64), (246, 122, 116), (250, 214, 96), .92, .5, .34)
im = Image.new('RGBA', (B, B)); cell(im, 0, 0, daisy); cell(im, 1, 0, rape); cell(im, 0, 1, pink); cell(im, 1, 1, camellia); finish(im, 'flowers.png', (130, 160, 70))

# 水鏡(手水鉢の水)と、社の鏡に映る向こう側: 月夜、鳥居、一輪も花のない枝。円の外は透明
def beyond(name, seed, torii, tint, S=512):
    Q = S * 2; r = random.Random(seed); y, x = np.mgrid[0:Q, 0:Q] / Q; g = ramp(y * 1.1, *tint); m = np.hypot(x - .66, y - .27)
    g = g + np.array([.80, .88, 1.0]) * (np.exp(-(m / .11) ** 2) * .55 + np.exp(-(m / .30) ** 2) * .20)[..., None]; g = np.where((m < .062)[..., None], np.array([.97, .98, 1.0]), g); im = Image.fromarray((np.clip(g, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for _ in range(60): a, b = r.random() * Q, r.random() * Q * .55; d.ellipse((a, b, a + 3, b + 3), fill=(190, 210, 245))
    ink = (12, 15, 38); X, Y, W = torii; w = W * Q; X *= Q; Y *= Q
    for sx in (-1, 1): d.polygon([(X + sx * w * .36 - w * .035, Y), (X + sx * w * .36 + w * .035, Y), (X + sx * w * .31 + w * .03, Y - w * .85), (X + sx * w * .31 - w * .03, Y - w * .85)], fill=ink)
    d.rectangle((X - w * .40, Y - w * .66, X + w * .40, Y - w * .60), fill=ink); d.polygon([(X - w * .58, Y - w * .95), (X, Y - w * .90), (X + w * .58, Y - w * .95), (X + w * .54, Y - w * .83), (X, Y - w * .80), (X - w * .54, Y - w * .83)], fill=ink); d.rectangle((0, Y - 2, Q, Q), fill=(16, 22, 52))
    def limb(px, py, a, L, t):
        if t < 1.2 or L < 14: return
        for _ in range(4): nx, ny = px + math.cos(a) * L / 4, py + math.sin(a) * L / 4; d.line((px, py, nx, ny), fill=ink, width=max(2, int(t))); d.ellipse((nx - t / 2, ny - t / 2, nx + t / 2, ny + t / 2), fill=ink); px, py = nx, ny; a += r.gauss(0, .10)
        for q in ((-1, 1) if r.random() < .92 else (r.choice((-1, 1)),)): limb(px, py, a + q * r.uniform(.22, .62), L * r.uniform(.66, .86), t * .66)
    limb(-20, Q * .42, -.18, Q * .27, 34); limb(Q * .10, -20, .95, Q * .20, 20)
    a = Image.new('L', (Q, Q), 0); ImageDraw.Draw(a).ellipse((4, 4, Q - 4, Q - 4), fill=255); im.putalpha(a); out(im.resize((S, S), Image.LANCZOS), name)
beyond('beyond_water.png', 4, (.60, .86, .30), ((10, 20, 58), (24, 52, 110), (46, 88, 150)))
beyond('beyond_mirror.png', 9, (.52, .84, .34), ((14, 22, 66), (34, 58, 128), (84, 112, 178)))
