"""つぐみの体格。新しい姿の寸法に合わせた骨組みを決め、前からある服(VRM)も同じ体格に直す。
python Tools/blender/tsugumi_body.py 元.vrm 出力.vrm      例) 元は git show b8c75bb:Assets/Tsugumi/tsugumi.vrm で取り出す(体格を直す前のもの)

骨の名前・親子・回転は元のまま、位置だけを替える。服の形は、骨ごとに長さと太さを合わせて重みでなじませる。座標は VRM のもの(x=左 y=上 z=前, m)"""
import json, struct, sys
import numpy as np

SCALE = 1.62                                   # 新しい姿の原画(高さ 1)から、ゲームの中の大きさへ
def W(p): p = np.asarray(p, float); return np.stack([p[..., 0]*SCALE, p[..., 2]*SCALE, (-p[..., 1]-.083)*SCALE-.014], -1)      # 原画の座標(Blender)→ VRM
# 原画の中の関節。腕と指は、腕を下ろした原画の姿勢のまま(左側。右は左右対称)
J = {"hips": (0, -.083, .525), "spine": (0, -.083, .565), "chest": (0, -.083, .625), "neck": (0, -.080, .765), "head": (0, -.082, .815)}
SIDE = {"shoulder": (.020, -.080, .742), "upper_arm": (.080, -.080, .735), "forearm": (.146, -.078, .628), "hand": (.1955, -.090, .532),
        "thigh": (.052, -.083, .530), "shin": (.056, -.085, .277), "foot": (.057, -.072, .062), "toe": (.057, -.125, .014)}
FINGERS = {"thumb": [(200, -108, 516), (206, -112, 505), (211, -115, 496), (216, -121.5, 484)], "index": [(227.5, -107, 509), (238.5, -111, 501), (248, -113.5, 493), (257.7, -115.5, 489)],
           "middle": [(229.5, -98, 506), (238, -98, 492), (243.5, -99.5, 480.5), (251, -100.4, 471)], "ring": [(228, -88, 504.5), (230.8, -85, 491.7), (234.5, -84.3, 480), (239.6, -83.3, 470)],
           "little": [(222, -76, 506), (223, -73.5, 493), (224, -72, 484), (227, -70, 474)]}

def load(f):
    b = open(f, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; return json.loads(b[20:20+n]), bytearray(b[28+n:])
def save(f, g, B):
    while len(B) % 4: B.append(0)
    g["buffers"][0]["byteLength"] = len(B); s = json.dumps(g, ensure_ascii=False, separators=(",", ":")).encode(); s += b" "*(-len(s) % 4)
    open(f, "wb").write(struct.pack("<4sII", b"glTF", 2, 28+len(s)+len(B))+struct.pack("<I4s", len(s), b"JSON")+s+struct.pack("<I4s", len(B), b"BIN\0")+bytes(B))
def rot(q):
    x, y, z, w = np.asarray(q, float)/np.linalg.norm(q); return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def quat(R):
    K = np.array([[R[0, 0]-R[1, 1]-R[2, 2], 0, 0, 0], [R[0, 1]+R[1, 0], R[1, 1]-R[0, 0]-R[2, 2], 0, 0], [R[0, 2]+R[2, 0], R[1, 2]+R[2, 1], R[2, 2]-R[0, 0]-R[1, 1], 0], [R[2, 1]-R[1, 2], R[0, 2]-R[2, 0], R[1, 0]-R[0, 1], R[0, 0]+R[1, 1]+R[2, 2]]])/3
    w, V = np.linalg.eigh(K); return V[:, -1]*(1 if V[3, -1] >= 0 else -1)
def turn(a, b):
    """a の向きを b へ向ける、いちばん小さい回転"""
    a, b = a/np.linalg.norm(a), b/np.linalg.norm(b); v = np.cross(a, b); c = a@b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3)+K+K@K/(1+c)
def parents(N): return {c: i for i, n in enumerate(N) for c in n.get("children", [])}
def worlds(N):
    par = parents(N); R, P = {}, {}
    def go(i):
        if i in R: return
        r, t = rot(N[i].get("rotation", (0, 0, 0, 1))), np.array(N[i].get("translation", (0, 0, 0)), float)
        if i in par: go(par[i]); R[i], P[i] = R[par[i]]@r, P[par[i]]+R[par[i]]@t
        else: R[i], P[i] = r, t
    for i in range(len(N)): go(i)
    return R, P
