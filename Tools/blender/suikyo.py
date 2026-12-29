# 第二章「水鏡の迷宮」: 地形・水面・見えない囲い・大水門・水車・水没回廊・地下水路・飛び石・小物と、配置(suikyo.json)
# 置き場所の決まっている大きな物は、盆地の座標のまま書き出す。寸法は suikyo_plan.py が持つ
import json, sys, os; sys.path.insert(0, os.path.dirname(__file__)); from suikyo_plan import *; from foliage import *
import importlib.util
_a = sys.argv; sys.argv = ['x', '--']; _s = importlib.util.spec_from_file_location('village', os.path.join(os.path.dirname(__file__), 'village.py')); v = importlib.util.module_from_spec(_s); _s.loader.exec_module(v); sys.argv = _a   # 里の部品(板・丸太・縄)を借りる
plank, log, rope, stone_col, WOOD, OLD, POST, LOG, STONE, MOSS, STRAW = v.plank, v.log, v.rope, v.stone_col, v.WOOD, v.OLD, v.POST, v.LOG, v.STONE, v.MOSS, v.STRAW
WET = hexc('#6E6256'); GOLD = hexc('#E8B94A'); IRON = hexc('#3E4048'); PALE = hexc('#D9D2C2'); RED = hexc('#B0483C')
def rock(k, c, d, rot=0, bevel=.07, noise=.07, dens=.7, mat='rock2', col=stone_col, **q): k.box(c, d, mat, col, bevel, rot=rot, dens=dens, noise=noise, nscale=1.7, **q)
class Walk:
    """当たりだけの面。歩ける坂と、箱"""
    def __init__(s): s.V, s.T = [], []
    def quad(s, a, b, c, d): n = len(s.V); s.V += [a, b, c, d]; s.T += [(n, n + 1, n + 2), (n, n + 2, n + 3)]
    def box(s, x0, x1, y0, y1, z0, z1):
        p = [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
        for f in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)): s.quad(*(p[i] for i in f))
    def ramp(s, a, b, w, thick=.5):
        """a から b へ下りる(上る)坂。w は半幅"""
        a, b = np.array(a, float), np.array(b, float); d = b - a; d[2] = 0; d /= np.linalg.norm(d); o = np.array([d[1], -d[0], 0]) * w; t = np.array([0, 0, thick])
        p = [a + o, b + o, b - o, a - o]; q = [x - t for x in p]; s.quad(*p); s.quad(*q[::-1])
        for i in range(4): j = (i + 1) % 4; s.quad(q[i], q[j], p[j], p[i])
    def save(s, name): k = Kit(); V = np.array(s.V, float); k.raw(V, np.tile([0, 0, 1.0], (len(V), 1)), (1, 1, 1), None, s.T, 'plain'); k.save(name)
def grid(xs, ys, Z, keep=None):
    m = len(xs); i, j = np.meshgrid(np.arange(len(ys) - 1), np.arange(m - 1), indexing='ij'); i, j = i.ravel(), j.ravel()
    if keep is not None: q = keep[i, j]; i, j = i[q], j[q]
    a = i * m + j; return np.vstack([np.stack([a, a + 1, a + m + 1], 1), np.stack([a, a + m + 1, a + m], 1)]), np.concatenate([i, i]), np.concatenate([j, j])

# ---- 地形 -----------------------------------------------------------------
NX, NY = 4, 3                                                # 描く区画の数
def lines(lo, hi, a, b, step, holes):
    q = np.concatenate([np.arange(lo, a, 6), np.arange(a, b, step), np.arange(b, hi + 6, 6)]); q = np.array([c for c in q if all(abs(c - h) > step * .4 for h in holes)] + list(holes)); return np.unique(np.round(q, 3))
def ground():
    xs = lines(-236, 230, -140, 128, 1.3, [h for H in HOLES for h in H[:2]]); ys = lines(-206, 214, -126, 112, 1.3, [h for H in HOLES for h in H[2:]]); X, Y = np.meshgrid(xs, ys); Z = height(X, Y)
    dx, dy = np.gradient(Z, xs, axis=1), np.gradient(Z, ys, axis=0); N = np.stack([-dx, -dy, np.ones_like(Z)], -1); N /= np.linalg.norm(N, axis=2)[..., None]
    x, y, z = X.ravel(), Y.ravel(), Z.ravel(); n = N.reshape(-1, 3); t = noise2(x, y, .07, 3, 2); g = lerp(np.array([.66, .78, .62]), np.array([.98, 1.0, .82]), np.clip(t + .5, 0, 1)[:, None]); wood = sstep(5, 16, z - 5)[:, None] * sstep(92, 112, np.hypot((x + 5) / 1.16, y + 6))[:, None]; g = lerp(g, np.array([.50, .66, .52]), wood)
    # くぼみほど暗く
    s = np.zeros_like(Z)
    for d in (2, 5): s += (np.roll(Z, d, 0) + np.roll(Z, -d, 0) + np.roll(Z, d, 1) + np.roll(Z, -d, 1)) / 4 - Z
    ao = np.clip(1 - .16 * np.maximum(s, 0), .45, 1).ravel(); c = np.hstack([g, ao[:, None]]); uv = np.stack([worn(x, y), dried(x, y) * sstep(2.9, 2.0, z)], 1); P = np.stack([x, y, z], 1)
    cx, cy = (xs[:-1] + xs[1:]) / 2, (ys[:-1] + ys[1:]) / 2; keep = np.ones((len(ys) - 1, len(xs) - 1), bool)
    for x0, x1, y0, y1 in HOLES: keep &= ~((cx[None] > x0) & (cx[None] < x1) & (cy[:, None] > y0) & (cy[:, None] < y1))
    T, i, j = grid(xs, ys, Z, keep); ex = [-999, -76, -8, 58, 999]; ey = [-999, -44, 30, 999]
    for a in range(NX):
        for b in range(NY):
            q = (cx[j] >= ex[a]) & (cx[j] < ex[a + 1]) & (cy[i] >= ey[b]) & (cy[i] < ey[b + 1]); t = T[q]; u, inv = np.unique(t, return_inverse=True); k = Kit(); k.raw(P[u], n[u], c[u], uv[u], inv.reshape(-1, 3), 'field'); k.save('mizu_ground_%d%d' % (a, b))
def waters():
    """水面。地面より上に出る所だけを敷く"""
    def sheet(name, x0, x1, y0, y1, want, level, step=2.0):
        xs, ys = np.arange(x0, x1 + step, step), np.arange(y0, y1 + step, step); X, Y = np.meshgrid(xs, ys); Z = height(X, Y); k = Kit(); W = want(X, Y) & (Z < level + .5); K = W[:-1, :-1] | W[1:, :-1] | W[:-1, 1:] | W[1:, 1:]; T, _, _ = grid(xs, ys, Z, K); u, inv = np.unique(T, return_inverse=True); V = np.stack([X.ravel(), Y.ravel(), np.zeros(X.size)], 1)[u]; k.raw(V, np.tile([0, 0, 1.0], (len(u), 1)), (1, 1, 1), V[:, :2] * .1, inv.reshape(-1, 3), 'river'); k.save(name)
    holes = lambda x, y: np.hypot(x - 8, y - 15.5) < 5.2      # 湖心の岩の下には敷かない
    lot = lambda x, y: inside(x, y, LOTUS); west = lambda x, y: x < -60
    sheet('mizu_lake', -78, 94, -56, 92, lambda x, y: ((inside(x, y, LAKE) > -5) | (poly(x, y, CREEK)[0] < 9)) & (lot(x, y) < .4) & ~holes(x, y) & ~((poly(x, y, WEST)[0] < 9) & (x < -72)) & (y < 90) & ~((x > 86) & (y < 24)), FLOOD)
    sheet('mizu_marsh', 18, 78, -48, -4, lambda x, y: lot(x, y) > -2.0, MARSH, 1.0)
    x0, x1, a, b = CLOISTER; sheet('mizu_inlet', x0 - 1, x1 + 1, a - 1, b + 1, lambda x, y: x > -999, MARSH, 1.0)
    sheet('mizu_west', -236, -70, -34, 22, lambda x, y: (poly(x, y, WEST + [(-240, -30)])[0] < 9), FLOOD)
    q = lambda x, y: np.hypot((x - BASIN_C[0]) / BASIN_R[0], (y - BASIN_C[1]) / BASIN_R[1]); sheet('mizu_pond', 66, 126, 70, 112, lambda x, y: q(x, y) < 1.12, POND)
    sheet('mizu_intake', -60, -40, 0, 18, lambda x, y: np.hypot(x - INTAKE[0], y - INTAKE[1]) < 7.5, INTAKE[2], 1.0)
    # 堰から湖へ下る流れ
    P = smooth([(p[0], p[1]) for p in RAVINE], 8); P = [(P[0][0] + 2, P[0][1] + 3)] + P + [(P[-1][0] - 6, P[-1][1] - 7)]; k = Kit(); V, UV, T, L = [], [], [], 0
    for i, (x, y) in enumerate(P):
        a, b = np.array(P[max(0, i - 1)]), np.array(P[min(len(P) - 1, i + 1)]); d = (b - a) / np.linalg.norm(b - a); o = np.array([d[1], -d[0]]); _, at = poly(x, y, RAVINE); L += math.dist(P[i], P[i - 1]) if i else 0; z = max(6.9 - 6.0 * float(np.clip(at / 53, 0, 1)) ** .55 + .05, FLOOD - .02 * (i == len(P) - 1)) if 0 < i else 6.95
        for s in np.linspace(-1, 1, 5): V.append((x + o[0] * s * 6.4, y + o[1] * s * 6.4, z)); UV.append((s, L))
        if i:
            for j in range(4): q = (i - 1) * 5 + j; T += [(q, q + 5, q + 1), (q + 1, q + 5, q + 6)]
    k.raw(V, np.tile([0, 0, 1.0], (len(V), 1)), (1, 1, 1), UV, T, 'river'); k.save('mizu_stream')
