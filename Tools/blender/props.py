# 鳥居・石灯籠・玉垣・岩・石段の材料
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
RED, STONE, DARK, GOLD, ROPE, MOSS = hexc('#D83A28'), hexc('#8E95A2'), hexc('#2E3340'), hexc('#E2B456'), hexc('#C9A46C'), hexc('#5F8A3C')
def mossy(base, lo=0.0, hi=1.5, amt=1.0):
    def f(v, n):
        t = np.array([n3(p, 1.7, 4, 3) for p in v]); k = np.clip((n[:, 2] * .8 + .15) + t * .9 - .35, 0, 1) * (1 - sstep(lo, hi, v[:, 2])) * amt
        return lerp(base[None], lerp(MOSS * .8, MOSS * 1.2, np.clip(t + .5, 0, 1)[:, None]), sstep(.15, .5, k)[:, None])
    return f

def torii():
    k = Kit(); X, H = 4.9, 10.6
    for s in (-1, 1):
        lean = lambda z: s * (X - z * .035)
        k.loft([[(lean(z) + r * math.cos(a), r * math.sin(a), z) for a in np.linspace(0, tau, 40, endpoint=False)] for z, r in [(z, .80 - z * .012) for z in np.linspace(1.2, H, 26)]], 'paint', RED, noise=.012, nscale=.8, angle=60)
        k.loft([[(lean(z) + r * math.cos(a), r * math.sin(a), z) for a in np.linspace(0, tau, 40, endpoint=False)] for z, r in ((-.6, 1.12), (0, 1.12), (.7, 1.08), (1.45, 1.05), (1.62, .98), (1.66, .80))], 'stone', mossy(DARK * 1.5, 1.0, 3.0), noise=.05, nscale=1.3, dens=.5, angle=60)
        k.lathe([(.76, 0), (1.04, .05), (1.1, .18), (1.06, .36), (.8, .42)], 'paint', RED * .92, (lean(H), 0, H - .16), 36, angle=30)
        for a in (-1, 1): k.box((lean(8.45) + a * .98, 0, 8.45 + .43), (.42, .62, .16), 'paint', RED * .8, .03, tilt=-a * .10)
    k.box((0, 0, 8.45), (13.6, .56, .86), 'paint', RED, .05, dens=.8)
    k.box((0, 0, 9.65), (.95, .5, 1.6), 'paint', RED * .95, .05, dens=.6)
    def beam(hw, dep, z0, th, up, mat, col, flare, n=41, over=0):
        R = []
        for i in range(n):
            t = i / (n - 1) * 2 - 1; x = t * hw; z = z0 + up * abs(t) ** 2.6; e = flare * t
            R.append([(x, -dep - over, z), (x, dep + over, z), (x + e, dep * 1.12 + over, z + th * .86), (x + e, 0, z + th * (1.0 + .22 * (over > 0))), (x + e, -dep * 1.12 - over, z + th * .86)])
        k.loft(R, mat, col, bevel=.035, angle=30)
    beam(8.0, .46, 10.62, .62, .85, 'paint', RED, .16); beam(8.45, .60, 11.22, .60, 1.0, 'paint', RED * 1.03, .26); beam(8.75, .74, 11.80, .30, 1.08, 'roofcap', DARK * 1.15, .30, over=.16)
    # 注連縄: 3本よりの縄と紙垂
    def cat(t): return np.array([lerp(-4.0, 4.0, t), -.62, 8.35 - 1.55 * (1 - (2 * t - 1) ** 2)])
    n = 190; ts = np.linspace(0, 1, n)
    for st in range(3):
        P = []; R = []
        for t in ts:
            r = .13 + .10 * math.sin(math.pi * t); a = t * 74 + st * tau / 3; P.append(cat(t) + np.array([0, math.cos(a) * r * .62, math.sin(a) * r * .62])); R.append(r * .66)
        k.tube(P, R, 'plain', ROPE, seg=8, var=.22)
    for i, t in enumerate((.14, .33, .52, .71, .88)):
        p = cat(t); p[2] -= .2; w, h = .19, .30; V, F = [], []
        for j in range(4):
            x0 = p[0] + j * .11 * (1 if i % 2 else -1); z = p[2] - j * h * .82; b = len(V); V += [(x0 - w, p[1] - .02 - j * .02, z), (x0 + w, p[1] - .02 - j * .02, z - .05), (x0 + w, p[1] - .05 - j * .02, z - h - .05), (x0 - w, p[1] - .05 - j * .02, z - h)]; F.append((b, b + 1, b + 2, b + 3))
        k.mesh(V, F, 'paper', (.98, .97, .94), solid=.012, var=.03)
        k.tube([p + np.array([.0, 0, .02 - q * .05]) for q in range(9)], [.09, .1, .1, .06, .05, .07, .09, .1, .1], 'plain', ROPE * .95, seg=8)
    k.ao(2.2, 24, ground=0); k.save('torii')

def sq_ring(h, z, rnd, n=8, up=0.0):
    """角の丸い正方形。up は角だけ持ち上げる量"""
    P = []
    for c in range(4):
        for j in range(n):
            t = j / n; a = (c + t) * tau / 4 - tau / 8; q = 1 / max(abs(math.cos(a)), abs(math.sin(a))); r = h * lerp(q, 1.0 + (q - 1) * .55, rnd); e = ((q - 1) / .4142) ** 2; P.append((r * math.cos(a), r * math.sin(a), z + up * e))
    return P
