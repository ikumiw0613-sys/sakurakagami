# 西の水庭「忘れられた参道」の寸法。ここが唯一の定義で、模型・歩ける床・進行の判定はすべてここから作る。
# 座標は x=右, y=奥(Unity の z), z=上 (m)
import math
BRIDGE = dict(a=(-17.6, 3.0), b=(-18.4, 14.6), width=2.8, top=.07)          # 幻の橋: 入口、出口、歩ける幅、足場の高さ
GATES = dict(at=[(-23.6, 22.3), (-19.3, 22.3), (-15.0, 22.3)], turn=[-14, 0, 12], half=1.38, answer=0, petals=[31, 27, 13])   # petals: 残っている花弁(5ビット)
CREST = dict(high=1.62, size=1.62)                                          # 鳥居の内に掛かる紋の高さと大きさ
TERRACE = dict(x0=-33.7, x1=-26.2, y0=22.0, y1=28.5, h=.90)                 # 祠の壇
STEPS = dict(y=26.0, width=2.1, run=1.9)                                    # 壇の東側の石段
SHRINE = dict(at=(-32.0, 26.2), turn=-90, scale=.47, front=(-29.2, 26.1))
DOOR = dict(at=(-30.2, 22.0), width=1.8, high=2.15, thick=.30, wall=.72, slide=1.72)
PATH = [(-30.2, 22.0, .90), (-30.8, 19.4, 1.35), (-31.0, 7.4, 1.35), (-30.2, 4.9, 1.35), (-28.3, 3.4, 1.18), (-24.2, .9, .02)]   # 帰りの高い石道
PATH_HALF = 1.25
BRANCH = dict(lit=(-10.2, 3.6), dark=(-9.7, -.75))                          # 分かれ道の対の灯籠。片方は前からあるもの
FAR = [(-21.9, 15.5), (-15.2, 14.3), (-21.45, 22.5), (-17.15, 22.5)]        # 橋を渡ると手前から灯る灯籠
MOUND = [(-11.6, 8.6, 3.3, 1.15), (-13.6, 11.2, 1.9, .7)]                   # 境内から橋を隠す築山 (x, y, 半径, 高さ)
POND = dict(r=3.4, soft=1.5, z=-.20)                                        # 橋のまわりだけ深い
def pond(x, y):
    """橋のまわりの深みの度合い 0〜1 (numpy の配列でもよい)"""
    import numpy as np
    (ax, ay), (bx, by) = BRIDGE['a'], BRIDGE['b']; ay -= .1; by -= 1.2; dx, dy = bx - ax, by - ay; t = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1); d = np.hypot(x - ax - dx * t, y - ay - dy * t); k = np.clip((POND['r'] - d) / POND['soft'], 0, 1); return k * k * (3 - 2 * k)
def path():
    """石道の折れ線の角を丸めたもの。見た目も当たりもこれを使う"""
    P = [tuple(map(float, p)) for p in PATH]
    for _ in range(3): P = [P[0]] + [tuple(a + (b - a) * t for a, b in zip(p, q)) for p, q in zip(P, P[1:]) for t in (.25, .75)] + [P[-1]]
    return P
