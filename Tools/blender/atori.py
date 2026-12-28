# アトリ: 黄色い小鳥。首に金の鈴、頭に三日月のような冠羽。高さ1で作り、置くときに縮める(顔は +y 向き)。羽根は道しるべの一枚
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
YEL, PALE, INK, CREAM, GOLD, CORD, WHITE = hexc('#FFD21F'), hexc('#FFEB8C'), hexc('#37334A'), hexc('#FFF4DC'), hexc('#D08A14'), hexc('#A85A10'), hexc('#FFFBEF')
B = [('body', -1, (0, 0, .34)), ('head', 0, (0, .02, .60))]
for n, s in (('L', -1), ('R', 1)): B += [('wing' + n, 0, (s * .27, .02, .52)), ('tip' + n, len(B), (s * .57, .02, .52))]
B += [('tail', 0, (0, -.22, .26)), ('legs', 0, (0, 0, .14)), ('bell', 0, (0, .30, .52))]
IX = {b[0]: i for i, b in enumerate(B)}
rigid = lambda n: (lambda v: np.tile([IX[n], 0, 0, 0, 1, 0, 0, 0], (len(v), 1)))
def blend(a, b, u): z = np.zeros(len(u)); return np.stack([z + IX[a], z + IX[b], z, z, 1 - u, u, z, z], 1)
def flower(x, y, r):          # 五弁の桜の中なら 1
    a = np.arctan2(y, x); d = np.hypot(x, y) / r; return 1 - sstep(.80, 1.0, d / (.62 + .38 * np.abs(np.cos(a * 2.5))))
