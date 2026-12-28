# 灯野の里の見取り図: 川・道・丘・石段と、歩ける範囲。地形・建物・草花・進行が、すべてこの寸法を使う
# 座標は x=東, y=北, z=上(m)。木橋の中心が原点で、川の水面が z=0。
# 同梱資料の 03_anchors.json を 0.5 倍にし、橋の南端から鳥居と一本桜が同時に見えるよう、桜を西へ寄せた。
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
CHERRY, HOME, TORII, BASIN, SHRINE = (24.5, 23.6), (-14.6, -30.0), (-11.0, 24.2), (-22.6, 38.6), (-17.6, 43.2)
DROP = .55                                                  # 岸を低くして、道から水面がよく見えるようにした分
BRIDGE_Z = 1.42 - DROP
def noise2(x, y, s, o=4, seed=0): return np.vectorize(lambda a, b: mn.fractal(Vector((a * s + seed, b * s - seed, seed * .3)), .5, 2, o))(x, y)
def river(x): return -2.5 * np.sin(np.asarray(x, float) / 13)
def width(x): return 6.0 + .6 * np.sin(np.asarray(x, float) * .13 + 1.2)
def bank(x, y):
    """川岸からの距離。川の中は負。北は正、南も正"""
    c = river(x); s = -2.5 / 13 * np.cos(np.asarray(x, float) / 13); return np.abs(y - c) / np.sqrt(1 + s * s) - width(x)
def poly(x, y, P):
    """折れ線までの距離と、折れ線に沿った道のり"""
    x, y = np.asarray(x, float), np.asarray(y, float); best, at, L = np.full(x.shape, 1e9), np.zeros(x.shape), 0.0
    for (ax, ay), (bx, by) in zip(P[:-1], P[1:]):
        dx, dy = bx - ax, by - ay; l = math.hypot(dx, dy); t = np.clip(((x - ax) * dx + (y - ay) * dy) / (l * l), 0, 1); d = np.hypot(x - ax - dx * t, y - ay - dy * t); m = d < best; best = np.where(m, d, best); at = np.where(m, L + t * l, at); L += l
    return best, at
def smooth(P, n=8):
    P = [np.array(p, float) for p in P]; out = []
    for i in range(len(P) - 1):
        a, b, c, d = P[max(0, i - 1)], P[i], P[i + 1], P[min(len(P) - 1, i + 2)]
        for s in range(n): t = s / n; out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t**3)))
    return out + [tuple(P[-1])]
# 道: (折れ線, 半幅)
ROADS = {k: (smooth(p), w) for k, (p, w) in {
    'home': ([(-9.2, -29.5), (-6.6, -26.5), (-3.2, -21.5), (-.6, -15), (0, -7)], 1.6),
    'yard': ([(-2.6, -17.5), (-1.2, -13)], 3.0),
    'south': ([(-1.5, -17.5), (6, -20.5), (14, -21)], 1.2),
    'east': ([(0, 6.5), (.4, 10), (3.6, 13.6), (10, 15.2), (14.6, 16.2), (18.6, 18.2)], 1.6),
    'back': ([(18.8, 18.6), (15.6, 23.4), (11.6, 26.4), (5.5, 24.6), (-1, 19.4), (-6.5, 16.2), (-11, 15.4)], 1.5),
    'short': ([(.4, 9.5), (-2.4, 12.4), (-6.5, 14.6), (-11, 15.6)], 1.5),
    'laundry': ([(-9.5, 15.2), (-13.6, 12.2)], 1.1),
    'north': ([(11.6, 26.4), (13, 34), (10, 44), (14, 58), (9, 74), (16, 100)], 1.2),
    'terrace': ([(-13, 27.6), (-10.6, 25.5)], 2.2) }.items()}
# 石段: (下, 上, 段の数, 半幅)。下と上は (x, y, z)
FLIGHTS = [((-11.0, 17.4, 1.07), (-11.0, 22.6, 2.87), 11, 2.1), ((-13.0, 28.4, 2.95), (-17.2, 36.0, 5.95), 18, 1.8), ((3.7, 5.9, .04), (3.7, 8.5, .83), 7, .85)]
def ramp(x, y, f):
    (ax, ay, az), (bx, by, bz), n, w = f; dx, dy = bx - ax, by - ay; l = math.hypot(dx, dy); t = ((x - ax) * dx + (y - ay) * dy) / (l * l); s = np.abs((x - ax) * dy - (y - ay) * dx) / l; return t, s, az + (bz - az) * np.clip(t, 0, 1)
