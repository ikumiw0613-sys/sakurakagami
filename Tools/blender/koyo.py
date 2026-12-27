# 狐面の小妖: 足のない影の体に、破れた着物と白い狐面。右手に小太刀、尾は1本(顔は +y 向き)
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
NIGHT, VIOLET, WISP, RED, GOLD, WHITE = hexc('#120E2A'), hexc('#4A3A86'), hexc('#2E8FB4'), hexc('#C4202C'), hexc('#F0C060'), hexc('#F7F5FF')
rng = np.random.default_rng(7)
B = [('hip', -1, (0, 0, .58)), ('chest', 0, (0, 0, .84)), ('head', 1, (0, 0, 1.10))]
ARM = {}
for s, n in ((1, 'R'), (-1, 'L')):
    P = [(s * .15, 0, 1.00), (s * .34, .03, .87), (s * .50, .08, .76)]; ARM[n] = (len(B), P)
    for i in range(3): B.append((('upper', 'lower', 'hand')[i] + n, 1 if i == 0 else len(B) - 1, P[i]))
HEM = len(B)
for i in range(4): a = i * tau / 4; B.append(('hem%d' % i, 0, (math.cos(a) * .14, math.sin(a) * .12, .50)))
TAIL = len(B); TP = np.array([(0, -.12 - .62 * math.sin(t * 1.9) * .8, .60 - .10 * math.sin(t * 3.1) + .62 * t * t) for t in np.linspace(0, 1, 40)])
for i in range(4): B.append(('tail%d' % i, 0 if i == 0 else len(B) - 1, tuple(TP[i * 10])))
rigid = lambda b: (lambda v: np.tile([b, 0, 0, 0, 1, 0, 0, 0], (len(v), 1)))
def wbody(v):
    low = 1 - sstep(.14, .52, v[:, 2]); up = sstep(.66, .84, v[:, 2]); a = np.arctan2(v[:, 1], v[:, 0]) % tau / tau * 4
    i = np.floor(a).astype(int) % 4; f = a - np.floor(a); j = (i + 1) % 4
    return np.stack([np.zeros(len(v)), np.ones(len(v)), i + HEM, j + HEM, (1 - low) * (1 - up), up * (1 - low), low * (1 - f), low * f], 1)
def warm(k0):
    def w(v):
        u = sstep(.27, .41, np.abs(v[:, 0])); z = np.zeros(len(v)); return np.stack([z + k0, z + k0 + 1, z, z, 1 - u, u, z, z], 1)
    return w
def dye(v, n):
    t = np.array([n3(p, 5, 3) for p in v]); c = lerp(NIGHT, VIOLET, np.clip(sstep(.30, 1.05, v[:, 2]) * .85 + t * .3, 0, 1)[:, None]); g = np.clip(1 - sstep(.02, .26, v[:, 2]) + t * .3, 0, 1); return lerp(c, WISP, (g * .75)[:, None])