def atori():
    k = Kit()
    # 体と頭
    f = lambda X, Y, Z: smin(smin(ell(X, Y, Z, (0, -.01, .355), (.325, .315, .270)), ell(X, Y, Z, (0, .015, .53), (.262, .255, .18)), .12), ell(X, Y, Z, (0, .03, .715), (.250, .232, .195)), .07)
    def skin(o, d):      # o から d の向きへ進んだときの、体の表面
        o, d = np.array(o, float), np.array(d, float) / np.linalg.norm(d); a, b = 0, .6
        for _ in range(30): m = (a + b) / 2; q = o + d * m; a, b = (m, b) if float(np.ravel(f(*[np.array([x]) for x in q]))[0]) < 0 else (a, m)
        return o + d * a
    V, F = sdf_mesh(f, (-.45, -.45, 0), (.45, .45, 1.0), .025)
    def col(v, n):
        x, y, z = v.T; t = np.array([n3(p, 9, 3) for p in v]) * .05; c = lerp(CREAM, YEL, sstep(.33, .47, z + t * 1.6)[:, None]); c = lerp(c, PALE, (np.clip(sstep(.60, .72, z) * sstep(.05, .2, y) * .35 + sstep(.1, .28, y) * sstep(.60, .50, z) * .45, 0, 1))[:, None])
        cap = sstep(-.02, .03, (z - .80) * .9 - y * .75 + t) * sstep(.60, .66, z + t); back = sstep(.03, -.02, y + .12 + t) * sstep(.10, .06, np.abs(x)) * 0; c = lerp(c, INK, np.clip(cap + back, 0, 1)[:, None])
        blush = np.exp(-(((np.abs(x) - .175) / .038) ** 2 + ((z - .665) / .025) ** 2)) * (y > 0); return lerp(c, hexc('#FF9E3A'), (blush * .55)[:, None])
    k.mesh(V, F, 'cloth', col, smooth=True, wfn=lambda v: blend('body', 'head', sstep(.54, .66, v[:, 2])), var=.04)
    # くちばし・目
    k.tube([(0, .235, .700), (0, .275, .699), (0, .315, .693), (0, .355, .683)], [.046, .036, .020, .002], 'lacquer', INK * .8, seg=12, flat=.8, wfn=rigid('head'))
    for s in (-1, 1):
        o = np.array((s * .52, .85, .10)); o /= np.linalg.norm(o); c = skin((0, .03, .725), o) - o * .008; u = np.cross(o, (0, 0, 1)); u /= np.linalg.norm(u); w = np.cross(u, o)
        def disc(r, h, off, mat, cl, e=1.12):
            R = [[c + o * (off + h * math.cos(p)) + (u * math.cos(a) * r + w * math.sin(a) * r * e) * math.sin(p) for a in np.linspace(0, tau, 20, endpoint=False)] for p in np.linspace(math.pi / 2, .02, 6)]
            VV = [q for r_ in R for q in r_]; FF = [(i * 20 + j, i * 20 + (j + 1) % 20, (i + 1) * 20 + (j + 1) % 20, (i + 1) * 20 + j) for i in range(5) for j in range(20)] + [tuple(100 + j for j in range(20))]; a = np.array([VV[q] for q in FF[0][:3]])
            if np.cross(a[1] - a[0], a[2] - a[0]) @ (a.mean(0) - c) < 0: FF = [q[::-1] for q in FF]
            k.mesh(VV, FF, mat, cl, smooth=True, wfn=rigid('head'), var=0, occlude=False)
        def iris(v, n): z = (v - c) @ w; return lerp(hexc('#D98A1E'), hexc('#17121C'), sstep(-.036, -.012, z)[:, None])
        disc(.049, .022, .008, 'plain', iris); q = c.copy(); c = q + u * s * .012 + w * .020 + o * .024; disc(.0135, .006, .003, 'paper', (1, 1, 1), 1); c = q - u * s * .010 - w * .018 + o * .024; disc(.006, .004, .003, 'paper', (1, 1, 1), 1)
    # 冠羽: 三日月の形に、後ろへ反る
    for x, h, b, r in ((0, .235, .17, .030), (-.045, .125, .13, .017), (.045, .135, .14, .018)):
        T_ = np.linspace(0, 1, 14); P = [(x * (1 + t), .02 + .045 * math.sin(t * 2.2) - b * t ** 2.2, .885 + h * math.sin(t * 1.9)) for t in T_]; k.tube(P, r * np.sin(np.clip(T_ * .86 + .13, 0, 1) * math.pi) ** .8 + .001, 'cloth', lambda v, n: lerp(YEL, PALE, sstep(.9, 1.1, v[:, 2])[:, None]), seg=10, flat=.6, wfn=rigid('head'), var=.02)
    # 翼: 左右へ広げた形。根元から先へ、墨色の地に黄色の帯と桜
    for n, s in (('L', -1), ('R', 1)):
        A, C = 34, 18; V, UV = [], []
        for i in range(A):
            t = i / (A - 1); sc = abs(math.sin(t * math.pi * 5.5)); lead = .13 * (1 - t ** 3) + .02; trail = -.17 - .11 * math.sin(min(t * 1.25, 1) * math.pi * .5) + .15 * t ** 4 - .035 * sc
            for j in range(C): u = j / (C - 1); V.append((s * (.22 + .56 * t - .05 * u * t), .02 + lerp(lead, trail, u), .52 + .050 * math.sin(u * math.pi) * (1 - t * .6) + .05 * math.sin(t * math.pi) * .6)); UV.append((t, u))
        F = [(i * C + j, i * C + j + 1, (i + 1) * C + j + 1, (i + 1) * C + j) for i in range(A - 1) for j in range(C - 1)]; F = F if s < 0 else [q[::-1] for q in F]
        def wc(v, nn, s=s):
            x, y = v[:, 0] * s, v[:, 1]; x = x - .05; t = (x - .17) / .56; c = np.tile(INK, (len(v), 1)); c = lerp(c, INK * 1.5, (np.abs(np.sin(t * math.pi * 5.5)) * .3)[:, None]); band = sstep(.030, .012, np.abs(y + .085 + .06 * t)) * sstep(.20, .30, t); tips = sstep(-.215, -.245, y) * sstep(.30, .42, t) * sstep(1.0, .8, t); c = lerp(c, YEL, np.clip(band + tips, 0, 1)[:, None])
            c = lerp(c, WHITE, flower(x - .335, y - .045, .068)[:, None]); c = lerp(c, GOLD, sstep(.013, .008, np.hypot(x - .335, y - .045))[:, None])
            for q in range(5): c = lerp(c, CREAM, (sstep(1.1, .8, np.hypot((x - .44 - q * .030) / .015, (y - .03 + q * .008 - (q % 2) * .014) / .0085)))[:, None])   # 稲穂
            return c
        k.mesh(V, F, 'cloth', wc, solid=.020, smooth=True, wfn=lambda v, n=n: blend('wing' + n, 'tip' + n, sstep(.50, .62, np.abs(v[:, 0]))), var=.03)
    # 尾: 三枚
    for x in (-1, 0, 1):
        T_ = np.linspace(0, 1, 12); P = [(x * (.030 + .070 * t), -.20 - .30 * t, .27 - .17 * t - abs(x) * .012) for t in T_]
        k.tube(P, .020 + .042 * np.sin(np.clip(T_ * .80 + .10, 0, 1) * math.pi) ** .7, 'cloth', lambda v, n, x=x: lerp(INK, YEL, (sstep(-.30, -.34, v[:, 1]) * sstep(-.47, -.44, v[:, 1]) * (abs(x) > 0))[:, None]), seg=12, flat=.28, wfn=rigid('tail'), up=(0, 0, 1), var=.03)
    # 脚
    for s in (-1, 1):
        k.tube([(s * .085, 0, .15), (s * .088, -.005, .08), (s * .090, .005, .018)], [.016, .012, .013], 'plain', INK, seg=8, wfn=rigid('legs'))
        for a in (-.5, 0, .5, math.pi): L = .085 if a < 3 else .055; k.tube([(s * .09, .005, .016), (s * .09 + math.sin(a) * L * .6, .005 + math.cos(a) * L * .6, .015), (s * .09 + math.sin(a) * L, .005 + math.cos(a) * L, .003)], [.012, .010, .003], 'plain', INK, seg=6, wfn=rigid('legs'))
    # 紐・蝶結び・鈴
    a = np.linspace(0, tau, 49); k.tube([skin((0, .015, .575 - .035 * math.sin(q)), (math.cos(q), math.sin(q), 0)) + np.array((math.cos(q), math.sin(q), 0)) * .006 for q in a], .015, 'gold', CORD, seg=8, cap=False, wfn=rigid('body'))
    b = skin((0, .015, .552), (.62, .78, 0)) + np.array((.62, .78, 0)) * .016
    for s in (-1, 1): k.tube([b, b + (s * .035, .012, .040), b + (s * .080, .0, .030), b + (s * .060, .004, -.012), b], .0115, 'gold', CORD, seg=7, wfn=rigid('body')); k.tube([b, b + (s * .018, .010, -.045), b + (s * .030, .006, -.095)], [.011, .011, .013], 'gold', CORD, seg=7, wfn=rigid('body'))
    by = skin((0, .015, .478), (0, 1, 0))[1] + .046
    k.lathe([(.002, -.056), (.026, -.050), (.047, -.030), (.056, -.004), (.060, -.002), (.060, .006), (.056, .008), (.046, .034), (.024, .050), (.010, .054), (.010, .066), (.002, .068)], 'gold', GOLD, (0, by, .478), 24, wfn=rigid('bell'), smooth=True)
    k.box((0, by + .040, .448), (.013, .020, .044), 'dark', INK * .4, bevel=.002, wfn=rigid('bell'))
    k.ao(.25, 14, floor=.45); k.save('atori', B)
def feather():
    k = Kit(); A, C = 22, 9; V = []
    for i in range(A):
        t = i / (A - 1); w = .040 * math.sin(min(1, t * 1.12) * math.pi) ** .7 * (1 - .25 * t) + .001
        for j in range(C): u = j / (C - 1) * 2 - 1; V.append((u * w + .05 * t * t, .012 * (1 - abs(u)) + .03 * math.sin(t * 2.6), -.15 + .34 * t + abs(u) * -.018))
    F = [(i * C + j, i * C + j + 1, (i + 1) * C + j + 1, (i + 1) * C + j) for i in range(A - 1) for j in range(C - 1)]
    k.mesh(V, F, 'cloth', lambda v, n: lerp(PALE, INK, sstep(.10, .16, v[:, 2])[:, None]), solid=.003, smooth=True, var=.05); k.tube([(0, .008, -.21), (0, .014, -.10), (.012, .034, .04), (.045, .02, .17)], [.004, .004, .003, .001], 'paper', CREAM, seg=6); k.save('feather')
reset()
for a in sys.argv[sys.argv.index('--') + 1:]: {'bird': atori, 'feather': feather}[a]()
