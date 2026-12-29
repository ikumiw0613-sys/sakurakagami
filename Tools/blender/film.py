"""撮影したコマ(Shots/film/名前/場面)を、直す前と後を左右に並べた動画にまとめる。

    blender -b --python-exit-code 1 -P Tools/blender/film.py -- 前の名前 後の名前 出力フォルダー

空振り(whiff.mp4)と命中(hit.mp4)の2本を作る。どちらも、始めは本編の背後視点を等速で、続けて斜め横からを 0.25 倍で見せる。
撮影は PlayCombat.Film.cs。背後は 1/60 秒、横は 1/120 秒ごとのコマなので、横は1枚を2コマずつ使うと、60 fps でちょうど 0.25 倍になる。
"""
import csv, os, sys
import bpy

W, H, BAR = 960, 720, 54
CUT = (160, 0, 1120, 720)      # 1280x720 から切り出すところ


def steps(path):
    with open(path, encoding='utf8') as f:
        return [(int(r['step']), float(r['time'])) for r in csv.DictReader(f)]


def label(ed, text, channel, start, length, x, size=26):
    t = ed.strips.new_effect(f'{text}{channel}{start}', 'TEXT', channel, start, length=length) if hasattr(ed.strips.new_effect, '__call__') and bpy.app.version >= (5, 0) \
        else ed.strips.new_effect(name=f'{text}{channel}{start}', type='TEXT', channel=channel, frame_start=start, frame_end=start + length)
    t.text = text; t.font_size = size; t.location = (x, 1 - BAR / 2 / (H + BAR)); t.color = (1, 1, 1, 1)
    if hasattr(t, 'anchor_x'): t.anchor_x = 'CENTER'; t.anchor_y = 'CENTER'
    else: t.align_x = 'CENTER'; t.align_y = 'CENTER'
    font = 'C:/Windows/Fonts/meiryo.ttc'
    if os.path.exists(font): t.font = bpy.data.fonts.load(font, check_existing=True)
    return t


def build(before, after, scenes, out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene; ed = s.sequence_editor_create(); r = s.render
    r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = W * 2, H + BAR, 100, 60
    s.view_settings.view_transform = 'Standard'
    r.image_settings.file_format = 'FFMPEG'; f = r.ffmpeg
    f.format, f.codec, f.constant_rate_factor, f.gopsize, f.audio_codec = 'MPEG4', 'H264', 'MEDIUM', 30, 'NONE'
    at = 1
    for scene, hold, title in scenes:
        n = min(len(os.listdir(f'{d}/{scene}')) for d in (before, after))
        for side, d in enumerate((before, after)):
            files = [x for x in sorted(os.listdir(f'{d}/{scene}'))[:n] for _ in range(hold)]
            st = ed.strips.new_image(name=f'{scene}{side}', filepath=f'{d}/{scene}/{files[0]}', channel=1 + side, frame_start=at, fit_method='ORIGINAL')
            for x in files[1:]: st.elements.append(x)
            st.frame_final_duration = len(files)
            st.crop.min_x, st.crop.max_x = CUT[0], 1280 - CUT[2]
            st.transform.offset_x, st.transform.offset_y = (-W / 2, W / 2)[side], -BAR / 2; st.blend_type = 'ALPHA_OVER'
            label(ed, ('直す前', '直した後')[side] + '  ' + title, 3 + side, at, len(files), (.25, .75)[side])
            # 何段目の、どの時刻かを出す
            rows = steps(f'{d}/{scene}.csv')[:n]
            i = 0
            while i < n:
                j = i
                while j < n and rows[j][0] == rows[i][0]: j += 1
                if rows[i][0]: label(ed, f'{rows[i][0]}段', 5 + side, at + i * hold, (j - i) * hold, (.04, .54)[side], 30)
                i = j
        at += n * hold
    s.frame_start, s.frame_end = 1, at - 1
    r.filepath = out; bpy.ops.render.render(animation=True)
    print('FILM', out, at - 1, 'frames')


if __name__ == '__main__':
    a, b, to = sys.argv[sys.argv.index('--') + 1:][:3]
    root = os.path.abspath('Shots/film').replace('\\', '/'); to = os.path.abspath(to).replace('\\', '/'); os.makedirs(to, exist_ok=True)
    only = sys.argv[-1] if sys.argv[-1] in ('whiff', 'hit') else ''
    for name, tail in (('whiff', ''), ('hit', 'hit')):
        if only in ('', name): build(f'{root}/{a}', f'{root}/{b}', [('back' + tail, 1, '等速'), ('side' + tail, 2, '0.25 倍')], f'{to}/{name}.mp4')
