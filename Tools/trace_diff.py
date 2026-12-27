# 操作感の記録を比べる: python Tools/trace_diff.py Logs/trace_a.csv Logs/trace_b.csv [許す差]  差が大きければ終了コード 1
import csv, sys
a, b = [list(csv.DictReader(open(p, encoding='utf8'))) for p in sys.argv[1:3]]; tol = float(sys.argv[3]) if len(sys.argv) > 3 else .002; bad = len(a) != len(b)
print('frames', len(a), len(b))
for k in a[0]:
    if k == 'state': n = sum(p[k] != q[k] for p, q in zip(a, b)); print(f'{k:7} 違うフレーム {n}'); bad |= n > 0; continue
    d = [abs(float(p[k]) - float(q[k])) for p, q in zip(a, b)]
    if k in ('ry', 'cpitch', 'cyaw'): d = [min(x, 360 - x) for x in d]
    m = max(d); print(f'{k:7} 最大差 {m:.6f} (フレーム {d.index(m)})'); bad |= m > tol
print('一致' if not bad else '差あり'); sys.exit(bad)
