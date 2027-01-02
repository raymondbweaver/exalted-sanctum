import json, os, sys
import xml.etree.ElementTree as ET

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import site_pages
DATA = os.path.join(ROOT, 'server', 'db', 'data')
SHEETS = os.path.join(ROOT, 'client', 'Assets', 'StreamingAssets', 'Sheets')
CELL = 16
COLUMNS = 64
STATS = ['MaxHitPoints', 'MaxMagicPoints', 'Attack', 'Defense', 'Speed', 'HpRegen', 'MpRegen', 'Dexterity']
EQUIP_STATS = {'MAXHP': 'HP', 'MAXMP': 'MP', 'ATT': 'ATT', 'DEF': 'DEF', 'SPD': 'SPD', 'VIT': 'VIT', 'WIS': 'WIS', 'DEX': 'DEX',
               'LUCK': 'Luck', 'CRIT': 'Crit'}


def number(text, default=None):
    if text is None:
        return default
    text = text.strip()
    try:
        return int(text[2:], 16) if text.lower().startswith('0x') else int(text)
    except ValueError:
        return default


class Sprites:
    def __init__(self):
        with open(os.path.join(SHEETS, 'sheets.json'), encoding='utf-8') as f:
            self.defs = {d['name']: d for d in json.load(f)}
        self.images = {}
        self.cells = []
        self.index = {}

    def image(self, d):
        if d['file'] not in self.images:
            path = os.path.join(SHEETS, d['file'])
            self.images[d['file']] = Image.open(path).convert('RGBA') if os.path.exists(path) else None
        return self.images[d['file']]

    def cut(self, sheet, index):
        d = self.defs.get(sheet)
        if d is None:
            return None
        img = self.image(d)
        if img is None:
            return None
        cw, ch = d['cellW'], d['cellH']
        if d.get('kind') == 'char' and d.get('sheetW', 0) > 0:
            per_row = max(1, img.width // d['sheetW'])
            x, y = (index % per_row) * d['sheetW'], (index // per_row) * d['sheetH']
        else:
            per_row = max(1, img.width // cw)
            x, y = (index % per_row) * cw, (index // per_row) * ch
        if x + cw > img.width or y + ch > img.height:
            return None
        box = img.crop((x, y, x + cw, y + ch))
        return box if box.getextrema()[3][1] > 0 else None

    def find(self, sheet, index):
        key = (sheet, index)
        if key in self.index:
            return self.index[key]
        found = self.cut(sheet, index)
        for twin in (sheet + 'Big16', sheet + 'Big32'):
            if found is None and twin in self.defs:
                found = self.cut(twin, index)
        cell = None
        if found is not None:
            box = found.getbbox() or (0, 0, found.width, found.height)
            if found.width != found.height:
                found = found.crop(box)
            scale = max(1, CELL // max(found.width, found.height))
            w, h = found.width * scale, found.height * scale
            if max(w, h) > CELL:
                ratio = CELL / max(w, h)
                w, h = max(1, round(w * ratio)), max(1, round(h * ratio))
            drawn = found.resize((w, h), Image.NEAREST)
            out = Image.new('RGBA', (CELL, CELL))
            out.paste(drawn, ((CELL - w) // 2, (CELL - h) // 2))
            cell = len(self.cells)
            self.cells.append(out)
        self.index[key] = cell
        return cell

    def of(self, element):
        for tag in ('Texture', 'AnimatedTexture', 'RandomTexture'):
            tex = element.find(tag)
            if tex is None:
                continue
            sheet = tex.findtext('File')
            index = number(tex.findtext('Index'))
            if tag == 'RandomTexture' and sheet is None:
                first = tex.find('Texture')
                sheet, index = (first.findtext('File'), number(first.findtext('Index'))) if first is not None else (None, None)
            if sheet and index is not None:
                return self.find(sheet.strip(), index)
        return None

    def atlas(self, path):
        rows = max(1, (len(self.cells) + COLUMNS - 1) // COLUMNS)
        sheet = Image.new('RGBA', (COLUMNS * CELL, rows * CELL))
        for i, cell in enumerate(self.cells):
            sheet.paste(cell, ((i % COLUMNS) * CELL, (i // COLUMNS) * CELL))
        sheet.save(path, lossless=True, quality=100, method=4)


def text(element, tag):
    value = element.findtext(tag)
    return value.strip() if value else ''


def main():
    args = sys.argv[1:]
    force = '--force' in args
    out = os.path.join(ROOT, 'site', 'game')
    if '--out' in args:
        out = os.path.abspath(args[args.index('--out') + 1])
    items_json, text_json, sprites_file = (os.path.join(out, f) for f in ('items.json', 'item-text.json', 'sprites.webp'))
    outputs = [items_json, text_json, sprites_file] + [os.path.join(out, f) for f in site_pages.OUTPUTS]
    inputs = [os.path.join(DATA, f) for f in os.listdir(DATA) if f.endswith('.xml')] + [os.path.join(SHEETS, 'sheets.json'), os.path.abspath(__file__)] + site_pages.inputs(ROOT)
    if not force and all(os.path.exists(p) for p in outputs):
        newest = max(os.path.getmtime(p) for p in inputs)
        if min(os.path.getmtime(p) for p in outputs) > newest:
            print(f'Site items are current ({items_json})')
            return
    sprites = Sprites()
    items, classes, pets, skins, abilities, roots = {}, {}, {}, {}, {}, []
    for name in sorted(os.listdir(DATA)):
        if not name.endswith('.xml'):
            continue
        try:
            root = ET.parse(os.path.join(DATA, name)).getroot()
        except ET.ParseError as error:
            print(f'WARN  {name}: {error}')
            continue
        roots.append(root)
        for e in root.iter('PetAbility'):
            t = number(e.get('type'))
            if t is not None:
                abilities[t] = e.get('id', '')
        for o in root.iter('Object'):
            t = number(o.get('type'))
            if t is None:
                continue
            kind = text(o, 'Class')
            shown = text(o, 'DisplayId') or o.get('id', '')
            if o.find('Item') is not None:
                slot = number(o.findtext('SlotType'), 0)
                tier = number(o.findtext('Tier'))
                entry = {'n': shown, 's': slot, 'x': sprites.of(o)}
                equipment = kind == 'Equipment' and slot not in (0, 10) and o.find('Consumable') is None
                if equipment and tier is not None:
                    entry['t'] = tier
                elif equipment:
                    entry['t'] = 'UT'
                if text(o, 'Description'):
                    entry['d'] = text(o, 'Description')
                if o.find('Soulbound') is not None:
                    entry['sb'] = 1
                bag = number(o.findtext('BagType'))
                if bag is not None:
                    entry['b'] = bag
                fame = number(o.findtext('FameBonus'))
                if fame:
                    entry['fb'] = fame
                feed = number(o.findtext('feedPower'))
                if feed:
                    entry['fp'] = feed
                bonus = [f"+{a.get('amount')} {EQUIP_STATS.get(a.get('stat', '').upper(), a.get('stat'))}"
                         for a in o.findall('ActivateOnEquip') if (a.text or '').strip() == 'IncrementStat' and a.get('amount')]
                if bonus:
                    entry['e'] = bonus
                items[t] = entry
            elif kind == 'Player':
                maxima = [number((o.find(s).get('max') if o.find(s) is not None else None), 0) for s in STATS]
                classes[t] = {'n': shown, 'x': sprites.of(o), 'max': maxima,
                              'slots': [number(v, 0) for v in text(o, 'SlotTypes').split(',')] if text(o, 'SlotTypes') else []}
            elif kind == 'Pet':
                pets[t] = {'n': shown, 'x': sprites.of(o), 'f': text(o, 'Family')}
            elif kind == 'PetSkin':
                skins[t] = {'n': shown, 'x': sprites.of(o)}
    os.makedirs(out, exist_ok=True)
    sprites.atlas(sprites_file)
    drawn = {t: {k: i[k] for k in ('n', 'x', 't') if k in i} for t, i in items.items()}
    said = {t: rest for t, rest in ((t, {k: v for k, v in i.items() if k not in ('n', 'x', 't', 's', 'b')}) for t, i in items.items()) if rest}
    site_pages.dump({'cell': CELL, 'columns': COLUMNS, 'items': drawn, 'classes': classes, 'pets': pets, 'skins': skins, 'abilities': abilities}, items_json)
    site_pages.dump(said, text_json)
    missing = sum(1 for i in items.values() if i['x'] is None)
    print(f'Site items: {len(items)} items ({missing} without a picture), {len(classes)} classes, {len(pets)} pets, {len(skins)} pet skins, '
          f'{len(sprites.cells)} sprites -> {sprites_file} ({os.path.getsize(sprites_file) // 1024} KB), items.json {os.path.getsize(items_json) // 1024} KB')
    site_pages.write(ROOT, roots, sprites, out)


if __name__ == '__main__':
    main()
# Last modified by raymond at 11:20 PM EST January 1st, 2027
