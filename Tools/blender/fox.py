# 白面の妖狐: 距離関数で体を彫り、毛束・面・注連縄・7本の尾を付け、骨を入れる(顔は -y 向き)
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
WHITE, SHADE, RED, GOLD, ROPE = hexc('#F5F7FF'), hexc('#B9C6EA'), hexc('#C4202C'), hexc('#F0C060'), hexc('#CFA96C'); rng = np.random.default_rng(5)
B = [('pelvis', -1, (0, 1.9, 2.95)), ('spine', 0, (0, .6, 2.9)), ('chest', 1, (0, -.9, 2.85)), ('neck', 2, (0, -1.9, 3.0)), ('head', 3, (0, -3.0, 2.55))]
LEG = {}
for s, n in ((1, 'R'), (-1, 'L')):
    f = -.55 if s > 0 else .25                            # 左右の前足を少し前後にずらす
    LEG['F' + n] = [(s * .62, -1.25, 2.55), (s * 1.12, -1.0 + f * .3, 1.55), (s * 1.38, -1.75 + f, .62), (s * 1.46, -2.10 + f, .20)]; LEG['H' + n] = [(s * .55, 2.05, 2.75), (s * .98, 1.25 - f * .4, 1.70), (s * 1.12, 2.55 - f * .5, 1.02), (s * 1.18, 2.15 - f * .5, .20)]
for n, P in LEG.items():
    par = 2 if n[0] == 'F' else 0
    for i in range(3): B.append((n + str(i), par if i == 0 else len(B) - 1, P[i]))
NB = len(B); SEG = [((0, 1.9, 2.95), (0, 2.6, 3.0)), ((0, .6, 2.9), (0, 1.9, 2.95)), ((0, -.9, 2.85), (0, .6, 2.9)), ((0, -1.9, 3.0), (0, -.9, 2.85)), ((0, -3.0, 2.55), (0, -4.5, 2.0))] + [(P[i], P[i + 1]) for P in LEG.values() for i in range(3)]
def wbody(v):
    D = np.stack([cone(v[:, 0], v[:, 1], v[:, 2], a, b, 0, 0) for a, b in SEG], 1); w = 1 / (D ** 5 + 1e-4); o = np.argsort(-w, 1)[:, :4]; q = np.take_along_axis(w, o, 1); return np.hstack([o, q / q.sum(1)[:, None]])
rigid = lambda b: (lambda v: np.tile([b, 0, 0, 0, 1, 0, 0, 0], (len(v), 1)))
HP, HA = np.array((0, -3.0, 2.62)), math.radians(24)          # 頭の傾き(うつむき)
def tilt(v, inv=False): v = np.asarray(v, float); c, s_ = math.cos(HA), math.sin(HA) * (-1 if inv else 1); q = v - HP; return np.stack([q[..., 0], q[..., 1] * c - q[..., 2] * s_, q[..., 1] * s_ + q[..., 2] * c], -1) + HP
def head_local(X, Y, Z):
    A = np.abs(X); d = ell(X, Y, Z, (0, -3.44, 2.46), (.50, .56, .43)); d = smin(d, cone(X, Y, Z, (0, -3.82, 2.36), (0, -4.98, 2.10), .27, .105), .17); d = smin(d, cone(X, Y, Z, (0, -3.70, 2.14), (0, -4.74, 1.95), .22, .070), .07)
    d = smin(d, ell(A, Y, Z, (.40, -3.32, 2.26), (.23, .34, .30)), .16); d = smin(d, ell(A, Y, Z, (.23, -3.86, 2.63), (.15, .20, .075)), .08); d = -smin(-d, ell(A, Y, Z, (.30, -4.02, 2.50), (.12, .15, .07)), .06); return smin(d, ell(X, Y, Z, (0, -5.05, 2.15), (.085, .08, .07)), .03)
