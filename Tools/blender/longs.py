# 大蛇(白蛇)と水龍(澪の龍形態)のモデル(.glb)を、Unity で使う形(.smsh)・絵(.jpg)・動き(.bytes)に直す。元の .glb はこのリポジトリに置かず、場所を渡す。
#   blender -b --factory-startup --python-exit-code 1 -P Tools/blender/longs.py -- 元のフォルダ [shirohebi] [mio_dragon] [hebi_tail]
# 元のフォルダには Shirohebi.glb と MioDragon.glb を置く(下の SET の hash は git hash-object の値。違う版を渡すと止まる)。
# .glb は右手系で前が +Z(龍は -X)。x を裏返し、龍は前を +Z へ回して、Unity の左手系に直す。どの骨も初めの姿勢で回っていないので、.smsh の「骨の位置だけ」で足りる。
# 動きは、初めの姿勢からの差(根もとから見た、骨の位置のずれと回転)を1コマずつ書き出す。どこへ動くかはゲームの側(SerpentRig・DragonRig)が決める。
# 白蛇には下顎の骨が無いので、口の線で面を切り分け、下顎・口の内側・牙を足す。hebi_tail は、柱へ巻きつく胴と尾の攻撃に使う、頭の無い体(同じ鱗と金の飾り)。
import sys, os, json, struct, hashlib; sys.path.insert(0, os.path.dirname(__file__)); from common import *
from mathutils import Matrix
TEX = os.path.join(OUT, '..', 'Textures')
SET = {  # 元のファイル, git の hash, 大きさ(元の1が何mか), 前を +Z へ回す向き, 残す三角形の割合, 絵の一辺
    'shirohebi': ('Shirohebi.glb', '454bec8cce7671582a6fcd8da60e37041966c6fa', 6.3, 0, .44, 2048),
    'mio_dragon': ('MioDragon.glb', 'e1576edb3077694c16a14fa863ba34b83d89dcaf', 12.0, 1, .42, 2048)}
FPS = 20
KIND = {5121: 'u1', 5123: 'u2', 5125: 'u4', 5126: 'f4'}; SIZE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
class Glb:
    def __init__(s, path, want):
        b = open(path, 'rb').read(); got = hashlib.sha1(b'blob %d\0' % len(b) + b).hexdigest()
        if got != want: raise SystemExit('Error 元のモデルの版が違います: %s %s' % (path, got))
        n = struct.unpack('<I', b[12:16])[0]; s.j = json.loads(b[20:20 + n]); s.b = b[28 + n:]
    def get(s, i):
        a = s.j['accessors'][i]; v = s.j['bufferViews'][a['bufferView']]; t = np.dtype('<' + KIND[a['componentType']]); k = SIZE[a['type']]; return np.frombuffer(s.b, t, a['count'] * k, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, k).astype(float)
    def image(s, i): v = s.j['bufferViews'][s.j['images'][s.j['textures'][i]['source']]['bufferView']]; o = v.get('byteOffset', 0); return s.b[o:o + v['byteLength']]
def trs(t, q): m = np.array(Matrix.Translation(Vector(t)) @ __import__('mathutils').Quaternion((q[3], q[0], q[1], q[2])).to_matrix().to_4x4()); return m

def write(name, v, n, c, uv, bone, w, heads, names, parent, subs):
    with open(os.path.join(OUT, name + '.smsh'), 'wb') as f:
        f.write(struct.pack('<4i', len(v), len(subs), 1, len(names)))
        for a, t in ((v, '<f4'), (n, '<f4'), ((np.clip(c, 0, 1) * 255).round(), 'u1'), (uv, '<f4'), (bone, '<i4'), (w, '<f4')): f.write(np.asarray(a).astype(t).tobytes())
        for i, b in enumerate(names): e = b.encode(); f.write(struct.pack('<i', len(e)) + e + struct.pack('<i3f', parent[i], *heads[i]))
        for m, t in subs: e = m.encode(); f.write(struct.pack('<i', len(e)) + e + struct.pack('<i', t.size) + t.astype('<i4').tobytes())

