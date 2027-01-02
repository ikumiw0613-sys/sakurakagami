# 剣戟の効果音を計算で作る: python Tools/make_sounds.py  → Assets/Game/Audio/*.wav
import numpy as np, os, wave
SR = 32000; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Game', 'Audio'); os.makedirs(OUT, exist_ok=True); rng = np.random.default_rng(7)
T = lambda s: np.arange(int(SR * s)) / SR
def band(x, lo, hi):                                       # 帯域だけ残す。lo, hi は時間で変わってもよい(短い窓で処理)
    n = len(x); w = 1024; h = w // 4; win = np.hanning(w); y = np.zeros(n + w); s = np.zeros(n + w); x = np.pad(x, (0, w)); f = np.fft.rfftfreq(w, 1 / SR)
    for i in range(0, n, h):
        a, b = (v[min(i, n - 1)] if np.ndim(v) else v for v in (lo, hi)); g = 1 / (1 + (a / np.maximum(f, 1)) ** 6) / (1 + (f / b) ** 6); y[i:i + w] += np.fft.irfft(np.fft.rfft(x[i:i + w] * win) * g, w) * win; s[i:i + w] += win ** 2
    return (y / np.maximum(s, .1))[:n]
noise = lambda s: rng.normal(size=int(SR * s))
def env(t, a, d, p=1.0): return np.clip(t / a, 0, 1) * np.exp(-np.maximum(t - a, 0) / d) ** p
def ring(t, fs, ds, amp=None): return sum((1 if amp is None else amp[i]) * np.sin(2 * np.pi * f * t + i * 1.7) * np.exp(-t / d) for i, (f, d) in enumerate(zip(fs, ds)))
def echo(x, s=.5, mix=.22, bright=5200):                    # 水辺の響き
    t = T(s); ir = band(rng.normal(size=len(t)) * np.exp(-t / (s * .28)), 250, bright); ir /= np.sqrt((ir ** 2).sum()); n = len(x) + len(ir); L = 1 << int(np.ceil(np.log2(n))); w = np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(ir, L), L)[:n]; return np.pad(x, (0, len(ir))) + w * mix
def save(name, x, peak=.85):
    x = np.tanh(x / np.abs(x).max() * 1.25); x = x / np.abs(x).max() * peak; f = int(SR * .006); x[-f:] *= np.linspace(1, 0, f); e = np.flatnonzero(np.abs(x) > .002)[-1] + 1; x = x[:e]
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
    spec = np.abs(np.fft.rfft(x)); print(f'{name:8} {len(x) / SR:.2f}s rms {np.sqrt((x ** 2).mean()):.3f} 重心 {(spec * np.fft.rfftfreq(len(x), 1 / SR)).sum() / spec.sum():.0f}Hz')
def whoosh(s, lo, hi, peak=.4, sharp=2.6): t = T(s); u = t / s; e = np.exp(-((u - peak) / (.42 / sharp)) ** 2); c = lo + (hi - lo) * np.exp(-((u - peak) / .28) ** 2); return band(noise(s), c * .6, c * 1.7) * e
def steel(s, base, bright=1.0, d=.35):                      # 刀の響き: 整数倍にならない高い倍音を重ねる
    t = T(s); fs = np.array([1, 1.51, 2.29, 2.76, 3.93, 5.18, 6.42]) * base; fs = fs[fs < SR * .46]; return ring(t, fs, d / (1 + np.arange(len(fs)) * .45), bright ** np.arange(len(fs)) * .8 ** np.arange(len(fs))) * np.clip(t / .0006, 0, 1)
def add(*xs): n = max(len(x) + o for x, o in xs); y = np.zeros(n); [y.__setitem__(slice(o, o + len(x)), y[o:o + len(x)] + x) for x, o in xs]; return y
at = lambda s: int(SR * s)
def thump(s, f0, f1, d): t = T(s); f = f1 + (f0 - f1) * np.exp(-t / .035); return np.sin(2 * np.pi * np.cumsum(f) / SR) * env(t, .002, d)
def voice(s, f, rough, formants, e):                        # 獣の声: 荒れた声帯の音に口の響きを重ねる
    t = T(s); f = f * (1 + .03 * np.sin(2 * np.pi * 23 * t) + rough * np.interp(t, T(s)[::200], rng.normal(size=len(t[::200])))); ph = np.cumsum(f) / SR; src = (2 * (ph % 1) - 1) + .5 * (2 * ((ph * .5) % 1) - 1) + rng.normal(size=len(t)) * .35; return sum(band(src, c * .75, c * 1.3) * g for c, g in formants) * e