k = Kit(); S = 48
# 着物: 裾は細く裂けて、煙のように伸びる
PROF = [(.300, .265, .10), (.292, .255, .20), (.262, .225, .34), (.222, .185, .48), (.170, .138, .62), (.162, .128, .70), (.178, .130, .82), (.186, .126, .93), (.160, .108, 1.01), (.085, .075, 1.07), (.055, .055, 1.12)]
jag = np.array([.11 * abs(math.sin(j / S * tau * 4.5)) ** 1.6 + .07 * rng.random() for j in range(S)])
R = [[(a * (1 + .05 * math.cos(j / S * tau * 9) * (z < .5)) * math.cos(j / S * tau), b * (1 + .05 * math.cos(j / S * tau * 9) * (z < .5)) * math.sin(j / S * tau), z + (jag[j] - .10 if i == 0 else 0)) for j in range(S)] for i, (a, b, z) in enumerate(PROF)]
m = S; V = [p for r in R for p in r]; F = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(len(R) - 1) for j in range(m)]
k.mesh(V, F, 'cloth', dye, smooth=True, wfn=wbody, var=.05)
for r0, z in ((.166, .615), (.172, .650), (.170, .685)): k.tube([(math.cos(a) * r0 * 1.03, math.sin(a) * r0 * .82, z) for a in np.linspace(0, tau, 33)], .021, 'plain', RED, seg=8, cap=False, wfn=wbody)
k.tube([(math.cos(a) * .184, math.sin(a) * .152, .652) for a in np.linspace(0, tau, 33)], .008, 'gold', GOLD, seg=6, cap=False, wfn=wbody)
for s in (-1, 1): k.tube([(s * -.012, .150, .72), (s * .030, .148, .84), (s * .062, .122, .97), (s * .060, .060, 1.07), (s * .030, -.05, 1.12)], [.013, .017, .018, .018, .014], 'plain', hexc('#D9D4F0'), seg=8, flat=.5, wfn=wbody)
# 袖: 手首へ向かって下へ広がる
for n, (b0, P) in ARM.items():
    P = np.array(P); s = 1 if n == 'R' else -1; W = warm(b0); rings = []
    for t in np.linspace(0, 1, 9):
        c = lerp(P[0], P[1], t * 2) if t < .5 else lerp(P[1], P[2], t * 2 - 1); d = np.array([0, 1.0, 0]); dn = np.array([s * -.35, 0, -.94]); drop = .070 + .235 * t ** 1.5; w = .066 + .012 * t
        rings.append([c + d * w * math.sin(a) * (1 if math.cos(a) < .3 else .8) + dn * (math.cos(a) * (drop * .5 + .03) + drop * .5 - .035) + (0, 0, .012 * math.sin(a * 5 + t * 9) * t) for a in np.linspace(0, tau, 20, endpoint=False)])
    m = 20; V = [p for r in rings for p in r]; F = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(8) for j in range(m)]
    a = np.array([V[q] for q in F[60][:3]]); mid = np.mean(rings[3], 0); F = F if np.cross(a[1] - a[0], a[2] - a[0]) @ (a.mean(0) - mid) > 0 else [f[::-1] for f in F]
    def sl(v, nn, P=P): q = sstep(.38, .50, np.abs(v[:, 0])); return lerp(dye(v + (0, 0, .10), nn), RED * .9, (sstep(.44, .47, np.abs(v[:, 0])) * .85)[:, None])
    k.mesh(V, F, 'cloth', sl, smooth=True, wfn=W, var=.04)
    h = P[2]; H = rigid(b0 + 2); k.tube([P[1], lerp(P[1], h, .6), h], [.030, .026, .028], 'dark', NIGHT, seg=10, wfn=W)
    k.lathe([(.004, -.045), (.030, -.030), (.036, 0), (.028, .028), (.004, .040)], 'dark', NIGHT, h, 12, wfn=H)
    if n == 'L':
        for j in range(4): u = (j - 1.5) * .017; k.tube([h + (u, .02, 0), h + (u * 1.6, .065, .004), h + (u * 2.0, .115, -.014)], [.011, .009, .002], 'dark', NIGHT, seg=6, wfn=H)
        continue
    # 小太刀: 手から前へまっすぐ
    k.tube([h + (0, y, 0) for y in (-.10, -.05, 0, .05, .09)], [.015, .017, .015, .016, .017], 'plain', RED * .7, seg=10, wfn=H, up=(1, 0, 0)); k.lathe([(.004, -.006), (.040, -.004), (.040, .004), (.004, .006)], 'gold', GOLD, (0, 0, 0), 16, wfn=H)
    q = k.V[-1]; k.V[-1] = np.stack([q[:, 0], q[:, 2], q[:, 1]], 1) + h + (0, .10, 0); q = k.N[-1]; k.N[-1] = np.stack([q[:, 0], q[:, 2], q[:, 1]], 1)
    for mt in ('gold',): k.T[mt][-1] = k.T[mt][-1][:, ::-1]
    L = np.linspace(0, 1, 14); V = []
    for t in L: y = .105 + .56 * t; z = .050 * t * t; w = .017 * (1 - .25 * t) * (1 if t < .9 else (1 - t) * 10 * .95 + .05); V += [h + (0, y, z + w), h + (.0045, y, z + w * .35), h + (0, y, z - w), h + (-.0045, y, z + w * .35)]
    F = [(i * 4 + j, i * 4 + (j + 1) % 4, (i + 1) * 4 + (j + 1) % 4, (i + 1) * 4 + j) for i in range(13) for j in range(4)]; a = np.array([V[q] for q in F[1][:3]]); F = F if np.cross(a[1] - a[0], a[2] - a[0])[0] > 0 else [f[::-1] for f in F]
    k.mesh(V, F, 'steel', lambda v, nn: np.tile(hexc('#CFE6FF'), (len(v), 1)), wfn=H, var=0, angle=25)
