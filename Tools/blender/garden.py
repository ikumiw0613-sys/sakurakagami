# 西の水庭「忘れられた参道」の造形。寸法は garden_plan.py
import sys, os, json; sys.path.insert(0, os.path.dirname(__file__)); from common import *; import garden_plan as G
RED, STONE, DARK, GOLD, ROPE, MOSS, WOOD = hexc('#C23F2E'), hexc('#8E95A2'), hexc('#2E3340'), hexc('#E2B456'), hexc('#C9A46C'), hexc('#5F8A3C'), hexc('#6E4A3A')
def mossy(base, lo=0.0, hi=1.5, amt=1.0):
    def f(v, n):
        t = np.array([n3(p, 1.7, 4, 3) for p in v]); k = np.clip((n[:, 2] * .8 + .15) + t * .9 - .35, 0, 1) * (1 - sstep(lo, hi, v[:, 2])) * amt
        return lerp(base[None], lerp(MOSS * .8, MOSS * 1.2, np.clip(t + .5, 0, 1)[:, None]), sstep(.15, .5, k)[:, None])
    return f
def flower(k, c, r, axis, mat, col, th=.02, petals=31):
    """五弁の桜。axis の向きを正面にした薄い板"""
    c, axis = np.array(c, float), np.array(axis, float); u = np.cross(axis, (0, 0, 1)); u /= np.linalg.norm(u); w = np.cross(u, axis); w = w if w[2] > 0 else -w
    for i in range(5):
        if not petals >> i & 1: continue
        a = i * tau / 5; d, s = u * math.sin(a) + w * math.cos(a), u * math.cos(a) - w * math.sin(a); P = [c + d * r * x + s * r * y for x, y in ((.10, 0), (.42, .27), (.78, .30), (1.0, .14), (.88, 0), (1.0, -.14), (.78, -.30), (.42, -.27))]
        V = [p + axis * o for o in (th, -th) for p in P]; k.mesh(V, [tuple(range(8)), tuple(range(15, 7, -1))] + [(j, j + 8, (j + 1) % 8 + 8, (j + 1) % 8) for j in range(8)], mat, col, var=.03)

def bridge():
    """幻の橋。原点=入口の中央、奥へ +y。水の中では裏から見えるので、下から見える面を描き込む"""
    (ax, ay), (bx, by) = G.BRIDGE['a'], G.BRIDGE['b']; L = math.hypot(bx - ax, by - ay); W = G.BRIDGE['width'] / 2; T = G.BRIDGE['top']; k = Kit(); arch = lambda s: .30 * math.sin(math.pi * min(max(s / L, 0), 1)); random.seed(4)
    n = int(L / .36)
    for i in range(n):                                    # 敷板。間を空けて、その下に光が漏れる
        k.box((0, (i + .5) * L / n, T - .018), (2 * W, L / n - .10, .036), 'g_wood', WOOD * random.uniform(.85, 1.2), .006, seg=1)
    for x in (-.70, .70): k.box((x, L / 2, T - .062), (.11, L, .05), 'g_wood', WOOD * .62, .01, seg=1, dens=1.2)
    for i in range(8): y = L * (i + .5) / 8; k.box((0, y, T - .068), (2 * W, .17, .04), 'g_paint', RED, .01, seg=1); flower(k, (0, y, T - .090), .30, (0, .001, -1), 'g_gold', GOLD * 1.05, .006)   # 桁の裏に桜の金具
    N = 8; out = lambda sd, z: sd * (W + .10 + .40 * z)          # 欄干は外へ開く。水の中では裏から見上げるので、まっすぐ立てると床に隠れる
    for sd in (-1, 1):
        x = sd * (W + .10)
        k.loft([[(x + dx, L * j / 24, z + (arch(L * j / 24) * .25 if z > .1 else 0)) for dx, z in ((-.085, .0), (.085, .0), (.085, .30), (-.085, .30))] for j in range(25)], 'g_paint', RED, bevel=.012, angle=40)   # 縁の桁: 歩ける端の目印
        k.loft([[(x + dx, L * j / 24, z + arch(L * j / 24) * .25) for dx, z in ((-.12, .30), (.12, .30), (.12, .345), (-.12, .345))] for j in range(25)], 'g_gold', GOLD, bevel=.008, angle=40)
        for h, r in ((.92, .078), (.60, .045)): k.tube([(out(sd, h), -.10 + (L + .2) * j / 28, h + arch(L * j / 28)) for j in range(29)], r, 'g_paint', RED * 1.04, seg=10)
        for i in range(N + 1):
            y = L * i / N; big = i in (0, N) or i == N // 2; h = (1.22 if big else 1.0) + arch(y); w = .105 if big else .07
            k.tube([(x, y, 0), (out(sd, h - arch(y)), y, h)], w, 'g_paint', RED, seg=12)
            for z in (.60, .92): k.lathe([(w * 1.2, -.05), (w * 1.2, .05)], 'g_gold', GOLD, (out(sd, z), y, z + arch(y)), 12, angle=40)
            if big or i % 2 == 0: s = 1.0 if big else .72; k.lathe([(.115 * s, 0), (.125 * s, .03), (.075 * s, .06), (.07 * s, .09), (.125 * s, .15), (.135 * s, .20), (.10 * s, .27), (.035 * s, .33), (.008, .37)], 'g_gold', GOLD * 1.05, (out(sd, h - arch(y)), y, h), 14, angle=50)
            if i < N:
                for q in (1, 2): yy = y + L / N * q / 3; k.tube([(out(sd, .30), yy, .30 + arch(yy) * .25), (out(sd, .60), yy, .60 + arch(yy))], .026, 'g_paint', RED * .92, seg=6)
            for face in (-1, 1): flower(k, (x + face * .092, y, .16 + arch(y) * .12), .115, (face, 0, 0), 'g_gold', GOLD * 1.1, .012)
    k.save('garden_bridge')