# 刀
save('swing', whoosh(.26, 700, 3400), .6); save('swing2', add((whoosh(.36, 420, 2900, .42), 0), (thump(.3, 130, 60, .08) * .5, at(.08))), .75)
t = T(.5); scrape = band(noise(.5), 2600 + 3800 * t / .5, 9000 + 3000 * t / .5) * np.exp(-((t - .10) / .07) ** 2); save('draw', echo(add((scrape * .8, 0), (steel(.7, 2350, .9, .28) * .35, at(.10)))), .6)
t = T(.32); save('sheathe', echo(add((band(noise(.32), 1800, 6000) * (t / .32) ** 2 * .5, 0), (steel(.10, 1500, .6, .02), at(.30)), (thump(.12, 420, 180, .02) * 1.4, at(.30)))), .7)
cut = lambda s, lo: band(noise(s), lo, 6500) * env(T(s), .001, .030)
save('hit', add((cut(.2, 900), 0), (thump(.2, 260, 90, .05) * 1.1, 0), (steel(.25, 2900, .7, .05) * .18, 0)), .8)
save('hit2', echo(add((cut(.3, 500) * 1.2, 0), (thump(.4, 200, 48, .12) * 1.7, 0), (steel(.4, 2500, .7, .09) * .25, 0), (cut(.2, 1500) * .6, at(.045)))), .92)
save('guard', echo(add((steel(.35, 980, .75, .07), 0), (thump(.2, 220, 110, .05) * 1.2, 0), (cut(.1, 2500) * .5, 0))), .75)
save('parry', echo(add((steel(.9, 1760, 1.0, .30), 0), (cut(.1, 3000) * .9, 0), (steel(.6, 2637, .9, .16) * .4, at(.004)))), .85)
save('perfect', echo(add((steel(1.6, 2093, 1.05, .62), 0), (steel(1.6, 3140, 1.0, .5) * .55, at(.003)), (cut(.12, 2500) * 1.3, 0), (thump(.5, 180, 42, .16) * 1.1, 0)), .9, .3), .95)
save('evade', echo(add((whoosh(.7, 300, 1800, .25, 1.6), 0), (ring(T(1.0), [1318, 1975, 2637], [.4, .3, .25]) * .10 * env(T(1.0), .05, .5), at(.06))), .8, .35), .65)
save('step', add((whoosh(.24, 500, 2200, .3), 0), (band(noise(.2), 1500, 7000) * env(T(.2), .01, .05) * .35, at(.03))), .5)
save('charge', echo(add((ring(T(.6), [1568, 2349, 3136], [.22, .18, .12]) * np.clip(T(.6) / .004, 0, 1), 0), (cut(.05, 5000) * .4, 0)), .5, .3), .5)
save('hurt', add((thump(.35, 210, 70, .09) * 1.4, 0), (cut(.2, 400), 0)), .8); save('down', echo(add((thump(.7, 150, 40, .2), 0), (steel(.8, 740, .7, .25) * .3, at(.30)), (cut(.2, 300) * .5, at(.42)))), .8)
# 妖狐
s = 1.7; t = T(s); save('roar', echo(voice(s, 95 + 75 * np.exp(-((t - .45) / .35) ** 2), .05, ((420, 1.2), (900, 1.0), (1900, .5), (3300, .22)), np.clip(t / .12, 0, 1) * np.clip((s - t) / .8, 0, 1)), 1.2, .4), .95)
s = .9; t = T(s); save('growl', voice(s, 58 + 26 * t, .09, ((260, 1.3), (620, .8), (1300, .3)), np.clip(t / .25, 0, 1) * np.clip((s - t) / .25, 0, 1)), .75)
s = .9; t = T(s); save('whine', echo(voice(s, 520 * np.exp(-t * 1.1) + 90 * np.sin(t * 14) * np.exp(-t * 3), .02, ((900, 1.0), (1700, .7), (3000, .3)), np.clip(t / .03, 0, 1) * np.exp(-t / .4)), .9, .35), .7)
save('claw', add((whoosh(.42, 220, 1500, .4, 2.0), 0), (whoosh(.3, 1200, 4200, .5) * .5, at(.08))), .85); save('glint', ring(T(.4), [3520, 5274, 7040], [.10, .08, .05]) * np.clip(T(.4) / .002, 0, 1), .5)
t = T(.8); save('danger', echo(add((ring(t, [196, 207.6, 415, 622], [.4, .4, .25, .2]) * np.clip(t / .006, 0, 1), 0), (thump(.5, 120, 50, .2) * 1.2, 0)), .7, .3), .85)
save('gather', echo(whoosh(1.0, 200, 1300, .8, 1.2), .6, .3), .6); save('dash', add((whoosh(.8, 150, 900, .2, 1.3), 0), (band(noise(.8), 900, 5000) * env(T(.8), .05, .25) * .5, 0), (thump(.4, 110, 40, .15) * 1.3, 0)), .95)
save('leap', add((whoosh(.5, 180, 800, .3, 1.5), 0), (band(noise(.3), 1000, 6000) * env(T(.3), .005, .08) * .4, 0)), .7); save('land', add((thump(.8, 100, 32, .25) * 1.6, 0), (band(noise(.7), 500, 5000) * env(T(.7), .008, .16) * .7, 0)), .95)
save('fire', whoosh(.5, 250, 1500, .25, 1.4), .6); save('burst', add((band(noise(.5), 200, 2600) * env(T(.5), .003, .10), 0), (thump(.3, 160, 60, .08), 0)), .75)
save('break', echo(add((steel(1.2, 620, .95, .4), 0), (steel(1.0, 1244, .95, .35) * .7, at(.02)), (thump(.9, 140, 36, .3) * 1.8, 0), (cut(.4, 600), 0)), 1.1, .4), .95)
bell = lambda f, d: ring(T(d), np.array([1, 2.0, 2.76, 5.4]) * f, [d * .35, d * .22, d * .14, d * .06], [1, .4, .5, .2]) * np.clip(T(d) / .003, 0, 1)
save('win', echo(add(*[(bell(f, 3.0) * g, at(o)) for f, o, g in ((587.3, 0, .8), (880, .22, .7), (932.3, .44, .6), (1174.7, .70, .8), (293.7, .70, .8))]), 1.6, .4), .8)
# 水鏡の技と、第二形態(乱数の順が変わらないよう、いつも最後に足す)
t = T(1.1); save('mirror', echo(add((ring(t, [523.3, 784, 1046.5, 1568], [.5, .4, .3, .2]) * np.clip(t / .05, 0, 1) * .5, 0), (band(noise(.5), 700, 3000) * env(T(.5), .06, .12) * .35, 0)), 1.0, .4), .6)
save('flip', echo(add((whoosh(.34, 700, 4200, .35, 2.2), 0), (ring(T(.7), [1568, 2349, 3520], [.22, .18, .12]) * np.clip(T(.7) / .004, 0, 1) * .16, at(.07)), (band(noise(.3), 3000, 9000) * env(T(.3), .02, .08) * .4, at(.05))), .7, .3), .7)
save('crack', echo(add((cut(.3, 1200) * 1.4, 0), (steel(.5, 1150, .8, .09) * .8, 0), (thump(.6, 190, 45, .18) * 1.5, 0), *[(steel(.25, 1900 + 420 * i, .8, .05) * .4, at(.10 + .07 * i)) for i in range(5)]), 1.0, .35), .95)
save('sink', echo(add((band(noise(1.1), 180, 1100) * env(T(1.1), .18, .32), 0), (thump(.9, 95, 34, .35) * 1.1, at(.05))), .8, .3), .8)
save('splash', add((thump(.9, 120, 34, .26) * 1.7, 0), (band(noise(1.0), 400, 6000) * env(T(1.0), .012, .24), 0), (whoosh(.5, 250, 1400, .3, 1.6) * .6, 0)), .95)
rush = [(whoosh(.20, 700, 3600 + 160 * (i % 5), .45) * (.6 + .4 * (i % 3) / 2), at(i * .030)) for i in range(18)]; save('ougi', echo(add(*rush, *[(steel(.3, 2300 + 210 * i, .8, .07) * .15, at(.07 * i)) for i in range(8)]), .8, .3), .9)
# 水庭: 幻の橋を踏む木の音、紋がひらく音、灯籠が灯る音、紋がほどける音、石戸(ここも最後に足す)
t = T(.22); save('garden_wood', echo(add((thump(.22, 330, 190, .030) * 1.0, 0), (ring(t, [412, 655, 1090], [.05, .035, .02], [1, .5, .25]) * np.clip(t / .001, 0, 1) * .5, 0), (band(noise(.10), 500, 2200) * env(T(.10), .001, .014) * .35, 0)), .5, .30, 3800), .6)
save('garden_bloom', echo(add(*[(bell(f, 1.8) * g, at(o)) for f, o, g in ((1174.7, 0, .5), (1568, .09, .45), (1760, .18, .40), (2349.3, .30, .35))], (band(noise(.8), 2500, 8000) * env(T(.8), .20, .22) * .10, 0)), 1.4, .45), .55)
save('garden_lamp', echo(add((band(noise(.35), 300, 2400) * env(T(.35), .03, .09) * .5, 0), (bell(587.3, 1.8) * .7, at(.05)), (bell(880, 1.6) * .35, at(.11))), 1.2, .4), .6)
t = T(.5); drop = lambda f, s=.25: np.sin(2 * np.pi * np.cumsum(f * (1 + .9 * np.clip(T(s) / .05, 0, 1))) / SR) * env(T(s), .002, .045); save('garden_drop', echo(add(*[(drop(f) * g, at(o)) for f, o, g in ((620, 0, 1), (820, .11, .7), (540, .20, .6), (980, .33, .4))]), 1.0, .4), .6)
s = 3.2; t = T(s); save('garden_door', echo(add((band(noise(s), 70, 620) * (.55 + .45 * np.sin(2 * np.pi * 5.3 * t) * np.sin(2 * np.pi * 1.7 * t)) * np.clip(t / .25, 0, 1) * np.clip((s - t) / .35, 0, 1), 0), (thump(.6, 90, 36, .2) * 1.1, at(3.05)), (thump(.4, 120, 50, .1) * .6, 0)), .8, .3, 2200), .75)
# アトリの鈴。小さな鈴を二度振る(ここも最後に足す)
t = T(1.1); tiny = lambda f: ring(t, [f, f * 1.48, f * 2.13, f * 2.87], [.34, .24, .14, .08], [1, .55, .35, .2]) * np.clip(t / .001, 0, 1)
save('bell', echo(add((tiny(2093) * .7, 0), (tiny(2349) * .45, at(.02)), (tiny(2093) * .5, at(.17)), (tiny(2637) * .25, at(.19))), 1.3, .45), .5)