# 頭: 黒い髪と、その前の白い面
C0 = np.array((0, .0, 1.24)); V, F = sdf_mesh(lambda X, Y, Z: smin(ell(X, Y, Z, (0, -.015, 1.245), (.142, .132, .160)), ell(X, Y, Z, (0, -.075, 1.14), (.120, .085, .150)), .05), (-.25, -.3, .9), (.25, .25, 1.5), .016, .1); k.mesh(V, F, 'cloth', NIGHT * 1.2, smooth=True, wfn=rigid(2), var=.05)
for i in range(46):
    a = lerp(-2.5, 2.5, rng.random()); z = 1.36 - .16 * rng.random(); p = np.array((math.sin(a) * .13, -math.cos(a) * .125 - .012, z)); L = rng.uniform(.30, .52) * (1 if abs(a) < 1.6 else .75); o = np.array((math.sin(a), -math.cos(a), 0))
    k.tube([p, p + o * .035 + (0, 0, -L * .3), p + o * .045 + (0, 0, -L * .65), p + o * (.03 + .05 * rng.random()) + (0, 0, -L)], [.020, .026, .018, .001], 'cloth', lerp(NIGHT, VIOLET, rng.random() * .55), seg=6, flat=.5, wfn=rigid(2), occlude=False)
def face(X, Y, Z):
    A = np.abs(X); d = ell(X, Y, Z, (0, .010, 1.245), (.158, .150, .178)); d = smin(d, cone(X, Y, Z, (0, .12, 1.185), (0, .238, 1.150), .058, .020), .05); d = smin(d, ell(A, Y, Z, (.085, .085, 1.175), (.055, .050, .045)), .04); return -smin(-d, ell(A, Y, Z, (.066, .165, 1.262), (.050, .030, .022)), .02)
def shell(X, Y, Z): h = face(X, Y, Z); return np.maximum(np.maximum(h - .010, -(h + .006)), .040 + .10 * np.maximum(1.12 - Z, 0) - Y)
def paint(v, n):
    x, z, A = v[:, 0], v[:, 2], np.abs(v[:, 0]); c = np.tile(WHITE, (len(v), 1)); q = np.zeros(len(v)); f = v[:, 1] > .05
    ex, ez = A - .068, z - 1.262; r = math.radians(24); u, w = ex * math.cos(r) + ez * math.sin(r), -ex * math.sin(r) + ez * math.cos(r); q = np.maximum(q, 1 - sstep(.85, 1.1, np.hypot(u / .058, w / .024)))   # 目のふち
    for i in range(3): zz = 1.178 - i * .026 + (A - .10) * (.30 - .2 * i); q = np.maximum(q, (1 - sstep(.0045, .0085, np.abs(z - zz))) * sstep(.078, .088, A) * (1 - sstep(.128 - i * .008, .136 - i * .008, A)))      # 頬の筋
    fz = z - 1.345; q = np.maximum(q, (1 - sstep(.0, .004, A - .016 * np.clip(1 - np.abs(fz) / .042, 0, 1) ** .7))); q = np.maximum(q, (1 - sstep(.004, .008, np.abs(A - .036 - .25 * np.abs(fz)))) * (1 - sstep(.020, .026, np.abs(fz))))              # 額の印
    c = lerp(c, RED, (q * f)[:, None]); nose = 1 - sstep(.020, .028, np.sqrt(x ** 2 + (v[:, 1] - .262) ** 2 + (z - 1.156) ** 2)); return lerp(c, NIGHT, nose[:, None])
