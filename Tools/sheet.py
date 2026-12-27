# 撮影した絵を並べて1枚にする: python Tools/sheet.py 出力名 列数 横幅 絵...
import sys, os
from PIL import Image, ImageDraw
out, n, w = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]); fs = sys.argv[4:]; h = w * 9 // 16
im = Image.new('RGB', (n * w, -(-len(fs) // n) * h))
for i, f in enumerate(fs): a = Image.open(f).resize((w, h)); ImageDraw.Draw(a).text((6, 6), os.path.basename(f)[:-4], fill=(255, 255, 0)); im.paste(a, (i % n * w, i // n * h))
im.save(f'Shots/{out}.jpg', quality=90)
