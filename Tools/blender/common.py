# 造形の共通部品。座標は x=右, y=奥, z=上(m)。書き出し時に Unity の (x, z, y) へ直す
import bpy, math, os, random, struct, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils import noise as mn
OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Game', 'Models')); os.makedirs(OUT, exist_ok=True)
tau = math.tau
def hexc(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def lerp(a, b, t): return a + (b - a) * t
def sstep(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def n3(p, s=1.0, o=4, seed=0.0): return mn.fractal(Vector((p[0] * s + seed, p[1] * s - seed, p[2] * s + seed * .7)), .5, 2.0, o)
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

class Kit:
    """部品を集めて1つのメッシュとして書き出す"""
    def __init__(s): s.V, s.N, s.C, s.U, s.T, s.W = [], [], [], [], {}, []; s.n = 0; s.occ = []
    def raw(s, v, n, c, uv, tri, mat, w=None, occlude=True):
        v = np.asarray(v, float); k = len(v); c = np.asarray(c, float)
        if c.ndim == 1: c = np.tile(c, (k, 1))
        if c.shape[1] == 3: c = np.hstack([c, np.ones((k, 1))])
        s.V.append(v); s.N.append(np.asarray(n, float)); s.C.append(c); s.U.append(np.asarray(uv, float) if uv is not None else np.zeros((k, 2)))
        s.W.append(w if w is not None else np.zeros((k, 8))); t = np.asarray(tri, int) + s.n; s.T.setdefault(mat, []).append(t); s.n += k
        if occlude: s.occ.append(t)
    def mesh(s, verts, faces, mat, col, bevel=0, seg=2, edge=1.28, smooth=False, sub=0, noise=0, nscale=1.5, uvs=None, var=.10, solid=0, angle=35, dens=0, wfn=None, occlude=True):
        """形を作って面取り・細分・凹凸をかけ、色のむら(角は明るく)を付けて加える"""
        me = bpy.data.meshes.new('m'); me.from_pydata([tuple(map(float, v)) for v in verts], [], [tuple(map(int, f)) for f in faces]); me.validate(); o = bpy.data.objects.new('o', me); bpy.context.scene.collection.objects.link(o)
        for i in (0, 1): me.materials.append(bpy.data.materials.get('M%d' % i) or bpy.data.materials.new('M%d' % i))
        if uvs is not None:
            l = me.uv_layers.new(name='u'); vi = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', vi); l.data.foreach_set('uv', np.asarray(uvs, float)[vi].ravel())
        if solid: m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = solid; m.offset = -1
        if dens:                                   # 長い面を分割して、遮蔽や色むらを受けられるようにする
            import bmesh; bm = bmesh.new(); bm.from_mesh(me)
            for _ in range(6):
                es = [e for e in bm.edges if e.calc_length() > dens]
                if not es: break
                bmesh.ops.subdivide_edges(bm, edges=es, cuts=1, use_grid_fill=True)
            bm.to_mesh(me); bm.free()
        if bevel: m = o.modifiers.new('b', 'BEVEL'); m.width = bevel; m.segments = seg; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(angle); m.material = 1; m.harden_normals = True
        if sub: m = o.modifiers.new('d', 'SUBSURF'); m.levels = sub; m.render_levels = sub
        for p in me.polygons: p.use_smooth = True
        if not smooth: m = o.modifiers.new('e', 'EDGE_SPLIT'); m.split_angle = math.radians(angle + 6)
        dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); e = ev.to_mesh()
        if noise:
            for v in e.vertices: v.co += v.normal * (n3(v.co, nscale) * noise)
            e.update()
        e.calc_loop_triangles(); L = len(e.loops); vi = np.empty(L, int); e.loops.foreach_get('vertex_index', vi)
        P = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', P); P = P.reshape(-1, 3); cn = np.empty(L * 3); e.corner_normals.foreach_get('vector', cn); cn = cn.reshape(-1, 3)
        mi = np.empty(len(e.polygons), int); e.polygons.foreach_get('material_index', mi); lt = np.empty(len(e.polygons), int); e.polygons.foreach_get('loop_total', lt); lm = np.repeat(mi, lt)
        U = np.zeros((L, 2))
        if e.uv_layers: u = np.empty(L * 2); e.uv_layers[0].data.foreach_get('uv', u); U = u.reshape(-1, 2)
        tri = np.empty(len(e.loop_triangles) * 3, int); e.loop_triangles.foreach_get('loops', tri)
        key = np.hstack([vi[:, None], np.round(cn * 50), np.round(U * 512), lm[:, None]]); _, ix, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
        v, nn = P[vi[ix]], cn[ix]; c = col(v, nn) if callable(col) else np.tile(np.asarray(col, float)[:3], (len(v), 1))
        t = np.array([n3(p, .9, 3, 11) for p in v]); c = np.clip(c * (1 + var * t)[:, None], 0, 1); c = np.where(lm[ix][:, None] == 1, np.clip(c * edge + .02, 0, 1), c)
        s.raw(v, nn, c, U[ix], inv[tri].reshape(-1, 3), mat, wfn(v) if wfn else None, occlude); ev.to_mesh_clear(); bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    def box(s, c, d, mat, col, bevel=.03, rot=0, tilt=0, taper=1, **k):
        x, y, z = np.array(d) / 2; v = np.array([[a * x * (taper if t > 0 else 1), b * y * (taper if t > 0 else 1), t * z] for t in (-1, 1) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        ct, st = math.cos(tilt), math.sin(tilt); v = v @ np.array([[ct, 0, -st], [0, 1, 0], [st, 0, ct]]); cr, sr = math.cos(rot), math.sin(rot); v = v @ np.array([[cr, sr, 0], [-sr, cr, 0], [0, 0, 1]])
        s.mesh(v + np.array(c), [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], mat, col, bevel=bevel, **k)
    def tube(s, path, rad, mat, col, seg=14, cap=True, flat=1.0, uvlen=1.0, smooth=True, wfn=None, prof=None, var=.08, up=(0, 0, 1), occlude=True, noise=0, nscale=1.5):
        """道のりに沿った管。太さは点ごと"""
        P = np.asarray(path, float); n = len(P); R = np.full(n, rad, float) if np.isscalar(rad) else np.asarray(rad, float); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9
        u = np.cross(T[0], np.array(up, float)); u = u if np.linalg.norm(u) > .05 else np.cross(T[0], [1, 0, 0]); u /= np.linalg.norm(u); V, UV, d = [], [], 0
        for i in range(n):
            u = u - T[i] * np.dot(u, T[i]); u /= np.linalg.norm(u); w = np.cross(T[i], u)
            if i: d += np.linalg.norm(P[i] - P[i - 1])
            for j in range(seg):
                a = j / seg * tau; q = prof[j] if prof is not None else 1; V.append(P[i] + (u * math.cos(a) + w * math.sin(a) * flat) * R[i] * q); UV.append((j / seg, d * uvlen))
        F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(n - 1) for j in range(seg)]
        if cap: F += [tuple(range(seg))[::-1], tuple((n - 1) * seg + j for j in range(seg))]
        s.mesh(V, F, mat, col, smooth=False, angle=50, uvs=UV, wfn=wfn, var=var, occlude=occlude, noise=noise, nscale=nscale)
    def loft(s, rings, mat, col, **k):
        """断面(同じ点数)を下から上へつなぐ"""
        m = len(rings[0]); V = [p for r in rings for p in r]; F = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(len(rings) - 1) for j in range(m)]
        F += [tuple(range(m))[::-1], tuple((len(rings) - 1) * m + j for j in range(m))]; s.mesh(V, F, mat, col, **k)
    def lathe(s, prof, mat, col, c=(0, 0, 0), seg=24, sq=0, **k):
        """(半径, 高さ) の並び。sq=1 で角の丸い四角になる"""
        def r(a): q = max(abs(math.cos(a)), abs(math.sin(a))); return lerp(1, 1 / q, sq)
        off = tau / 8 if sq else 0
        s.loft([[(c[0] + max(R, .001) * r(j / seg * tau) * math.cos(j / seg * tau), c[1] + max(R, .001) * r(j / seg * tau) * math.sin(j / seg * tau), c[2] + z) for j in range(seg)] for R, z in prof], mat, col, **k)
    def add(s, o, pos=(0, 0, 0), rot=0, scale=1):
        cr, sr = math.cos(rot), math.sin(rot); R = np.array([[cr, sr, 0], [-sr, cr, 0], [0, 0, 1]]); base = s.n
        for v, n, c, u, w in zip(o.V, o.N, o.C, o.U, o.W): s.V.append(v @ R * scale + np.array(pos)); s.N.append(n @ R); s.C.append(c); s.U.append(u); s.W.append(w); s.n += len(v)
        for m, t in o.T.items(): s.T.setdefault(m, []).extend([x + base for x in t])
        s.occ += [x + base for x in o.occ]
    def ao(s, dist=2.5, rays=20, ground=None, power=1.0, floor=.25):
        V = np.vstack(s.V); N = np.vstack(s.N); C = np.vstack(s.C); T = np.vstack(s.occ); P = [Vector(p) for p in V]; tr = [tuple(map(int, t)) for t in T]
        if ground is not None: b = len(P); P += [Vector(q) for q in ((-999, -999, ground), (999, -999, ground), (999, 999, ground), (-999, 999, ground))]; tr += [(b, b + 1, b + 2), (b, b + 2, b + 3)]
        bv = BVHTree.FromPolygons(P, tr); D = []
        for i in range(rays): z = (i + .5) / rays; a = i * 2.399963; r = math.sqrt(1 - z * z); D.append((r * math.cos(a), r * math.sin(a), z))
        D = np.array(D); cache = {}
        for i in range(len(V)):
            k = tuple(np.round(np.hstack([V[i] * 200, N[i] * 8])).astype(int)); q = cache.get(k)
            if q is None:
                n = N[i] / (np.linalg.norm(N[i]) + 1e-9); a = np.array([1, 0, 0]) if abs(n[0]) < .8 else np.array([0, 1, 0]); u = np.cross(n, a); u /= np.linalg.norm(u); w = np.cross(n, u); o = Vector(V[i] + n * .012); h = 0
                for d in D @ np.array([u, w, n]):
                    x = bv.ray_cast(o, Vector(d), dist)
                    if x[0] is not None: h += 1 - x[3] / dist * .6
                q = cache[k] = max(floor, (1 - h / rays)) ** power
            C[i, 3] = q
        s.V, s.N, s.C, s.U, s.W = [V], [N], [C], [np.vstack(s.U)], [np.vstack(s.W)]
    def save(s, name, bones=None):
        V, N, C, U, W = (np.vstack(x) for x in (s.V, s.N, s.C, s.U, s.W)); N = N / (np.linalg.norm(N, axis=1)[:, None] + 1e-9)
        with open(os.path.join(OUT, name + '.smsh'), 'wb') as f:
            f.write(struct.pack('<4i', len(V), len(s.T), 1 if bones else 0, len(bones) if bones else 0)); f.write(V[:, [0, 2, 1]].astype('<f4').tobytes()); f.write(N[:, [0, 2, 1]].astype('<f4').tobytes()); f.write((np.clip(C, 0, 1) * 255).round().astype('u1').tobytes()); f.write(U.astype('<f4').tobytes())
            if bones:
                f.write(W[:, :4].astype('<i4').tobytes()); f.write(W[:, 4:].astype('<f4').tobytes())
                for nm, par, hd in bones: b = nm.encode(); f.write(struct.pack('<i', len(b)) + b + struct.pack('<i3f', par, hd[0], hd[2], hd[1]))
            tot = 0
            for m, t in s.T.items(): t = np.vstack(t)[:, [0, 2, 1]]; b = m.encode(); f.write(struct.pack('<i', len(b)) + b + struct.pack('<i', t.size) + t.astype('<i4').tobytes()); tot += len(t)
        print('MODEL %s: verts %d tris %d mats %s' % (name, len(V), tot, list(s.T)))

def sdf_mesh(fn, lo, hi, vox, adapt=0.0):
    """距離関数 fn(X,Y,Z) から、なめらかな網を作る"""
    import openvdb; lo, hi = np.array(lo, float), np.array(hi, float); n = np.ceil((hi - lo) / vox).astype(int) + 1; ax = [lo[i] + np.arange(n[i]) * vox for i in range(3)]
    D = np.clip(fn(*np.meshgrid(*ax, indexing='ij')), -4 * vox, 4 * vox).astype(np.float32); g = openvdb.FloatGrid(4 * vox); g.copyFromArray(D); g.gridClass = openvdb.GridClass.LEVEL_SET
    p, t, q = g.convertToPolygons(0.0, adapt); F = [tuple(x[::-1]) for x in t.tolist()] + [tuple(x[::-1]) for x in q.tolist()]; V = p * vox + lo
    a = V[np.array([f[:3] for f in F])]; vol = np.einsum('ij,ij->i', a[:, 0], np.cross(a[:, 1], a[:, 2])).sum()
    return V, (F if vol > 0 else [f[::-1] for f in F])
def smin(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)
def cone(X, Y, Z, a, b, ra, rb):
    a, b = np.array(a, float), np.array(b, float); d = b - a; h = np.clip(((X - a[0]) * d[0] + (Y - a[1]) * d[1] + (Z - a[2]) * d[2]) / (d @ d), 0, 1)
    return np.sqrt((X - a[0] - d[0] * h)**2 + (Y - a[1] - d[1] * h)**2 + (Z - a[2] - d[2] * h)**2) - (ra + (rb - ra) * h)
def ell(X, Y, Z, c, r): q = np.sqrt(((X - c[0]) / r[0])**2 + ((Y - c[1]) / r[1])**2 + ((Z - c[2]) / r[2])**2); return (q - 1) * min(r)
