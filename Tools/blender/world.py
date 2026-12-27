# 地形・石畳・遠い山・滝・石段の縁・歩ける面と、置き物の配置(layout.json)
import sys, os, json; sys.path.insert(0, os.path.dirname(__file__)); from common import *; import garden_plan as G
MOSS, ROCK, SOIL = hexc('#5C8440'), hexc('#6C7790'), hexc('#3B4456')
CX, W0, TOP = -4.0, 4.6, 16.53                             # 石段の中心・半幅・上の高さ
STEPS, y, z = [], 29.0, 0.0
for fl in range(3):
    for i in range(29): z += TOP / 87; STEPS.append((y, z)); y += .34
    if fl < 2: y += 2.5
YT = y
RY = [28.9] + [s[0] for s in STEPS] + [YT, 200]; RZ = [0] + [s[1] for s in STEPS] + [TOP, TOP]
def noise2(x, y, s, o=4, seed=0): f = np.vectorize(lambda a, b: mn.fractal(Vector((a * s + seed, b * s - seed, seed * .3)), .5, 2, o)); return f(x, y)
def height(x, y):
    x, y = np.asarray(x, float), np.asarray(y, float); n, n2 = noise2(x, y, .035, 4, 5), noise2(x, y, .16, 3, 9)
    d = np.hypot(np.maximum(np.maximum(-34.5 - x, x - 34.5), 0), np.maximum(np.maximum(-26 - y, y - 31), 0)); hills = np.where(d > 0, 1.5 * sstep(0, 3.5, d) + np.maximum(d - 3, 0) * .30 * (1 + n * .9) + n2 * .7 * sstep(0, 5, d), -.38 + n2 * .05); hills = np.minimum(hills, 30 + n * 14)
    edge = 38.5 + n2 * 2.2 + 3.0 * np.exp(-((x + 19) / 3.2) ** 2); left = TOP * sstep(0, 5.0, y - edge); right = TOP * sstep(33, 61, y + n * 5 + n2 * 1.5) ; hill = np.where(x < CX, left, right); m = sstep(44, 32, np.abs(x + 2)); hill = hill * m + hills * (1 - m)
    h = np.where(y > 31, np.maximum(hill, hills * (1 - m * sstep(31, 36, y) * sstep(60, 44, y) * (x < CX))), hills)
    pool = sstep(9, 6, np.abs(x + 19)) * sstep(40.5, 38.0, y) * (y > 28); h = lerp(h, -.5, pool)
    pl = sstep(36, 28, np.abs(x + 4)) * sstep(60, 63, y) * sstep(108, 98, y); h = lerp(h, TOP - .03, pl)
    ry = np.interp(y, RY, RZ) - .42; c = sstep(W0 + 2.6, W0 + .7, np.abs(x - CX)) * (y > 28.5) * (y < YT + .5); return lerp(h, np.minimum(ry, TOP - .1), c)
def dry(x, y): n = noise2(x, y, .22, 3, 2); return 1 - sstep(-1.3, 1.3, np.maximum(np.asarray(x) + .6, np.asarray(y) - 1.2) + n * 4.0)
def walk(x, y): return lerp(lerp(-.085, .045, dry(x, y)), G.POND['z'], G.pond(x, y))   # 幻の橋のまわりだけ少し深い
def gridmesh(xs, ys, Z, colf, mat, name, ao=None):
    X, Y = np.meshgrid(xs, ys); P = np.stack([X, Y, Z], -1); gx = np.gradient(Z, axis=1) / np.gradient(X, axis=1); gy = np.gradient(Z, axis=0) / np.gradient(Y, axis=0); N = np.stack([-gx, -gy, np.ones_like(Z)], -1); N /= np.linalg.norm(N, axis=-1)[..., None]
    m = len(xs); i, j = np.meshgrid(np.arange(len(ys) - 1), np.arange(m - 1), indexing='ij'); a = (i * m + j).ravel(); T = np.vstack([np.stack([a, a + 1, a + m + 1], 1), np.stack([a, a + m + 1, a + m], 1)]); k = Kit(); v = P.reshape(-1, 3); k.raw(v, N.reshape(-1, 3), colf(v, N.reshape(-1, 3)), v[:, :2], T, mat); k.save(name)
