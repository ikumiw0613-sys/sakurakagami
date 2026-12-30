# 第二章の物語で使う小物と、仮の薙刀。大蛇と水龍は longs.py
#   bash Tools/models.sh suigo:props suigo:jizo …
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
WOOD, OLD, STRAW, RED, INK, IRON = hexc('#9C7448'), hexc('#6E5438'), hexc('#CDB071'), hexc('#B5342E'), hexc('#2A2630'), hexc('#6C7486')
def jizo():
    k = Kit(); g = hexc('#8C8F8C'); k.box((0, 0, .11), (.62, .56, .22), 'rock2', g * .85, .04, dens=.5, noise=.02)       # 参道のお地蔵さん。頭に葉が一枚
    k.lathe([(.001, .20), (.20, .22), (.22, .34), (.19, .62), (.14, .80), (.08, .86)], 'rock2', g, (0, 0, 0), 20, smooth=True); k.lathe([(.05, .80), (.13, .88), (.155, .99), (.14, 1.10), (.08, 1.17), (.001, 1.19)], 'rock2', g * 1.08, (0, 0, 0), 20, smooth=True)
    k.lathe([(.120, .84), (.185, .74), (.215, .62), (.20, .61), (.17, .73), (.11, .82)], 'cloth2', hexc('#B8332B'), (0, 0, 0), 20, smooth=True)
    for s in (-1, 1):
        k.tube([(s * .035 + s * .045 * u, .150 - .012 * u * u, 1.005 - .012 * math.sin(u * math.pi)) for u in np.linspace(0, 1, 6)], .006, 'plain', INK, seg=5); k.tube([(s * .16, .05, .66), (s * .10, .17, .60), (.0, .20, .66)], .032, 'rock2', g, seg=8)
    L = [(.0, -.11), (.045, -.05), (.055, .01), (.03, .07), (.0, .12), (-.03, .07), (-.055, .01), (-.045, -.05)]; k.mesh([(x + .01, y, 1.205 - 1.1 * x * x - .8 * y * y) for x, y in L] + [(.01, 0, 1.208)], [(i, (i + 1) % 8, 8) for i in range(8)], 'plain', hexc('#6E9B45'), solid=.005)
    k.ao(.4, 8); k.save('jizo')