def gate():
    """小さな鳥居。奥へ +y。三つとも同じ形"""
    k = Kit(); X = G.GATES['half'] + .16; H = 2.92
    for s in (-1, 1):
        k.loft([[(s * (X - z * .03) + r * math.cos(a), r * math.sin(a), z) for a in np.linspace(0, tau, 16, endpoint=False)] for z, r in [(z, .15 - z * .008) for z in np.linspace(.2, H, 8)]], 'paint', RED, angle=60)
        k.lathe([(.27, -.5), (.27, .12), (.24, .22), (.20, .26)], 'stone', mossy(DARK * 1.6, .1, .6), (s * X, 0, 0), 16, angle=50)
        for a in (-1, 1): k.box((s * (X - .07) + a * .2, 0, 2.45), (.10, .12, .05), 'paint', RED * .8, .01)
    k.box((0, 0, 2.52), (3.9, .13, .19), 'paint', RED, .015, dens=.8); k.box((0, 0, 2.76), (.30, .12, .36), 'paint', RED * .95, .012)
    def beam(hw, dep, z0, th, up, mat, col, flare):
        R = []
        for i in range(17): t = i / 8 - 1; x = t * hw; z = z0 + up * abs(t) ** 2.4; e = flare * t; R.append([(x, -dep, z), (x, dep, z), (x + e, dep * 1.1, z + th), (x + e, -dep * 1.1, z + th)])
        k.loft(R, mat, col, bevel=.012, angle=30)
    beam(2.12, .13, H, .16, .16, 'paint', RED, .05); beam(2.26, .17, H + .16, .15, .18, 'paint', RED * 1.03, .07); beam(2.34, .21, H + .31, .08, .19, 'roofcap', DARK * 1.15, .08)
    k.ao(1.2, 16, ground=0); k.save('garden_gate')

def sweep(line, prof):
    """折れ線に沿って断面 [(横, 高さの差)] を運ぶ。曲がり角は留め継ぎ"""
    P = np.array(line, float); n = len(P); R = []
    for i in range(n):
        d0 = P[i][:2] - P[i - 1][:2] if i else P[1][:2] - P[0][:2]; d1 = P[i + 1][:2] - P[i][:2] if i < n - 1 else d0; d0 = d0 / np.linalg.norm(d0); d1 = d1 / np.linalg.norm(d1); t = d0 + d1; t /= np.linalg.norm(t); r = np.array([t[1], -t[0]]) / max(.5, t @ d0)
        R.append([(P[i][0] + r[0] * x, P[i][1] + r[1] * x, z if a else P[i][2] + z) for x, z, a in prof])
    return R