def mouth(P, UV, W, T, names):
    """口の線で切り分ける。P は元の大きさ(Unity の向き)。下顎(Jaw)と牙(Fang)の骨、口の内側の面を足す"""
    f = np.array([.408, 0, .913]); r = np.array([.913, 0, -.408]); U = P @ f; H = P[:, 1]; S = P @ r
    line = lambda u: np.interp(u, [.111, .149, .1845, .2224, .2494, .274], [.626, .615, .6068, .600, .593, .592])
    back = .122; head = names.index('Head'); tongue = names.index('Tongue'); mid = float(np.median(S[(U > .2) & (H > .59) & (H < .64) & (W[:, head] > .9)]))
    inside = (U > back) & (W[:, head] > .5) & (abs(S - mid) < .085) & (H < line(U) + .06) & (H > line(U) - .045)          # 喉から下は、顎といっしょに動かさない
    on = inside[T].all(1) & (W[T][:, :, tongue].max(1) < .02); g = H - line(U); keep = [T[~on]]; upper, lower, seams = [], [], []
    V, UU, WW = [P], [UV], [W]; n = len(P)
    def add(p, u, w): nonlocal n; V.append(p[None]); UU.append(u[None]); WW.append(w[None]); n += 1; return n - 1
    cache = {}
    def cut(a, b):
        k = (min(a, b), max(a, b))
        if k not in cache: a, b = k; t = g[a] / (g[a] - g[b]); cache[k] = add(P[a] + (P[b] - P[a]) * t, UV[a] + (UV[b] - UV[a]) * t, W[a] + (W[b] - W[a]) * t)
        return cache[k]
    for t in T[on]:
        s = g[t] >= 0
        if s.all(): upper.append(t); continue
        if not s.any(): lower.append(t); continue
        i = int(np.argmax(s == (s.sum() == 1))); a, b, c = t[i], t[(i + 1) % 3], t[(i + 2) % 3]; x, y = cut(a, b), cut(a, c)
        one, two = (upper, lower) if s[i] else (lower, upper); one.append([a, x, y]); two += [[x, b, c], [x, c, y]]; seams.append((x, y))
    V, UU, WW = np.concatenate(V), np.concatenate(UU), np.concatenate(WW); jaw = len(names); W2 = np.hstack([WW, np.zeros((len(V), 2))])
    lo = np.unique(np.array(lower)); new = np.full(len(V), -1); new[lo] = len(V) + np.arange(len(lo)); low = V[lo]; wl = W2[lo].copy(); k = sstep(back, back + .03, low @ f)
    wl = wl * (1 - k)[:, None]; wl[:, jaw] += k; V = np.concatenate([V, low]); UU = np.concatenate([UU, UU[lo]]); W2 = np.concatenate([W2, wl]); keep += [np.array(upper), new[np.array(lower)]]
    # 舌は下顎と半分だけいっしょに動く
    t = W2[:, tongue]; W2[:, jaw] += t * .5; W2[:, tongue] *= .5
    # 口の内側: 切り口から、まん中へ向けて張る。上は浅いくぼみ、下は浅い皿
    seams = np.array(seams); inner = []; red = []; base = len(V); pv, pw, pt = [], [], []
    for up in (1, 0):
        for x, y in seams:
            q = V[[x, y]]; u = q @ f; m = np.array([f * a + r * mid + np.array([0, b + (.016 if up else -.004) * sstep(.274, .24, a), 0]) for a, b in zip(u, line(u))]); o = base + sum(len(z) for z in pv)
            k = sstep(back, back + .03, u) if not up else np.zeros(2); w = np.zeros((4, W2.shape[1])); w[:, head] = 1 - np.tile(k, 2); w[:, jaw] = np.tile(k, 2); pv.append(np.concatenate([q, m])); pw.append(w); pt += [[o, o + 1, o + 3], [o, o + 3, o + 2], [o, o + 3, o + 1], [o, o + 2, o + 3]]
    # 牙: ふだんは上顎に寝かせておき、口が開くと起きる(Fang の骨)
    fang = f * .243 + r * mid; fang[1] = line(.243) + .008
    for s in (-1, 1):
        c = f * .243 + r * (mid + s * .020); c[1] = fang[1]; ring = []
        for l, rad in ((0, .0062), (.02, .0048), (.036, .0026), (.048, .0002)):
            for a in range(7): ring.append(c - f * l + np.array([0, .10 * l + .9 * l * l * 4, 0]) + rad * (r * math.cos(a * tau / 7) + np.array([0, math.sin(a * tau / 7), 0])))
        o = base + sum(len(z) for z in pv); w = np.zeros((28, W2.shape[1])); w[:, jaw + 1] = 1; pv.append(np.array(ring)); pw.append(w)
        for j in range(3):
            for a in range(7): b = (a + 1) % 7; A, B, C, D = o + j * 7 + a, o + j * 7 + b, o + j * 7 + 7 + a, o + j * 7 + 7 + b; pt += [[A, C, B], [B, C, D]]
    teeth = 56; pv, pw = np.concatenate(pv), np.concatenate(pw); extra = (pv, pw, np.array(pt) , len(pv) - teeth, base)
    hinge = f * (back + .004) + r * mid; hinge[1] = line(back) + .004
    print('MODEL 口: 上 %d 下 %d 切り口 %d まん中 %.3f' % (len(upper), len(lower), len(seams), mid))
    return V, UU, W2, np.concatenate(keep), [('Jaw', hinge), ('Fang', fang)], extra