def head_sdf(X, Y, Z): c, s_ = math.cos(HA), -math.sin(HA); y, z = Y - HP[1], Z - HP[2]; return head_local(X, y * c - z * s_ + HP[1], y * s_ + z * c + HP[2])
def body_sdf(X, Y, Z):
    A = np.abs(X); d = ell(X, Y, Z, (0, -1.0, 2.72), (.92, 1.15, 1.02)); d = smin(d, ell(X, Y, Z, (0, .7, 2.85), (.70, 1.35, .72)), .5); d = smin(d, ell(X, Y, Z, (0, 2.0, 2.90), (.80, .95, .82)), .45)
    d = smin(d, cone(X, Y, Z, (0, -1.5, 3.0), (0, -3.05, 2.5), .78, .48), .35); d = smin(d, head_sdf(X, Y, Z), .16)
    for n, P in LEG.items():
        R = (.52, .25, .145, .165) if n[0] == 'F' else (.72, .36, .155, .17); l = cone(X, Y, Z, P[0], P[1], R[0], R[1])
        for i in (1, 2): l = smin(l, cone(X, Y, Z, P[i], P[i + 1], R[i], R[i + 1]), .10)
        x, y, z = P[3]; l = smin(l, ell(X, Y, Z, (x, y - .16, .19), (.27, .36, .19)), .09)
        for j in range(4): u = (j - 1.5) * .135; l = smin(l, ell(X, Y, Z, (x + u, y - .46 + abs(j - 1.5) * .06, .13), (.082, .17, .13)), .025)
        d = smin(d, l, .22)
    return d
def shade(v, n): t = np.array([n3(p, 1.2, 3) for p in v]); return lerp(SHADE, WHITE, np.clip(.62 + n[:, 2] * .35 + t * .4 + sstep(.3, 2.0, v[:, 2]) * .3, 0, 1)[:, None])
k = Kit(); V, F = sdf_mesh(body_sdf, (-2.1, -5.0, -.15), (2.1, 3.6, 4.3), .06, .22); k.mesh(V, F, 'fur', shade, smooth=True, wfn=wbody, var=.03); full = k
bvh = BVHTree.FromPolygons([Vector(p) for p in V], F)
def lock(p, n, d, L, w, bone=None, col=None, curl=.35, mat='fur'):
    """毛束: 根元が太く先のとがった、少し反った平たい房"""
    p, n, d = np.array(p), np.array(n), np.array(d, float); d = d / np.linalg.norm(d); s = np.cross(d, n); s /= np.linalg.norm(s) + 1e-9; m = 4; V, N, C, T = [], [], [], []
    for i in range(m):
        t = i / (m - 1); c = p - n * .05 + d * L * t + n * (curl * L * (t * .9 - t * t * .55)); r = w * (1 - t) ** .75 * (1 + .5 * t)
        for a, o in ((-1, 0), (0, .55), (1, 0), (0, -.25)): V.append(c + s * r * a + n * r * o); q = n * .75 + s * a * .55 + n * o * .4 + d * .12; N.append(q / np.linalg.norm(q)); C.append(np.append(lerp(SHADE * .94, WHITE, min(1, .35 + t)) if col is None else lerp(col * .75, col, t), lerp(.55, 1, t)))
    for i in range(m - 1):
        for j in range(4): a, b = i * 4 + j, i * 4 + (j + 1) % 4; T += [(a, b, b + 4), (a, b + 4, a + 4)]
    a = np.array([V[q] for q in T[0]]); T = T if np.cross(a[1] - a[0], a[2] - a[0]) @ (a.mean(0) - p + n * .0 - d * L * .1) > 0 else [t[::-1] for t in T]
    w4 = wbody(p[None]) if bone is None else bone; k.raw(V, N, np.clip(C, 0, 1), None, T, mat, np.tile(w4, (len(V), 1)), occlude=False)