def props():
    k = Kit(); k.tube([(0, y, 0) for y in np.linspace(-1.05, 1.0, 14)], .016, 'plain', RED * .75, seg=10)       # 薙刀: 原点が右手、+y が刃先(Unity の +Z)
    for y in (-1.05, .96): k.tube([(0, y, 0), (0, y + .10, 0)], .021, 'gold', hexc('#D9B55A'), seg=10)
    B = [(0, 1.06 + .46 * u, .10 * u ** 2.2) for u in np.linspace(0, 1, 16)]; k.loft([[(0, y, z - .030 * (1 - u ** 3)), (.006 * (1 - u), y, z + .002), (0, y, z + .026 * (1 - u ** 2.4) + .001), (-.006 * (1 - u), y, z + .002)] for (x, y, z), u in zip(B, np.linspace(0, .995, 16))], 'steel', IRON * 1.6, angle=20)
    for i in range(5): k.tube([(0, .90, 0), (.02 * math.sin(i * 1.3), .84 - .02 * i, -.05), (.03 * math.sin(i * 1.3), .80, -.16)], [.007, .012, .004], 'plain', hexc('#4AA3C8'), seg=6)
    k.ao(.1, 8); k.save('naginata')
    k = Kit(); sori = lambda y: .034 * np.clip((y - .02) / .8, 0, 1.1) ** 2                                       # 木刀: 刀(katana)と同じ向き。+y が切っ先、+z が刃
    k.loft([[(.0125 * math.cos(t) * q, y, -sori(y) + .0175 * math.sin(t) * q) for t in np.arange(12) / 12 * tau][::-1] for y, q in [(-.21, .7), (-.20, 1), (.0, 1.04), (.40, .95), (.76, .82), (.82, .5), (.835, .1)]], 'plain', hexc('#D3AC74'), var=.05); k.ao(.1, 8); k.save('bokken')
    k = Kit(); k.lathe([(.001, -.15), (.10, -.11), (.15, 0), (.10, .11), (.001, .15)], 'eye', hexc('#FF2A1E'), (0, 0, 0), 8, smooth=False); k.save('gem')
    k = Kit(); k.tube([(0, 0, z) for z in np.linspace(-.3, 2.3, 9)], .035, 'plain', hexc('#8FA85C'), seg=8, var=.1); k.save('take')                                            # 的の竹
    for i in range(6): k.tube([(0, 0, .2 + i * .4), (0, 0, .23 + i * .4)], .042, 'plain', hexc('#6D8444'), seg=8)
    k.save('take'); k = Kit(); k.tube([(0, y, 0) for y in np.linspace(-.6, 2.5, 9)], .022, 'plain', hexc('#9DB265'), seg=7); k.save('sao')                                     # 河童の竿。+y が先
    k = Kit(); k.mesh([(x, 2.42 + .03 * math.sin(z * 9 + x * 8), -.02 - z) for z in np.linspace(0, .5, 6) for x in (-.17, 0, .17)], [(i * 3 + j, i * 3 + j + 1, i * 3 + j + 4, i * 3 + j + 3) for i in range(5) for j in range(2)], 'cloth2', hexc('#D8463C'), solid=.006, smooth=True); k.save('nuno')
    k = Kit(); k.tube([(x, 0, 0) for x in np.linspace(-1.5, 1.5, 9)], .30, 'wood2', OLD * 1.1, seg=14, noise=.02)
    for s in (-1, 1):
        for r in (.24, .16, .08): k.tube([(s * 1.5, 0, 0), (s * 1.512, 0, 0)], r, 'wood2', STRAW * (.8 if r != .16 else .6), seg=14)
    k.ao(.4, 8); k.save('maruta')                                                                                # 転がる丸太。軸は x
    k = Kit(); k.tube([(0, 0, z) for z in np.linspace(-.5, 1.5, 6)], .085, 'wood2', OLD, seg=10, noise=.01); k.tube([(0, 0, 1.38), (.0, .30, 1.40)], .02, 'wood2', OLD * .8, seg=6)
    k.lathe([(.02, .10), (.07, .07), (.085, -.02), (.075, -.07), (.02, -.08)], 'gold', hexc('#E0B44C'), (0, .30, 1.26), 14, smooth=True); k.ao(.3, 8); k.save('suzu_kui')     # 鈴の下がった杭
    k = Kit(); k.tube([(0, 0, z) for z in np.linspace(-.5, 1.1, 6)], .11, 'wood2', OLD * .9, seg=10, noise=.02)
    for z in (.70, .76, .82): k.tube([(.125 * math.cos(t), .125 * math.sin(t), z) for t in np.linspace(0, tau, 18)], .025, 'plain', STRAW, seg=6, cap=False)
    k.ao(.3, 8); k.save('kui')                                                                                    # 固定杭
    k = Kit()                                                                                                     # 留め綱: 杭と堰を結ぶ太い綱
    for t0 in (0, math.pi): k.tube([(-.9 + 1.8 * u, .055 * math.cos(u * 26 + t0), .75 + .55 * u - .10 * math.sin(u * math.pi) + .055 * math.sin(u * 26 + t0)) for u in np.linspace(0, 1, 44)], .055, 'plain', STRAW, seg=8)
    k.tube([(-.9, 0, z) for z in (-.4, .2, .95)], .13, 'wood2', OLD, seg=10); k.ao(.3, 8); k.save('tomezuna')
    k = Kit()                                                                                                     # 点検口の板
    for i in range(7): k.box((-1.05 + i * .35, 0, 1.25), (.33, .08, 2.5), 'wood2', OLD * random.uniform(.8, 1.1), .012)
    for z in (.5, 2.0): k.box((0, -.07, z), (2.5, .08, .20), 'wood2', OLD * .7, .01)
    k.ao(.4, 8); k.save('tenken'); k = Kit(); random.seed(4); k.box((0, 0, 0), (.33, .08, 1.2), 'wood2', OLD, .012); k.save('itakire')
    k = Kit()                                                                                                     # 焼き魚の串: 原点は串の根元
    k.tube([(0, 0, z) for z in (-.08, .2, .46)], .006, 'plain', STRAW, seg=6); k.loft([[(w * math.cos(t), .4 * w * math.sin(t), z) for t in np.arange(12) / 12 * tau] for z, w in ((.14, .012), (.17, .045), (.26, .062), (.35, .045), (.40, .035), (.42, .008))], 'plain', lambda v, n: lerp(hexc('#C98B4A'), hexc('#5E3A22'), sstep(.3, .9, np.sin(v[:, 2] * 90) * .5 + .5)[:, None]), sub=1, smooth=True); k.mesh([(0, 0, .15), (-.05, 0, .09), (.05, 0, .09)], [(0, 1, 2), (0, 2, 1)], 'plain', hexc('#7A4A28')); k.save('yakizakana')
    k = Kit()                                                                                                     # たき火の炉
    for i in range(9): a = i / 9 * tau; k.box((.42 * math.cos(a), .42 * math.sin(a), .07), (.22, .16, .18), 'rock2', hexc('#7B7C80') * random.uniform(.8, 1.1), .04, rot=a)
    for i in range(5): a = i * 1.3; k.tube([(.28 * math.cos(a), .28 * math.sin(a), .04), (-.05 * math.cos(a), -.05 * math.sin(a), .22)], .035, 'wood2', INK * 1.4, seg=7)
    k.ao(.4, 8); k.save('ro')
    k = Kit(); w = .42                                                                                            # 椀(水は別の板)
    k.lathe([(.001, .012), (.045, .012), (.05, .0), (.052, .012), (.075, .035), (.092, .075), (.088, .076), (.070, .040), (.001, .026)], 'plain', RED * .85, (0, 0, 0), 24, smooth=True); k.ao(.1, 8); k.save('wan')
    k = Kit(); k.lathe([(.30, 0), (.33, .10), (.33, .24), (.29, .34), (.30, .35), (.27, .33), (.27, .02)], 'wood2', WOOD * .8, (0, 0, 0), 18)
    for z in (.08, .26): k.tube([(.335 * math.cos(t), .335 * math.sin(t), z) for t in np.linspace(0, tau, 24)], .014, 'plain', STRAW * .8, seg=5, cap=False)
    k.box((.31, 0, .18), (.03, .13, .13), 'plain', INK, .005); k.ao(.4, 8); k.save('oke')                         # 焼き印のある桶
    k = Kit(); k.mesh([(x, 0, z) for z in np.linspace(1.9, 2.9, 5) for x in np.linspace(-1.5, 1.5, 9)], [(i * 9 + j, i * 9 + j + 1, i * 9 + j + 10, i * 9 + j + 9) for i in range(4) for j in range(8)], 'cloth2', lambda v, n: np.where((np.floor((v[:, 0] + 1.5) / .5) % 2 == 0)[:, None], hexc('#EDE3CF'), hexc('#3F7FA6')), solid=.01)      # 屋台
    for x in (-1.5, 1.5):
        for y in (0, .9): k.tube([(x, y, -.2), (x, y, 2.9 - .5 * y)], .05, 'wood2', WOOD * .8, seg=8)
    k.box((0, .45, .80), (3.1, .95, .07), 'wood2', WOOD, .01); k.box((0, .02, .45), (3.0, .05, .70), 'wood2', OLD, .01); k.mesh([(-1.7, -.35, 2.75), (1.7, -.35, 2.75), (1.7, 1.2, 2.35), (-1.7, 1.2, 2.35)], [(0, 1, 2, 3)], 'cloth2', hexc('#B5483E'), solid=.02)
    for i in range(8): k.lathe([(.001, .0), (.09, .02), (.11, .10), (.08, .16), (.001, .17)], 'plain', [hexc('#E9A23B'), hexc('#C8452F'), hexc('#8FB04A')][i % 3], (-1.2 + i * .34, .45 + .15 * (i % 2), .84), 10, smooth=True)
    k.ao(.6, 8); k.save('yatai')
    k = Kit(); k.lathe([(.05, .0), (.15, .04), (.20, .16), (.15, .28), (.05, .32)], 'glow', hexc('#FFB060'), (0, 0, 0), 16, smooth=True)
    for z in (-.02, .31): k.lathe([(.001, 0), (.075, 0), (.075, .03), (.001, .03)], 'plain', INK, (0, 0, z), 12)
    k.save('chochin')                                                                                             # 吊り提灯
    k = Kit(); k.box((0, 0, .08), (3.5, 5.0, .16), 'rock2', hexc('#8B8E90'), .05, dens=.6, noise=.02); k.box((0, 0, .18), (1.0, 1.0, .06), 'rock2', hexc('#6D7072'), .04); k.ao(.5, 8); k.save('ishibuta')      # 湖の底への石段をふさぐ石
    k = Kit()                                                                                                     # 太い鱗
    for i in range(3): a = i * .5; k.mesh([(.30 * math.sin(t) * (1 - .3 * math.cos(t)), .34 * math.cos(t), .05 * (1 - (t / math.pi - 1) ** 2)) for t in np.linspace(0, tau, 24)[:-1]] + [(0, 0, .10)], [(j, (j + 1) % 23, 23) for j in range(23)], 'dark2', lerp(hexc('#4F7A52'), hexc('#8FC08A'), i / 3), solid=.02) if i == 0 else None
    k.save('uroko'); k = Kit(); k.box((0, 0, 0), (.62, .80, .015), 'plain', hexc('#EADFC2'), .004)
    for a, b in (((-.2, -.3), (-.05, .0)), ((-.05, .0), (.12, .1)), ((.12, .1), (.2, .3)), ((-.05, 0), (-.22, .2))): k.tube([(a[0], a[1], .012), (b[0], b[1], .012)], .008, 'plain', INK, seg=5)
    k.save('ezu')                                                                                                 # 水路図
    k = Kit(); k.lathe([(.11, 0), (.14, .02), (.13, .30), (.11, .52), (.05, .55), (.001, .56)], 'cloth2', hexc('#C9B78E'), (0, 0, 0), 14, smooth=True)
    for z in (.18, .40): k.tube([(.145 * math.cos(t), .145 * math.sin(t), z) for t in np.linspace(0, tau, 20)], .012, 'plain', hexc('#4A7FA0'), seg=5, cap=False)
    k.save('nimotsu')                                                                                             # 旅の荷
globals()[sys.argv[sys.argv.index('--') + 1]]()