def convert(name, folder):
    file, sha, scale, turn, keep, side = SET[name]; g = Glb(os.path.join(folder, file), sha); J = g.j; N = J['nodes']; skin = J['skins'][0]; jt = skin['joints']; ib = g.get(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1); par = {c: i for i, n in enumerate(N) for c in n.get('children', [])}
    A = np.diag([-scale, scale, scale, 1.]); A = (np.array([[0, 0, -1, 0], [0, 1, 0, 0], [1, 0, 0, 0], [0, 0, 0, 1.]]) @ A) if turn else A; Ai = np.linalg.inv(A); R = A[:3, :3] / scale
    names = [N[i]['name'] for i in jt]; idx = {j: i for i, j in enumerate(jt)}; heads = np.array([np.linalg.inv(m)[:3, 3] for m in ib]); parent = [idx.get(par.get(j), -1) for j in jt]
    # 動き
    for an in J['animations']:
        ch = [(c['target']['node'], c['target']['path'], g.get(an['samplers'][c['sampler']]['input'])[:, 0], g.get(an['samplers'][c['sampler']]['output'])) for c in an['channels'] if c['target']['path'] != 'scale']; long = max(c[2][-1] for c in ch); F = int(round(long * FPS)) + 1; out = []
        for fr in range(F):
            t = min(fr / FPS, long); L = {i: [np.array(n.get('translation', (0, 0, 0)), float), np.array(n.get('rotation', (0, 0, 0, 1)), float)] for i, n in enumerate(N)}
            for node, path, T, Q in ch:
                i = int(np.clip(np.searchsorted(T, t, 'right') - 1, 0, len(T) - 2)); u = np.clip((t - T[i]) / (T[i + 1] - T[i]), 0, 1); a, b = Q[i], Q[i + 1]
                if path == 'rotation' and a @ b < 0: b = -b
                q = a + (b - a) * u; L[node][path == 'rotation'] = q / np.linalg.norm(q) if path == 'rotation' else q
            G = {}
            def go(i):
                if i not in G: G[i] = go(par[i]) @ trs(*L[i]) if i in par else trs(*L[i])
                return G[i]
            for k, i in enumerate(jt):
                M = A @ go(i) @ ib[k] @ Ai; h = (A @ np.append(heads[k], 1))[:3]; q = Matrix(M[:3, :3].tolist()).to_quaternion(); out.append([*(M[:3, :3] @ h + M[:3, 3] - h), q.x, q.y, q.z, q.w, 1, 1, 1])
        with open(os.path.join(OUT, '%s_%s.bytes' % (name, an['name'].lower())), 'wb') as h: h.write(struct.pack('<3i', len(jt), F, FPS)); h.write(np.array(out, '<f4').tobytes())
    # 形: 絵の継ぎ目で分かれた点を、位置でまとめてから減らす
    P, UV, W, T, G_ = [], [], [], [], []; n = 0
    for k, pr in enumerate(p for m in J['meshes'] for p in m['primitives']):
        a = pr['attributes']; v = g.get(a['POSITION']); P.append(v); UV.append(g.get(a['TEXCOORD_0'])); w = np.zeros((len(v), len(jt))); q = g.get(a['WEIGHTS_0']); jn = g.get(a['JOINTS_0']).astype(int); np.add.at(w, (np.arange(len(v))[:, None], jn), q); W.append(w); T.append(g.get(pr['indices']).reshape(-1, 3).astype(int) + n); G_.append(np.full(len(v), k)); n += len(v)
    P, UV, W, T, G_ = np.concatenate(P), np.concatenate(UV), np.concatenate(W), np.concatenate(T), np.concatenate(G_); P = P * [-1, 1, 1]; extra = None
    if name == 'shirohebi':
        # 蓮の飾りの先は、とぐろの上に載った形で作られていて、頭が動くと間の面が長く伸びる。飾りととぐろの境で面を外す
        bead = [i for i, x in enumerate(names) if len(x) == 2]; other = [i for i, x in enumerate(names) if len(x) > 2 and x not in ('Head', 'Tongue')]; b_ = W[:, bead].sum(1); mine = b_ > .5; W[mine[:, None] & np.isin(np.arange(W.shape[1]), other)[None]] = 0; W[(~mine)[:, None] & np.isin(np.arange(W.shape[1]), bead)[None] & (W[:, names.index('Head')] < .02)[:, None]] = 0
        W /= W.sum(1)[:, None]; coil = W[:, other].sum(1) > .5; mix = mine[T].any(1) & coil[T].any(1); print('MODEL 飾りととぐろの境で外した面 %d' % mix.sum()); T = T[~mix]
    if name == 'shirohebi': gold = G_[T[:, 0]] == 1; tg = T[gold]; P, UV, W, T, more, extra = mouth(P, UV, W, T[~gold], names)
    else: more = []; gold = np.zeros(1, bool)
    names2 = names + [m[0] for m in more]; heads2 = np.concatenate([heads * [-1, 1, 1]] + [m[1][None] for m in more]); par2 = parent + [names.index('Head')] * len(more)
    _, first, inv = np.unique(np.hstack([np.round(P / 2e-6), (W.argmax(1) == names2.index('Jaw'))[:, None] if more else np.zeros((len(P), 1))]), axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
    tri = inv[T][:, ::-1]; ok = (tri[:, 0] != tri[:, 1]) & (tri[:, 1] != tri[:, 2]) & (tri[:, 0] != tri[:, 2]); tri = tri[ok]; me = bpy.data.meshes.new('m'); me.from_pydata((P[first] * scale).tolist(), [], tri.tolist()); lv = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', lv); assert (lv == tri.ravel()).all()
    me.uv_layers.new(name='u').data.foreach_set('uv', UV[T[:, ::-1][ok].ravel()].ravel()); o = bpy.data.objects.new('o', me); bpy.context.scene.collection.objects.link(o); WF = W[first]
    for b, nm in enumerate(names2):
        vg = o.vertex_groups.new(name=nm); q = np.round(WF[:, b], 2)
        for x in np.unique(q[q > 0]): vg.add(np.where(q == x)[0].tolist(), float(x), 'REPLACE')
    for p in me.polygons: p.use_smooth = True
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = keep
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); e.calc_loop_triangles(); L = len(e.loops); vi = np.empty(L, int); e.loops.foreach_get('vertex_index', vi); q = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', q); q = q.reshape(-1, 3); cn = np.empty(L * 3); e.corner_normals.foreach_get('vector', cn); cn = cn.reshape(-1, 3); uv = np.empty(L * 2); e.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); lt = np.empty(len(e.loop_triangles) * 3, int); e.loop_triangles.foreach_get('loops', lt)
    WV = np.zeros((len(e.vertices), len(names2)))
    for i, v in enumerate(e.vertices):
        for x in v.groups: WV[i, x.group] = x.weight
    _, ix, iv = np.unique(np.hstack([vi[:, None], np.round(uv * 4096)]), axis=0, return_index=True, return_inverse=True); v, nn, uu, ww, tr = q[vi[ix]], cn[ix], uv[ix], WV[vi[ix]], iv.ravel()[lt].reshape(-1, 3); c = np.ones((len(v), 4)); subs = [(name, tr)]
    # 遠くからでも立体に見えるよう、くぼみを暗くしておく(頂点の色の a が陰)
    bvh = BVHTree.FromPolygons(q.tolist(), vi[lt].reshape(-1, 3).tolist()); D = [Vector(d).normalized() for d in [(math.cos(k * 2.4) * math.sqrt(1 - z * z), math.sin(k * 2.4) * math.sqrt(1 - z * z), z) for k, z in enumerate(np.linspace(-.95, .95, 20))]]; seen = {}
    for i in range(len(v)):
        k = vi[ix[i]]
        if k not in seen:
            nr = Vector(nn[i]); hit = tot = 0
            for d in D:
                x = d.dot(nr)
                if x > .1: tot += x; r = bvh.ray_cast(Vector(v[i]) + nr * .012, d, .8); hit += x * (1 - r[3] / .8) if r[0] else 0
            seen[k] = 1 - .62 * hit / max(tot, 1e-6)
        c[i, 3] = seen[k]
    if extra:
        # 金具は細いので減らさない
        pv, pw, pt, soft, base = extra; a = len(v); gp = P0 = g.get(J['meshes'][0]['primitives'][1]['attributes']['POSITION']) * [-1, 1, 1]; w = np.zeros((len(gp), len(names2))); w[:, names.index('Head')] = 1; g0 = g.get(J['meshes'][0]['primitives'][1]['indices']).reshape(-1, 3).astype(int)
        def normals(p, t): x = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]); r = np.zeros_like(p); [np.add.at(r, t[:, i], x) for i in range(3)]; return r / (np.linalg.norm(r, axis=1)[:, None] + 1e-12)
        pt = pt - base; mt = pt[:, ::-1]; pn = normals(pv, np.where((pt < soft).all(1)[:, None], mt, mt)); pn[:soft // 2] = [0, -1, 0]; pn[soft // 2:soft] = [0, 1, 0]; col = np.tile([.66, .20, .23, 1.], (len(pv), 1)); col[soft:, :3] = [.96, .93, .84]; deep = np.arange(soft) % 4 >= 2; col[:soft][deep, :3] = [.40, .08, .13]
        gt = g0[:, ::-1]; v = np.concatenate([v, pv * scale, gp * scale]); nn = np.concatenate([nn, pn, normals(gp, gt)]); uu = np.concatenate([uu, np.zeros((len(pv) + len(gp), 2))]); ww = np.concatenate([ww, pw, w]); c = np.concatenate([c, col, np.tile([.86, .62, .22, 1.], (len(gp), 1))]); subs += [('hebi_mouth', mt + a), ('yokai', gt + a + len(pv))]
    v, nn, hd = v @ np.diag([1, 1, 1]), nn, heads2 * scale
    if turn: Y = np.array([[0, 0, -1], [0, 1, 0], [1, 0, 0.]]); v, nn, hd = v @ Y.T, nn @ Y.T, hd @ Y.T
    top = np.argsort(-ww, axis=1)[:, :4]; w4 = np.take_along_axis(ww, top, 1); w4 /= w4.sum(1)[:, None]
    order = sorted(range(len(names2)), key=lambda i: (lambda f, d=0: f(f, i, 0))(lambda f, q, d: d if par2[q] < 0 else f(f, par2[q], d + 1))); new = np.zeros(len(order), int); new[order] = np.arange(len(order))
    write(name, v, nn, c, uu * [1, -1] + [0, 1], new[top], w4, hd[order], [names2[i] for i in order], [new[par2[i]] if par2[i] >= 0 else -1 for i in order], subs)
    # 骨の並びを変えたので、動きの並びも合わせる(足した骨は動かない)
    for an in J['animations']:
        p = os.path.join(OUT, '%s_%s.bytes' % (name, an['name'].lower())); b = open(p, 'rb').read(); k, F, fps = struct.unpack('<3i', b[:12]); m = np.frombuffer(b[12:], '<f4').reshape(F, k, 10); full = np.zeros((F, len(order), 10), '<f4'); full[:, :, 6:] = 1; full[:, :k] = m; full = full[:, order]
        with open(p, 'wb') as h: h.write(struct.pack('<3i', len(order), F, fps)); h.write(full.tobytes())
    raw = os.path.join(bpy.app.tempdir, name + '.png'); open(raw, 'wb').write(g.image(J['materials'][0]['pbrMetallicRoughness']['baseColorTexture']['index'])); im = bpy.data.images.load(raw); was = tuple(im.size); im.scale(side, side); s = bpy.context.scene.render.image_settings; im.file_format = 'JPEG'; im.save(filepath=os.path.join(TEX, name + '.jpg'), quality=88)
    print('MODEL %s: verts %d tris %d (元 %d) 骨 %d 絵 %s→%d 高さ %.2f 長さ %.2f' % (name, len(v), sum(len(t) for _, t in subs), len(T), len(order), was, side, np.ptp(v[:, 1]), np.ptp(v[:, 2])))

def tail(name='hebi_tail'):
    """頭の無い白蛇の体。骨は LongBody の並び(head, jaw, 1 m おき)。頭の側は、とぐろか水の中に隠す"""
    n = 24; long = float(n); names = ['head', 'jaw'] + ['b%d' % i for i in range(n)]; heads = [(0, 0, 0), (0, 0, .1)] + [(0, 0, -1. - i) for i in range(n)]; parent = [-1, 0] + [-1] * n; K = 24; S = np.linspace(0, long, n * 4 + 1)
    rad = lambda s: np.interp(s, [0, 2, long * .45, long * .75, long * .92, long], [.50, .56, .54, .36, .15, .015]); v, nn, uv, b, w = [], [], [], [], []
    for s in S:
        r = rad(s); dr = (rad(min(long, s + .1)) - rad(max(0, s - .1))) / .2; i = min(int(s), n - 1); u = sstep(0, 1, s - i)
        for a in range(K + 1): t = a / K * tau; x, y = math.sin(t), -math.cos(t); v.append((r * x, r * y * .93, -s)); nn.append(np.array([x, y, dr]) / math.hypot(1, dr)); uv.append((a / K, s / 2)); b.append((0 if i == 0 else i + 1, i + 2, 0, 0)); w.append((1 - u, u, 0, 0))
    t = [[i * (K + 1) + a, i * (K + 1) + a + 1, (i + 1) * (K + 1) + a] for i in range(len(S) - 1) for a in range(K)] + [[i * (K + 1) + a + 1, (i + 1) * (K + 1) + a + 1, (i + 1) * (K + 1) + a] for i in range(len(S) - 1) for a in range(K)]
    c = np.ones((len(v), 4)); c[:, 3] = [.72 + .28 * sstep(-.9, .1, q[1]) for q in nn]; t = np.array(t); p = np.array(v); f = t[len(t) // 4]; out = np.dot(np.cross(p[f[1]] - p[f[0]], p[f[2]] - p[f[0]]), np.array(nn)[f[0]]); t = t if out > 0 else t[:, ::-1]
    write(name, v, nn, c, uv, b, w, heads, names, parent, [(name, t)])
    # 鱗の絵: 横は体のまわり(まん中が背)、縦は 2 m。色は白蛇の絵から取った
    H = 512; y, x = np.mgrid[0:H, 0:H] / H; back = 1 - np.abs(x - .5) * 2; img = np.zeros((H, H, 3)); k = 26; a, d = x * k, y * k * .62; row = np.floor(d * 2); fx = (a + .5 * (row % 2)) % 1 - .5; fy = (d * 2) % 1 - .5; e = np.maximum(np.abs(fx) + np.abs(fy) * .5, 0); edge = sstep(.36, .52, e); shade = .5 - fy
    white, blue, belly, line = hexc('#EFEDEE'), hexc('#C9D2E6'), hexc('#DDD2C2'), hexc('#9C97A6'); img = lerp(white, blue, (sstep(.25, .9, 1 - back) * .55 + .18 * shade)[..., None]); img = lerp(img, line, (edge * .55)[..., None])
    u = sstep(.30, .24, back); seg = (y * 9) % 1; under = lerp(belly * .80, belly * 1.04, sstep(0, .22, seg)[..., None]); under = lerp(under, line * .8, (sstep(.05, 0, np.minimum(seg, 1 - seg)) * .8)[..., None]); img = lerp(img, under, u[..., None])
    gold, dark, pale = hexc('#D79A35'), hexc('#8A5418'), hexc('#F6DC94')
    for cx in (.34, .66):       # 金の花菱。体の両肩に、1 m おき
        for cy in (.25, .75):
            px, py = (x - cx) * 3.4, (y - cy) * 2; q = np.abs(px) / .235 + np.abs(py) / .30; m = sstep(1.0, .94, q); rim = sstep(.70, .80, q) * m; ang = np.arctan2(py, px); rr = np.hypot(px, py); pet = sstep(.02, -.01, rr - .085 - .030 * np.cos(5 * ang)); col = lerp(gold, dark, (sstep(.55, .70, q) * (1 - rim))[..., None] * .7); col = lerp(col, pale, (np.maximum(pet, rim * .5))[..., None]); img = lerp(img, col, m[..., None])
    im = bpy.data.images.new('u', H, H); im.pixels.foreach_set(np.concatenate([np.clip(img, 0, 1), np.ones((H, H, 1))], 2).astype(np.float32).ravel()); im.file_format = 'JPEG'; im.save(filepath=os.path.join(TEX, name + '.jpg'), quality=92); print('MODEL %s: verts %d tris %d' % (name, len(v), len(t)))
a = sys.argv[sys.argv.index('--') + 1:]; reset()
for x in a[1:] or [*SET, 'hebi_tail']: tail() if x == 'hebi_tail' else convert(x, a[0])