# 序章の里: 流れ続ける川(つなぎ目なし)、橋板と土の足音、うぐいす、水に落ちる花びら(ここも最後に足す)
s = 7.0; x = noise(s + 1); lo = 1 + .28 * np.interp(T(s + 1), np.arange(0, s + 1.4, .35), rng.normal(size=len(np.arange(0, s + 1.4, .35)))); x = (band(x, 260, 1500) + .55 * band(noise(s + 1), 1500, 5200) * np.clip(lo, .3, 2)) * np.clip(lo, .5, 1.6); n, m = int(SR * s), SR; q = np.linspace(0, 1, m); y = x[:n].copy(); y[:m] = y[:m] * np.sqrt(q) + x[n:n + m] * np.sqrt(1 - q); y = y / np.abs(y).max() * .6
with wave.open(os.path.join(OUT, 'river.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
save('step_wood', add((thump(.16, 210, 120, .028), 0), (band(noise(.08), 300, 1500) * env(T(.08), .001, .012) * .5, 0)), .55); save('step_soil', add((band(noise(.12), 250, 2600) * env(T(.12), .006, .022), 0), (thump(.10, 120, 70, .02) * .5, 0)), .4)
def chirp(s, f0, f1, k=1): t = T(s); f = f0 + (f1 - f0) * (t / s) ** k; return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.clip(t / .02, 0, 1) * np.clip((s - t) / .04, 0, 1)
save('uguisu', echo(add((chirp(.85, 1780, 1800) * np.clip(T(.85) / .7, 0, 1), 0), (chirp(.10, 2500, 3900), at(.90)), (chirp(.14, 3700, 2500), at(1.02)), (chirp(.20, 3300, 2700, .6), at(1.18))), 1.4, .5, 6000), .22)
save('petal_drop', echo(add((drop(740, .4), 0), (drop(1010, .3) * .3, at(.10)), (ring(T(1.6), [523.3, 1046.5], [.7, .4], [1, .4]) * np.clip(T(1.6) / .08, 0, 1) * .25, at(.05))), 1.6, .5), .5)
# 第三章: 城攻めの合図の笛と、遠い海
s = .62; t = T(s); f = 2050 + 130 * np.clip(t / .05, 0, 1) + 26 * np.sin(2 * np.pi * 27 * t); save('whistle', echo(add((np.sin(2 * np.pi * np.cumsum(f) / SR) * np.clip(t / .02, 0, 1) * np.clip((s - t) / .09, 0, 1), 0), (band(noise(s), 1700, 3200) * np.clip(t / .03, 0, 1) * np.clip((s - t) / .1, 0, 1) * .22, 0)), .9, .35, 6000), .45)
s = 3.4; t = T(s); save('sea', echo(band(noise(s), 120, 1500) * np.sin(np.pi * t / s) ** 1.6, .8, .3, 2600), .4)