def terrain():
    xs = np.unique(np.concatenate([np.arange(-150, -46, 4), np.arange(-46, 46, 1.25), np.arange(46, 151, 4)])); ys = np.unique(np.concatenate([np.arange(-130, -30, 4), np.arange(-30, 66, 1.25), np.arange(66, 175, 3.5)])); X, Y = np.meshgrid(xs, ys); Z = height(X, Y)
    def col(v, n):
        t = noise2(v[:, 0], v[:, 1], .5, 3); s = sstep(.62, .80, n[:, 2] + t * .15)[:, None]; g = lerp(MOSS * .72, MOSS * 1.12, np.clip(t + .5, 0, 1)[:, None]); c = lerp(ROCK[None], g, s); inn = ((np.abs(v[:, 0]) < 34.5) & (v[:, 1] > -26) & (v[:, 1] < 31))[:, None]; pl = ((np.abs(v[:, 0] + 4) < 27) & (v[:, 1] > YT - 1) & (v[:, 1] < 96))[:, None]
        return np.where(inn, SOIL, np.where(pl, hexc('#A9A7A4') * (1 + .15 * t[:, None]), c))
    gridmesh(xs, ys, Z, col, 'ground', 'terrain')
    gx, gy = np.arange(-35, 36, 1.0), np.arange(-27, 30.1, 1.0); GX, GY = np.meshgrid(gx, gy); gridmesh(gx, gy, walk(GX, GY), lambda v, n: np.ones((len(v), 3)), 'none', 'walk')
def mountains():
    th = np.linspace(0, tau, 241); rs = np.linspace(165, 470, 26); T, R = np.meshgrid(th, rs); X, Y = np.cos(T) * R, np.sin(T) * R + 20
    f = np.vectorize(lambda a, b: mn.hetero_terrain(Vector((a * .011, b * .011, 4.2)), .9, 2.1, 6, .55)); g = np.vectorize(lambda a, b: 1 - abs(mn.fractal(Vector((a * .009, b * .009, 1.7)), .55, 2.1, 5)) * 2.1)
    r = np.clip(g(X, Y), 0, 1.2); r[:, -1] = r[:, 0]; H = (8 + 112 * sstep(165, 420, R)) * (.25 + .85 * r ** 1.6) * (.75 + .35 * np.sin(T * 3 + 1.0) + .18 * np.sin(T * 7)) - 6; H[:, -1] = H[:, 0]
    H = (H + 6) * .95 * sstep(470, 372, R) - 6; P = np.stack([X, Y, H], -1).reshape(-1, 3); m = len(th); i, j = np.meshgrid(np.arange(len(rs) - 1), np.arange(m - 1), indexing='ij'); a = (i * m + j).ravel(); Q = np.vstack([np.stack([a, a + m + 1, a + 1], 1), np.stack([a, a + m, a + m + 1], 1)]); fn = np.cross(P[Q[:, 1]] - P[Q[:, 0]], P[Q[:, 2]] - P[Q[:, 0]])
    if fn[:, 2].sum() < 0: Q = Q[:, ::-1]; fn = -fn
    N = np.zeros_like(P); [np.add.at(N, Q[:, c], fn) for c in range(3)]; k = Kit(); t = noise2(P[:, 0], P[:, 1], .03, 4)[:, None]; k.raw(P, N, np.clip(lerp(hexc('#3E5A6E'), hexc('#6A8296'), np.clip(t + .5, 0, 1)), 0, 1), None, Q, 'mount'); k.save('mountains')
