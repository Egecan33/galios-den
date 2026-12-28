#!/usr/bin/env python3
"""A strip (one frame every half second, with shot and clock) and an mp4 for each film in unity/Gallery/film.

Take the pictures first, by running the PlayMode test SceneFilm (SCENE_FILM names the scenes and looks), then:

    python3 tools/scene_film.py [name-part] [--step 0.5] [--no-video]

Needs Pillow and ffmpeg.
"""
import argparse, glob, os, subprocess
from PIL import Image, ImageDraw, ImageFont

FPS = 12
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'unity', 'Gallery', 'film')


def strip(folder, step, wide):
    rows = [l.split('\t') for l in open(os.path.join(folder, 'list.txt')).read().splitlines()]
    picked = rows[::max(1, round(step * FPS))]
    first = Image.open(os.path.join(folder, '0000.jpg'))
    w = 200 if first.width < first.height else 330
    h = round(first.height * w / first.width)
    cols = 10 if first.width < first.height else 6
    font = ImageFont.load_default()
    pages = []
    per = cols * (3 if first.width < first.height else 7)
    for start in range(0, len(picked), per):
        part = picked[start:start + per]
        lines = (len(part) + cols - 1) // cols
        sheet = Image.new('RGB', (cols * (w + 4), lines * (h + 18)), (32, 32, 38))
        draw = ImageDraw.Draw(sheet)
        for i, (frame, line, shot, clock, seconds) in enumerate(part):
            x, y = i % cols * (w + 4), i // cols * (h + 18)
            sheet.paste(Image.open(os.path.join(folder, f'{int(frame):04d}.jpg')).resize((w, h), Image.LANCZOS), (x, y + 14))
            draw.text((x + 2, y + 1), f'{line} {shot} {clock}/{seconds}', fill=(255, 220, 140), font=font)
        name = f'{folder}-strip{len(pages) + 1}.jpg'
        sheet.save(name, quality=88)
        pages.append(name)
    return pages


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('part', nargs='?', default='')
    p.add_argument('--step', type=float, default=0.5)
    p.add_argument('--no-video', action='store_true')
    a = p.parse_args()
    for folder in sorted(glob.glob(os.path.join(ROOT, '*'))):
        if not os.path.isdir(folder) or a.part not in folder:
            continue
        for old in glob.glob(folder + '-strip*.jpg'):
            os.remove(old)
        print(*strip(folder, a.step, False), sep='\n')
        if not a.no_video:
            subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-framerate', str(FPS), '-i', os.path.join(folder, '%04d.jpg'), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', folder + '.mp4'], check=True)
            print(folder + '.mp4')


if __name__ == '__main__':
    main()