def even(line, step=.85):
    """ほぼ同じ間隔に取り直した折れ線"""
    P = np.array(line, float); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P[:, :2], axis=0), axis=1))]); n = round(d[-1] / step); t = np.linspace(0, d[-1], n + 1); return [tuple(np.interp(q, d, P[:, i]) for i in range(3)) for q in t]
def blocks(k, a, b, z0, z1, th, rng, h=.32, col=STONE):
    """石を積んだ壁。z1 は端ごとの高さ (z_a, z_b)"""
    a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); d = (b - a) / L; rot = math.atan2(d[1], d[0]); z = z0; row = 0; top = max(z1)
    while z < top - .02:
        hh = min(h * rng.uniform(.9, 1.1), top - z); hh = top - z if top - z - hh < .12 else hh; s = -rng.uniform(0, .4) if row % 2 else 0
        while s < L:
            w = rng.uniform(.5, .95); e = min(s + w, L); s0 = max(s, 0); e = L if L - e < .22 else e
            if e - s0 > .05:
                m = (s0 + e) / 2; lim = lerp(z1[0], z1[1], m / L); hz = min(hh, lim - z)
                if hz > .06: p = a + d * m; k.box((p[0], p[1], z + hz / 2), (e - s0 - .02, th * rng.uniform(.94, 1.04), hz - .015), 'stone', mossy(col * rng.uniform(.85, 1.08), .1, 1.9, .8), .028, rot=rot, seg=1)
            s = e if e == L else s + w
            if e == L: break
        z += hh; row += 1
def slab(k, c, rx, ry, z, rot, rng, col=STONE, th=.22, mat='paving'):
    """縁の不ぞろいな平石"""
    m = 11; q = rng.uniform(.9, 1.06, m); cr, sr = math.cos(rot), math.sin(rot); pt = lambda i, s: (math.cos(i / m * tau) * rx * q[i] * s, math.sin(i / m * tau) * ry * q[i] * s)
    k.loft([[(c[0] + x * cr - y * sr, c[1] + x * sr + y * cr, zz) for x, y in (pt(i, s) for i in range(m))] for s, zz in ((1.0, z - th), (1.02, z - .05), (.965, z))], mat, mossy(col * rng.uniform(.95, 1.1), 0, 9, .35), bevel=.012, angle=30, seg=1)
def paved(k, x0, x1, y0, y1, zf, rng, inside=lambda x, y: True, size=(.7, 1.15)):
    y = y0
    while y < y1 - .05:
        dy = min(rng.uniform(.6, .9), y1 - y); dy = y1 - y if y1 - y - dy < .3 else dy; x = x0
        while x < x1 - .05:
            dx = min(rng.uniform(*size), x1 - x); dx = x1 - x if x1 - x - dx < .3 else dx; cx, cy = x + dx / 2, y + dy / 2
            if inside(cx, cy): k.box((cx, cy, zf(cx, cy) - .09), (dx - .03, dy - .03, .18), 'paving', mossy(STONE * rng.uniform(.88, 1.08), 0, 9, .4), .02, seg=1)
            x += dx
        y += dy