FLATS = [((-9.2, -11.6), 5.0, 1.46), (HOME, 6.8, 1.95), ((-19.2, 13.8), 4.6, 1.62), ((17.5, -24.5), 5.5, 1.7)]   # 家の敷地
HOUSES = [('house0', -9.2, -11.6, 1.44, 90, 1.0), ('house1', HOME[0], HOME[1], 1.93, 90, 1.0), ('house2', -19.6, 14.0, 1.60, 118, 1.0), ('house2', 17.5, -24.5, 1.68, -40, 1.05)]
# 歩ける範囲。見えない壁で囲む
BOUND = [(-22, -38), (-4, -38.5), (4, -31), (11, -27), (15, -18), (22, -14), (24, -4), (38, -5), (39, 12), (38, 31), (30, 36), (16, 35), (3, 30.5), (-4.5, 26.5), (-7.4, 27.5), (-12.2, 36), (-12.6, 48), (-27.5, 48), (-28, 32), (-20.5, 29), (-15.6, 26.6), (-15.6, 19.5), (-27, 20), (-27.5, 5), (-26, -6), (-22, -9), (-22, -38)]
STEP_T = 1.35                                                # 棚田の1段の高さ
def valley(x, y): return np.maximum(y - 39, 0) * .105 + np.maximum(y - 54, 0) * .085 + np.maximum(x - 46, 0) * .06 + np.maximum(-y - 34, 0) * .02
def terraced(x, y):
    """棚田: ゆるい谷を段に刻む。返すのは高さと、段の中での位置(0〜1)"""
    e = valley(x, y) + (noise2(x, y, .013, 2, 21) * 1.7 + noise2(x, y, .05, 2, 4) * .25) * sstep(40, 60, np.maximum(y, x)); q = np.maximum(e, 0) / STEP_T; f = q - np.floor(q); return (np.floor(q) + sstep(.80, .97, f)) * STEP_T, f, np.floor(q)
def field(x, y): return sstep(38, 43, np.maximum(y, x - 3)) * sstep(-6, 2, x - np.maximum(y - 60, 0) * -.12) * (y > -30)
def height(x, y):
    x, y = np.asarray(x, float), np.asarray(y, float); n, n2 = noise2(x, y, .035, 4, 5), noise2(x, y, .17, 3, 9); b = bank(x, y); north = y > river(x)
    base = np.where(north, 1.38 + .020 * np.clip(y - 7, 0, 30), 1.40 + .020 * np.clip(-y - 8, 0, 26)) + n2 * .07 * sstep(1, 6, b)
    r = np.hypot((x - CHERRY[0]) / 1.25, y - CHERRY[1]); base += 2.25 * sstep(14.0, 2.5, r)                                     # 桜の丘
    w = np.maximum.reduce([(-26 - x) * (1 + .3 * n), (-39 - y), np.where((x < 2) & (y > 40), np.minimum(y - 46, (2 - x) * .8), 0), np.where(y < 0, (x - 24) * .8 - np.maximum(y + 12, 0) * 3, 0), np.zeros_like(x)]); wood = np.minimum(np.maximum(w, 0) * .30 * (1 + n * .8) + n2 * .5 * sstep(0, 5, w), 24 + n * 12) * sstep(1.5, 17, b)     # まわりの森の斜面
    side = sstep(-5.0, -8.6, x - np.maximum(y - 26, 0) * .1) * sstep(-34, -27, x); knoll = 1.62 + 1.86 * sstep(17.0, 22.6, y) + 3.02 * sstep(28.4, 36.0, y - (x + 15.1) * -.553 * .5); h = base + (np.maximum(knoll, base) - base) * side * (y > 14)
    tz, _, _ = terraced(x, y); fm = field(x, y); h = lerp(h, 1.9 + tz, fm); h = h + wood * (1 - fm)
    for (cx, cy), R, z in FLATS: h = lerp(h, z, sstep(R + 2.6, R - .6, np.hypot(x - cx, y - cy)))
    h = lerp(h, 6.5, sstep(8.6, 6.4, np.hypot(x + 19.6, y - 41.6))); h = lerp(h, 3.46, sstep(3.0, 1.9, np.hypot(x + 11.8, y - 25.6)))
    for f in FLIGHTS: t, s, z = ramp(x, y, f); c = sstep(f[3] + 1.1, f[3] + .1, s) * (t > -.02) * (t < 1.03); h = lerp(h, z - .26 + DROP, c)
    for k, zz in (('short', 0), ('back', 0)): d, _ = poly(x, y, ROADS[k][0]); h = lerp(h, h - n2 * .07, sstep(2.4, 1.2, d))
    h = h - DROP; bed = -1.0 + n2 * .22; wall = sstep(-1.5, .55, b - n2 * .35); h = lerp(bed, h, wall); far = sstep(26, 60, np.abs(x)); return lerp(h, np.where(b < 6, lerp(bed, h, sstep(-1.5, 5, b)), h), far)
def dirt(x, y):
    """道の土の濃さ 0〜1"""
    n = noise2(x, y, .55, 3, 2) * .55; m = np.zeros(np.shape(x))
    for k, (P, w) in ROADS.items(): d, at = poly(x, y, P); m = np.maximum(m, sstep(w + .45, w - .55, d + n * (1.0 if k != 'yard' else 1.4)))
    m = np.maximum(m, sstep(5.2, 3.4, np.hypot(x + 19.4, y - 40.6) + n)); return m * (bank(x, y) > .25)
def covered(x, y, pad=0.0):
    """家・石段・橋・丘の上の敷物など、草を生やさない所"""
    m = np.zeros(np.shape(x), bool)
    for (cx, cy), R, z in FLATS: m |= np.hypot(x - cx, y - cy) < R * .74 + pad
    for f in FLIGHTS: t, s, z = ramp(x, y, f); m |= (s < f[3] + .35 + pad) & (t > -.08) & (t < 1.06)
    m |= np.hypot(x - SHRINE[0], y - SHRINE[1]) < 3.4 + pad; m |= np.hypot(x - BASIN[0], y - BASIN[1]) < 1.2 + pad; m |= np.hypot(x - CHERRY[0] - .4, y - CHERRY[1]) < 2.2 + pad; m |= (np.abs(x - CHERRY[0] + 4.0) < 1.5 + pad) & (np.abs(y - CHERRY[1] + 4.4) < 1.2 + pad); return m
