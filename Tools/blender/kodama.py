# 桜に住む小さな妖怪: ミノ(蓑を着た子)、ウロ(苔のひげの年寄り)、マメ(葉をかぶった、いちばん小さい子)。高さ1前後で作り、置くときに縮める(顔は +y 向き)
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
SKIN, BARK, DEEP, MOSS, LEAF, BUD, STRAW, INK, WHITE, BLUSH = hexc('#F3E3C6'), hexc('#8A6248'), hexc('#4A3230'), hexc('#7FA050'), hexc('#8CC653'), hexc('#F48FB4'), hexc('#D9B056'), hexc('#1E1620'), hexc('#FFFDF6'), hexc('#F2907E')
B = [('body', -1, (0, 0, .10)), ('head', 0, (0, 0, .46)), ('armL', 0, (-.21, .02, .37)), ('armR', 0, (.21, .02, .37)), ('eyes', 1, (0, .22, .64)), ('lids', 1, (0, .22, .64)), ('top', 1, (0, 0, .92)), ('footL', -1, (-.10, .02, .06)), ('footR', -1, (.10, .02, .06))]
IX = {b[0]: i for i, b in enumerate(B)}
rigid = lambda n: (lambda v: np.tile([IX[n], 0, 0, 0, 1, 0, 0, 0], (len(v), 1)))
def neck(v): u = sstep(.40, .52, v[:, 2]); z = np.zeros(len(v)); return np.stack([z + IX['body'], z + IX['head'], z, z, 1 - u, u, z, z], 1)
def kodama(who):
    k = Kit(); rng = np.random.default_rng({'mino': 3, 'uro': 5, 'mame': 9}[who]); old, tiny = who == 'uro', who == 'mame'
    skin = {'mino': SKIN, 'uro': lerp(SKIN, BARK, .32), 'mame': hexc('#FBEBD8')}[who]; coat = {'mino': hexc('#B9744C'), 'uro': BARK, 'mame': hexc('#9DBB6A')}[who]
    # 体と頭: ひと続きの、どんぐりのような形
    f = lambda X, Y, Z: smin(ell(X, Y, Z, (0, 0, .29), (.225, .200, .225)), ell(X, Y, Z, (0, .005, .66), (.285, .255, .250)), .07)
    V, F = sdf_mesh(f, (-.4, -.4, 0), (.4, .4, 1.05), .022)
    def col(v, n):
        x, y, z = v.T; t = np.array([n3(p, 8, 3) for p in v]); face = 1 - sstep(.86, 1.0, np.hypot(x / .225, (z - .635) / .175) + t * .05); face = face * (y > .02)
        c = lerp(np.tile(coat, (len(v), 1)), coat * .90, sstep(.0, .6, t)[:, None]); c = lerp(c, skin, face[:, None]); ch = np.exp(-(((np.abs(x) - .150) / .040) ** 2 + ((z - .575) / .024) ** 2)) * (y > 0); return lerp(c, BLUSH, (ch * .75)[:, None])
    k.mesh(V, F, 'cloth', col, smooth=True, wfn=neck, var=.05)
    bv = BVHTree.FromPolygons([Vector(p) for p in V], [tuple(map(int, q)) for q in F])
    def on(x, z, o): q = bv.ray_cast(Vector((x, 1, z)), Vector((0, -1, 0))); return np.array(q[0]) + np.array(q[1]) * o * (1 if q[1][1] > 0 else -1)
    # 目: 開いた目と閉じた目。どちらかの骨を縮めて切り替える
    for s in (-1, 1):
        ex, ez, er = s * .098, .640, (.040 if old else .050)
        def dome(r, h, cx, cz, off, cl, b):
            R = [[on(cx + math.cos(a) * r * u * .86, cz + math.sin(a) * r * u, off + h * (1 - u * u)) for a in np.linspace(0, tau, 20, endpoint=False)] for u in (1, .8, .55, .25, .02)]; VV = [q for r_ in R for q in r_]; FF = [(i * 20 + j, i * 20 + (j + 1) % 20, (i + 1) * 20 + (j + 1) % 20, (i + 1) * 20 + j) for i in range(4) for j in range(20)]
            a = np.array([VV[q] for q in FF[0][:3]]); FF = FF if np.cross(a[1] - a[0], a[2] - a[0])[1] > 0 else [q[::-1] for q in FF]; k.mesh(VV, FF, 'paper', cl, smooth=True, wfn=rigid(b), var=0, occlude=False)
        dome(er, .006, ex, ez, .003, INK, 'eyes'); dome(er * .32, .003, ex + .012, ez + er * .42, .011, WHITE, 'eyes'); dome(er * .16, .002, ex - .014, ez - er * .4, .011, WHITE, 'eyes')
        k.tube([on(ex + math.cos(a) * er * .95, ez - .004 + math.sin(a) * er * .42, .004) for a in np.linspace(math.pi, tau, 11)], .0072, 'plain', INK, seg=6, wfn=rigid('lids'), occlude=False)
        if old: k.tube([on(ex + s * d, ez + .078 - d * d * 9, .010) for d in np.linspace(-.05, .06, 7)], [.006, .014, .018, .020, .018, .013, .004], 'cloth', WHITE * .93, seg=8, wfn=rigid('head'))
    if not old: k.tube([on(x, .560 + x * x * 5, .003) for x in np.linspace(-.028, .028, 7)], .0052, 'plain', hexc('#8E3B3B'), seg=6, wfn=rigid('head'), occlude=False)
    # 手と足
    for n, s in (('L', -1), ('R', 1)):
        k.tube([(s * .175, .02, .385), (s * .245, .055, .320), (s * .280, .090, .245)], [.048, .046, .040], 'cloth', coat * .9, seg=12, wfn=rigid('arm' + n)); k.lathe([(.002, -.040), (.030, -.030), (.040, 0), (.030, .030), (.002, .040)], 'cloth', skin, (s * .286, .098, .222), 12, smooth=True, wfn=rigid('arm' + n))
        VV, FF = sdf_mesh(lambda X, Y, Z: ell(X, Y, Z, (s * .105, .045, .050), (.066, .095, .050)), (-.25, -.12, -.02), (.25, .2, .14), .014); k.mesh(VV, FF, 'cloth', coat * .62, smooth=True, wfn=rigid('foot' + n), var=.04)
    def leaf(p, d, L, w, cl, b='top', up=(0, 0, 1)):      # 一枚の葉。根元 p から d の向きへ、反りながら伸びる
        p, d = np.array(p, float), np.array(d, float); d /= np.linalg.norm(d); sd = np.cross(d, up); sd /= np.linalg.norm(sd); nn = np.cross(sd, d); VV = []
        for i in range(9):
            t = i / 8; c = p + d * L * t + nn * (.35 * L * math.sin(t * 2.0) * .5 - L * .22 * t * t); ww = w * math.sin(math.pi * min(t * .92 + .06, 1)) ** .8
            for u in (-1, -.5, 0, .5, 1): VV.append(c + sd * ww * u + nn * abs(u) * ww * .35)
        FF = [(i * 5 + j, i * 5 + j + 1, (i + 1) * 5 + j + 1, (i + 1) * 5 + j) for i in range(8) for j in range(4)]; k.mesh(VV, FF, 'paper', lambda v, n: lerp(cl, cl * .72, (np.exp(-(((v - p) @ sd) / .006) ** 2))[:, None]), smooth=True, solid=.006, wfn=rigid(b), var=.06)
    if who == 'mino':
        # 桜のつぼみの帽子と、蓑
        k.lathe([(.002, .235), (.030, .215), (.066, .150), (.082, .085), (.070, .030), (.034, .0)], 'cloth', lambda v, n: lerp(BUD, WHITE, sstep(1.05, 1.14, v[:, 2])[:, None] * .35), (0, -.01, .895), 18, smooth=True, wfn=rigid('top'))
        for i in range(5): a = i * tau / 5 + .3; leaf((math.cos(a) * .02, math.sin(a) * .02 - .01, .895), (math.cos(a), math.sin(a), .55), .17, .042, LEAF)
        for r, (z, R0, L, m) in enumerate(((.265, .235, .20, 40), (.355, .215, .18, 36), (.435, .175, .17, 30))):
            for i in range(m): a = (i + rng.random() * .6 + r * .5) * tau / m; o = np.array((math.cos(a), math.sin(a) * .92, 0)); l = L * rng.uniform(.85, 1.15); p = o * R0 + (0, 0, z + .05); k.tube([p, p + o * .042 + (0, 0, -l * .4), p + o * (.058 + rng.random() * .025) + (0, 0, -l)], [.012, .013, .002], 'cloth', lerp(STRAW, STRAW * .66, rng.random()), seg=5, flat=.6, wfn=rigid('body'))
        k.tube([(math.cos(a) * .178, math.sin(a) * .165, .462) for a in np.linspace(0, tau, 33)], .014, 'plain', hexc('#B5452F'), seg=8, cap=False, wfn=rigid('body'))
    if old:
        # 苔のひげと、枝の角、杖
        for i in range(34): x = (rng.random() - .5) * .28; z = .575 - rng.random() * .035; l = rng.uniform(.16, .30) * (1 - abs(x) * 2.2); p = on(x, z, .004); k.tube([p, p + (x * .10, .030, -l * .45), p + (x * .25, .012, -l)], [.014, .017, .002], 'cloth', lerp(MOSS, hexc('#DDE6C0'), rng.random() * .75), seg=6, flat=.6, wfn=rigid('head'))
        for s, L in ((-1, .26), (1, .19)):
            p = np.array((s * .11, -.02, .87)); k.tube([p, p + (s * .05, 0, L * .5), p + (s * .03, -.02, L)], [.030, .021, .007], 'bark', DEEP * 1.3, seg=9, noise=.006, nscale=16, wfn=rigid('top')); k.tube([p + (s * .045, 0, L * .45), p + (s * .115, .01, L * .72)], [.014, .004], 'bark', DEEP * 1.3, seg=7, wfn=rigid('top'))
        for i in range(5): a = rng.random() * tau; r = rng.random() * .13; leaf((math.cos(a) * r, math.sin(a) * r - .03, .885), (math.cos(a), math.sin(a), .5), .10, .030, lerp(MOSS, LEAF, rng.random()))
        k.tube([(.300, .135, .0), (.292, .125, .28), (.300, .120, .56), (.270, .115, .66), (.225, .120, .655)], [.020, .017, .019, .017, .012], 'bark', DEEP * 1.2, seg=9, noise=.004, nscale=14, wfn=rigid('armR'))
    if tiny:
        # 双葉
        for s in (-1, 1): leaf((0, -.01, .885), (s, .10, .75), .235, .068, LEAF * (1.04 if s > 0 else .94))
        k.tube([(0, -.01, .86), (0, -.01, .91)], .014, 'plain', LEAF * .8, seg=8, wfn=rigid('top')); k.tube([(math.cos(a) * .190, math.sin(a) * .172, .448) for a in np.linspace(0, tau, 33)], .020, 'cloth', BUD, seg=8, cap=False, wfn=rigid('body'))
    k.ao(.25, 14, floor=.45, ground=0); k.save('kodama_' + who, B)