def stone():
    """祠の壇・石段・高い石道・石戸の枠・平石・築山。見た目だけ(当たりは hit)"""
    rng = np.random.default_rng(31); k = Kit(); T, S, D = G.TERRACE, G.STEPS, G.DOOR; h = T['h']; dx, dy = D['at']; hw = D['width'] / 2
    paved(k, T['x0'] + .2, T['x1'] - .2, T['y0'] + .3, T['y1'] - .1, lambda x, y: h, rng)
    y0, y1 = S['y'] - S['width'] / 2, S['y'] + S['width'] / 2; blocks(k, (T['x1'] - .15, T['y0']), (T['x1'] - .15, y0), -.3, (h, h), .3, rng); blocks(k, (T['x1'] - .15, y1), (T['x1'] - .15, T['y1']), -.3, (h, h), .3, rng)
    blocks(k, (dx + hw + .35, T['y0']), (T['x1'], T['y0']), -.3, (h, h), .3, rng); blocks(k, (T['x1'], T['y1']), (T['x0'], T['y1']), -.3, (h, h), .3, rng)
    n = 4
    for i in range(n): k.box((T['x1'] + S['run'] * (1 - (i + .5) / n), S['y'], h * (i + 1) / n - .15 - .1), (S['run'] / n + .05, S['width'], .5), 'stone', mossy(STONE * rng.uniform(.92, 1.06), 0, 1.5, .5), .025, seg=1, dens=.6)
    for s in (-1, 1): k.box((T['x1'] + .28, S['y'] + s * (S['width'] / 2 + .17), h / 2 - .1), (.34, .32, h + .9), 'stone', mossy(STONE, .2, 1.6), .04, seg=1, dens=.4)
    # 石戸の枠: 東の袖に戸が引き込まれる
    H = h + D['high']; w = D['wall']; blocks(k, (dx + hw, dy), (dx + hw + D['slide'] + .35, dy), h - .9, (H, H), w, rng, .42, STONE * .92); blocks(k, (T['x0'], dy), (dx - hw, dy), h - .9, (H, H), w, rng, .42, STONE * .92)
    k.box((dx + .1, dy, H + .17), (D['width'] + 1.5, w + .16, .34), 'stone', mossy(STONE * .95, 2, 5), .04, seg=1, dens=.5, noise=.02); k.box((dx, dy, h - .1), (D['width'], w, .22), 'stone', STONE * .8, .02, seg=1)
    # 高い石道
    line = even(G.path()); B = G.PATH_HALF
    R = sweep(line, [(-B, -.5, False), (B, -.5, False), (B, -.035, False), (-B, -.035, False)]); k.loft([[tuple(p) for p in r] for r in R], 'paving', STONE * .62, seg=1, dens=1.2)   # 石の継ぎ目の下
    for i, (a, b) in enumerate(zip(line, line[1:])):
        a, b = np.array(a), np.array(b); d = (b - a)[:2]; L = np.linalg.norm(d); r = np.array([d[1], -d[0]]) / L; rot = math.atan2(d[1], d[0]); m = (a + b) / 2; e = rng.uniform(-.3, .3); lift = max(m[2], .02)
        for x0, x1 in ((-B, e), (e, B)): p = m[:2] + r * (x0 + x1) / 2; k.box((p[0], p[1], lift - .12), (L + .02, x1 - x0 - .03, .24), 'paving', mossy(STONE * rng.uniform(.88, 1.1), 0, 9, .45), .02, rot=rot, seg=1)
    for s in (-1, 1):
        P = [np.array([*q[0]]) for q in ([r_] for r_ in [ring[0] for ring in sweep(line[::2] + ([line[-1]] if len(line) % 2 == 0 else []), [(s * (B + .12), 0, False)])])]
        for i in range(len(P) - 1):
            a, b = P[i], P[i + 1]; low = i == len(P) - 2; A, C = a[:2], b[:2]
            if i == 0: A = A + (C - A) * .3
            blocks(k, A, C, -.3, (a[2] - .02, b[2] - .02 if not low else .05), .28, rng, .36)
            L = np.linalg.norm(C - A); m = 1                       # 低い石の手すり
            for j in range(m + (i == len(P) - 2)): q = lerp(np.array([*A, a[2]]), np.array([*C, b[2]]), j / m); k.box((q[0], q[1], q[2] + .16), (.17, .17, .42), 'stone', mossy(STONE * rng.uniform(.9, 1.05), .2, 2), .02, seg=1, rot=math.atan2(*(C - A)[::-1]))
            k.tube([(*(A), a[2] + .27), (*(C), b[2] + .27)], .055, 'stone', STONE * .95, seg=8)
    # 平石: 岸の見晴らし、橋の両端、門から石段への飛び石
    (ax, ay), (bx, by) = G.BRIDGE['a'], G.BRIDGE['b']
    slab(k, (ax, ay - 1.0), 1.45, 1.25, .062, .05, rng, STONE * 1.12, .3); slab(k, (bx, by + .72), 1.7, .95, .062, -.05, rng, STONE * 1.1, .3)
    for x, y in [(-23.9, 24.3), (-21.6, 24.2), (-16.0, 23.9), (-17.2, 23.5), (-20.2, 23.7), (-23.4, 25.5)] + [(-15.6, 1.35), (-14.5, 1.5), (-13.2, 1.3), (-11.9, 1.6), (-18.6, .15), (-19.9, -.3)]: slab(k, (x, y), rng.uniform(.42, .6), rng.uniform(.36, .5), .05, rng.uniform(0, 3), rng, STONE * 1.05)
    k.ao(1.4, 14); k.save('garden_stone')
    k = Kit()                                              # 築山
    for cx, cy, R, H in G.MOUND:
        V, F, m = [], [], 26
        for i in range(9):
            r = R * i / 8
            for j in range(m): a = j / m * tau; q = r * (1 + .10 * math.sin(a * 3 + cx) + .06 * math.sin(a * 5)); x, y = cx + math.cos(a) * q, cy + math.sin(a) * q; V.append((x, y, H * float(1 - sstep(0, 1, i / 8)) * 1.0 + n3((x, y, 0), .9, 3) * .10 * (i < 8) - .16))
        F = [(i * m + j, (i + 1) * m + j, (i + 1) * m + (j + 1) % m, i * m + (j + 1) % m) for i in range(8) for j in range(m)]; k.mesh(V, F, 'moss', lambda v, n: lerp(MOSS * .55, MOSS * 1.05, np.clip(np.array([n3(p, 1.1, 3) for p in v]) + .5, 0, 1)[:, None]), smooth=True, angle=70)
    k.save('garden_mound')