A = np.array([V[f[0]] for f in F]); cnt = 0
for _ in range(26000):
    i = rng.integers(len(F)); p = A[i]; x, y, z = p; q = bvh.find_nearest(Vector(p)); n = np.array(q[1]); L = 0
    if -3.15 < y < -.5 and z > 1.9: L = lerp(.38, .74, sstep(1.9, 3.7, z)); pr = .15                  # たてがみ・胸
    elif -.5 <= y < 2.6 and z > 2.9: L = .46; pr = .10
    elif y >= 1.5 and 1.4 < z <= 2.9: L = .38; pr = .075
    elif -.5 <= y < 1.5 and 1.9 < z < 2.5 and n[2] < -.2: L = .34; pr = .09
    elif 1.25 < z < 2.9 and y > -2.6: L = .32; pr = .065
    elif .62 < z <= 1.25 and n[1] > -.2: L = .22; pr = .07                                                 # 脚の後ろ
    if not L or rng.random() > pr * 1.0: continue
    d = np.array([x * .10, 1.0, -.25 + .25 * (z > 3.0)]) + rng.normal(size=3) * .13
    if z < 2.0: d = np.array([0, .75, -.75]) + rng.normal(size=3) * .1
    d -= n * (d @ n) * .85; lock(p, n, d, L * rng.uniform(.75, 1.3), L * rng.uniform(.20, .30)); cnt += 1
k = Kit()                                                  # ここから頭の部品(傾ける前の座標)
for s in (-1, 1):
    for i in range(34): t = rng.random(); p = (s * lerp(.56, .34, abs(t - .4)), -3.42 + t * .30 + rng.uniform(-.12, .16), 2.72 - t * .75); lock(p, (s * .85, -.25, .1), (s * .6, .75, -.35 - t * .3), rng.uniform(.40, .66), .11, rigid(4)(np.zeros((1, 3))))      # ほお
    b, tip = np.array((s * .29, -3.26, 2.74)), np.array((s * .54, -3.02, 3.86)); up = (tip - b) / np.linalg.norm(tip - b); out = np.array((s * .75, -.62, 0)); out /= np.linalg.norm(out); fw = np.cross(up, np.array((1., 0, 0)) * s); fw = np.array((s * .30, -.95, -.05)); fw -= up * (fw @ up); fw /= np.linalg.norm(fw); sd = np.cross(up, fw); H = np.linalg.norm(tip - b)   # 耳
    for deep, mat, col, sc in ((.0, 'fur', WHITE, 1.0), (-.045, 'plain', RED, .72)):
        R = []
        for t in np.linspace(0, 1, 11):
            w = .27 * sc * (1 - t ** 1.7) * (1 + .35 * math.sin(math.pi * t)) + .004; c = b + up * H * (.06 * (sc < 1) + t * (1 if sc == 1 else .82)); ring = []
            for a in np.linspace(0, tau, 16, endpoint=False): ca, sa = math.cos(a), math.sin(a); ring.append(c + sd * w * ca + fw * ((.16 * w * sa + (.42 * w * ca * ca)) if sc == 1 else (.05 * w * sa + .42 * w * ca * ca + .095)))
            R.append(ring)
        VV = [q for r in R for q in r]; m = 16; FF = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(10) for j in range(m)]; a = np.array([VV[q] for q in FF[0][:3]]); FF = FF if np.cross(a[1] - a[0], a[2] - a[0]) @ (a.mean(0) - np.mean(R[0], 0)) > 0 else [f[::-1] for f in FF]; k.mesh(VV, FF, mat, col, smooth=True, wfn=rigid(4), var=.04)
    for i in range(9): lock(b + sd * (i - 4) * .035 + fw * .08, fw, up + sd * (i - 4) * .10, rng.uniform(.26, .46), .026, rigid(4)(np.zeros((1, 3))), curl=.1)
k.lathe([(.01, -.055), (.07, -.045), (.095, 0), (.08, .045), (.01, .07)], 'dark', hexc('#1B1620'), (0, -5.10, 2.17), 14, wfn=rigid(4))
# 面: 頭の表面に沿った厚みのある殻。縁は曲面で切る
ax = lambda y: np.interp(y, [-5.0, -3.8, -3.2], [2.06, 2.27, 2.30])
def mask_sdf(X, Y, Z):
    h = head_local(X, Y, Z); A = np.abs(X); d = np.maximum(h - .055, -(h + .035)); low = ax(Y) + .02 + .20 * sstep(.28, .52, A) - .06 * sstep(-4.3, -4.8, Y); d = np.maximum(d, (low - Z) * .9); d = np.maximum(d, (Y + 3.30 + .30 * A * A - .10 * np.cos(X * 9)) * .9); return np.maximum(d, -(Y + 4.96))