def bounds():
    """歩ける範囲の縁に立つ、見えない壁"""
    s = 1.0; xs, ys = np.arange(-150, 142, s), np.arange(-134, 122, s); X, Y = np.meshgrid(xs, ys); L, H, K = low(X, Y), high(X, Y), link(X, Y); A = np.maximum(np.maximum(L, H), K); S = []
    def contour(F, ok=None):
        c = [((0, 0), (1, 0)), ((1, 0), (1, 1)), ((1, 1), (0, 1)), ((0, 1), (0, 0))]; q = F > 0; m = q[:-1, :-1].astype(int) + q[1:, :-1] + q[:-1, 1:] + q[1:, 1:]
        for i, j in zip(*np.nonzero((m > 0) & (m < 4))):
            pts = []
            for (ax, ay), (bx, by) in c:
                f, g = F[i + ay, j + ax], F[i + by, j + bx]
                if (f > 0) != (g > 0): t = f / (f - g); pts.append((xs[j] + s * (ax + (bx - ax) * t), ys[i] + s * (ay + (by - ay) * t)))
            for a, b in zip(pts[::2], pts[1::2]):
                mx, my = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
                if ok is None or ok(mx, my): S.append((a, b))
    contour(A); near = lambda F: (lambda x, y: float(F(np.array([x]), np.array([y]))[0]))
    lo, hi, li = near(low), near(high), near(link); contour(L, lambda x, y: hi(x, y) > .02 and li(x, y) < 0); contour(H, lambda x, y: lo(x, y) > .02 and li(x, y) < 0)
    for B in BLOCKS: S.extend(zip(B[:-1], B[1:]))
    P = np.array([p for q in S for p in q]); Z = height(P[:, 0], P[:, 1]); V, T = [], []
    for i in range(0, len(P), 2):
        a, b = P[i], P[i + 1]; n = len(V); lo_, hi_ = min(Z[i], Z[i + 1]) - 1.5, max(Z[i], Z[i + 1]) + 26; V += [(*a, lo_), (*b, lo_), (*b, hi_), (*a, hi_)]; T += [(n, n + 1, n + 2), (n, n + 2, n + 3), (n, n + 2, n + 1), (n, n + 3, n + 2)]
    k = Kit(); k.raw(V, np.tile([0, 0, 1.0], (len(V), 1)), (1, 1, 1), None, T, 'plain'); k.save('mizu_bounds'); print('囲い', len(S))

# ---- 大水門 ----------------------------------------------------------------
def gate():
    k = Kit(); random.seed(3); W, H = 12.6, 19.0
    for s in (-1, 1):
        k.box((s * (W + 1.3), 0, H / 2 + .6), (2.7, 2.7, H + 4), 'plain', OLD * .82, .12, dens=1.4, noise=.05, nscale=.8); k.box((s * (W + 1.3), 0, H + 3.0), (3.4, 3.4, .7), 'plain', OLD * .7, .1); k.box((s * (W + 1.3), 0, H + 3.8), (2.4, 2.4, 1.1), 'plain', OLD * .8, .1)
        rock(k, (s * (W + 1.3), -.2, .6), (4.4, 4.2, 2.6), dens=1.0, noise=.14)
        for z in (3.2, 8.6, 14.2): k.box((s * (W + 1.3), 0, z), (2.95, 2.95, .42), 'brass', IRON, .04)
    k.box((0, .1, H + .7), (W * 2 + 5.4, 2.3, 1.7), 'plain', OLD * .8, .1, dens=2); k.box((0, .1, H + 2.3), (W * 2 + 2, 1.7, .5), 'plain', OLD * .66, .08)
    n = 15
    for s in (-1, 1):                                        # 左右の扉
        for i in range(n): w = W / n; x = s * (i + .5) * w; plank(k, (x, .55 + (i % 2) * .05, H / 2), (w - .03, .42, H), OLD * random.uniform(.66, .92), 0, .03, seed=i * 7 + s, mat='wood', dens=3)
        for z in (1.6, 6.0, 10.6, 15.2): plank(k, (s * W / 2, .22, z), (W - .3, .34, .85), OLD * .74, 0, .05, seed=int(z) + s); [k.lathe([(.16, 0), (.12, .10), (.02, .15)], 'brass', IRON, (s * (.9 + q * 1.8), .05, z), 8) for q in range(7)] if False else None
        for z in (3.8, 13.0): k.box((s * W / 2, .18, z), (W - .5, .2, .24), 'brass', IRON, .03)
    k.box((0, .1, H / 2), (.5, .5, H), 'brass', IRON * 1.1, .05)
    # 三日月の紋
    c = np.array([0, -.12, 13.6]); R = 2.5; k.mesh([(c[0] + math.cos(a) * R * 1.14, c[1] + d, c[2] + math.sin(a) * R * 1.14) for d in (0, .22) for a in np.linspace(0, tau, 40, endpoint=False)], [tuple(range(39, -1, -1))[::-1], tuple(range(40, 80))[::-1]] + [(i, (i + 1) % 40, (i + 1) % 40 + 40, i + 40) for i in range(40)], 'brass', IRON * .8, angle=40)
    out = [(math.cos(a) * R, math.sin(a) * R) for a in np.linspace(-2.55, 2.55, 30)]; inn = [(.95 + math.cos(a) * R * .80, math.sin(a) * R * .80) for a in np.linspace(-2.28, 2.28, 30)]; out = [(-x, y) for x, y in out]; inn = [(-x, y) for x, y in inn]
    # 外側の弧と内側の弧を帯でつなぐ
    out = [(math.cos(a) * R, math.sin(a) * R) for a in np.linspace(.75, tau - .75, 32)]; q = math.cos(.75) * R; r = math.hypot(R * math.sin(.75), q - 1.15); b = math.atan2(R * math.sin(.75), q - 1.15); inn = [(1.15 + math.cos(a) * r, math.sin(a) * r) for a in np.linspace(b, tau - b, 32)]
    V = [(x, c[1] - d, c[2] + z) for d in (.02, .26) for P in (out, inn) for x, z in P]; F = []
    for i in range(31): F += [(64 + i, 64 + i + 1, 96 + i + 1, 96 + i), (i, i + 1, 64 + i + 1, 64 + i), (32 + i + 1, 32 + i, 96 + i, 96 + i + 1)]
    k.mesh(V, F, 'gold', GOLD, angle=40); k.mesh([V[i] for i in range(64, 128)], [(i + 1, i, 32 + i, 32 + i + 1) for i in range(31)], 'gold', GOLD, angle=40)
    k.ao(2.5, 14, ground=0); k.save('mizu_gate')

