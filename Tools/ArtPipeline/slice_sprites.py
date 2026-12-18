from pathlib import Path
import json
import numpy as np
from PIL import Image


def gutters(image, columns):
    alpha = np.asarray(image.getchannel('A')) >= 48
    coverage = alpha.sum(axis=0 if columns else 1)
    edges = [0]
    for i in range(1, 4):
        expected = len(coverage) * i / 4
        radius = int(len(coverage) * .065)
        edges.append(min(range(int(expected)-radius, int(expected)+radius), key=lambda p: (coverage[p], abs(p-expected))))
    return edges + [len(coverage)]


def crop_frame(image):
    mask = np.asarray(image.getchannel('A')) >= 48
    xs = np.flatnonzero(mask.sum(axis=0) >= max(3, image.height // 45))
    ys = np.flatnonzero(mask.sum(axis=1) >= max(3, image.width // 45))
    if not len(xs) or not len(ys):
        raise ValueError('Empty frame')
    return image.crop((int(xs[0]), int(ys[0]), int(xs[-1])+1, int(ys[-1])+1))


def register(frame, target, name, index, first, anchor_scale):
    left, top, right, bottom = (round(p / 4) for p in target)
    width, height = right-left, bottom-top
    if name in ('Player', 'Gunner', 'Brute'):
        if index < 4:
            left, top, right, bottom = (round(p / 4) for p in first)
            width, height = right-left, bottom-top
        fitted_width = min(60, round(height * frame.width / frame.height))
        left = max(2, min(62-fitted_width, round((left+right-fitted_width) / 2)))
        width = fitted_width
    if name == 'Props':
        row = index // 4
        left, top, right, bottom = (round(p / 4) for p in first)
        width, height = right-left, bottom-top
        if row in (1, 2):
            width = min(58, max(1, round(frame.width * anchor_scale)))
            height = min(54, max(1, round(frame.height * anchor_scale)))
            left = max(2, min(62-width, round((left+right-width)/2)))
            top = bottom-height
    canvas = Image.new('RGBA', (64, 64))
    canvas.paste(frame.resize((width, height), Image.Resampling.NEAREST), (left, top))
    return canvas.resize((256, 256), Image.Resampling.NEAREST)


def pack(raw, destination, manifest):
    for sheet in manifest['sheets']:
        name = sheet['name']
        image = Image.open(raw / (name + '.png')).convert('RGBA')
        targets = [frame.get('registrationBounds', frame['bounds']) for frame in sheet['frames']]
        sheet_image = Image.new('RGBA', (1024, 1024))
        source_rects = []
        ys = gutters(image, False)
        for row in range(4):
            xs = gutters(image.crop((0, ys[row], image.width, ys[row+1])), True)
            first_target = targets[row*4] if name == 'Props' else targets[0]
            first_frame = crop_frame(image.crop((xs[0], ys[row], xs[1], ys[row+1])))
            scale = (first_target[2]-first_target[0]) / (4 * first_frame.width)
            for column in range(4):
                index = row*4+column
                frame = sheet['frames'][index]
                rect = (xs[column], ys[row], xs[column+1], ys[row+1])
                source_rects.append(list(rect))
                canvas = register(crop_frame(image.crop(rect)), targets[index], name, index, first_target, scale)
                bounds = canvas.getbbox()
                if bounds is None or min(bounds[:2]) <= 0 or max(bounds[2:]) >= 256:
                    raise ValueError(f'{name} {frame["name"]}: clipped frame {bounds}')
                frame['registrationBounds'] = targets[index]
                frame['bounds'] = list(bounds)
                if name == 'Weapons':
                    alpha = np.asarray(canvas.getchannel('A'))
                    muzzle_x = bounds[2]-6
                    active = np.flatnonzero(alpha[:, muzzle_x] >= 64)
                    if len(active):
                        frame['muzzle'] = [bounds[2]-4, int(np.median(active))]
                path = destination / 'Frames' / name / (frame['name'] + '.png')
                path.parent.mkdir(parents=True, exist_ok=True)
                canvas.save(path)
                sheet_image.paste(canvas, (column*256, row*256))
        sheet['sourceRects'] = source_rects
        path = destination / 'Sheets' / (name + '.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        sheet_image.save(path)
        print(name, '16 frames')
    (destination / 'slices.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')


if __name__ == '__main__':
    project = Path(__file__).resolve().parents[2]
    raw = project / 'ArtSource/StreetReaper/Raw'
    destination = project / 'Assets/Art/Sprites'
    manifest = json.loads((destination / 'slices.json').read_text(encoding='utf-8'))
    pack(raw, destination, manifest)
