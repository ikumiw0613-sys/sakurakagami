# 妖怪のモデル(.glb)を、Unity で使う形(.smsh)と動き(.bytes)に直す。元の .glb はこのリポジトリに置かず、場所を渡す。
#   blender -b --factory-startup --python-exit-code 1 -P Tools/blender/yokai.py -- 元のフォルダ [名前…]
# .glb は右手系で前が +Z。x を裏返して Unity の左手系に直す。どの頂点も骨1本にだけ付くので、骨ごとに形を減らしても、つなぎ目は開かない。
# 骨は初めの姿勢で回っていないものに置き直し、動きは「親から見た位置・回転・大きさ」を1コマずつ書き出す(YokaiMotion が読む)。
import sys, os, json, struct; sys.path.insert(0, os.path.dirname(__file__)); from common import *
# 名前: (元のファイル, 背の高さ m, 残す三角形の割合)。背の高さは、つぐみ(1.5 m)と並べて決めた
SET = {
    'nagi': ('kappa_v3/07_ane/ane.glb', 1.18, .42), 'shizuku': ('kappa_v3/08_ototo/ototo.glb', .92, .42),
    'nagi_far': ('kappa_v3/07_ane/ane.glb', 1.18, .13), 'shizuku_far': ('kappa_v3/08_ototo/ototo.glb', .92, .13),
    'kasa': ('09_kasa/kasa.glb', 1.7, 1), 'kagami': ('10_kagami/kagami.glb', .72, 1), 'suimon': ('11_suimon/suimon.glb', 1.35, 1), 'koi': ('12_koi/koi.glb', .62, 1),
}
KIND = {5120: 'i1', 5121: 'u1', 5122: 'i2', 5123: 'u2', 5125: 'u4', 5126: 'f4'}; SIZE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
class Glb:
    def __init__(s, path):
        b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; s.j = json.loads(b[20:20 + n]); s.b = b[28 + n:]
    def get(s, i):
        a = s.j['accessors'][i]; v = s.j['bufferViews'][a['bufferView']]; t = np.dtype('<' + KIND[a['componentType']]); k = SIZE[a['type']]; at = v.get('byteOffset', 0) + a.get('byteOffset', 0); step = v.get('byteStride', 0)
        if step and step != t.itemsize * k: r = np.stack([np.frombuffer(s.b, t, k, at + step * j) for j in range(a['count'])])
        else: r = np.frombuffer(s.b, t, a['count'] * k, at).reshape(-1, k)
        return r.astype(float) / {'i1': 127, 'u1': 255, 'i2': 32767, 'u2': 65535}[KIND[a['componentType']]] if a.get('normalized') else r
def trs(t, q, s):
    x, y, z, w = q; R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    m = np.eye(4); m[:3, :3] = R * np.asarray(s); m[:3, 3] = t; return m
def slerp(a, b, u):
    d = np.dot(a, b); b = -b if d < 0 else b; d = abs(d)
    if d > .9995: q = a + (b - a) * u
    else: h = math.acos(min(1, d)); q = (a * math.sin((1 - u) * h) + b * math.sin(u * h)) / math.sin(h)
    return q / np.linalg.norm(q)
def split(m):
    """行列を、位置・回転・大きさに分ける"""
    from mathutils import Matrix
    t, q, s = Matrix(m.tolist()).decompose(); return np.array(t), np.array([q.x, q.y, q.z, q.w]), np.array(s)