MV, MF = sdf_mesh(mask_sdf, (-.9, -5.2, 1.6), (.9, -2.9, 3.2), .032, .12); zc = ax(MV[:, 1]) + .04; rr = np.hypot(MV[:, 0], MV[:, 2] - zc); arc = np.arctan2(MV[:, 0], np.maximum(MV[:, 2] - zc, .001)) * rr
UV = np.stack([arc / 1.42 + .5, np.clip((MV[:, 1] + 5.02) / 1.80, .01, .99)], 1); k.mesh(MV, MF, 'mask', (1, 1, 1), smooth=True, uvs=UV, wfn=rigid(4), var=0)
tr = []; [tr.extend([(f[0], f[i], f[i + 1]) for i in range(1, len(f) - 1)]) for f in MF]; hh = head_local(MV[:, 0], MV[:, 1], MV[:, 2]); tr = [t for t in tr if hh[list(t)].min() > .03]; uvb = BVHTree.FromPolygons([Vector((u[0], u[1], 0)) for u in UV], tr)
def at(u, v, o=.010):
    q = uvb.ray_cast(Vector((u, v, 1)), Vector((0, 0, -1)))
    if q[0] is None: return None
    i = tr[q[2]]; from mathutils.geometry import barycentric_transform as bt; a = [Vector((*UV[j], 0)) for j in i]; b_ = [Vector(MV[j]) for j in i]; n = (b_[1] - b_[0]).cross(b_[2] - b_[0]).normalized(); n = n if n.z > 0 else -n; return np.array(bt(q[0], *a, *b_) + n * o)
for s in (-1, 1):                                          # 中央(白金)から縁(濃琥珀)へグラデーション発光する切れ長の目
    m = 28; cu, cv = .5 + s * .20, .615
    T0 = [(.5 + s * (.20 + .098 * math.cos(a / m * tau)), .618 + .040 * math.cos(a / m * tau) + .036 * math.sin(a / m * tau) * (1 - .35 * math.cos(a / m * tau)) * (1.0 if math.sin(a / m * tau) < 0 else .55)) for a in range(m)]
    rings_spec = ((.42, .0158, (1.00, .84, .32)), (.76, .0132, (.94, .46, .06)), (1.00, .0100, (.48, .10, .02)))
    c = at(cu, cv, .0175)
    Rpts = [[at(lerp(cu, u, rr), lerp(cv, v, rr), off) for u, v in T0] for rr, off, _ in rings_spec]
    if c is None or any(p is None for ring_ in Rpts for p in ring_): print('Error eye'); continue
    EV = [c] + [p for ring_ in Rpts for p in ring_]
    EC = [(1.00, .97, .82)] + [col for _, _, col in rings_spec for _ in range(m)]
    EF = [(0, 1 + i, 1 + (i + 1) % m) for i in range(m)]
    for r_ in range(len(rings_spec) - 1):
        b0, b1 = 1 + r_ * m, 1 + (r_ + 1) * m
        EF += [(b0 + i, b1 + i, b1 + (i + 1) % m, b0 + (i + 1) % m) for i in range(m)]
    a_tri = np.array([EV[EF[0][0]], EV[EF[0][1]], EV[EF[0][2]]])
    if np.cross(a_tri[1] - a_tri[0], a_tri[2] - a_tri[0])[2] <= 0: EF = [q[::-1] for q in EF]
    EV_arr, EC_arr = np.asarray(EV, float), np.asarray(EC, float)
    def eye_col(v, nn, EV_arr=EV_arr, EC_arr=EC_arr):
        ix = np.argmin(((v[:, None] - EV_arr[None]) ** 2).sum(-1), 1)
        return EC_arr[ix]
    k.mesh(EV, EF, 'eye', eye_col, smooth=True, wfn=rigid(4), var=0)
    P_ = [at(.5 + s * .188, .612 + q, .022) for q in (-.026, -.012, .004, .018)]; k.tube([p for p in P_ if p is not None], [.006, .016, .016, .006], 'dark', (.10, .02, .05), seg=6, wfn=rigid(4))
