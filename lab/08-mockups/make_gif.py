# Builds anim/constellate-loop.gif from the frames that anim.py writes.
# Every frame is a drawing of the design. None is a screenshot of running code.
import glob, os, subprocess
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
D = os.path.join(HERE, 'anim')
# How long each frame stays, in milliseconds. One entry for each frame of anim.py.
DUR = [1200, 1300, 1100, 1400, 1600, 1300, 2000, 450, 450, 1200, 2500, 1600, 1100, 1600, 700, 500, 500, 600, 3800]

svgs = sorted(glob.glob(os.path.join(D, 'loop-*.svg')))
assert len(svgs) == len(DUR), f'{len(svgs)} frames, {len(DUR)} durations'
frames = []
for s in svgs:
    p = s[:-4] + '.png'
    subprocess.run(['rsvg-convert', '-w', '1440', s, '-o', p], check=True)
    frames.append(Image.open(p).convert('RGB'))

# One palette for all frames, so that no colour shifts from frame to frame.
w, h = frames[0].size
mosaic = Image.new('RGB', (w * 5, h * 4))
for i, f in enumerate(frames):
    mosaic.paste(f, ((i % 5) * w, (i // 5) * h))
pal = mosaic.quantize(colors=256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)
out = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in frames]
out[0].save(os.path.join(D, 'constellate-loop.gif'), save_all=True, append_images=out[1:],
            duration=DUR, loop=0, disposal=1, optimize=False)
print('frames', len(out), 'seconds', sum(DUR) / 1000, 'bytes', os.path.getsize(os.path.join(D, 'constellate-loop.gif')))