MV, MF = sdf_mesh(shell, (-.2, -.02, 1.0), (.2, .30, 1.46), .0075, .0); k.mesh(MV, MF, 'koyo_mask', paint, smooth=True, wfn=rigid(2), var=0)
bv = BVHTree.FromPolygons([Vector(p) for p in MV], MF)
def on(x, z, o): q = bv.ray_cast(Vector((x, 1, z)), Vector((0, -1, 0))); return np.array(q[0]) + (0, o, 0)
for s in (-1, 1):
    r = math.radians(24); E_ = [(s * (.068 + math.cos(a) * .042 * math.cos(r) - math.sin(a) * .0105 * math.sin(r)), 1.262 + math.cos(a) * .042 * math.sin(r) + math.sin(a) * .0105 * math.cos(r)) for a in np.linspace(0, tau, 20, endpoint=False)]
    V = [on(x, z, .003) for x, z in E_] + [on(s * .068, 1.262, .006)]; F = [(i, (i + 1) % 20, 20) for i in range(20)]; a = np.array([V[0], V[1], V[20]]); F = F if np.cross(a[1] - a[0], a[2] - a[0])[1] > 0 else [f[::-1] for f in F]; k.mesh(V, F, 'eye', (.25, .85, 1), wfn=rigid(2), var=0)
    b, tip = np.array((s * .088, .045, 1.375)), np.array((s * .150, .010, 1.590)); up = tip - b; H_ = np.linalg.norm(up); up /= H_; fw = np.array((s * .28, .95, .1)); fw -= up * (fw @ up); fw /= np.linalg.norm(fw); sd = np.cross(up, fw)
    for mat, col, sc, off in (('koyo_mask', WHITE, 1, 0), ('koyo_mask', RED, .60, .017)):
        rr = [[b + up * H_ * (t * (1 if sc == 1 else .78) + .05 * (sc < 1)) + (sd * math.cos(a) * .056 * sc + fw * (math.sin(a) * .020 * sc)) * (1 - t ** 1.8 + .01) * (1 + .3 * math.sin(math.pi * t)) + fw * off * (1 - t * .6) for a in np.linspace(0, tau, 14, endpoint=False)] for t in np.linspace(0, 1, 9)]
        VV = [q for r_ in rr for q in r_]; FF = [(i * 14 + j, i * 14 + (j + 1) % 14, (i + 1) * 14 + (j + 1) % 14, (i + 1) * 14 + j) for i in range(8) for j in range(14)]; a = np.array([VV[q] for q in FF[0][:3]]); FF = FF if np.cross(a[1] - a[0], a[2] - a[0]) @ (a.mean(0) - np.mean(rr[0], 0)) > 0 else [f[::-1] for f in FF]; k.mesh(VV, FF, mat, col, smooth=True, wfn=rigid(2), var=0)
    # 面の紐と房
    k.tube([(s * .152, .045, 1.225), (s * .175, .040, 1.16), (s * .170, .050, 1.08), (s * .176, .050, 1.00)], .006, 'plain', RED, seg=6, wfn=rigid(2)); k.lathe([(.004, .02), (.014, .01), (.012, -.01), (.022, -.075), (.003, -.072)], 'plain', RED, (s * .176, .050, .985), 10, wfn=rigid(2))
# 尾: 白く、先だけ青い火の色
T_ = np.linspace(0, 1, 40); RT = (.030 + .085 * np.sin(np.clip(T_ / .62, 0, 1) * math.pi / 2) ** 1.6) * np.where(T_ > .62, np.cos(np.clip((T_ - .62) / .38, 0, 1) * math.pi / 2) ** .9, 1); RT[-1] = .003
def near(v): return np.argmin(((v[:, None] - TP[None]) ** 2).sum(-1), 1) / 39
def tw(v): j = near(v) * 4 - .5; a = np.clip(np.floor(j), 0, 3).astype(int); c = np.clip(a + 1, 0, 3); u = np.clip(j - a, 0, 1); z = np.zeros(len(v)); return np.stack([a + TAIL, c + TAIL, z, z, 1 - u, u, z, z], 1)
def tc(v, n): t = near(v); return lerp(lerp(VIOLET, WHITE, sstep(.05, .35, t)[:, None]), WISP * 1.2, sstep(.72, .90, t + .03 * np.sin(np.arctan2(v[:, 2], v[:, 0]) * 5))[:, None])
k.tube(TP, RT, 'fur', tc, seg=24, prof=[1 + .07 * math.cos(j / 24 * tau * 6) for j in range(24)], wfn=tw, var=.02, up=(1, 0, 0))
k.ao(.35, 14, floor=.35); k.save('koyo', B)