def rope():
    # 桜の封: 幹に巻く縄(半径1で作る)と、紙垂。青い糸が走る
    k = Kit(); T = np.linspace(0, tau, 97)
    for q in range(3): k.tube([((1 + .055 * math.cos(a * 12 + q * tau / 3)) * math.cos(a), (1 + .055 * math.cos(a * 12 + q * tau / 3)) * math.sin(a), .055 * math.sin(a * 12 + q * tau / 3)) for a in np.linspace(0, tau, 133)], .052, 'cloth', hexc('#CBB27E'), seg=5, cap=False, var=.12)
    k.tube([(1.10 * math.cos(a), 1.10 * math.sin(a), .03 * math.sin(a * 7)) for a in T], .013, 'eye', (.12, .62, 1.0), seg=6, cap=False, var=0)
    for i in range(7):
        a = i * tau / 7 + .2; o = np.array((math.cos(a), math.sin(a), 0)); sd = np.array((-math.sin(a), math.cos(a), 0)); x, z = 0, -.05
        for j in range(4): V = [o * (1.10 + .012 * j) + sd * (x + u) + (0, 0, z + w) for u, w in ((-.075, 0), (.075, 0), (.075, -.17), (-.075, -.17))]; k.mesh(V, [(0, 1, 2, 3)], 'paper', WHITE, solid=.008, var=.03); x += .055 * (1 if j % 2 == 0 else -1); z -= .15
    k.save('seal_rope')
for a in sys.argv[sys.argv.index('--') + 1:]: rope() if a == 'rope' else kodama(a)