def shimenawa(k, a, b, sag, r0, seed=0):
    a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); side = np.cross((b - a) / L, (0, 0, 1)); cat = lambda t: lerp(a, b, t) - np.array([0, 0, sag * (1 - (2 * t - 1) ** 2)]); n = int(L * 22)
    for st in range(2):
        P, R = [], []
        for t in np.linspace(0, 1, n): r = r0 * (.65 + .6 * math.sin(math.pi * t)); q = t * L * 15 + st * tau / 2; P.append(cat(t) + side * math.cos(q) * r * .6 + np.array([0, 0, math.sin(q) * r * .6])); R.append(r * .75)
        k.tube(P, R, 'plain', ROPE, seg=7, var=.2)
    return cat, side
def shide(k, p, side, s=1.0, flip=1):
    u = np.cross(side, (0, 0, 1)); V, F = [], []
    for j in range(3): q = np.array(p) + u * j * .055 * s * flip + side * (.01 + j * .012); z = -j * .13 * s; b = len(V); V += [q + u * -.055 * s + (0, 0, z), q + u * .055 * s + (0, 0, z - .02), q + u * .055 * s + (0, 0, z - .16 * s - .02), q - u * .055 * s + (0, 0, z - .16 * s)]; F.append((b, b + 1, b + 2, b + 3))
    k.mesh(V, F, 'paper', (.98, .97, .94), solid=.006, var=.03)
