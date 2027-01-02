import base64, collections, json, struct, zlib
import xml.etree.ElementTree as ET

from PIL import Image

TILE = 8
WALLS = ('Wall', 'CaveWall', 'ConnectedWall')


def number(text, default=None):
    try:
        text = (text or '').strip()
        return int(text[2:], 16) if text.lower().startswith('0x') else int(text)
    except ValueError:
        return default


def pictures(element):
    found = []
    for child in element:
        if child.tag in ('Texture', 'AnimatedTexture') and child.findtext('File'):
            found.append((child.findtext('File').strip(), number(child.findtext('Index'), 0)))
        elif child.tag == 'RandomTexture':
            found += pictures(child)
    return found


class World:

    def __init__(self, roots, sprites):
        self.sprites = sprites
        self.ground, self.objects, self.cache = {}, {}, {}
        for root in roots:
            for g in root.iter('Ground'):
                self.ground[g.get('id')] = {'pictures': pictures(g), 'color': number(g.findtext('Color'))}
            for o in root.iter('Object'):
                top = o.find('Top')
                self.objects[o.get('id')] = {
                    'class': (o.findtext('Class') or '').strip(), 'pictures': pictures(o), 'top': pictures(top) if top is not None else [],
                    'flat': o.find('DrawOnGround') is not None, 'size': number(o.findtext('Size') or o.findtext('MinSize'), 100),
                    'color': number(o.findtext('Color')), 'static': o.find('Static') is not None}

    def picture(self, key):
        if key not in self.cache:
            image = self.sprites.cut(*key)
            for twin in ('Big16', 'Big32'):
                if image is None and key[0] + twin in self.sprites.defs:
                    image = self.sprites.cut(key[0] + twin, key[1])
            self.cache[key] = image
        return self.cache[key]

    @staticmethod
    def pick(choices, x, y):
        return choices[(x * 7919 + y * 104729) % len(choices)]

    def average(self, key):
        image = self.picture(key)
        if image is None:
            return None
        data = image.convert('RGBA').tobytes()
        solid = [data[i:i + 3] for i in range(0, len(data), 4) if data[i + 3] > 127]
        return tuple(sum(p[i] for p in solid) // len(solid) for i in range(3)) if solid else None

    def color(self, info):
        if info.get('color') is not None:
            c = info['color']
            return (c >> 16) & 255, (c >> 8) & 255, c & 255
        return self.average(info['pictures'][0]) if info['pictures'] else None


class Map:
    def __init__(self, path):
        with open(path, encoding='utf-8-sig') as f:
            jm = json.load(f)
        self.width, self.height = jm['width'], jm['height']
        self.dict = jm['dict']
        self.cells = struct.unpack('>%dH' % (self.width * self.height), zlib.decompress(base64.b64decode(jm['data'])))

    def at(self, x, y):
        return self.dict[self.cells[y * self.width + x]]

    def used(self):
        xs, ys = [], []
        for i, c in enumerate(self.cells):
            if self.dict[c].get('ground') or self.dict[c].get('objs'):
                xs.append(i % self.width)
                ys.append(i // self.width)
        return min(xs), min(ys), max(xs) + 1, max(ys) + 1

    def region(self, name):
        hits = [(i % self.width, i // self.width) for i, c in enumerate(self.cells)
                if any(r.get('id') == name for r in self.dict[c].get('regions') or [])]
        return (sum(h[0] for h in hits) // len(hits), sum(h[1] for h in hits) // len(hits)) if hits else None


def draw(world, jm, box):
    left, top, right, bottom = box
    canvas = Image.new('RGBA', ((right - left) * TILE, (bottom - top) * TILE), (0, 0, 0, 255))
    missing, standing = collections.Counter(), []
    for y in range(top, bottom):
        for x in range(left, right):
            cell = jm.at(x, y)
            ground = world.ground.get(cell.get('ground'))
            if ground and ground['pictures']:
                tile = world.picture(world.pick(ground['pictures'], x, y))
                if tile is None:
                    missing[cell['ground']] += 1
                else:
                    canvas.paste(tile, ((x - left) * TILE, (y - top) * TILE), tile)
            for o in cell.get('objs') or []:
                info = world.objects.get(o['id'])
                if info:
                    standing.append((x, y, o['id'], info))
    for x, y, name, info in sorted(standing, key=lambda s: (not s[3]['flat'] and s[3]['class'] not in WALLS, s[1])):
        wall = info['class'] in WALLS
        choices = info['top'] if wall and info['top'] else info['pictures']
        image = world.picture(world.pick(choices, x, y)) if choices else None
        if image is None:
            missing[name] += 1
            continue
        if not wall and info['size'] not in (100, 0):
            size = max(1, round(image.width * info['size'] / 100)), max(1, round(image.height * info['size'] / 100))
            image = image.resize(size, Image.NEAREST)
        px, py = (x - left) * TILE, (y - top) * TILE
        if not wall:
            px += (TILE - image.width) // 2
            py += (TILE - image.height) // 2 if info['flat'] else TILE - image.height
        if image.getextrema()[3][1] > 0:
            canvas.paste(image, (px, py), image)
    return canvas.convert('RGB'), missing


def minimap(world, jm, box):
    left, top, right, bottom = box
    colors = []
    for cell in jm.dict:
        color = None
        ground = world.ground.get(cell.get('ground'))
        if ground:
            color = world.color(ground)
        for o in cell.get('objs') or []:
            info = world.objects.get(o['id'])
            if info and (info['color'] is not None or info['class'] in WALLS):
                color = world.color(info if info['color'] is not None else dict(info, pictures=info['top'] or info['pictures'])) or color
        colors.append(bytes(color) + b'\xff' if color else b'\0\0\0\0')
    rows = [b''.join([colors[c] for c in jm.cells[y * jm.width + left:y * jm.width + right]]) for y in range(top, bottom)]
    return Image.frombytes('RGBA', (right - left, bottom - top), b''.join(rows))
# Last modified by raymond at 11:20 PM EST January 1st, 2027