flip = lambda p: np.array([-p[0], p[1], p[2]])

def posed():
    """原画の姿勢(腕を下ろした姿)での関節の位置"""
    P = {k: W(v) for k, v in J.items()}
    for k, v in SIDE.items(): P[k+".L"] = W(v); P[k+".R"] = flip(W(v))
    for f, L in FINGERS.items():
        for i, v in enumerate(L): q = W(np.array(v)/1000); P[f"{f}_{i+1}.L"], P[f"{f}_{i+1}.R"] = q, flip(q)      # _4 は指先
    return P
def rest(old):
    """基本姿勢(腕を真横へ開いた姿)での関節の位置と、基本姿勢→原画の姿勢 への骨ごとの回転。old は元の骨の位置(目と親指の向きに使う)"""
    A = posed(); T = {k: v.copy() for k, v in A.items()}; D = {k: np.eye(3) for k in A}
    for s, x in (("L", 1.), ("R", -1.)):
        X = np.array([x, 0, 0]); n = lambda b: b+"."+s; mid = (A[n("index_1")]+A[n("middle_1")]+A[n("ring_1")])/3
        for b, e in (("upper_arm", A[n("forearm")]), ("forearm", A[n("hand")]), ("hand", mid)):
            p = {"forearm": "upper_arm", "hand": "forearm"}.get(b); d = D[n(p)] if p else np.eye(3); D[n(b)] = turn(d@X, e-A[n(b)])@d
        for b, p in (("forearm", "upper_arm"), ("hand", "forearm")): T[n(b)] = T[n(p)]+X*np.linalg.norm(A[n(b)]-A[n(p)])
        for f in FINGERS:
            d = D[n("hand")]; T[n(f+"_1")] = T[n("hand")]+d.T@(A[n(f+"_1")]-A[n("hand")])
            for i in (1, 2, 3):
                a, b = n(f"{f}_{i}"), n(f"{f}_{i+1}"); to = X
                if f == "thumb": to = old[b]-old[a] if i < 3 else old[n("thumb_3")]-old[n("thumb_2")]; to = to/np.linalg.norm(to)
                T[b] = T[a]+to*np.linalg.norm(A[b]-A[a]); D[a] = turn(d@to, A[b]-A[a])@d; d = D[a]
    return T, A, D

