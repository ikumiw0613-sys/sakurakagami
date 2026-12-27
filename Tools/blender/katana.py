# つぐみの刀と鞘。原点は右手の握り、刃先は Unity の +Z、刃は +Y を向く。刀と鞘は同じ座標で作るので、重ねると納刀になる
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
NAVY, ROSE, GOLD, STEEL, HA, PALE = hexc('#16204F'), hexc('#E9668F'), hexc('#F0C060'), hexc('#8FA3CE'), hexc('#F6FAFF'), hexc('#F3DCE8')
A0, A1 = .062, .850                                         # 刃の根元と切っ先
sori = lambda z: .040 * np.clip((z - .02) / .83, 0, 1.1) ** 2   # 反り(刃と逆の +y へ)
def turn(k):                                               # 作るときは +z が切っ先、-y が刃
    f = lambda v: np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1); k.V = [f(v) for v in k.V]; k.N = [f(v) for v in k.N]
def oval(z, a, b, n, c=0, p=2.0): t = np.arange(n) / n * tau; q = lambda v: np.sign(v) * np.abs(v) ** (2 / p); return [(a * q(math.cos(i)), b * q(math.sin(i)) + c + sori(z), z) for i in t]
k = Kit()
R = []
for z in np.concatenate([np.linspace(A0, .775, 26), np.linspace(.79, A1, 9)]):
    u = np.clip((z - .775) / (A1 - .775), 0, 1); h = .0155 * (1 - .16 * (z - A0) / .79); e = h * (1 - u ** 1.7) * 1.0; w = .0036 * (1 - .82 * u ** 1.4); s = sori(z)   # 切っ先は刃の側が背へ向かって反る
    R.append([(0, s - e - .0002, z), (w, s - e * .10 + h * .16 * 0 + h * u * .5, z), (w * .72, s + h * .86, z), (0, s + h, z), (-w * .72, s + h * .86, z), (-w, s - e * .10 + h * u * .5, z)])
def steel(v, n):                                           # 刃文: 刃の側だけ白く、ゆるく波打つ
    y = v[:, 1] - sori(v[:, 2]); m = sstep(-.0030, -.0062, y + .0016 * np.sin(v[:, 2] * 95) + .0008 * np.sin(v[:, 2] * 41)); return lerp(STEEL, HA, m[:, None])
fine = []                                                  # 刃の面を細かく割って、刃文の境目を出す
for r in R: a = [np.array(p) for p in r]; fine.append([a[0], lerp(a[0], a[1], .35), lerp(a[0], a[1], .7), a[1], a[2], a[3], a[4], a[5], lerp(a[0], a[5], .7), lerp(a[0], a[5], .35)])
k.loft(fine, 'steel', steel, angle=24, var=.01)
k.loft([oval(z, .0062, .0185, 20) for z in (.054, .082)], 'gold', GOLD, bevel=.001)      # はばき
def petal(z, r): t = np.arange(60) / 60 * tau; return [(r * (1 - .17 * abs(math.cos(2.5 * a)) ** 5) * math.cos(a), r * (1 - .17 * abs(math.cos(2.5 * a)) ** 5) * math.sin(a) + .001, z) for a in t]
k.loft([petal(.046, .036), petal(.0475, .0385), petal(.0525, .0385), petal(.054, .036)], 'gold', hexc('#C98A5A'), angle=50)      # 桜の鍔
k.loft([oval(z, a, b, 28, p=2.3) for z, a, b in ((.032, .0125, .0180), (.034, .0135, .0190), (.045, .0135, .0190), (.046, .0125, .0182))], 'gold', GOLD)
def wrap(v, n):                                            # 柄巻き: ひし形に下地が見える
    a = np.arctan2(v[:, 0] / .012, v[:, 1] / .017) / tau * 2; z = v[:, 2] / .030; p, q = (a + z) % 1, (a - z) % 1; d = np.minimum(np.abs(p - .5), np.abs(q - .5)); return lerp(NAVY * 1.5, PALE, sstep(.10, .17, .5 - np.maximum(np.abs(p - .5), np.abs(q - .5)))[:, None])
k.loft([oval(z, .0118 + .0010 * math.cos((z + .06) * 26), .0168 + .0012 * math.cos((z + .06) * 26), 40, p=2.3) for z in np.linspace(-.200, .033, 74)], 'plain', wrap, var=.02)
k.loft([oval(z, a, b, 28, p=2.3) for z, a, b in ((-.214, .0060, .0100), (-.211, .0115, .0165), (-.198, .0138, .0190), (-.196, .0132, .0184))], 'gold', GOLD)
turn(k); k.ao(.03, 10); k.save('katana')
k = Kit()
def lacquer(v, n):                                         # 漆: 濃紺に、鞘尻へ向かって花びらが散る
    a = np.arctan2(v[:, 0] / .012, (v[:, 1] - sori(v[:, 2])) / .02) * .016; c = np.tile(NAVY * .95, (len(v), 1)); g = np.random.default_rng(4)
    for _ in range(90):
        z0, a0, r, th = .20 + .66 * g.random() ** .7, g.uniform(-.05, .05), g.uniform(.0045, .0085), g.uniform(0, tau); x, y = a - a0, v[:, 2] - z0; X, Y = x * math.cos(th) + y * math.sin(th), -x * math.sin(th) + y * math.cos(th); m = sstep(1.1, .8, np.hypot(X / (r * .62), Y / r)); c = lerp(c, lerp(ROSE, PALE, g.random()), m[:, None])
    return c
k.loft([oval(z, .0128 - .002 * (z > .86), .0215 - .0035 * np.clip((z - .1) / .76, 0, 1), 44, p=2.3) for z in np.linspace(.066, .872, 250)], 'lacquer', lacquer, var=0)
k.loft([oval(z, a, b, 32, p=2.3) for z, a, b in ((.0635, .0120, .0205), (.065, .0142, .0232), (.080, .0142, .0232), (.082, .0130, .0218))], 'gold', GOLD)      # 鯉口
k.loft([oval(z, a, b, 32, p=2.3) for z, a, b in ((.846, .0126, .0182), (.848, .0136, .0194), (.878, .0126, .0182), (.884, .0080, .0125))], 'gold', GOLD)      # こじり
z = .165; k.tube([(.012, sori(z), z - .012), (.022, sori(z), z - .007), (.022, sori(z), z + .007), (.012, sori(z), z + .012)], .0045, 'gold', GOLD, seg=8)      # 栗形
for t in np.linspace(-.022, .022, 6): k.tube([(.0150 * math.cos(a) , .0245 * math.sin(a) + sori(z), z + .03 + t) for a in np.linspace(0, tau, 26)], .0036, 'plain', ROSE, seg=6, cap=False)      # 下げ緒
for s, L in ((-1, .20), (1, .25)): k.tube([(.022 + .006 * math.sin(u * 3), sori(z) + s * (.004 + .018 * u) + .012 * u, z + .01 + L * u - .02 * math.sin(u * 3.1)) for u in np.linspace(0, 1, 14)], .0036, 'plain', ROSE, seg=6)
turn(k); k.ao(.03, 10); k.save('saya')