def lantern():
    k = Kit(); S = STONE; m = mossy(S, .4, 1.3); L = lambda R, c=S, **q: k.loft([sq_ring(*r) for r in R], 'stone', c, noise=.018, nscale=3.5, angle=28, **q)
    L([(.62, -.3, .2), (.62, .20, .2), (.58, .25, .3)], m, bevel=.02, dens=.3); L([(.47, .25, .3), (.46, .40, .3), (.36, .50, .5)], m, bevel=.02, dens=.3)
    L([(.25, .48, .7), (.23, .62, .7), (.20, .95, .7), (.205, 1.25, .7), (.25, 1.38, .7)], m, dens=.2); L([(.26, .86, .5), (.28, .90, .5), (.28, .98, .5), (.26, 1.02, .5)])
    L([(.27, 1.36, .4), (.42, 1.50, .3), (.45, 1.54, .25), (.45, 1.64, .25), (.36, 1.68, .3)], bevel=.012)
    k.loft([sq_ring(.245, 1.67, 0), sq_ring(.245, 2.13, 0)], 'glow', (1, .72, .36), var=0)      # 火袋の灯り
    for a in range(4):
        c, s_ = math.cos(a * tau / 4), math.sin(a * tau / 4); R = lambda x, y: (x * c - y * s_, x * s_ + y * c)
        k.box((*R(.27, .27), 1.90), (.085, .085, .47), 'stone', S * .95, .012); 
        for z in (1.70, 2.11): k.box((*R(.285, 0), z), (.05, .5, .06), 'stone', S * .95, .008, rot=a * tau / 4)
        for y in (-.115, 0, .115): k.box((*R(.262, y), 1.9), (.022, .02, .40), 'plain', hexc('#3A2A24'), 0, rot=a * tau / 4)
        for z in (1.83, 1.97): k.box((*R(.262, 0), z), (.022, .44, .02), 'plain', hexc('#3A2A24'), 0, rot=a * tau / 4)
    top = mossy(S * .9, 3, 4, .75)
    L([(.36, 2.12, .2, 8, 0), (.68, 2.17, .05, 8, .13), (.70, 2.23, .05, 8, .15), (.52, 2.33, .08, 8, .06), (.36, 2.46, .12, 8, .02), (.22, 2.60, .3, 8, 0), (.17, 2.66, .5, 8, 0)], top, bevel=.012, dens=.25)
    k.lathe([(.12, 0), (.17, .03), (.17, .08), (.09, .11), (.10, .15), (.155, .22), (.15, .29), (.08, .36), (.02, .43)], 'stone', S, (0, 0, 2.66), 18, angle=50); k.ao(1.0, 24, ground=0); k.save('lantern')

def fence():
    k = Kit(); m = mossy(STONE * .95, .3, 1.5, .9); random.seed(3)
    for i in range(5):
        x = -2 + i * .8 + .4; big = i == 0; h = 1.5 if big else 1.22 + random.uniform(-.04, .04); w = .30 if big else .2
        if big: x = -2.0
        k.box((x, 0, h / 2 - .2), (w, w, h + .4), 'stone', m, .03, dens=.35, noise=.012, nscale=3); k.box((x, 0, h + .05), (w * 1.12 if big else w * .9, w * 1.12 if big else w * .9, .10), 'stone', m, .035, taper=.6)
    for z in (.42, .92): k.box((0, 0, z), (4.0, .13, .17), 'stone', m, .02, dens=.5, noise=.01, nscale=3)
    k.ao(1.0, 20, ground=0); k.save('fence')

def rocks():
    for r in range(4):
        rng = np.random.default_rng(40 + r); ns = rng.normal(size=(15, 3)); ns[:, 2] *= .55; ns /= np.linalg.norm(ns, axis=1)[:, None]; ds = rng.uniform(.62, 1.0, 15)
        if r > 1: ns[:, 2] *= .4; ns /= np.linalg.norm(ns, axis=1)[:, None]
        sc = [(1.2, 1, .8), (1, .9, 1.1), (1, .9, 1.9), (1.7, 1, 1.5)][r]
        def f(X, Y, Z):
            x, y, z = X / sc[0], Y / sc[1], Z / sc[2]; d = np.full(X.shape, -9.0)
            for n, q in zip(ns, ds): d = -smin(-d, -(x * n[0] + y * n[1] + z * n[2] - q), .05)
            w = np.sin(Z * 7 + np.sin(X * 3 + r) * 1.2) * .02 + np.sin(X * 5 + Y * 4 + Z * 2) * .025; return d + w      # 層になった岩肌
        V, F = sdf_mesh(f, (-2.4, -2, -2.4), (2.4, 2, 2.4), .11, .02); k = Kit(); hi = V[:, 2].max()
        k.mesh(V, F, 'rock', lambda v, n: lerp(lerp(hexc('#5D6880'), hexc('#8D99AC'), sstep(-.6, .7, n[:, 2] + n[:, 0] * .3)[:, None]), MOSS[None] * .85, sstep(.55, .85, n[:, 2] + np.array([n3(p, 1.4) for p in v]) * .5)[:, None]), noise=.07, nscale=2.2, angle=26); k.ao(1.5, 18); k.save('rock%d' % r)

def step():
    k = Kit(); random.seed(5); x = -4.5                      # 幅9mの一段。不ぞろいの石を並べる
    while x < 4.4:
        w = min(random.uniform(1.0, 1.9), 4.5 - x); w = 4.5 - x if 4.5 - x - w < .6 else w
        k.box((x + w / 2, .25 + random.uniform(-.015, .015), -.14), (w - .02, .54, .34), 'stone', mossy(STONE * random.uniform(.88, 1.06), -.5, .6, .45), .028, dens=.5, noise=.012, nscale=2.5); x += w
    k.ao(.6, 16); k.save('step')
reset(); [globals()[a]() for a in (sys.argv[sys.argv.index('--') + 1:] or ['torii', 'lantern', 'fence', 'rocks', 'step'])]
