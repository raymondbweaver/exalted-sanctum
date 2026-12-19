"""The website's item pictures and names: site/game/items.json and site/game/sprites.png, made from the game data and the
client's sprite sheets. Usage: python -I scripts/make-site-items.py [--force] [--out site/game]
"""
import json, os, sys
import xml.etree.ElementTree as ET

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = os.path.join(ROOT, 'server', 'db', 'data')
SHEETS = os.path.join(ROOT, 'client', 'Assets', 'StreamingAssets', 'Sheets')
CELL = 16
COLUMNS = 64
STATS = ['MaxHitPoints', 'MaxMagicPoints', 'Attack', 'Defense', 'Speed', 'HpRegen', 'MpRegen', 'Dexterity']  # characters.stats order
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
        self.cells = []      # 16 x 16 images, in atlas order
        self.index = {}      # (sheet, index) -> atlas cell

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
        sheet.save(path, optimize=True)


def text(element, tag):
    value = element.findtext(tag)
    return value.strip() if value else ''


def main():
    args = sys.argv[1:]
    force = '--force' in args
    out = os.path.join(ROOT, 'site', 'game')
    if '--out' in args:
        out = os.path.abspath(args[args.index('--out') + 1])
    items_json, sprites_png = os.path.join(out, 'items.json'), os.path.join(out, 'sprites.png')
    inputs = [os.path.join(DATA, f) for f in os.listdir(DATA) if f.endswith('.xml')] + [os.path.join(SHEETS, 'sheets.json'), os.path.abspath(__file__)]
    if not force and os.path.exists(items_json) and os.path.exists(sprites_png):
        newest = max(os.path.getmtime(p) for p in inputs)
        if min(os.path.getmtime(items_json), os.path.getmtime(sprites_png)) > newest:
            print(f'Site items are current ({items_json})')
            return
    sprites = Sprites()
    items, classes, pets, skins, abilities = {}, {}, {}, {}, {}
    for name in sorted(os.listdir(DATA)):
        if not name.endswith('.xml'):
            continue
        try:
            root = ET.parse(os.path.join(DATA, name)).getroot()
        except ET.ParseError as error:
            print(f'WARN  {name}: {error}')
            continue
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
    sprites.atlas(sprites_png)
    with open(items_json, 'w', encoding='utf-8', newline='\n') as f:
        json.dump({'cell': CELL, 'columns': COLUMNS, 'items': items, 'classes': classes, 'pets': pets, 'skins': skins,
                   'abilities': abilities}, f, ensure_ascii=False, separators=(',', ':'))
    missing = sum(1 for i in items.values() if i['x'] is None)
    print(f'Site items: {len(items)} items ({missing} without a picture), {len(classes)} classes, {len(pets)} pets, {len(skins)} pet skins, '
          f'{len(sprites.cells)} sprites -> {sprites_png} ({os.path.getsize(sprites_png) // 1024} KB), items.json {os.path.getsize(items_json) // 1024} KB')


if __name__ == '__main__':
    main()