def convert(name, folder):
    file, tall, keep = SET[name]; g = Glb(os.path.join(folder, file)); J = g.j; N = J['nodes']; skin = J['skins'][0]; jt = skin['joints']; ib = g.get(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1); par = {c: i for i, n in enumerate(N) for c in n.get('children', [])}; names = [N[i]['name'] for i in jt]
    an = J['animations'][0]; ch = [(c['target']['node'], c['target']['path'], g.get(an['samplers'][c['sampler']]['input'])[:, 0], g.get(an['samplers'][c['sampler']]['output']), an['samplers'][c['sampler']].get('interpolation')) for c in an['channels']]; long = max(c[2][-1] for c in ch); FPS = 24; F = int(round(long * FPS)) + 1
    def world(t):
        L = {i: [np.array(n.get('translation', (0, 0, 0)), float), np.array(n.get('rotation', (0, 0, 0, 1)), float), np.array(n.get('scale', (1, 1, 1)), float)] for i, n in enumerate(N)}
        for node, path, T, V, how in ch:
            i = int(np.clip(np.searchsorted(T, t, 'right') - 1, 0, len(T) - 1)); k = min(i + 1, len(T) - 1); u = 0 if k == i or how == 'STEP' else np.clip((t - T[i]) / (T[k] - T[i]), 0, 1)
            L[node][{'translation': 0, 'rotation': 1, 'scale': 2}[path]] = slerp(V[i], V[k], u) if path == 'rotation' else V[i] + (V[k] - V[i]) * u
        G = {}
        def go(i): G[i] = G.get(i) if i in G else (go(par[i]) @ trs(*L[i]) if i in par else trs(*L[i])); return G[i]
        return np.array([go(i) @ ib[k] for k, i in enumerate(jt)])
    P, Nn, C, B, T = [], [], [], [], []; n = 0
    for pr in (p for m in J['meshes'] for p in m['primitives']):
        a = pr['attributes']; v = g.get(a['POSITION']); P.append(v); Nn.append(g.get(a['NORMAL'])); c = g.get(a['COLOR_0'])[:, :3]; C.append(c); w = g.get(a['WEIGHTS_0']); B.append(g.get(a['JOINTS_0'])[np.arange(len(v)), w.argmax(1)].astype(int)); T.append(g.get(pr['indices']).reshape(-1, 3).astype(int) + n); n += len(v)
    P, Nn, C, B, T = np.vstack(P), np.vstack(Nn), np.vstack(C), np.concatenate(B), np.vstack(T)
    M0 = world(0); at = lambda M, V, b: np.einsum('nij,nj->ni', M[b][:, :3, :3], V) + M[b][:, :3, 3]
    now = at(M0, P, B); low = now[:, 1].min(); high = now[:, 1].max(); k = tall / (high - low)                    # 高さは、動き始めの姿で測る
    K = np.diag([k, k, k, 1.]); K[1, 3] = -low * k; Ki = np.linalg.inv(K); flip = np.diag([-1., 1, 1, 1]); A = flip @ K; Ai = np.linalg.inv(A)
    heads = np.array([(A @ np.append(np.linalg.inv(ib[i])[:3, 3], 1))[:3] for i in range(len(jt))]); idx = {j: i for i, j in enumerate(jt)}
    def up(j):
        while j in par:
            j = par[j]
            if j in idx: return idx[j]
        return -1
    parent = [up(j) for j in jt]; order = sorted(range(len(jt)), key=lambda i: (lambda f, d=0: f(f, i, 0))(lambda f, q, d: d if parent[q] < 0 else f(f, parent[q], d + 1))); new = {o: i for i, o in enumerate(order)}
    # 動き
    out = []; bend = 0
    for f in range(F):
        M = world(min(f / FPS, long)); W = [A @ M[b] @ Ai @ trs(heads[b], (0, 0, 0, 1), (1, 1, 1)) for b in range(len(jt))]
        for b in order:
            m = W[b] if parent[b] < 0 else np.linalg.inv(W[parent[b]] + np.diag([1e-6, 1e-6, 1e-6, 0])) @ W[b]; t, q, s = split(m); bend = max(bend, np.abs(trs(t, q, s) - m)[:3, :3].max()); out.append(np.concatenate([t, q, s]))
    if not name.endswith('_far'):                             # 遠くの形は、近くの形と同じ動きを使う
      with open(os.path.join(OUT, name + '_motion.bytes'), 'wb') as h: h.write(struct.pack('<3i', len(jt), F, FPS)); h.write(np.array(out, '<f4').tobytes())
    # 形: 骨ごとに、近い点をまとめてから減らす
    V = (A @ np.hstack([P, np.ones((len(P), 1))]).T).T[:, :3]; NN = Nn * [-1, 1, 1]; kit = dict(v=[], n=[], c=[], b=[], t=[]); total = 0
    for b in range(len(jt)):
        t = T[B[T[:, 0]] == b]
        if not len(t): continue
        if keep >= 1: u, inv = np.unique(t, return_inverse=True); v, nn, c, tri = V[u], NN[u], C[u], inv.reshape(-1, 3)[:, ::-1]
        else:
            u, inv = np.unique(np.round(V[t.ravel()] / 2e-5).astype(np.int64), axis=0, return_inverse=True); f = inv.reshape(-1, 3)[:, ::-1]; pos = np.zeros((len(u), 3)); pos[inv.ravel()] = V[t.ravel()]; col = C[t[:, ::-1]]; ok = (f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2]); f, col = f[ok], col[ok]
            me = bpy.data.meshes.new('m'); me.from_pydata(pos.tolist(), [], f.tolist()); at_ = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); flat = np.ones((len(me.loops), 4)); lv = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', lv)
            flat[:, :3] = col.reshape(-1, 3) if len(me.loops) == len(col) * 3 else .5; at_.data.foreach_set('color', flat.ravel()); o = bpy.data.objects.new('o', me); bpy.context.scene.collection.objects.link(o)
            for p in me.polygons: p.use_smooth = True
            rate = keep if names[b] not in ('eye-1', 'eye1', 'iris-1', 'iris1', 'brow-1', 'brow1', 'voice', 'smile-1', 'smile1') else min(1, keep * 1.6)
            m = o.modifiers.new('d', 'DECIMATE'); m.ratio = rate; m2 = o.modifiers.new('e', 'EDGE_SPLIT'); m2.split_angle = math.radians(52); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); e.calc_loop_triangles(); L = len(e.loops)
            vi = np.empty(L, int); e.loops.foreach_get('vertex_index', vi); q = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', q); q = q.reshape(-1, 3); cn = np.empty(L * 3); e.corner_normals.foreach_get('vector', cn); cn = cn.reshape(-1, 3); cc = np.empty(L * 4); e.color_attributes['c'].data.foreach_get('color', cc); cc = cc.reshape(-1, 4)[:, :3]
            lt = np.empty(len(e.loop_triangles) * 3, int); e.loop_triangles.foreach_get('loops', lt); _, ix, iv = np.unique(np.hstack([vi[:, None], np.round(cn * 24), np.round(cc * 20)]), axis=0, return_index=True, return_inverse=True); v, nn, c, tri = q[vi[ix]], cn[ix], cc[ix], iv.ravel()[lt].reshape(-1, 3); bpy.data.objects.remove(o)
        kit['v'].append(v); kit['n'].append(nn); kit['c'].append(c); kit['b'].append(np.full(len(v), new[b])); kit['t'].append(tri + total); total += len(v)
    v, nn, c, b, tri = (np.concatenate(kit[x]) for x in 'vncbt'); nn = nn / (np.linalg.norm(nn, axis=1)[:, None] + 1e-9)
    srgb = np.clip(np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055), 0, 1); col = np.hstack([srgb, np.ones((len(c), 1))])      # .glb の頂点の色は、明るさに比例した値
    with open(os.path.join(OUT, name + '.smsh'), 'wb') as f:
        f.write(struct.pack('<4i', len(v), 1, 1, len(jt))); f.write(v.astype('<f4').tobytes()); f.write(nn.astype('<f4').tobytes()); f.write((col * 255).round().astype('u1').tobytes()); f.write(np.zeros((len(v), 2), '<f4').tobytes())
        f.write(np.hstack([b[:, None], np.zeros((len(v), 3), int)]).astype('<i4').tobytes()); f.write(np.tile(np.array([1, 0, 0, 0], '<f4'), (len(v), 1)).tobytes())
        for o in order: nm = names[o].encode(); f.write(struct.pack('<i', len(nm)) + nm + struct.pack('<i3f', -1 if parent[o] < 0 else new[parent[o]], *heads[o]))
        f.write(struct.pack('<i', 5) + b'yokai' + struct.pack('<i', tri.size) + tri.astype('<i4').tobytes())
    print('MODEL %s: verts %d tris %d (元 %d) 骨 %d コマ %d 大きさ x%.2f 骨のゆがみ %.4f 骨 %s 頭 %s' % (name, len(v), len(tri), len(T), len(jt), F, k, bend, [names[o] for o in order], np.round(heads[order[2]], 2)))
a = sys.argv[sys.argv.index('--') + 1:]; reset(); [convert(n, a[0]) for n in (a[1:] or SET)]