def tassel(p, b, s=1.0):
    p = np.array(p); W = rigid(b); k.lathe([(.01, .09), (.07, .06), (.09, 0), (.07, -.06), (.01, -.09)], 'gold', GOLD, p, 12, wfn=W); 
    for q in (.13, .20): k.tube([p + (math.cos(a) * q * .5, 0, .16 + math.sin(a) * q * .5) for a in np.linspace(0, tau, 14)], .022, 'plain', RED, seg=6, wfn=W)
    k.lathe([(.05, 0), (.065, -.04), (.06, -.10), (.085, -.14), (.12, -.42), (.13, -.62), (.01, -.60)], 'plain', RED, p - (0, 0, .08), 14, wfn=W)
for s in (-1, 1): tassel((s * .66, -3.40, 2.56), 4)
for i in range(len(k.V)): k.V[i] = tilt(k.V[i]); k.N[i] = tilt(k.N[i] + HP) - HP
full.add(k); k = full
for n, P in LEG.items():                                   # 爪
    x, y, z = P[3]; bn = [b[0] for b in B].index(n + '2')
    for j in range(4): u = (j - 1.5) * .135; y0 = y - .58 + abs(j - 1.5) * .06; k.tube([(x + u, y0, .15), (x + u * 1.05, y0 - .12, .13), (x + u * 1.08, y0 - .22, .03)], [.045, .036, .004], 'dark', hexc('#4A4458'), seg=7, wfn=rigid(bn))
# 首の注連縄
N_ = 150; ring = lambda t: np.array([math.cos(t) * 1.02, -1.75 + math.sin(t) * .10 - .55 * math.sin(t) * .0 + .62 * (math.sin(t) < 0) * math.sin(t) * .35, 2.72 + math.sin(t) * 1.02])
for st in range(3): k.tube([ring(a / N_ * tau) + np.array([math.cos(a / N_ * tau) * .05 * math.cos(a * .62 + st * 2.094), .055 * math.sin(a * .62 + st * 2.094), math.sin(a / N_ * tau) * .05 * math.cos(a * .62 + st * 2.094)]) for a in range(N_ + 1)], .068, 'plain', ROPE, seg=6, wfn=wbody, var=.2, cap=False)
for a in (-2.7, -2.1, -1.05, -.45):                        # 首の紙垂: ジグザグに折れた1枚の連続帯(uv.y で根元固定・先端風揺れ)
    sign = -1.0 if a < -1.5 else 1.0
    out = np.array([math.cos(a) * .68, -1.0, .06]); out /= np.linalg.norm(out)
    down = np.array([math.cos(a) * .12, -.12, -1.0]); down -= out * (down @ out); down /= np.linalg.norm(down)
    side = np.cross(down, out); side /= np.linalg.norm(side)
    p = ring(a) * np.array([1.11, 1, 1]) + out * (.08 + .07 * abs(math.cos(a))) + (0, -.04, -.02)
    folds = ((.00, .00, .000, .062, .00), (.06, .12, .024, .072, .26), (-.07, .25, .012, .082, -.26), (.08, .39, .036, .092, .26), (-.03, .56, .028, .100, -.18))
    SV, SU, SF = [], [], []
    for j, (sx, dd, oo, hw, sl) in enumerate(folds):
        t = j / (len(folds) - 1); c_ = p + side * (sx * sign) + down * dd + out * oo
        for u_, sgn in ((0.0, -1.0), (1.0, 1.0)): SV.append(c_ + side * (hw * sgn) + down * (hw * sl * sign * sgn)); SU.append((u_, t))
    for j in range(len(folds) - 1): b = j * 2; SF.append((b, b + 1, b + 3, b + 2))
    k.mesh(SV, SF, 'paper', (.98, .97, .95), smooth=False, angle=18, uvs=SU, solid=.010, wfn=rigid(2), var=.02)