def holy():
    """石段の上の注連縄と、祠の前の古鏡、散った花"""
    k = Kit(); T, S = G.TERRACE, G.STEPS; h = T['h']; x = T['x1'] - .35; w = S['width'] / 2 + .22
    for s in (-1, 1): k.tube([(x, S['y'] + s * w, h - .2), (x, S['y'] + s * w, h + 3.15)], .085, 'plain', WOOD * .9, seg=10, noise=.01); k.lathe([(.16, 0), (.16, .16), (.12, .20)], 'stone', STONE, (x, S['y'] + s * w, h), 10)
    cat, side = shimenawa(k, (x + .02, S['y'] - w - .15, h + 2.98), (x + .02, S['y'] + w + .15, h + 2.98), .26, .062)
    for i, t in enumerate((.2, .4, .6, .8)): shide(k, cat(t) - np.array([0, 0, .07]), side, 1.1, 1 if i % 2 else -1)
    fx, fy = G.SHRINE['front']; mx = fx - 1.02                # 鏡: 表は東
    k.box((mx, fy, h + .09), (.62, .80, .18), 'stone', STONE * .95, .03, seg=1); k.box((mx, fy, h + .26), (.40, .58, .16), 'stone', STONE * 1.02, .025, seg=1)
    for s in (-1, 1): k.tube([(mx, fy + s * .10, h + .34), (mx, fy + s * .24, h + .46), (mx, fy + s * .34, h + .66), (mx + .01, fy + s * .33, h + .80)], [.035, .035, .03, .022], 'lacquer', DARK * .7, seg=8)
    def disc(r, x0, x1, mat, col, y=fy, z=h + .84): k.loft([[(x, y + math.cos(a) * q, z + math.sin(a) * q) for a in np.linspace(0, tau, 36, endpoint=False)] for x, q in ((x0, r * .97), ((x0 + x1) / 2, r), (x1, r * .97))], mat, col, var=.03, angle=40)
    disc(.355, mx - .03, mx + .035, 'gold', GOLD * .75); disc(.305, mx + .03, mx + .042, 'steel', hexc('#7E8FA8'))
    k.ao(.8, 14); k.save('garden_holy')

def door():
    """石戸。原点=敷居の中央。結び紐は別(解けて落ちる)"""
    D = G.DOOR; W, H, t = D['width'], D['high'], D['thick']; k = Kit(); k.box((0, 0, H / 2), (W + .12, t, H - .02), 'stone', mossy(STONE * .98, 0, 1.0, .7), .04, dens=.35, noise=.014, nscale=2)
    for f in (-1, 1): flower(k, (0, f * (t / 2 + .012), H * .60), .44, (0, f, 0), 'stone', STONE * 1.22, .02); k.box((0, f * (t / 2 + .01), .16), (W * .9, .05, .10), 'stone', STONE * .8, .015, seg=1)
    k.ao(.6, 14); k.save('garden_door')
    k = Kit()
    for f in (-1, 1):
        for s in (-1, 1): k.tube([(s * W * .5 * (1 - q), f * (t / 2 + .05 + .02 * math.sin(math.pi * q)), H * .60 + .55 * (1 - q) * s * (1 if f > 0 else -1)) for q in np.linspace(0, 2, 14)], .032, 'g_cord', hexc('#C8303A'), seg=8, var=.15)
        for s in (-1, 1): k.tube([(s * .04, f * (t / 2 + .09), H * .60), (s * .14, f * (t / 2 + .10), H * .60 - .12), (s * .10, f * (t / 2 + .10), H * .60 - .46)], [.03, .028, .022], 'g_cord', hexc('#C8303A'), seg=8); k.lathe([(.02, .02), (.04, -.02), (.055, -.16), (.03, -.18)], 'g_cord', hexc('#E8C16A'), (s * .10, f * (t / 2 + .10), H * .60 - .46), 8)
        k.lathe([(.01, -.08), (.075, -.05), (.09, 0), (.075, .05), (.01, .08)], 'g_cord', hexc('#D8404A'), (0, f * (t / 2 + .09), H * .60), 10)
    k.save('garden_cord')