def slabs(seed, x0, x1, y0, y1, zfn, qfn, name, skip=lambda x, y: False):
    rng = np.random.default_rng(seed); ch = {}; y = y0
    while y < y1:
        dy = rng.uniform(.75, 1.2); x = x0 - rng.uniform(0, 1.0)
        while x < x1:
            dx = rng.uniform(.95, 1.95); cx, cy = x + dx / 2, y + dy / 2; g = rng.uniform(.012, .032); q = float(qfn(cx, cy)); hw, hd = dx / 2 - g, dy / 2 - g
            if skip(cx, cy) or (q < .3 and rng.random() < .035): x += dx; continue
            z = float(zfn(cx, cy)) + rng.uniform(-.016, .012); tilt = rng.uniform(-.006, .006, 2); r = rng.uniform(.04, .12); cs = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; ring = []
            for a, (sx, sy) in enumerate(cs):
                j = rng.uniform(0, .05, 2); px, py = sx * (hw - j[0]), sy * (hd - j[1]); ring += [(px - sx * r * (a % 2 == 1), py - sy * r * (a % 2 == 0)), (px - sx * r * (a % 2 == 0), py - sy * r * (a % 2 == 1))]
            ring = np.array(ring); V, N, C, T = [], [], [], []; base = lerp(hexc('#737D92'), hexc('#8F98AB'), rng.random()) * rng.uniform(.88, 1.08); ms = rng.random() < .30 + .25 * q
            for lvl, (s, dz, nz, ao, br) in enumerate(((.0, .0, 1, 1, 1), (.965, -.003, .95, .97, 1.10), (1.0, -.026, .40, .60, .9), (1.0, -.22, 0, .25, .7))):
                for p in (ring if lvl else np.zeros((1, 2))):
                    q2 = p - np.sign(p) * (1 - s) * .8; o = p / (np.linalg.norm(p) + 1e-6); w = np.array([cx + q2[0], cy + q2[1], z + dz + q2 @ tilt]); V.append(w); n_ = np.array([*(o * math.sqrt(max(0, 1 - nz * nz))), nz]); N.append(n_)
                    mo = np.clip(n3(w, .9, 3, 4) * 1.6 + (.15 if ms else -.45) + (s > .9) * .25, 0, 1) * (lvl > 0); C.append((*lerp(base * br, MOSS * rng.uniform(.8, 1.05), mo * (.4 + .6 * q)), ao))
            for l in range(3):
                b = 1 + (l - 1) * 8
                for i in range(8):
                    if l == 0: T.append((0, 1 + i, 1 + (i + 1) % 8))
                    else: T += [(b + i, b + 8 + i, b + 8 + (i + 1) % 8), (b + i, b + 8 + (i + 1) % 8, b + (i + 1) % 8)]
            ch.setdefault((int((cx - x0 + 3) // 24), int((cy - y0 + 1) // 19)), []).append((V, N, C, T)); x += dx
        y += dy
    for key, L in ch.items():
        k = Kit(); 
        for V, N, C, T in L: k.raw(V, N, C, np.array(V)[:, :2], T, 'paving')
        k.save(name + '_%d_%d' % key)
def paving():
    slabs(12, -33.0, 33.5, -25.0, 28.6, walk, dry, 'paving')
    slabs(5, -30.5, 23, YT + 1.0, 97, lambda x, y: TOP + .0, lambda x, y: .75, 'plaza', lambda x, y: (abs(x - CX) < 13.5 and 73.5 < y < 93.5) or (abs(abs(x - CX) - 17.5) < 5.2 and 79.5 < y < 90.5) or y > 74 + 4 * math.sin(x * .3))
def misc():
    k = Kit(); S = hexc('#8E95A2'); fl = [(29.0, 0), (29 + 29 * .34 + 2.5, TOP / 3), (29 + 58 * .34 + 5, TOP * 2 / 3)]
    for y0, z0 in fl:                                     # 石段の袖石
        for s in (-1, 1):
            x = CX + s * (W0 + .28); L, H = 29 * .34, TOP / 3; V = [(x + a * .26, y0 + b * L, z0 + b * H + c) for b in (0, 1) for a in (-1, 1) for c in (-1.2, .52)]; k.mesh(V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (1, 5, 7, 3), (0, 2, 6, 4)], 'stone', S, bevel=.05, dens=.8, noise=.02)
            k.box((x, y0 + .1, z0 + .35), (.8, .8, 1.5), 'stone', S * 1.03, .05, dens=.4); k.box((x, y0 + .1, z0 + 1.18), (1.0, 1.0, .22), 'stone', S * 1.05, .05, taper=.75)
    for y0, z0 in ((29 + 29 * .34, TOP / 3), (29 + 58 * .34 + 2.5, TOP * 2 / 3)): k.box((CX, y0 + 1.25, z0 - .6), (2 * W0 + 1.1, 2.55, 1.2), 'stone', S * .97, .03, dens=1.2)
    k.ao(1.2, 14); k.save('stairs')
    k = Kit(); V, N, U, C = [], [], [], []; m, n = 13, 40                    # 滝
    for i in range(n):
        t = i / (n - 1); z = 13.6 * (1 - t) ** .92 - .05; yy = 42.8 - 4.6 * (1 - (1 - min(t * 2.6, 1)) ** 2) - t * .9; w = lerp(1.7, 2.9, t)
        for j in range(m): u = j / (m - 1) * 2 - 1; V.append((-19 + u * w + math.sin(z * .6) * .15, yy + .35 * u * u - .18 * math.sin(u * 7 + z), z)); N.append((u * .4, -1, .25)); U.append((u * .5 + .5, t)); C.append((1, 1, 1, 1 - abs(u) ** 3))
    a = np.array([i * m + j for i in range(n - 1) for j in range(m - 1)]); k.raw(V, N, C, U, np.vstack([np.stack([a, a + m, a + 1], 1), np.stack([a + 1, a + m, a + m + 1], 1)]), 'fall'); k.save('waterfall')
def layout():
    rng = np.random.default_rng(77); I = {}; h = lambda x, y: float(height(x, y))
    def put(m, x, y, z=None, r=0, s=1.0): I.setdefault(m, []).append([round(float(q), 3) for q in (x, h(x, y) if z is None else z, y, r, s)])
    put('torii', 9.5, 15.5, 0, -7)
    LT = [(-10.2, 3.6), (-4.6, 9.8), (1.3, 17.5), (17.8, 7.0), (18.5, 21.5), (-13.0, 16.5), (-10.4, 26.8), (2.4, 26.8), (24.5, -4), (-19, -9), (8, -14), (-7, -16)]
    for x, y in LT: put('lantern', x, y, -.05, rng.uniform(-5, 5), 1.0)
    for y0, z0 in ((29 + 29 * .34 + 1.25, TOP / 3), (29 + 58 * .34 + 3.75, TOP * 2 / 3), (YT + 1.0, TOP)):
        for s in (-1, 1): put('lantern', CX + s * (W0 + 1.35), y0, z0 + .0, 0, .95)
    for s in (-1, 1):
        for y in (68.5, 74): put('lantern', CX + s * 6.2, y, TOP, 0, 1.0)
    put('shrine', CX, 83.5, TOP - .05); put('hokora', -30.5, 58, h(-30.5, 58) + .1, 20, 1.2) ; put('hokora', 21, 60, h(21, 60) + .5, -25, 1.25); put('hokora', -15.5, 47.5, h(-15.5, 47.5) + .2, 12, .85)
    for x in np.arange(-32, 33, 4.0):
        if not (-10 < x < 2): put('fence', x, 28.9, -.1)
        put('fence', x, -25.2, -.1)
    for y in np.arange(-23, 28, 4.0): put('fence', -34, y, -.1, 90); put('fence', 34, y, -.1, 90)
    for x in np.arange(-31, 24, 4.0):
        if not (-11 < x < 3): put('fence', x, YT + .4, TOP - .1)
    SK = [('sakura2', -12.2, -1.2, 8, 1.18), ('sakura0', 21.0, .5, 150, 1.12), ('sakura1', 27, 9, 40, 1.2), ('sakura0', 25.5, 17.5, 200, 1.25), ('sakura1', -20.5, 8.5, 90, 1.2), ('sakura0', -26.5, 17, 20, 1.3), ('sakura1', -19, 25.2, 250, 1.1), ('sakura0', 29, 25.5, 170, 1.2), ('sakura2', -28, -2, 70, 1.1), ('sakura0', -25, -14, 300, 1.2), ('sakura1', 26, -13, 130, 1.25), ('sakura0', 9, -21.5, 230, 1.15), ('sakura1', -9, -21, 10, 1.2), ('sakura0', 5.6, 27.0, 60, .85)]
    for m, x, y, r, s in SK: put(m, x, y, -.12, r, s)
    for x, y in ((-24, 67), (16.5, 67), (-27, 76), (20, 78), (7, 50), (12, 57), (-13.5, 57.5), (-25, 52), (9, 41), (19, 47), (-33, 45)): put(['sakura0', 'sakura1'][int(rng.integers(2))], x, y, None, rng.uniform(0, 360), rng.uniform(.95, 1.25))
    free = lambda x, y: not (abs(x) < 37 and -28 < y < 33) and not (-13 < x < 15 and 20 < y < 58) and not (abs(x - CX) < 9 and y < 100 and y > 20) and not (abs(x + 4) < 27 and 61 < y < 98) and not (abs(x + 19) < 7.5 and y < 48 and y > 20) and all(math.hypot(x - a, y - b) > 5 for a, b in ((-30.5, 58), (21, 60), (-15.5, 47.5)))
    c = 0
    while c < 430:
        x, y = rng.uniform(-125, 125), rng.uniform(-105, 160)
        if free(x, y) and min(abs(x) - 34, 99) + 0 > -999 and rng.random() < (1.0 if math.hypot(x, y - 20) < 95 else .55): put('cedar%d' % rng.integers(2), x, y, h(x, y) - .4, rng.uniform(0, 360), rng.uniform(.75, 1.5)); c += 1
    c = 0
    while c < 330:
        x, y = rng.uniform(-48, 48), rng.uniform(-40, 66)
        if free(x, y): put('bush', x, y, h(x, y) - .1, rng.uniform(0, 360), rng.uniform(.8, 2.0)); c += 1
    spots = [(p[0], p[2]) for m in ('sakura0', 'sakura1', 'sakura2') for p in I[m]] + [tuple(q) for q in LT]
    c = 0
    while c < 2600:
        if rng.random() < .07: a = spots[rng.integers(len(spots))]; r, t = .55 + abs(rng.normal()) * .35, rng.uniform(0, 6.3); x, y = a[0] + math.cos(t) * r, a[1] + math.sin(t) * r; zz = max(-.06, h(x, y))
        else:
            x, y = rng.uniform(-44, 44), rng.uniform(-36, 62)
            if not free(x, y): continue
            zz = h(x, y)
        put('grass', x, y, zz - .03, rng.uniform(0, 360), rng.uniform(.7, 1.5)); c += 1
    for i in range(46):                                   # 崖と滝まわりの岩
        x = rng.uniform(-36, -10.5)
        if abs(x + 19) < 3.4: continue
        y = 40.5 + rng.uniform(-1.6, 2.4); z = rng.uniform(-.5, 12.5); put('rock%d' % rng.choice([2, 3]), x, y + z * .13, z, rng.uniform(-35, 35), rng.uniform(1.3, 2.5))
    for x, y, z, s in ((-23.6, 40.6, 3, 2.6), (-14.6, 40.4, 3, 2.5), (-23.2, 41.5, 9, 2.4), (-14.9, 41.6, 9, 2.3), (-22.3, 37.6, 0, 1.3), (-16, 37.3, 0, 1.2), (-19.4, 36.6, -.35, .8), (-25.5, 36, 0, 1.6), (-12.6, 35.8, 0, 1.5)): put('rock%d' % rng.choice([0, 1, 2]), x, y, z, rng.uniform(0, 360), s)
    for i in range(60):
        x, y = rng.uniform(-44, 44), rng.uniform(-36, 60)
        if free(x, y): put('rock%d' % rng.integers(4), x, y, h(x, y) - .2, rng.uniform(0, 360), rng.uniform(.6, 1.7))
    for x, y, s in ((13.6, -5.8, .9), (15.0, -5.0, .6), (-14.7, 5.2, .8), (30, 14, 1.2), (-30, 9, 1.1), (17.5, 11, .6), (-16, -5, .55), (23, 3, .7)): put('rock%d' % rng.integers(2), x, y, -.1, rng.uniform(0, 360), s)
    json.dump({'steps': [round(float(q), 4) for y, z in STEPS for q in (CX, z - .03, y, 0, 1)], 'items': [{'name': k_, 'p': [q for r in v for q in r]} for k_, v in I.items()], 'top': TOP, 'yTop': YT}, open(os.path.join(OUT, 'layout.json'), 'w')); print('MODEL layout', {a: len(b) for a, b in I.items()})
reset(); [globals()[a]() for a in sys.argv[sys.argv.index('--') + 1:]]