tassel(ring(-math.pi / 2) + (0, -.2, -.12), 2)
# 尾: 7本。S字に反りながら扇のように広がる
NT = 7; TB = 7
for i in range(NT):
    f = (i - 3) / 3; b0 = len(B); P = []; p = np.array([f * .22, 2.75 + .12 * (1 - abs(f)), 3.05 + .12 * (1 - abs(f))]); L = 7.6 - 1.0 * abs(f) + .35 * (i % 2); n = 64
    for j in range(n):                                     # 仰角と方位を道のりに沿って変える
        t = j / (n - 1); el = lerp(.35, 1.45 - .55 * abs(f), sstep(0, .38, t)) - 2.5 * sstep(.45, 1.0, t) * (.75 + .4 * abs(f)); az = f * (1.05 + .55 * sstep(.2, .9, t)) + (.35 if f >= 0 else -.35) * sstep(.55, 1, t); d = np.array([math.sin(az) * math.cos(el * .9), math.cos(az) * math.cos(el) * (.62), math.sin(el)]); P.append(p.copy()); p = p + d / np.linalg.norm(d) * L / n
    P = np.array(P); T_ = np.linspace(0, 1, n); R = (.15 + .60 * np.sin(np.clip(T_ / .50, 0, 1) * math.pi / 2) ** 2.0) * np.where(T_ > .50, np.cos(np.clip((T_ - .50) / .50, 0, 1) * math.pi / 2) ** .95, 1); R[-1] = .01; R *= 1 - .10 * abs(f)
    for q in range(TB): B.append(('tail%d_%d' % (i, q), 0 if q == 0 else len(B) - 1, tuple(P[int(q / TB * (n - 1))])))
    def tw(v, b0=b0, P=P): 
        j = np.argmin(((v[:, None] - P[None]) ** 2).sum(-1), 1) / (n - 1) * TB - .5; a = np.clip(np.floor(j), 0, TB - 1).astype(int); c = np.clip(a + 1, 0, TB - 1); u = np.clip(j - a, 0, 1); z = np.zeros(len(v)); return np.stack([a + b0, c + b0, z, z, 1 - u, u, z, z], 1)
    def tcol(v, nn, P=P, i=i):
        j = np.argmin(((v[:, None] - P[None]) ** 2).sum(-1), 1); g = np.gradient(P, axis=0)[j]; r = v - P[j]; t = (j + (r * g).sum(1) / (g * g).sum(1)) / (n - 1); a = np.arctan2(r[:, 2] + r[:, 1], r[:, 0]); w = .5 + .5 * np.sin(a * 1.0 + t * 7.5 + i * 1.7); m = sstep(.74, .90, w) * sstep(.34, .50, t) * sstep(.92, .74, t); c = lerp(SHADE * .92, WHITE, np.clip(.25 + t * .9 + nn[:, 2] * .3, 0, 1)[:, None]); return lerp(c, RED * 1.02, m[:, None])
    prof = [1 + .055 * math.cos(j / 22 * tau * 5) + .03 * math.cos(j / 22 * tau * 9 + i) for j in np.arange(36) * 22 / 36]; k.tube(P, R, 'fur', tcol, seg=36, prof=prof, wfn=tw, var=.02, smooth=True)
    G = np.gradient(P, axis=0)
    for q in range(80):                                    # 尾の毛先を割る房
        t = rng.uniform(.30, .97); j = int(t * (n - 1)); d = G[j] / np.linalg.norm(G[j]); u = np.cross(d, [.3, .2, 1]); u /= np.linalg.norm(u); w = np.cross(d, u); a = rng.uniform(0, tau); nn = u * math.cos(a) + w * math.sin(a); LL = rng.uniform(.5, .95) * (1.15 if t > .7 else .8); lock(P[j] + nn * R[j] * .93, nn, d * 1.0 + nn * .02, LL, LL * .17, tw(P[j][None]), curl=.04)
k.ao(1.2, 10); print('locks', cnt); k.save('fox', B)