def hit():
    """歩ける面と壁。すべて閉じた箱か、折れ線を掃いた形"""
    k = Kit(); T, S, D = G.TERRACE, G.STEPS, G.DOOR; h = T['h']; dx, dy = D['at']; hw = D['width'] / 2; B = lambda x0, x1, y0, y1, z0, z1: k.box(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, z1 - z0), 'none', (1, 1, 1), 0)
    B(T['x0'] - .3, T['x1'], T['y0'] - .1, T['y1'] + .15, -.6, h)
    y0, y1, x = S['y'] - S['width'] / 2, S['y'] + S['width'] / 2, T['x1']; k.mesh([(x, y0, -.6), (x, y1, -.6), (x + S['run'] + .25, y0, -.12), (x + S['run'] + .25, y1, -.12), (x, y0, h), (x, y1, h)], [(4, 2, 3, 5), (0, 4, 5, 1), (0, 2, 4), (1, 5, 3), (0, 1, 3, 2)], 'none', (1, 1, 1))
    for s in (-1, 1): B(x + .11, x + .45, S['y'] + s * (S['width'] / 2 + .17) - .16, S['y'] + s * (S['width'] / 2 + .17) + .16, -.6, h + .35)
    for s in (-1, 1): w = S['width'] / 2 + .22; B(x - .45, x - .25, S['y'] + s * w - .1, S['y'] + s * w + .1, h - .2, h + 2.4)
    H = h + D['high'] + .5; w = D['wall'] / 2; B(dx + hw, dx + hw + D['slide'] + .35, dy - w, dy + w, -.6, H); B(T['x0'] - .3, dx - hw, dy - w, dy + w, -.6, H); B(dx - hw - .1, dx + hw + .1, dy - w, dy + w, h + D['high'], H)
    fx, fy = G.SHRINE['front']; B(fx - 1.33, fx - .71, fy - .4, fy + .4, h, h + 1.2)
    q = G.PATH_HALF; P = G.path(); P[0] = (P[0][0], P[0][1] + .1, P[0][2]); P.append((P[-1][0] + .55, P[-1][1] - .33, -.12))
    # 上面、両側の壁(手すりの上まで)、底
    prof = lambda s: [(-q - .26, -.6, True), (-q - .26, .50, False), (-q + .02, .50, False), (-q + .02, 0, False), (q - .02, 0, False), (q - .02, .50, False), (q + .26, .50, False), (q + .26, -.6, True)]
    R = sweep(P[:-1], prof(0)); m = 8; V = [p for r in R for p in r]; F = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(len(R) - 1) for j in range(m)] + [tuple(range(m))[::-1], tuple((len(R) - 1) * m + j for j in range(m))]
    a = np.array(V, float); T_ = [t for f in F for t in ([f[:3], (f[0], f[2], f[3])] if len(f) == 4 else [])]; vol = sum(np.dot(a[t[0]], np.cross(a[t[1]], a[t[2]])) for t in T_); F = F if vol > 0 else [f[::-1] for f in F]; k.mesh(V, F, 'none', (1, 1, 1))
    (ax, ay), (bx, by) = G.BRIDGE['a'], G.BRIDGE['b']
    for c, rx, ry in (((ax, ay - 1.0), 1.45, 1.25), ((bx, by + .72), 1.7, .95)): V = [(c[0] + math.cos(i / 12 * tau) * rx * s, c[1] + math.sin(i / 12 * tau) * ry * s, z) for s, z in ((1.12, -.13), (.97, .062)) for i in range(12)]; k.mesh(V, [(i, (i + 1) % 12, (i + 1) % 12 + 12, i + 12) for i in range(12)] + [tuple(range(12, 24))], 'none', (1, 1, 1))
    k.save('garden_hit')
def plan():
    d = dict(bridge=dict(a=G.BRIDGE['a'], b=G.BRIDGE['b'], width=G.BRIDGE['width'], top=G.BRIDGE['top']), gates=[dict(at=a, turn=t, petals=p) for a, t, p in zip(G.GATES['at'], G.GATES['turn'], G.GATES['petals'])], gateHalf=G.GATES['half'], answer=G.GATES['answer'], crestHigh=G.CREST['high'], crestSize=G.CREST['size'],
        terrace=G.TERRACE['h'], shrine=G.SHRINE, door=G.DOOR, path=[c for p in G.PATH for c in p], branchLit=G.BRANCH['lit'], branchDark=G.BRANCH['dark'], far=[c for p in G.FAR for c in p], mound=[c for p in G.MOUND for c in p])
    json.dump(d, open(os.path.join(OUT, 'garden.json'), 'w'), indent=1); print('MODEL garden.json')
reset(); [globals()[a]() for a in sys.argv[sys.argv.index('--') + 1:]]