HEAD = 1.24                                    # 頭の大きさの比
def refit(src, out):
    g, B = load(src); N = g["nodes"]; assert "体格" not in json.dumps(g["asset"], ensure_ascii=False), "すでに体格を直した VRM です"
    par = parents(N); R, P = worlds(N); at = {n["name"]: i for i, n in enumerate(N)}; old = {k: P[i] for k, i in at.items()}; T, _, _ = rest(old)
    # 骨ごとの「縮め方」: 骨の軸の向きと、太さ
    L = {}; nx = {"hips": ("spine", (1.22, None, 1.15)), "spine": ("chest", (1.32, None, 1.2)), "chest": ("neck", (1.5, None, 1.25)), "neck": ("head", (1.12, None, 1.12))}
    span = lambda a, b: np.linalg.norm(T[b]-T[a])/np.linalg.norm(old[b]-old[a])
    for b, (e, k) in nx.items(): L[b] = np.diag([k[0], span(b, e) if b != "hips" else 1.05, k[2]])
    L["head"] = np.eye(3)*HEAD
    for s in "LR":
        L["shoulder."+s] = np.diag([span("shoulder."+s, "upper_arm."+s), 1.2, 1.15]); n = lambda b: b+"."+s
        for a, b in (("upper_arm", "forearm"), ("forearm", "hand")): L[n(a)] = np.diag([span(n(a), n(b)), 1.15, 1.15])
        L[n("hand")] = np.eye(3)*(np.linalg.norm(T[n("middle_1")]-T[n("hand")])/np.linalg.norm(old[n("middle_1")]-old[n("hand")]))
        for a, b in (("thigh", "shin"), ("shin", "foot")): L[n(a)] = np.diag([1.12, span(n(a), n(b)), 1.12])
        L[n("foot")] = L[n("toe")] = np.diag([1.1, T[n("foot")][1]/old[n("foot")][1], 1.1])
        for f in FINGERS:
            for i in (1, 2, 3): L[n(f"{f}_{i}")] = L[n("hand")]
    L["eye.L"] = L["eye.R"] = L["head"]
    for s in "LR": T["eye."+s] = T["head"]+HEAD*(old["eye."+s]-old["head"])
    M, Q = {}, {}                              # 節ごとの線形部分と新しい位置
    def go(i):
        if i in Q: return
        n = N[i]["name"]
        if n in L: M[i], Q[i] = L[n], T[n]
        elif i in par and N[par[i]]["name"] not in ("root", "tsugumi_rig"):
            p = par[i]; go(p); M[i] = M[p]
            if n.startswith("cape") and N[p]["name"] == "chest": M[i] = np.diag([1.2, .95, 1.2])       # 外套は、胴の伸びにつき合わせない
            if N[p]["name"] == "hips": M[i] = np.diag([1.22, .80, 1.15])          # 裾は脚の長さに合わせる
            Q[i] = Q[p]+M[i if N[p]["name"] == "hips" or n.startswith("cape") else p]@(P[i]-P[p])
        else: M[i], Q[i] = np.eye(3), P[i]
    for i in range(len(N)): go(i)
    for i, n in enumerate(N):
        if i in par and n["name"] not in ("root", "Tsugumi_body", "Tsugumi_eyes"): n["translation"] = [round(float(v), 7) for v in R[par[i]].T@(Q[i]-Q[par[i]])]
        n.pop("scale", None)
    def acc(i, c, t="<f4"):
        a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]; assert "byteStride" not in v or v["byteStride"] == c*np.dtype(t).itemsize
        return np.frombuffer(memoryview(B), t, a["count"]*c, v.get("byteOffset", 0)+a.get("byteOffset", 0)).reshape(-1, c), a
    joints = g["skins"][0]["joints"]; Mj, Qj, Pj = (np.stack([d[i] for i in joints]) for d in (M, Q, P)); Ni = np.linalg.inv(Mj).transpose(0, 2, 1); types = {5121: "u1", 5123: "<u2"}
    for m in g["meshes"]:
        for p in m["primitives"]:
            a = p["attributes"]; v, va = acc(a["POSITION"], 3); nr, _ = acc(a["NORMAL"], 3); j, _ = acc(a["JOINTS_0"], 4, types[g["accessors"][a["JOINTS_0"]]["componentType"]]); w, _ = acc(a["WEIGHTS_0"], 4); j = j.astype(int); w_ = (w/w.sum(1, keepdims=True)).astype(float)
            for t in p.get("targets", []): d, da = acc(t["POSITION"], 3); d[:] = np.einsum("vk,vkab,vb->va", w_, Mj[j], d); da["min"], da["max"] = d.min(0).tolist(), d.max(0).tolist()
            v[:] = np.einsum("vk,vka->va", w_, np.einsum("vkab,vkb->vka", Mj[j], v[:, None]-Pj[j])+Qj[j]); va["min"], va["max"] = v.min(0).tolist(), v.max(0).tolist(); q = np.einsum("vk,vkab,vb->va", w_, Ni[j], nr); nr[:] = q/np.linalg.norm(q, axis=1, keepdims=True)
    ib, _ = acc(g["skins"][0]["inverseBindMatrices"], 16)
    for k, i in enumerate(joints): X = np.eye(4); X[:3, :3] = R[i].T; X[:3, 3] = -R[i].T@Q[i]; ib[k] = X.T.ravel()
    x = g["extensions"]; look = x["VRMC_vrm"].get("lookAt")
    if look: look["offsetFromHeadBone"] = [round(v*HEAD, 5) for v in look["offsetFromHeadBone"]]
    for c in x["VRMC_springBone"]["colliders"]:
        i = c["node"]; s = c["shape"].get("sphere") or c["shape"]["capsule"]; f = lambda o: [round(float(v), 5) for v in R[i].T@(M[i]@(R[i]@np.array(o, float)))]
        s["offset"] = f(s["offset"]); s["radius"] = round(s["radius"]*(HEAD if N[i]["name"] == "head" else 1.12), 5)
        if "tail" in s: s["tail"] = f(s["tail"])
    g["asset"]["generator"] = str(g["asset"].get("generator", ""))+" / 体格: Tools/blender/tsugumi_body.py"; save(out, g, B); print("MODEL", out, len(B)//1024, "KB")
if __name__ == "__main__" and "--" not in sys.argv: refit(sys.argv[1], sys.argv[2])