# ---- 水車 ------------------------------------------------------------------
def wheel():
    k = Kit(); random.seed(8); R, W, n = 4.2, .85, 20
    for s in (-1, 1):
        for r, w in ((R, .16), (R * .80, .13), (R * .40, .12)):
            for i in range(n * 2):
                a, b = i / (n * 2) * tau, (i + 1.02) / (n * 2) * tau; k.mesh([(math.cos(q) * (r + e * w), s * W + d * .06, math.sin(q) * (r + e * w)) for d in (-1, 1) for q, e in ((a, -1), (b, -1), (b, 1), (a, 1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'wood', OLD * random.uniform(.8, 1.0), bevel=.01, seg=1, uvs=[(i * .1 + u, v_) for u, v_ in ((0, 0), (.1, 0), (.1, .1), (0, .1)) * 2])
        for i in range(10): a = i / 10 * tau; plank(k, (math.cos(a) * R * .5, s * W, math.sin(a) * R * .5), (.16, .10, R * 1.0), WOOD * .66, 0, .01, seed=i) if False else log(k, (math.cos(a) * .3, s * W, math.sin(a) * .3), (math.cos(a) * R, s * W, math.sin(a) * R), .075, OLD, 7, n=2, ends=False)
    for i in range(n):                                       # 水受け
        a = i / n * tau; c, s = math.cos(a), math.sin(a); p = np.array([c, 0, s]) * R * .90; t = np.array([-s, 0, c]); r = np.array([c, 0, s]) * .8 + t * .35; r /= np.linalg.norm(r); w = np.cross(r, [0, 1, 0])
        k.mesh([p + r * x * .5 + np.array([0, y * W, 0]) + w * z * .025 for z in (-1, 1) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'wood', WET * random.uniform(.9, 1.2), uvs=[(x * .4 + i * .3, y * .15) for y, x in ((0, 0), (0, 1), (1, 1), (1, 0)) * 2])
    log(k, (0, -2.2, 0), (0, 2.6, 0), .24, LOG * .8, 12); k.ao(1.2, 12); k.save('mizu_wheel')
    k = Kit(); base = -5.4                                   # 軸を受ける石の柱と、かけひ
    for y in (-1.75, 2.0): rock(k, (0, y, base / 2 - .2), (1.7, 1.1, -base - .2), noise=.12, taper=.8); k.box((0, y, .02), (1.1, .8, .5), 'plain', POST, .04)
    for s in (-1, 1): plank(k, (3.2, s * .72, 4.62), (5.2, .10, .55), OLD * .9, 0, seed=s + 5)
    plank(k, (3.2, 0, 4.40), (5.2, 1.5, .10), OLD * .8)
    for x in (1.6, 5.2):
        for s in (-1, 1): log(k, (x, s * .85, base), (x, s * .85, 4.9), .14, LOG * .7, 9)
        log(k, (x, -1.2, 4.3), (x, 1.2, 4.3), .11, LOG * .7, 8)
    k.ao(1.6, 12, ground=base); k.save('mizu_frame')

# ---- 水没回廊: 見通し台の東の低い入り江に建つ、上下二段の回廊 ----------------------------------
LOWER, UPPER, DECK, LEDGE = .95, 5.4, 2.82, 3.3
def cloister():
    k, w = Kit(), Walk(); random.seed(6); x0, x1, y0, y1 = CLOISTER
    def floor(ax, bx, ay, by, z, stone):
        if stone:
            for i in range(int(round((bx - ax) / 1.6))):
                for j in range(int(round((by - ay) / 1.6))): nx, ny = round((bx - ax) / 1.6), round((by - ay) / 1.6); rock(k, (ax + (i + .5) * (bx - ax) / nx, ay + (j + .5) * (by - ay) / ny, z - .15 + random.uniform(-.015, .015)), ((bx - ax) / nx - .03, (by - ay) / ny - .03, .30), bevel=.04, noise=.02, dens=0, mat='stair2')
        else:
            n = int((bx - ax) / .28) if bx - ax > by - ay else int((by - ay) / .28)
            for i in range(n):
                t = (i + .5) / n; plank(k, (lerp(ax, bx, t), (ay + by) / 2, z - .05), ((bx - ax) / n - .015, by - ay, .10), WOOD * random.uniform(.6, .8), 0, .008, seed=i) if bx - ax > by - ay else plank(k, ((ax + bx) / 2, lerp(ay, by, t), z - .05), (bx - ax, (by - ay) / n - .015, .10), WOOD * random.uniform(.6, .8), 0, .008, seed=i)
        w.box(ax, bx, ay, by, z - .4, z)
    def post(x, y, a, b, r=.17): log(k, (x, y, a), (x, y, b), r, RED * random.uniform(.75, .95), 10, .02, n=3); rock(k, (x, y, a + .1), (.62, .62, .45), noise=.03, dens=0); w.box(x - .22, x + .22, y - .22, y + .22, a, b)
    def rail(ax, ay, bx, by, z):
        for h, r in ((.92, .055), (.50, .045)): log(k, (ax, ay, z + h), (bx, by, z + h), r, RED * .8, 7, n=2)
        l = math.dist((ax, ay), (bx, by)); n = max(1, round(l / 1.7))
        for i in range(n + 1): t = i / n; log(k, (lerp(ax, bx, t), lerp(ay, by, t), z - .1), (lerp(ax, bx, t), lerp(ay, by, t), z + 1.05), .065, RED * .85, 7, n=2)
        w.box(min(ax, bx) - .08, max(ax, bx) + .08, min(ay, by) - .08, max(ay, by) + .08, z - .1, z + 1.9)
    def roof(ax, bx, ay, by, z, along):
        """切妻の瓦屋根"""
        ex, rise = .75, 1.25; c = np.array([(ax + bx) / 2, (ay + by) / 2]); hw = ((by - ay) if along else (bx - ax)) / 2 + ex; hl = ((bx - ax) if along else (by - ay)) / 2 + ex; m = 9
        for s in (-1, 1):
            V = []; UV = []
            for q in (0, -.12):
                for i in range(m):
                    t = i / (m - 1); o = s * hw * t; h = z + rise * (1 - t) ** 1.25 + q + .06 * t ** 4
                    for e in (-1, 1): V.append((c[0] + e * hl, c[1] + o, h) if along else (c[0] + o, c[1] + e * hl, h)); UV.append((e * hl * .5, t * hw * .6))
            F = []
            for i in range(m - 1): a = i * 2; F += [(a, a + 1, a + 3, a + 2), (a + 2 * m + 2, a + 2 * m + 3, a + 2 * m + 1, a + 2 * m)]
            F += [(2 * m - 2, 2 * m - 1, 4 * m - 1, 4 * m - 2)]; flip = (s > 0) == along; F = [f if flip else f[::-1] for f in F]; k.mesh(V, F, 'tiles_old', np.array([.17, .22, .34]), uvs=UV, angle=30)
        a, b = ((c[0] - hl, c[1], z + rise + .06), (c[0] + hl, c[1], z + rise + .06)) if along else ((c[0], c[1] - hl, z + rise + .06), (c[0], c[1] + hl, z + rise + .06)); k.tube([a, b], .17, 'cap_old', np.array([.15, .20, .32]), seg=8)
        for s in (-1, 1): o = s * (hw - ex); (log(k, (c[0] - hl, c[1] + o, z - .1), (c[0] + hl, c[1] + o, z - .1), .13, RED * .8, 8, n=3) if along else log(k, (c[0] + o, c[1] - hl, z - .1), (c[0] + o, c[1] + hl, z - .1), .13, RED * .8, 8, n=3))
    # 入り口の台(西の岸につながる)
    floor(84, 90.6, -2.2, 7.2, DECK, True); rail(88.2, -2.1, 90.5, -2.1, DECK)
    rail(90.5, 2.8, 90.5, 4.3, DECK); [log(k, (90.5, 4.3, DECK + h), (90.5, 7.1, DECK + h), .05, RED * .8, 7, n=2) for h in (.3, .6)]; w.box(90.42, 90.58, 4.3, 7.2, DECK - .1, DECK + .72)      # 梯子段の下は低い柵
    # 下段へ下りる石段と、下段の回廊: 東へ、北へ、西へ
    for i in range(7): rock(k, (90.6 + (i + .5) * .43, .9, DECK - (i + 1) * .225 - .25), (.46, 3.4, .5), bevel=.03, noise=.02, dens=0, mat='stair2')
    w.ramp((90.5, .9, DECK), (93.6, .9, LOWER), 1.75); [w.box(90.6, 93.6, y - .1, y + .1, .4, 4.6) for y in (-.95, 2.75)]
    floor(93.5, 111.5, -.9, 2.7, LOWER, True); floor(108, 111.5, 2.7, 15.1, LOWER, True); floor(103.8, 108, 11.6, 15.1, LOWER, True)
    for x in np.linspace(94.3, 110.9, 7): post(x, -1.0, .3, 4.1); (post(x, 2.8, .3, 4.1) if x < 107.5 else None)
    for y in np.linspace(4.6, 15.2, 5): post(111.6, y, .3, 4.1); (post(107.9, y, .3, 4.1) if y < 10.6 else None)
    for x in (104.2, 107.8): post(x, 15.2, .3, 4.1)
    for a in ((94.3, -1.0, 111.5, -1.0), (94.3, 2.8, 94.5, 2.8), (96.5, 2.8, 107.8, 2.8), (107.8, 11.5, 103.8, 11.5), (111.6, -1, 111.6, 15.2), (107.9, 2.8, 107.9, 11.5), (111.5, 15.2, 103.8, 15.2)): rail(*a, LOWER)
    roof(93.6, 111.6, -1.0, 2.8, 4.2, True); roof(107.9, 111.6, 3.4, 15.2, 4.2, False)
    # 上段へ上る石段(東から西へ)と、上段の回廊
    n = 19
    for i in range(n): x = 103.8 - (i + .5) * 6.6 / n; h = LOWER + (i + 1) * (UPPER - LOWER) / n; rock(k, (x, 13.35, h / 2 + .1), (6.6 / n + .02, 3.4, h - .2), bevel=.03, noise=.02, dens=0, mat='stair2')
    w.ramp((103.9, 13.35, LOWER), (97.2, 13.35, UPPER), 1.75, .8); [w.box(97.2, 103.8, y - .1, y + .1, .4, 7.2) for y in (11.5, 15.2)]
    for y in (11.55, 15.2): [log(k, (103.6, y, LOWER + q), (97.2, y, UPPER + q), .06, RED * .8, 7, n=2) for q in (.5, .95)]
    floor(92.6, 97.3, 11.4, 15.3, UPPER, False); floor(92.8, 97.0, 4.0, 11.4, UPPER, False)
    for x, y in ((93, 15.0), (96.9, 15.0), (96.9, 11.6), (93, 11.6), (96.8, 7.8), (93, 7.8), (96.8, 4.2), (93, 4.2)): post(x, y, .3, 8.3, .19)
    rail(92.8, 15.2, 97.2, 15.2, UPPER); rail(97.0, 4.1, 97.0, 7.95, UPPER); rail(97.0, 10.75, 97.0, 11.5, UPPER); rail(92.9, 4.1, 97.0, 4.1, UPPER); rail(92.7, 7.6, 92.7, 11.6, UPPER)
    roof(92.9, 97.0, 4.2, 15.0, 8.4, False)
    # 中庭: 上段から、途中の棚を経て飛び降りる小島。てこがあり、下段の回廊からは入れない(戸は小島の側からだけ開く)
    floor(97.1, 99.1, 8.0, 10.7, LEDGE, False); [post(99.0, y, .3, LEDGE - .1, .14) for y in (8.1, 10.6)]; rail(97.2, 7.95, 99.1, 7.95, LEDGE); rail(97.2, 10.75, 99.1, 10.75, LEDGE)
    floor(98.6, 104.2, 4.2, 10.8, LOWER, True); floor(94.6, 98.6, 4.4, 6.2, LOWER, True); floor(94.6, 96.4, 2.7, 4.4, LOWER, True)
    for a in ((98.6, 4.2, 104.2, 4.2), (104.2, 4.2, 104.2, 10.8), (104.2, 10.8, 98.6, 10.8), (98.6, 6.3, 98.6, 10.8), (94.5, 2.8, 94.5, 6.3), (94.5, 6.3, 98.6, 6.3), (96.5, 2.8, 96.5, 4.3), (96.5, 4.3, 98.6, 4.3)): rail(*a, LOWER)
    # てこから跳ね橋へ渡した綱。上段から見て、つながりが分かるように
    log(k, (103.6, 9.6, .5), (103.6, 9.6, 3.6), .10, LOG * .8, 9); rope_ = [(103.2, 8.6, 1.6), (103.6, 9.6, 3.5), (96.9, 11.6, 7.6), (93.0, 11.6, 7.5), (92.8, 12.3, 5.6)]; k.tube(rope_, .028, 'plain', hexc('#C9B27A'), seg=6)
    k.ao(1.8, 12, ground=.6); k.save('mizu_cloister'); w.save('mizu_cloister_walk')
    k = Kit()                                                # 跳ね橋(原点が蝶番、+x へ延びる)
    L = 5.6
    for i in range(22): plank(k, ((i + .5) * L / 22, 0, -.05), (L / 22 - .015, 2.3, .09), WOOD * random.uniform(.7, .9), 0, .008, seed=i)
    for s in (-1, 1): log(k, (0, s * .95, -.18), (L, s * .95, -.18), .11, LOG * .75, 9); [log(k, (a, s * 1.12, -.1), (a, s * 1.12, .95), .06, RED * .85, 7, n=2) for a in (.2, 2.8, 5.4)]; log(k, (.1, s * 1.12, .9), (5.5, s * 1.12, .9), .05, RED * .8, 7, n=2)
    k.ao(1, 10); k.save('mizu_draw')
    k = Kit(); H = UPPER - DECK; L = 3.4                      # 戻りの梯子段(原点が上端、-x へ下りる)
    for s in (-1, 1): plank(k, (-L / 2, s * .85, -H / 2 - .1), (.10, .12, .34), WOOD) if False else log(k, (0, s * .85, -.12), (-L, s * .85, -H - .12), .10, LOG * .8, 8, n=3)
    for i in range(12): t = (i + .5) / 12; plank(k, (-L * t, 0, -H * t - .04), (.26, 1.7, .07), WOOD * .85, 0, .008, seed=i)
    k.ao(1, 10); k.save('mizu_ladder')
def lever():
    k = Kit(); rock(k, (0, 0, .12), (.9, .7, .5), noise=.03)
    for s in (-1, 1): plank(k, (0, s * .16, .72), (.16, .08, 1.0), POST, 0)
    k.ao(.6, 10, ground=0); k.save('mizu_lever'); k = Kit(); log(k, (0, 0, -.2), (0, 0, 1.15), .05, LOG, 9, n=3); rope(k, (0, 0, 1.0), .05, turns=5); k.save('mizu_handle')

# ---- 地下水路 ----------------------------------------------------------------
def tunnel():
    W, H, k, w = 1.6, 2.9, Kit(), Walk(); mid = smooth([p[:3] for p in TUNNEL[1:-2]], 7); P = [TUNNEL[0], *[tuple(lerp(np.array(TUNNEL[0]), np.array(TUNNEL[1]), t)) for t in (.376, .5, .75)], *mid, *[tuple(lerp(np.array(TUNNEL[-2]), np.array(TUNNEL[-1]), t)) for t in (0, .3, .5, .673)], TUNNEL[-1]]
    P = [np.array(p, float) for p in P]; Q = []
    for i, p in enumerate(P):
        a, b = P[max(0, i - 1)], P[min(len(P) - 1, i + 1)]; d = (b - a)[:2]; d /= np.linalg.norm(d)
        if i <= 3: d = np.array([0, 1.0])
        if i >= len(P) - 5: d = np.array([0, 1.0])
        if i == len(P) - 6: d = d + np.array([0, .0]); d /= np.linalg.norm(d)
        Q.append((p, np.array([d[1], -d[0], 0])))
    wide = lambda p: W + 1.9 * math.exp(-(np.hypot(p[0] - 25, p[1] - 52) / 6.5) ** 2) + .25 * n3(p, .3, 2)                 # 途中に、少し広い所
    def ring(i):
        p, o = Q[i]; top = i <= 1 or i >= len(Q) - 2; e = i <= 3 or i >= len(Q) - 5; r = W if e else wide(p); g = 3.0 if i <= 1 else 3.6; h = H + (r - W) * .5
        if not e: p = p + o * (r - W) * .85              # 広がるのは、曲がりの外側だけ。内側は面が重なる
        if top: return [p - o * r, p - o * r + [0, 0, g + .55 - p[2]], p + o * r + [0, 0, g + .55 - p[2]], p + o * r], r
        return [p - o * r, p - o * r + [0, 0, h * .72], p - o * r * .62 + [0, 0, h], p + o * r * .62 + [0, 0, h], p + o * r + [0, 0, h * .72], p + o * r], r
    def strip(A, B, mat, col, noise=.07, dens=.8):
        l = max(1, int(np.linalg.norm(B[0] - A[0]) / 2.2)); k.mesh([*A, *B[::-1]], [(3, 2, 1, 0)], mat, col, dens=dens, noise=noise, nscale=1.1, uvs=[(0, 0), (1, 0), (1, 1), (0, 1)]); w.quad(B[0], B[1], A[1], A[0])
    dark = lambda v_, n: stone_col(v_, n, .9) * .72
    for i in range(len(Q) - 1):
        a, _ = ring(i); b, _ = ring(i + 1)
        if len(a) != len(b):                                  # 口から天井のある所へ
            f, g = (a, b) if len(a) == 4 else (b, a); a = [f[0], f[0] + (g[1] - g[0]), None, None, f[3] + (g[4] - g[5]), f[3]] if False else a
            lo, hi = (a, b) if len(a) == 4 else (b, a); first = len(a) == 4
            pair = lambda s, t: strip(np.array([lo[s[0]], lo[s[1]]]), np.array([hi[t[0]], hi[t[1]]]), 'rock2', dark) if first else strip(np.array([hi[t[0]], hi[t[1]]]), np.array([lo[s[0]], lo[s[1]]]), 'rock2', dark)
            pair((0, 1), (0, 1)); pair((2, 3), (4, 5)); F = [lo[3], lo[0]], [hi[5], hi[0]]; strip(np.array(F[0] if first else F[1]), np.array(F[1] if first else F[0]), 'stair2', dark, .02)
            continue
        m = len(a)
        for j in range(m): q = (j + 1) % m
        for j in range(m):
            q = (j + 1) % m
            if m == 4 and j == 1: continue                     # 口の上は空
            if m > 4 and j != m - 1: c, e_ = sum(a) / m, sum(b) / m; out = lambda v_, o_: v_ + (v_ - o_) * .05; k.mesh([out(a[j], c), out(a[q], c), out(b[q], e_), out(b[j], e_)], [(3, 2, 1, 0)], 'rock2', lambda v_, n: stone_col(v_, n, .9) * .35, dens=0, uvs=[(0, 0), (1, 0), (1, 1), (0, 1)])      # 岩肌の継ぎ目から外が見えないよう、裏にもう一枚
            strip(np.array([a[j], a[q]]), np.array([b[j], b[q]]), 'stair2' if j == m - 1 else 'rock2', dark, .02 if j == m - 1 else .10)
    # 口の縁石と、階段の段
    for (x0, x1, y0, y1), g, end in zip(HOLES, (3.0, 3.6), (1, 0)):
        for x in (x0 - .28, x1 + .28): rock(k, (x, (y0 + y1) / 2, g + .22), (.6, y1 - y0 + .9, .95), noise=.05, dens=.8); w.box(x - .3, x + .3, y0 - .3, y1 + .3, g - .5, g + 2.2)
        yy = y1 + .3 if end else y0 - .3; rock(k, ((x0 + x1) / 2, yy, g + .22), (x1 - x0 + 1.5, .7, .95), noise=.05, dens=.8); w.box(x0 - .5, x1 + .5, yy - .35, yy + .35, g - .4, g + 2.2)
        out = .28 if end else -.28; rock(k, ((x0 + x1) / 2, yy + out, g - 1.05), (x1 - x0 + 1.6, .5, 2.2), noise=.03, dens=.5, col=dark); [rock(k, (x, (y0 + y1) / 2 + out * 2, g - 2.4), (.4, y1 - y0 + 1.0, 4.9), noise=.03, dens=.4, col=dark) for x in (x0 - .42, x1 + .42)]      # 縁石の下と壁の継ぎ目から、空が透けないように
    for a, b, n in ((TUNNEL[0], TUNNEL[1], 42), (TUNNEL[-1], TUNNEL[-2], 44)):
        for i in range(n): t = (i + .5) / n; p = lerp(np.array(a, float), np.array(b, float), t); k.box((p[0], p[1], p[2] - .13), (W * 2, abs(b[1] - a[1]) / n + .02, .26), 'stair2', dark, .02)
    k.ao(2.2, 10); k.save('mizu_tunnel'); w.save('mizu_tunnel_walk')
    k = Kit(); V, T = [], []
    for i in range(4, len(Q) - 5): p, o = Q[i]; r = wide(p); p = p + o * (r - W) * .85; V += [p - o * r + [0, 0, .09], p + o * r + [0, 0, .09]]
    for i in range(len(V) // 2 - 1): a = i * 2; T += [(a, a + 1, a + 3), (a, a + 3, a + 2)]
    k.raw(V, np.tile([0, 0, 1.0], (len(V), 1)), (1, 1, 1), None, T, 'river'); k.save('mizu_under')

# ---- 堰・滝・参道の戸 ------------------------------------------------------------
def weir():
    k, w = Kit(), Walk(); a, b = np.array([*WEIR[0], 0.]), np.array([*WEIR[1], 0.]); d = (b - a) / np.linalg.norm(b - a); L = np.linalg.norm(b - a); rot = math.atan2(d[1], d[0]); at = lambda t, o, z: tuple(a + d * t + np.array([d[1], -d[0], 0]) * o + np.array([0, 0, z]))
    for t in (-.6, 3.4, 7.2, L + .6): rock(k, at(t, 0, 5.4), (1.3, 3.4, 5.4), rot, noise=.12, dens=1.0)
    n = 36
    for i in range(n): plank(k, at(-1.4 + (i + .5) * (L + 2.8) / n, 0, 8.06), ((L + 2.8) / n - .02, 2.8, .12), WOOD * random.uniform(.65, .85), rot, .01, seed=i)
    for o in (-1.1, 1.1): log(k, at(-1.4, o, 7.88), at(L + 1.4, o, 7.88), .16, LOG * .7, 10)
    for o in (-1.35, 1.35):
        for t in np.linspace(-1.2, L + 1.2, 7): log(k, at(t, o, 7.9), at(t, o, 9.05), .08, RED * .85, 8, n=2)
        log(k, at(-1.2, o, 8.95), at(L + 1.2, o, 8.95), .06, RED * .8, 7, n=3)
    p = [at(-1.8, 1.4, 8.1), at(L + 1.8, 1.4, 8.1), at(L + 1.8, -1.4, 8.1), at(-1.8, -1.4, 8.1)]; w.quad(*p); w.quad(*[(x, y, z - .5) for x, y, z in p][::-1])
    for o in (-1.4, 1.4): q = [at(-1.6, o, 7.6), at(L + 1.6, o, 7.6), at(L + 1.6, o, 10), at(-1.6, o, 10)]; w.quad(*q); w.quad(*q[::-1])
    k.ao(2, 12); k.save('mizu_weir'); w.save('mizu_weir_walk')
    k = Kit()                                                 # 上げ下げする水門板(3枚)
    for t0, t1 in ((.1, 2.7), (4.1, 6.5), (7.9, L - .1)):
        for i in range(5): plank(k, at((t0 + t1) / 2, .3, 4.2 + i * .74), (t1 - t0, .22, .70), OLD * random.uniform(.7, .9), rot, .02, seed=i)
        for t in (t0 + .4, t1 - .4): plank(k, at(t, .08, 6.0), (.16, .16, 4.4), POST, rot)
    k.ao(1, 10); k.save('mizu_sluice')
def falls():
    k = Kit(); n, m = 26, 15; V, C, UV = [], [], []; T = []
    for i in range(n):
        t = i / (n - 1); z = 30.2 - 23.1 * t ** 1.05; y = 105.5 - 5.0 * min(1, t * 6) ** .6 - 2.4 * t
        for j in range(m): s = j / (m - 1) * 2 - 1; V.append((FALL[0] + s * (4.6 + 1.5 * t), y + .55 * n3((s * 3, t * 2, 0), 1.1, 2) + 1.2 * s * s, z)); C.append((1, 1, 1, float(sstep(1.0, .74, abs(s))) * (1 if t < .97 else .6))); UV.append((j / (m - 1) * 1.7, z * .30))
    for i in range(n - 1):
        for j in range(m - 1): a = i * m + j; T += [(a, a + m, a + 1), (a + 1, a + m, a + m + 1)]
    k.raw(V, np.tile([0, -1.0, .2], (len(V), 1)), C, UV, T, 'fall'); k.save('mizu_falls')
def door():
    k = Kit(); random.seed(5)                                 # 参道をふさぐ石の門と、上へ引き上がる板戸(別の形)
    for s in (-1, 1): rock(k, (s * 2.35, 0, 1.8), (1.1, 1.2, 4.4), noise=.10); rock(k, (s * 3.7, .1, 1.0), (1.9, 1.0, 3.0), noise=.14); rock(k, (s * 5.2, .2, .6), (1.7, .9, 2.2), noise=.14)
    k.box((0, 0, 4.25), (6.6, .7, .5), 'plain', OLD * .8, .05); k.box((0, 0, 4.7), (7.4, 1.0, .22), 'plain', OLD * .7, .04)
    for x in (-1.5, 1.5): log(k, (x, -.5, 4.35), (x, .5, 4.35), .16, LOG * .8, 10)
    k.ao(1.2, 12, ground=0); k.save('mizu_door'); k = Kit()
    for i in range(9): plank(k, (-1.72 + (i + .5) * 3.44 / 9, 0, 1.72), (3.44 / 9 - .012, .14, 3.4), OLD * random.uniform(.75, 1.0), 0, .012, seed=i)
    for z in (.5, 1.75, 3.0): plank(k, (0, -.12, z), (3.4, .12, .24), POST * 1.1)
    k.ao(.8, 10); k.save('mizu_shutter')
    k = Kit()                                                 # 縄の下がる櫓
    for s in (-1, 1): log(k, (s * .95, 0, -.4), (s * .8, 0, 3.1), .11, LOG * .85, 9)
    log(k, (-1.2, 0, 2.95), (1.2, 0, 2.95), .11, LOG * .8, 9); k.lathe([(.26, -.06), (.30, 0), (.26, .06)], 'wood', OLD, (0, 0, 2.95), 14); k.ao(.8, 10, ground=0); k.save('mizu_rack'); k = Kit()
    for x in (-.09, .09): k.tube([(x, 0, z) for z in np.linspace(0, -2.0 if x < 0 else -1.4, 9)], .032, 'plain', STRAW * .85, seg=7, var=.3)
    rope(k, (-.09, 0, -1.95), .03, turns=6, w=.05); k.lathe([(.02, 0), (.12, -.10), (.13, -.24), (.02, -.30)], 'wood', WOOD, (-.09, 0, -2.0), 10); k.save('mizu_rope')
def bamboo_gate():
    k = Kit(); random.seed(2)
    for i in range(15): x = -1.75 + i * .25; k.tube([(x, 0, -.2), (x + .01, 0, 2.35 + random.uniform(-.1, .1))], .055, 'plain', hexc('#7E9A54') * random.uniform(.85, 1.15), seg=7)
    for z in (.5, 1.9): k.tube([(-1.85, -.08, z), (1.85, -.08, z)], .05, 'plain', hexc('#9AA864'), seg=7)
    for x in (-1.85, 1.85): log(k, (x, 0, -.4), (x, 0, 2.7), .10, LOG * .8, 9)
    k.ao(.6, 8); k.save('mizu_bamboo_gate')

# ---- くり返し使う小物 -------------------------------------------------------------
def bits():
    k = Kit(); random.seed(1)                                 # 長さ 2 m の桟橋。くり返してつなぐ(+y へ延びる、上面が z=0)
    for i in range(8): plank(k, (random.uniform(-.03, .03), (i + .5) * .25, -.05), (2.7, .235, .09), WOOD * random.uniform(.68, .92), 0, .01, seed=i)
    for x in (-1.0, 1.0): log(k, (x, -.02, -.2), (x, 2.02, -.2), .11, LOG * .72, 8, n=3, ends=False)
    k.ao(.8, 10); k.save('mizu_deck'); k = Kit()              # 桟橋の脚。水に浸かっていた所が白い
    for x in (-1.15, 1.15): log(k, (x, 0, -5), (x, 0, .75), .14, LOG * .75, 10, n=9); k.lathe([(.145, -3), (.152, -2.95), (.152, -1.5), (.145, -1.4)], 'plain', PALE * .9, (x, 0, 0), 10); rope(k, (x, 0, .45), .14, turns=4)
    log(k, (-1.35, 0, -.42), (1.35, 0, -.42), .11, LOG * .7, 9); k.ao(1, 8); k.save('mizu_leg')
    k = Kit(); log(k, (0, 0, -.6), (.03, .02, 2.9), .13, LOG * .7, 11, .03); k.lathe([(.136, 0), (.142, .02), (.142, .42), (.136, .46)], 'plain', PALE, (.015, .01, 1.78), 11)                # 水位の杭: 白い帯が、もとの水面
    for z in (.5, .9, 1.3): k.box((.02, -.135, z), (.12, .02, .035), 'plain', PALE, 0)
    k.ao(.6, 10, ground=0); k.save('mizu_stake')
    k = Kit(); n = 15; L, B = 2.5, .62; R = []                # 小舟
    for i in range(n): t = i / (n - 1) * 2 - 1; b = B * (1 - abs(t) ** 2.6) ** .7 + .05; z = .16 * t * t * abs(t) * 2.2; R.append([(x * b, t * L, h + z) for x, h in ((-1, .46), (-.92, .16), (-.55, -.02), (.55, -.02), (.92, .16), (1, .46), (.90, .46), (.82, .18), (.48, .05), (-.48, .05), (-.82, .18), (-.90, .46))])
    m = 12; k.mesh([p for r in R for p in r], [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(n - 1) for j in range(m)] + [tuple(range(m))[::-1], tuple((n - 1) * m + j for j in range(m))], 'wood', OLD * .92, uvs=[(p[1] * .28, j * .13) for r in R for j, p in enumerate(r)], angle=40)
    for y in (-1.1, .2, 1.3): plank(k, (0, y, .34), (1.12, .26, .05), WOOD * .8, 0)
    k.ao(.8, 14); k.save('mizu_boat'); k = Kit(); log(k, (0, -1.9, 0), (0, 1.2, 0), .035, LOG, 7, n=3); plank(k, (0, 1.6, 0), (.16, .9, .03), WOOD, 0); k.save('mizu_oar')
    for nm, r, seed in (('mizu_sink', 1.02, 4), ('mizu_steady', 1.75, 9)):   # 上面が z=0
        k = Kit(); random.seed(seed); q = [1 + .09 * math.sin(j * 1.7 + seed) + .05 * math.sin(j * 2.9) for j in range(18)]; ring = lambda s, z: [(math.cos(j / 18 * tau) * r * q[j] * s, math.sin(j / 18 * tau) * r * q[j] * s, z) for j in range(18)]; k.loft([ring(.80, -2.2 if r > 1.2 else -.7), ring(1.04, -.5), ring(1.0, -.12), ring(.90, 0)], 'rock2', stone_col, noise=.05, nscale=1.6, dens=.5)
        if r > 1.2: k.loft([ring(1.18, -2.2), ring(1.42, -.75), ring(1.36, -.38), ring(1.30, -.32)], 'rock2', stone_col, noise=.05, nscale=1.6, dens=.6)
        k.ao(.9, 12, ground=-1.4); k.save(nm)
    k = Kit()                                                 # 浮き板
    for i in range(5): log(k, (-.72 + i * .36, -4.1, -.10), (-.72 + i * .36, 4.1, -.10), .16, LOG * random.uniform(.7, .9), 9)
    for y in (-3.4, 0, 3.4): log(k, (-.95, y, .05), (.95, y, .05), .06, WOOD * .8, 7, n=2); [rope(k, (x, y, .04), .10, axis=(0, 1, 0), turns=3, w=.03) for x in (-.72, .72)]
    k.ao(.6, 10); k.save('mizu_raft')
    k = Kit(); rock(k, (0, 0, 1.6), (.95, .95, 5.0), noise=.10, taper=.82); rock(k, (0, 0, 4.25), (1.25, 1.25, .5), noise=.05); k.ao(1.2, 12, ground=0); k.save('mizu_pillar')   # 取水口の石柱
    k = Kit(); rock(k, (0, 0, -.16), (1.5, 1.05, .34), noise=.05, dens=.5, mat='plain', col=hexc('#8E8A80')); k.ao(.5, 8); k.save('mizu_slab')
    k = Kit(); C = hexc('#E9DFC8'); k.mesh([(x, y, z) for x, y, z in ((-.5, 0, 0), (.5, 0, 0), (.5, 0, 1), (-.5, 0, 1))], [(0, 1, 2, 3)], 'paper', C); k.save('mizu_card')
def bamboo():
    for nm, seed, H in (('mizu_bamboo0', 1, 10.5), ('mizu_bamboo1', 2, 8.6)):
        k = Kit(); rng = np.random.default_rng(seed); lean = rng.uniform(-.5, .5, 2); P = lambda z: (lean[0] * (z / H) ** 2.2 * 2.2, lean[1] * (z / H) ** 2.2 * 2.2, z); zs = np.concatenate([[-.4], *[[z - .03, z, z + .03] for z in np.arange(.5, H * .96, .62)]]); r = lambda z: .072 * (1 - .72 * max(z, 0) / H); G = hexc('#86A858')
        k.tube([P(z) for z in zs], [r(z) * (1.14 if i % 3 == 2 else 1) for i, z in enumerate(zs)], 'plain', lambda V, n: np.tile(lerp(G * .8, G * 1.15, .5), (len(V), 1)) * (.8 + .035 * V[:, 2:]), seg=7, var=.12); C = []
        for z in np.arange(H * .38, H, .42):
            for _ in range(3 if z > H * .55 else 2): a = rng.uniform(0, tau); l = rng.uniform(.4, 1.25) * (1.2 - .6 * z / H); p = np.array(P(z)); C.append(p + [math.cos(a) * l, math.sin(a) * l, -.12 * l + rng.uniform(-.1, .2)])
        cards(k, C, 1.25, 'bamboo', lambda c, q: np.hstack([lerp(np.array([.62, .74, .60]), np.array([1, 1, .82]), np.clip(c[:, 2:] / H, 0, 1)) * q.uniform(.85, 1.08, (len(c), 1)), np.full((len(c), 1), .9)]), lambda q, n: np.tile([1, 0], (n, 1)), np.array([0, 0, H * .6]), seed=seed, upb=.3); k.ao(1.5, 6, ground=0) if False else None; k.save(nm)
def reed():
    k = Kit(); rng = np.random.default_rng(3); V, N, C, T = [], [], [], []; up = np.array([0, 0, 1.0])       # 高さ 1 の葦のひと株
    for i in range(15):
        a = rng.uniform(0, tau); o = np.array([math.cos(a), math.sin(a), 0]); s = np.array([-o[1], o[0], 0]) * .011; r = rng.uniform(.02, .20); H = rng.uniform(.62, 1.05); bend = rng.uniform(.05, .24); n = len(V); col = lerp(hexc('#5E7F3E'), hexc('#B9B266'), rng.uniform(0, .8))
        for t in (0, .5, .82, 1): q = o * (r + bend * t * t) + up * (H * (t - .1 * t ** 3 * (bend > .15))); w = s * (1 - t ** 3); V += [q - w, q + w]; N += [o * .5 + up * .8] * 2; C += [np.append(col * (.55 + .5 * t), 1)] * 2
        for j in range(3): b = n + j * 2; T += [(b, b + 1, b + 3), (b, b + 3, b + 2), (b, b + 3, b + 1), (b, b + 2, b + 3)]
        if i % 4 == 0: k.tube([q, q + up * .05 + o * .01, q + up * .12 + o * .03], [.012, .016, .004], 'plain', hexc('#8A6A48'), seg=5)
    k.raw(V, np.array(N) / np.linalg.norm(N, axis=1)[:, None], C, None, T, 'plain'); k.save('mizu_reed')
def lotus():
    k = Kit(); rng = np.random.default_rng(5); done = []; X, Y = rng.uniform(20, 78, 900), rng.uniform(-46, -8, 900); d = inside(X, Y, LOTUS); keep = [(x, y) for x, y, q in zip(X, Y, d) if q > .4]
    clear = STONES + STEADY; GREEN = hexc('#5E9A54')
    for x, y in keep:
        r = rng.uniform(.34, .80)
        if any(math.dist((x, y), c) < r + (2.4 if c in STEADY else 1.25) for c in clear) or any(math.dist((x, y), q[:2]) < (r + q[2]) * .86 for q in done) or float(noise2(np.array([x]), np.array([y]), .12, 2, 7)[0]) < -.18: continue
        done.append((x, y, r)); a0 = rng.uniform(0, tau); n = 14; h = .03 if rng.random() < .75 else rng.uniform(.25, .6); c = GREEN * rng.uniform(.8, 1.2); V = [(x, y, h - .02)] + [(x + math.cos(a0 + j / n * 5.9) * r, y + math.sin(a0 + j / n * 5.9) * r, h + .035 + .03 * math.sin(j * 2.3)) for j in range(n + 1)]
        k.mesh(V, [(0, j, j + 1) for j in range(1, n + 1)] + [(0, j + 1, j) for j in range(1, n + 1)], 'plain', c, uvs=[(0, 0)] * len(V), angle=80, var=.06)
        if h > .1: k.tube([(x, y, -1), (x, y, h)], .018, 'plain', GREEN * .8, seg=5)
        if rng.random() < .30:                               # 花
            fx, fy, fz = x + r * .5, y + r * .4, rng.uniform(.22, .62); k.tube([(fx, fy, -1), (fx, fy, fz)], .016, 'plain', GREEN * .8, seg=5); P = hexc('#F2A8C4')
            for ring, m, up, l in ((0, 7, .45, .30), (1, 7, .95, .27), (2, 5, 1.6, .20)):
                for j in range(m):
                    a = j / m * tau + ring * .45; o = np.array([math.cos(a), math.sin(a), up]); o /= np.linalg.norm(o); s = np.array([-math.sin(a), math.cos(a), 0]) * .095; b = np.array([fx, fy, fz]); T = b + o * l; M = b + o * l * .55 - np.array([0, 0, .03]); k.mesh([b, M + s, T, M - s], [(0, 1, 2, 3), (3, 2, 1, 0)], 'paper', lerp(hexc('#FFF1F2'), P, .45 + .2 * ring), uvs=[(0, 0)] * 4, angle=80, var=.05)
            k.lathe([(.05, 0), (.06, .06), (.0, .07)], 'plain', hexc('#E8C860'), (fx, fy, fz), 8)
    k.save('mizu_lotus'); print('蓮', len(done))

# ---- 配置 ------------------------------------------------------------------
def layout():
    rng = np.random.default_rng(22); I = {}
    def put(n, x, y, r=0, s=1, z=None, dz=0): I.setdefault(n, []).extend([round(float(x), 3), round(float(height(x, y) if z is None else z) + dz, 3), round(float(y), 3), round(float(r) % 360, 1), round(float(s), 3)])
    def many(n, X, Y, S, dz=0.0):
        for x, y, z, s in zip(X, Y, height(X, Y) + dz if len(X) else [], S): I.setdefault(n, []).extend([round(float(x), 2), round(float(z), 2), round(float(y), 2), round(float(rng.uniform(0, 360)), 0), round(float(s), 2)])
    slope = lambda x, y, s: np.hypot(height(np.asarray(x) + s, y) - height(np.asarray(x) - s, y), height(x, np.asarray(y) + s) - height(x, np.asarray(y) - s)) / s / 2
    steep = lambda x, y: np.maximum(slope(x, y, .6), slope(x, y, 1.8))      # 崖には、草も石も置かない
    walkable = lambda x, y: np.maximum(np.maximum(low(x, y), high(x, y)), link(x, y)); road = lambda x, y: np.minimum.reduce([along(x, y, P)[0] - w for P, w in PATHS.values()])
    for n, x, y, r, s in HOUSES2 + RUINS: put(n, x, y, r, s, dz=-.05)
    put('lantern', -8.4, -76.5, 40, .8); put('lantern', 2.2, -77.5, 320, .8); put('torii', -6.2, -108.5, 2, .42, z=10.1)
    for x, y in ((-9.0, -101), (-1.6, -100), (76.2, 8.2), (76, 15.6), (-34, 68.8), (-17, 68.8), (-34, 78.5), (-17, 78.5), (-111, 18), (-104.4, 18), (-88, 25.4), (12.4, 9), (62.8, 92), (88, 66)): put('lantern', x, y, rng.uniform(0, 360), .72)
    # 取水口の石柱、水位の杭、捨てられた舟、川底の段
    for i in range(6): a = .5 + i * tau / 6; put('mizu_pillar', INTAKE[0] + math.cos(a) * 6.4, INTAKE[1] + math.sin(a) * 6.4, rng.uniform(0, 360), .8 if i % 2 else .62, dz=-.3)
    for x, y in ((-79, 10), (-75.5, 6.4), (-71.0, -3.2), (-64.4, -9.5), (-62.5, -21.5), (-52, -23.8), (-50, -31.6), (-37, -28.0), (-31, -35), (-19, -29.6), (-10, -36.4), (3, -30.6), (14, -37), (17.5, -28.8), (62, 23.5), (56, 13.6)): put('mizu_stake', x, y, rng.uniform(0, 360), rng.uniform(.9, 1.1))
    for x, y, r, s in ((-70.8, -17.5, 30, 1.1), (-46.5, -25.4, 75, 1.15), (-13, -30, 110, 1.0), (57, 25, 60, 1.0)): put('mizu_boat', x, y, r, s, dz=.02)
    for P in (PATHS['bed'][0], PATHS['down'][0], PATHS['intake'][0], PATHS['shore'][0], PATHS['causeway'][0]):
        acc = 0
        for (ax, ay, az), (bx, by, bz) in zip(P[:-1], P[1:]):
            l = math.dist((ax, ay), (bx, by)); acc += l
            if acc > (1.35 if P is not PATHS['bed'][0] else 2.4): acc = 0; put('mizu_slab', bx + rng.uniform(-.18, .18), by + rng.uniform(-.18, .18), -math.degrees(math.atan2(by - ay, bx - ax)) + 90 + rng.uniform(-10, 10), rng.uniform(.9, 1.25), dz=.04)
    # 岩の筋: 湖の底を区切る
    for Q in BLOCKS:
        for (ax, ay), (bx, by) in zip(Q[:-1], Q[1:]):
            for t in np.arange(0, 1, 1.9 / math.dist((ax, ay), (bx, by))): put('rock%d' % rng.integers(4), ax + (bx - ax) * t + rng.uniform(-.5, .5), ay + (by - ay) * t + rng.uniform(-.5, .5), rng.uniform(0, 360), rng.uniform(1.0, 1.7), dz=.3)
    # 参道は、岩と竹で視界を絞る
    P, w = PATHS['sando']
    for i, (x, y, z) in enumerate(P[::3]):
        for s in (-1, 1):
            if -113.5 < y < -106 and s < 0: continue
            put('rock%d' % rng.integers(4), x + s * (w + 1.6 + rng.uniform(0, .8)), y + rng.uniform(-.6, .6), rng.uniform(0, 360), rng.uniform(.9, 1.5), dz=-.1)
    # 岸の丸石
    for ring, lo in ((LAKE, 0), (LOTUS, -1.6)):
        for (ax, ay), (bx, by) in zip(ring, ring[1:] + ring[:1]):
            for t in np.arange(0, 1, 1.5 / max(math.dist((ax, ay), (bx, by)), .1)):
                x, y = ax + (bx - ax) * t + rng.uniform(-.9, .9), ay + (by - ay) * t + rng.uniform(-.9, .9)
                if rng.random() < .62 and road(x, y) > .4 and (x < 84 or y > 25 or y < -8): put('boulder%d' % rng.integers(3), x, y, rng.uniform(0, 360), rng.uniform(.6, 1.5), dz=-.05)
    for P in (RAVINE, WEST[1:], CREEK):
        Q = smooth(P, 6); Q = Q[:-4] if P is not RAVINE else Q
        for (ax, ay), (bx, by) in zip(Q[:-1], Q[1:]):
            d = np.array([bx - ax, by - ay]); l = np.linalg.norm(d); d /= l
            for s in (-1, 1):
                for t in np.arange(0, l, 1.7): x, y = ax + d[0] * t + d[1] * s * (5.6 + rng.uniform(-.7, .9)), ay + d[1] * t - d[0] * s * (5.6 + rng.uniform(-.7, .9)); (put('boulder%d' % rng.integers(3), x, y, rng.uniform(0, 360), rng.uniform(.7, 1.7), dz=-.05) if road(x, y) > .5 and not (abs(x + 108) < 2.6) else None)
    for i in range(46): a = i / 46 * tau; x, y = BASIN_C[0] + math.cos(a) * BASIN_R[0] * 1.03, BASIN_C[1] + math.sin(a) * BASIN_R[1] * 1.04; (put('boulder%d' % rng.integers(3), x, y, rng.uniform(0, 360), rng.uniform(.6, 1.6), dz=-.1) if math.dist((x, y), (73.5, 78)) > 6.5 and float(height(x, y)) < 8.7 and steep(x, y) < .8 else None)
    # 木立: 歩ける所の外の斜面に
    n = 5200; X, Y = rng.uniform(-205, 200, n), rng.uniform(-180, 188, n); Z = height(X, Y); W = walkable(X, Y); f = noise2(X, Y, .03, 2, 14); r = np.hypot((X + 5) / 1.16, Y + 6); ok = (W < -3.4) & (Z > 5.4) & (f > -.36) & (r < 176)
    ok &= ~((np.abs(X + 25.5) < 19) & (Y > 60)) & ~((np.abs(X - FALL[0]) < 9) & (Y > 92)) & (inside(X, Y, LAKE) < -7) & ~((X > -46) & (X < 34) & (Y > -68) & (Y < -38)) & ~((X > -80) & (X < 40) & (Y < -40) & (Y > -62) & (Z < 14) & (rng.random(n) < .6)); X, Y, r = X[ok], Y[ok], r[ok]; done = []
    for x, y, q in zip(X, Y, r):
        if len(done) >= 760: break
        if all((x - a) ** 2 + (y - b) ** 2 > (24 if q < 120 else 40) for a, b, _ in done): done.append((x, y, q))
    for x, y, q in done: put(('sato_cedar%d' if q < 112 and rng.random() < .5 else 'cedar%d') % rng.integers(2), x, y, rng.uniform(0, 360), rng.uniform(.62, .92) if q < 112 else rng.uniform(1.0, 1.7), dz=-.2)
    # 竹: 参道と、竹林の獣道
    n = 9000; X, Y = rng.uniform(-60, 124, n), rng.uniform(-128, 4, n); d1 = np.minimum(along(X, Y, PATHS['sando'][0])[0] - 2.9, along(X, Y, PATHS['under'][0])[0] - 2.6); d2 = np.minimum(along(X, Y, PATHS['grove'][0])[0] - 2.4, np.hypot(X - B[0], Y - B[1]) - 7.2); free = (np.hypot(X + 3.3, Y + 73) > 12) & (np.hypot(X + 6, Y + 118) > 5.2) & (np.hypot(X + 39, Y + 105) > 4.6) & (road(X, Y) > .6)
    ok = free & (((d1 > .2) & (d1 < 7.5) & (Y < -83)) | ((d2 > .2) & (d2 < 9) & (X > 84) & (Y < -10))); X, Y = X[ok], Y[ok]; take = rng.random(len(X)) < .85; X, Y = X[take][:1500], Y[take][:1500]
    for q in (0, 1): m = np.arange(len(X)) % 2 == q; many('mizu_bamboo%d' % q, X[m], Y[m], rng.uniform(.82, 1.2, m.sum()))
    # 桜と欅を少し。里と丘の目印に
    for n, x, y, s in (('sakura0', -11.5, -68.5, .85), ('sakura1', -124, 44, .9), ('sakura2', -84.5, 36, .8), ('sakura0', 63, 98.5, .8), ('sakura1', 114.5, 30, .75)): put(n, x, y, rng.uniform(0, 360), s, dz=-.1)
    for x, y, s in ((-122, 10.5, 1.1), (-126, 19, 1.3), (-86, 44, 1.3), (-37, 80.5, 1.2), (96, 60, 1.3), (92, -20, 1.2), (12, -74, 1.2)): put('sato_keyaki%d' % rng.integers(2), x, y, rng.uniform(0, 360), s, dz=-.05)
    # 里の暮らしの物
    for n, x, y, r, s in (('sato_barrel', -115, 22, 0, 1), ('sato_barrel', -114.2, 22.8, 0, .9), ('sato_firewood', -112.6, 37.4, 20, 1), ('sato_laundry', -122, 25.5, 40, 1), ('sato_baskets', -96.6, 24, 60, 1), ('sato_baskets', -118.5, 21, 200, 1), ('sato_barrel', -95.2, 30.4, 0, 1), ('sato_firewood', -127, 33.5, 100, 1), ('sato_barrel', 104, 41, 0, 1), ('sato_baskets', 110, 46.6, 30, 1)): put(n, x, y, r, s)
    # 草と低木: 歩ける所の近く
    n = 60000; X, Y = rng.uniform(-140, 126, n), rng.uniform(-128, 106, n); W = walkable(X, Y); ok = (W > -9) & (W < 60); X, Y, W = X[ok], Y[ok], W[ok]; D = worn(X, Y); M = dried(X, Y); Z = height(X, Y); q = np.hypot((X - BASIN_C[0]) / BASIN_R[0], (Y - BASIN_C[1]) / BASIN_R[1]); ok = (D < .42) & (M < .12) & (Z > 2.5) & (q > 1.06); x0, x1, y0, y1 = CLOISTER; ok &= ~((X > 82) & (X < x1 + 1) & (Y > y0 - 1) & (Y < y1 + 1))
    for a, b, c, d in HOLES: ok &= ~((X > a - 1) & (X < b + 1) & (Y > c - 1) & (Y < d + 1))
    front = (X > -34) & (X < 26) & (Y > -66.5) & (Y < -36); ok &= ~(front & (rng.random(len(X)) < .86))      # 丘の前は、眺めをふさがない
    X, Y, W = X[ok], Y[ok], W[ok]; f = noise2(X, Y, .13, 3, 31); g = rng.random(len(X)) < .20 + .30 * np.clip(f + .3, 0, 1) + .2 * (W < 1.5); X, Y, W = X[g][:11000], Y[g][:11000], W[g][:11000]; g = steep(X, Y) < 1.0; X, Y, W = X[g], Y[g], W[g]; tall = rng.random(len(X)) < .5; many('sato_grass0', X[tall], Y[tall], rng.uniform(.8, 1.5, tall.sum())); many('sato_grass1', X[~tall], Y[~tall], rng.uniform(.9, 1.5, (~tall).sum()))
    g = steep(X, Y) < .9; X, Y, W = X[g], Y[g], W[g]; clear_ = ~((X > -34) & (X < 26) & (Y > -66.5) & (Y < -36)); s = clear_ & (W < .2) & (rng.random(len(X)) < .10); many('sato_bush', X[s], Y[s], rng.uniform(.8, 1.7, s.sum()), -.05); s = clear_ & (W < 1.0) & (rng.random(len(X)) < .035); many('sato_azalea', X[s], Y[s], rng.uniform(.8, 1.3, s.sum()), -.05)
    # 葦: 湿地と水際
    n = 9000; X, Y = rng.uniform(16, 82, n), rng.uniform(-50, -4, n); d = inside(X, Y, LOTUS); ok = (d > -2.6) & (d < 1.1) & (road(X, Y) > .5); ok &= np.array([all(math.dist((x, y), c) > 2.2 for c in STONES + STEADY) for x, y in zip(X, Y)]); X, Y = X[ok][:1100], Y[ok][:1100]; many('mizu_reed', X, Y, rng.uniform(1.6, 2.7, len(X)), -.1)
    # どの場所がどの水面かの升目(1 m)。0 なし 1 湖 2 湿地 3 回廊の入り江 4 西の川 5 淵 6 取水口
    X, Y = np.meshgrid(np.arange(372) - 239.5, np.arange(180) - 59.5); Q = np.zeros(X.shape, np.uint8); x0, x1, y0, y1 = CLOISTER
    Q[(inside(X, Y, LAKE) > -7) | (poly(X, Y, CREEK)[0] < 9)] = 1; Q[(poly(X, Y, WEST)[0] < 9) & (X < -72)] = 4; Q[inside(X, Y, LOTUS) > -2] = 2; Q[(X > x0 - 1) & (X < x1 + 1) & (Y > y0 - 1) & (Y < y1 + 1)] = 3; Q[np.hypot((X - BASIN_C[0]) / BASIN_R[0], (Y - BASIN_C[1]) / BASIN_R[1]) < 1.1] = 5; Q[np.hypot(X - INTAKE[0], Y - INTAKE[1]) < 7.5] = 6
    Q[(abs(X - 8) < 4) & (Y > 11) & (Y < 23)] = 0; Q[(abs(X + 25) < 4) & (Y > 56) & (Y < 72)] = 0; open(os.path.join(OUT, 'suikyo_zones.bytes'), 'wb').write(Q.tobytes())      # 地下への階段の中には、水がない
    pts = dict(start=(-6, -117), p01=P01[:2], rope=(-39, -105), door=(-4.9, -94), p02=(-3.6, -64.0), p03=(-107, 22), p04=P04[:2], p05=(18.5, -33), p06=(86, 1), p07=(8, 10.5), p08=(26.8, 51.5), p09=(-25, 74), p10=(66, 90), a=A[:2], b=B[:2], c=(111, 60), view=(78, 12), intake=(-55.5, 5), pier=(-51, 72), wheel=WHEEL[:2], shrine=SHRINE, torii=TORII)
    Pt = [dict(name=k, p=[round(float(q), 3) for q in (x, height(x, y), y)]) for k, (x, y) in pts.items()]
    json.dump(dict(items=[dict(name=k, p=q) for k, q in I.items()], points=Pt, stones=[round(float(c), 3) for p in STONES for c in p], steady=[float(c) for p in STEADY for c in p], paths=[dict(name=k, w=w, p=[round(float(c), 2) for q in P for c in (q[0], q[2], q[1])]) for k, (P, w) in PATHS.items()], tunnel=[float(c) for p in TUNNEL for c in (p[0], p[2], p[1])]), open(os.path.join(OUT, 'suikyo.json'), 'w')); print('MODEL suikyo:', {k: len(q) // 5 for k, q in I.items()})
reset(); [globals()[a]() for a in sys.argv[sys.argv.index('--') + 1:]]
