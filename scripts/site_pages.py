import collections, json, os, re, zlib, base64

from PIL import Image

import site_maps
from site_maps import number

PIECE = 512
PLAN = 116
ICONS = ['icon_nexus', 'icon_combat', 'clock_icon', 'icon_exalted', 'icon_note', 'icon_stats', 'icon_social', 'icon_teleport',
         'icon_menu', 'icon_decline', 'icon_arrow', 'icon_search', 'fame_icon', 'gold_icon', 'icon_info']
SLOTS = {1: 'Sword', 2: 'Dagger', 3: 'Bow', 4: 'Tome', 5: 'Shield', 6: 'Leather armor', 7: 'Heavy armor', 8: 'Wand', 9: 'Ring', 11: 'Spell',
         12: 'Seal', 13: 'Cloak', 14: 'Robe', 15: 'Quiver', 16: 'Helm', 17: 'Staff', 18: 'Poison', 19: 'Skull', 20: 'Trap', 21: 'Orb',
         22: 'Prism', 23: 'Scepter', 24: 'Katana', 25: 'Star', 27: 'Wakizashi', 28: 'Lute', 29: 'Mace', 30: 'Sheath', 31: 'Sigil'}

DUNGEONS = {
    'Abyss of Demons': (['Archdemon Malphas'], None),
    'Advanced Kogbold Steamworks': (['KSW Kogbold Flying Machine', 'KSW Factory Control Core'], 'kogbold-a1'),
    'Ancient Ruins': (['Ruins Boss Golem'], None),
    'Beachzone': (['Masked Party God'], 'beachzone'),
    "Belladonna's Garden": (['vlntns Botany Bella'], 'belladonna'),
    'Candyland Hunting Grounds': (['Gigacorn', 'MegaRototo', 'Desire Troll', 'Spoiled Creampuff', 'Swoll Fairy'], None),
    'Cave of A Thousand Treasures': (['Golden Oryx Effigy'], None),
    'Cnidarian Reef': (['CR Royal Cnidarian'], 'cnidarianreef'),
    'Court of Oryx': (['Craig, Intern of the Mad God'], 'courtoforyx'),
    'Crystal Cavern': (['mc'], None),
    'Cultist Hideout': (['LH Malus 2'], None),
    'Cursed Library': (['Library Avalon the Archivist'], None),
    "Davy Jones' Locker": (['Davy Jones'], None),
    'Deadwater Docks': (['DWD Jon Bilgewater the Pirate King'], None),
    'Forbidden Jungle': (['Mixcoatl the Masked God'], None),
    'Forest Maze': (['Mama Megamoth'], None),
    'Fungal Cavern': (['GC Boss'], None),
    'Haunted Cemetery': (['Haunted Cemetery Boss Troll', 'Haunted Cemetery Boss Bride', 'Haunted Cemetery Boss Caretaker',
                          'Haunted Cemetery Boss Pumpkin', 'Haunted Cemetery Boss Skuld'], 'hauntedcemetery'),
    'Heroic Undead Lair': (['HUDL Septavius the Ghost God'], None),
    'Hidden Interregnum': (['MOTMG Wanderer Boss Hard'], 'interregnum'),
    'High Tech Terror': (['F.E.R.A.L.'], 'hightechterror'),
    'Ice Citadel': (['ic Esben the Neurotic'], 'icecitadel'),
    'Ice Tomb': (['Ice Tomb Attacker', 'Ice Tomb Defender', 'Ice Tomb Support'], 'icetomb'),
    'Infernal Abyss of Demons': (['Infernal Archdemon Malphas'], None),
    'Kogbold Steamworks': (['KSW Kogbold Flying Machine', 'KSW Factory Control Core'], 'kogbold'),
    'Lair of Draconis': (['LOD Pyyr the Crimson Dragon', 'LOD Nikao the Azure Dragon', 'LOD Limoz the Viridian Dragon',
                          'LOD Feargus the Obsidian Dragon', 'LOD Ivory Wyvern'], 'lairofdraconis'),
    'Lair of Shaitan': (['md2 Head of Shaitan'], 'shaitan'),
    'Legacy Heroic Abyss of Demons': (['Heroic Archdemon Malphas'], 'legacyheroicabyss'),
    'Legacy Heroic Undead Lair': (['Heroic Septavius the Ghost God'], 'legacyheroicudl'),
    'Legacy Ocean Trench': (['Thessal the Mermaid Goddess'], 'legacyoceantrench'),
    'Legacy Shatters': (['shtrs Legacy Bridge Sentinel', 'shtrs Legacy The Forgotten King'], 'legacyshatters'),
    'Lost Halls': (['LH Marble Colossus'], None),
    'Mad Lab': (['Dr Terrible'], None),
    'Magic Woods': (['MW Fountain Spirit'], None),
    'Manor of the Immortals': (['Lord Ruthven'], None),
    'Moonlight Village': (['MV Dancer Miko', 'MV Drummer Kaguya', 'MV Sage Genji'], 'moonlightvillage'),
    'Mountain Temple': (['Daichi the Fallen'], None),
    'Ocean Trench': (['OT Thessal the Mermaid Goddess'], None),
    "Oryx's Castle": (['Oryx Stone Guardian Left', 'Oryx Stone Guardian Right'], 'OryxCastle'),
    "Oryx's Chamber": (['Oryx the Mad God 1'], 'oryxchamber'),
    "Oryx's Sanctuary": (['O3B Boss', 'O3C Boss', 'Treasurer Gemsbok', 'Archbishop Leucoryx', 'Oryx the Mad God 3'], 'sanctuary'),
    'Parasite Chambers': (['pD Boss'], None),
    'Pirate Cave': (['Dreadstump the Pirate King'], None),
    "Puppet Master's Encore": (['Puppet Master v2'], 'puppetencore'),
    "Puppet Master's Theatre": (['The Puppet Master'], None),
    'Santa Workshop': (['SW Gift Boss'], 'santaworkshop'),
    'Secluded Thicket': (['Tezcacoatl the Great Basilisk', 'El Dorado', 'Xolotl the Lightning God'], 'secludedthicket'),
    'Snake Pit': (['Stheno the Snake Queen'], None),
    'Spectral Penitentiary': (['SpecPen Groundskeeper Gretch', 'SpecPen Griefkeeper Zole', 'SpecPen Doctor Lobotomik', 'SpecPen Overseer Oculon',
                               'SpecPen Soulwarden Murcian'], 'spectralpenitentiary'),
    'Spider Den': (['Arachna the Spider Queen'], None),
    'Sprite World': (['Limon the Sprite God'], None),
    'Sulfurous Wetlands': (['SulfW Boss'], None),
    'The Crawling Depths': (['Son of Arachna'], None),
    'The Hive': (['TH Queen Bee'], None),
    'The Inner Workings': ([], 'innerworkings'),
    'The Machine': (['Null'], 'themachine'),
    'The Nest': (['EH King Bee'], None),
    'The Shatters': (['shtrs Bridge Sentinel', 'shtrs Twilight Archmage', 'shtrs The Forgotten King'], 'Shatters'),
    'The Tavern': (['Tavern Barkeep Boss'], 'thetavern'),
    'The Third Dimension': (['3D Boss Head', '3D Tesseract Goddess'], None),
    'The Void': (['LH Void Entity'], 'thevoid'),
    'Tomb of the Ancients': (['Tomb Defender', 'Tomb Support', 'Tomb Attacker'], None),
    'Toxic Sewers': (['DS Gulpord the Slime God'], None),
    'Undead Lair': (['Septavius the Ghost God'], None),
    'Wine Cellar': (['Oryx the Mad God 2'], 'oryxchamber'),
    'Woodland Labyrinth': (['Epic Larva', 'Epic Mama Megamoth', 'Murderous Megamoth'], None),
}


class Atlas:

    def __init__(self, width=512):
        self.width, self.placed, self.keys = width, [], {}

    def add(self, key, image):
        if image is None:
            return None
        if key not in self.keys:
            box = image.getbbox()
            image = image.crop(box) if box else image
            self.keys[key] = len(self.placed)
            self.placed.append([image, None])
        return self.keys[key]

    def pack(self):
        x = y = shelf = 0
        for slot in sorted(self.placed, key=lambda s: (-s[0].height, -s[0].width)):
            w, h = slot[0].size
            if x + w > self.width:
                x, y, shelf = 0, y + shelf + 1, 0
            slot[1] = [x, y, w, h]
            x, shelf = x + w + 1, max(shelf, h)
        self.height = y + shelf
        sheet = Image.new('RGBA', (self.width, max(1, self.height)))
        for image, box in self.placed:
            sheet.paste(image, box[:2])
        return sheet

    def rect(self, index):
        return None if index is None else self.placed[index][1]


def save(image, path):
    image.save(path, lossless=True, quality=50, method=3)
    return os.path.getsize(path)


def dump(value, path):
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        json.dump(value, f, ensure_ascii=False, separators=(',', ':'))


def key_text(description):
    text = re.split(r'\\n|\n', (description or '').strip())[0].strip()
    parts = [p.strip() for p in re.split(r'(?<=[.!?])\s+', text) if p.strip()]
    rest = [p for p in parts[1:] if not re.search(r'testing purposes|10 or more stars|Sprite Credits', p)]
    if rest:
        return ' '.join(rest)
    half = re.match(r'^(?:A|An) .*?\b(?:to|opening|reveals)\b.*?,\s+(.+)$', parts[0]) if parts else None
    return half.group(1)[:1].upper() + half.group(1)[1:] if half else ''


class Pages:
    def __init__(self, root, roots, sprites, out):
        self.root, self.roots, self.sprites, self.out = root, roots, sprites, out
        self.world = site_maps.World(roots, sprites)
        self.objects = {}
        for r in roots:
            for o in r.iter('Object'):
                self.objects[o.get('id')] = o
        self.notes = []

    def warn(self, text):
        print('WARN  site: ' + text)

    def note(self, name, size):
        self.notes.append(f'{name} {size // 1024} KB')

    def path(self, name):
        return os.path.join(self.out, name)

    def worlds(self, name):
        return os.path.join(self.root, 'server', 'wServer', 'realm', 'worlds', name)

    def shown(self, o):
        return (o.findtext('DisplayId') or '').strip() or o.get('id')

    def look(self, o):
        for key in self.world.objects[o.get('id')]['pictures']:
            image = self.world.picture(key)
            if image is not None and image.getbbox():
                return image
        return None


    def nexus(self):
        info = {'piece': PIECE, 'tile': site_maps.TILE, 'snow': {'from': [12, 1], 'to': [1, 30]}}
        for name, file in (('winter', 'winternexus.jm'), ('plain', 'exaltnexus.jm')):
            jm = site_maps.Map(self.worlds(file))
            left, top, right, bottom = box = jm.used()
            picture, missing = site_maps.draw(self.world, jm, box)
            total, prefix = 0, 'nexus-winter' if name == 'winter' else 'nexus'
            for y in range(0, picture.height, PIECE):
                for x in range(0, picture.width, PIECE):
                    total += save(picture.crop((x, y, min(x + PIECE, picture.width), min(y + PIECE, picture.height))), self.path(f'{prefix}-{y // PIECE}-{x // PIECE}.webp'))
            total += save(site_maps.minimap(self.world, jm, box), self.path(f'{prefix}-map.webp'))
            spawn = jm.region('Spawn') or ((left + right) // 2, (top + bottom) // 2)
            info[name] = {'pictures': prefix, 'width': right - left, 'height': bottom - top, 'spawn': [spawn[0] - left, spawn[1] - top]}
            portals = jm.region('Realm Portals')
            if portals:
                info[name]['portals'] = [portals[0] - left, portals[1] - top]
            self.note(prefix, total)
            self.preview('preview-winter.jpg' if name == 'winter' else 'preview.jpg', picture, info[name]['spawn'])
        dump(info, self.path('nexus.json'))

    def preview(self, name, picture, spawn):
        w, h = 600, 315
        x = max(0, min(picture.width - w, round((spawn[0] + .5) * site_maps.TILE - w * .68)))
        y = max(0, min(picture.height - h, round((spawn[1] - 4.5) * site_maps.TILE - h / 2)))
        sheet = picture.crop((x, y, x + w, y + h)).resize((w * 2, h * 2), Image.NEAREST).convert('RGBA')
        logo = Image.open(os.path.join(self.root, 'site', 'logo.png')).convert('RGBA')
        logo = logo.resize((500, round(500 * logo.height / logo.width)), Image.LANCZOS)
        sheet.alpha_composite(logo, (36, (sheet.height - logo.height) // 2))
        sheet.convert('RGB').save(self.path(name), quality=80, subsampling=0, optimize=True)
        self.note(name, os.path.getsize(self.path(name)))


    def realm(self):
        maps = os.path.join(self.root, 'server', 'maps')
        jm = site_maps.Map(os.path.join(maps, 'realm.jm'))
        full = site_maps.minimap(self.world, jm, (0, 0, jm.width, jm.height)).convert('RGB')
        half = full.resize((jm.width // 2, jm.height // 2), Image.NEAREST)
        with open(os.path.join(maps, 'realm.biomes.json'), encoding='utf-8-sig') as f:
            data = json.load(f)
        raw = zlib.decompress(base64.b64decode(data['biome']))
        step = 8
        w, h = data['width'] // step, data['height'] // step
        grid = [[raw[(y * step + step // 2) * data['width'] + x * step + step // 2] for x in range(w)] for y in range(h)]
        far = [[0] * w for _ in range(h)]
        edge = collections.deque()
        for y in range(h):
            for x in range(w):
                if x in (0, w - 1) or y in (0, h - 1) or any(grid[y + b][x + a] != grid[y][x] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    edge.append((x, y)); far[y][x] = 1
        while edge:
            x, y = edge.popleft()
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= x + a < w and 0 <= y + b < h and not far[y + b][x + a]:
                    far[y + b][x + a] = far[y][x] + 1
                    edge.append((x + a, y + b))
        atlas, biomes, taken, spots = Atlas(), [], [], [[] for _ in data['biomes']]
        for y in range(h):
            for x in range(w):
                spots[grid[y][x]].append((far[y][x], x, y))
        for index in sorted(range(len(spots)), key=lambda i: len(spots[i])):
            name, cells = data['biomes'][index], spots[index]
            roster = (data['rosters'].get(name) or {}).get('enemies') or []
            if not cells or not roster:
                continue
            cells.sort(reverse=True)
            room = lambda c: all(abs(c[1] - a) > w * .105 or abs(c[2] - b) > h * .034 for a, b in taken)
            _, x, y = next((c for c in cells if c[0] > 2 and room(c)), cells[0])
            taken.append((x, y))
            lives, names = [], set()
            for enemy in roster:
                o = self.objects.get(enemy[0])
                image = self.look(o) if o is not None and 'Spawner' not in enemy[0] else None
                shown = self.shown(o) if o is not None else ''
                if image is None or shown in names:
                    continue
                names.add(shown)
                lives.append([shown, atlas.add(enemy[0], image)])
                if len(lives) == 8:
                    break
            biomes.append({'name': name, 'x': round(100 * (x + .5) / w, 1), 'y': round(100 * (y + .5) / h, 1), 'tiles': len(cells), 'lives': lives})
        size = save(atlas.pack(), self.path('realm-enemies.webp'))
        for b in biomes:
            b['lives'] = [[n, atlas.rect(i)] for n, i in b['lives']]
        biomes.sort(key=lambda b: b['name'])
        self.note('realm', size + save(half, self.path('realm.webp')))
        dump({'tiles': jm.width, 'sheet': [atlas.width, atlas.height], 'biomes': biomes}, self.path('realm.json'))


    def dungeons(self):
        handler = open(os.path.join(self.root, 'server', 'wServer', 'networking', 'handlers', 'UsePortalPacketHandler.Dungeons.cs'), encoding='utf-8-sig').read()
        body = handler[handler.index('HashSet<ushort>'):]
        opens = {int(v, 16) for line in body[:body.index('};')].split('\n') for v in re.findall(r'0x[0-9a-fA-F]+', line.split('//')[0])}
        limits = open(os.path.join(self.root, 'server', 'wServer', 'realm', 'WorldLimits.cs'), encoding='utf-8-sig').read()
        difficulty = {n: int(v) / 1000 for n, v in re.findall(r'\{\s*"([^"]+)",\s*(\d+)\s*\}', limits[:limits.index('DifficultyThousandths(')])}
        made = {f[:-len('MapGenerator.cs')] for f in os.listdir(self.worlds('')) if f.endswith('MapGenerator.cs')}
        exalts = collections.defaultdict(list)
        for r in self.roots:
            if r.tag == 'Exaltations':
                for stat in r.iter('Stat'):
                    for d in stat.iter('Dungeon'):
                        if stat.get('name') not in exalts[d.get('name')]:
                            exalts[d.get('name')].append(stat.get('name'))
        keys = collections.defaultdict(list)
        for o in self.objects.values():
            for a in o.findall('Activate'):
                if (a.text or '').strip() == 'CreatePortal' and a.get('id'):
                    keys[a.get('id')].append(o)
        bxp = {e.get('id'): number(e.get('bxp'), 0) for r in self.roots for e in r.iter('Enemy') if e.get('bxp')}
        atlas, plans, found, told = Atlas(), Atlas(), [], set()
        for o in self.objects.values():
            world = (o.findtext('DungeonName') or '').strip()
            if number(o.get('type')) not in opens or not world or world in told or not keys.get(o.get('id')):
                continue
            told.add(world)
            if world not in DUNGEONS:
                self.warn(f'the dungeon {world} has no line in DUNGEONS (site_pages.py): its bosses and map are not shown')
            bosses, plan = DUNGEONS.get(world, ([], None))
            entry = {'name': 'Santa\'s Workshop' if world == 'Santa Workshop' else self.shown(o) if o.findtext('DisplayId') else world, 'portal': atlas.add(o.get('id'), self.look(o) or self.look(keys[o.get('id')][0])), 'bosses': []}
            rated = [k for k in keys[o.get('id')] if k.findtext('DungeonDifficulty')]
            level = difficulty.get(world) or difficulty.get(entry['name']) or (float(rated[0].findtext('DungeonDifficulty')) if rated else 0)
            if level:
                entry['difficulty'] = level
            texts = [t for t in (key_text(k.findtext('Description')) for k in keys[o.get('id')]) if t]
            if texts:
                entry['text'] = texts[0]
            for boss in bosses:
                b = self.objects.get(boss)
                image = self.look(b) if b is not None else None
                if image is None:
                    self.warn(f'{world}: the boss "{boss}" has no {"picture" if b is not None else "object"} in the data')
                    continue
                name = self.shown(b)
                if name not in [n for n, _ in entry['bosses']]:
                    entry['bosses'].append([name, atlas.add(boss, image)])
            paid = sum(number(self.objects[b].findtext('BXP')) or bxp.get(b, 0) for b in bosses if b in self.objects) // 1000
            if paid:
                entry['bxp'] = paid
            if exalts.get(world):
                entry['exalts'] = exalts[world]
            if re.sub(r"[^A-Za-z]", '', world.replace(' of ', ' ').replace(' the ', ' ')) in made or any(self.same(world, m) for m in made):
                entry['made'] = 1
            if plan:
                if os.path.exists(self.worlds(plan + '.jm')):
                    jm = site_maps.Map(self.worlds(plan + '.jm'))
                    image = site_maps.minimap(self.world, jm, jm.used())
                    image = image.crop(image.getbbox())
                    by = -(-max(image.size) // PLAN)
                    if by > 1:
                        image = image.resize((image.width // by, image.height // by), Image.BOX)
                    entry['plan'] = plans.add(plan, image)
                else:
                    self.warn(f'{world}: no map {plan}.jm')
            found.append(entry)
        for name in DUNGEONS:
            if name not in told:
                self.warn(f'DUNGEONS names {name}, which no key opens')
        size = save(atlas.pack(), self.path('dungeons.webp')) + save(plans.pack(), self.path('plans.webp'))
        for d in found:
            d['portal'] = atlas.rect(d['portal'])
            d['bosses'] = [[n, atlas.rect(i)] for n, i in d['bosses']]
            if 'plan' in d:
                d['plan'] = plans.rect(d['plan'])
        found.sort(key=lambda d: (d.get('difficulty', 99), d['name'].replace('The ', '')))
        dump({'sheet': [atlas.width, atlas.height], 'plans': [plans.width, plans.height], 'dungeons': found}, self.path('dungeons.json'))
        self.note(f'{len(found)} dungeons', size)

    @staticmethod
    def same(world, made):
        words = re.findall(r'[A-Z][a-z]*', made)
        plain = re.sub(r"[^a-z ]", '', world.lower())
        special = {'CaveTreasures': 'cave of a thousand treasures', 'Candyland': 'candyland hunting grounds', 'Manor': 'manor of the immortals', 'Abyss': 'abyss of demons'}
        if made in special:
            return plain == special[made]
        return [w.lower() for w in words] == [w for w in plain.split() if w not in ('of', 'the', 'demons', 'master')] or \
            [w.lower() for w in words] == [w for w in plain.split() if w != 'of'] or \
            ''.join(words).lower() == re.sub(r'[^a-z]', '', world.lower()).replace('master', '').replace('locker', '').replace('puppets', 'puppet')


    def classes(self):
        atlas, found = Atlas(256), []
        for o in self.objects.values():
            if (o.findtext('Class') or '').strip() != 'Player':
                continue
            slots = [number(v, 0) for v in (o.findtext('SlotTypes') or '').split(',')][:3]
            for slot in slots:
                if slot not in SLOTS:
                    self.warn(f'{self.shown(o)} uses slot type {slot}, which SLOTS (site_pages.py) does not name')
            found.append({'name': self.shown(o), 'type': number(o.get('type')), 'picture': atlas.add(o.get('id'), self.look(o)), 'gear': [SLOTS.get(s, '') for s in slots],
                          'text': (o.findtext('Description') or '').strip(), 'hp': number(o.find('MaxHitPoints').get('max')), 'mp': number(o.find('MaxMagicPoints').get('max'))})
        size = save(atlas.pack(), self.path('classes.webp'))
        for c in found:
            c['picture'] = atlas.rect(c['picture'])
        dump({'sheet': [atlas.width, atlas.height], 'classes': found}, self.path('classes.json'))
        self.note(f'{len(found)} classes', size)


    def season(self):
        atlas, seasons = Atlas(256), []
        for r in self.roots:
            if r.tag != 'Seasons':
                continue
            for s in r.findall('Season'):
                season = {'name': s.get('name'), 'start': s.get('start'), 'end': s.get('end'), 'passes': []}
                for p in s.findall('Pass'):
                    line = {'id': p.get('id'), 'name': p.get('name'), 'end': p.get('end') or s.get('end'), 'total': number(p.get('total')), 'steps': []}
                    for m in p.findall('Milestone'):
                        rewards = []
                        for w in m.findall('Reward'):
                            if w.get('gold'):
                                rewards.append(['Gold', number(w.get('gold')), None])
                                continue
                            o = self.objects.get(w.get('item'))
                            if o is None:
                                self.warn(f'the season pass gives "{w.get("item")}", which is no item')
                                continue
                            rewards.append([re.sub(r' x1$', '', self.shown(o)), number(w.get('amount'), 1), atlas.add(o.get('id'), self.look(o))])
                        line['steps'].append([number(m.get('n')), number(m.get('bxp')), rewards])
                    season['passes'].append(line)
                seasons.append(season)
        missions = []
        for r in self.roots:
            if r.tag != 'Missions':
                continue
            for s in r.findall('Season'):
                for m in s.findall('Mission'):
                    prizes = [(self.objects.get(w.get('item')), number(w.get('amount'), 1)) for w in m.findall('Reward')]
                    missions.append({'tree': s.get('tree'), 'active': s.get('active'), 'name': re.sub(r'\s*\(Repeatable\)', '', m.get('name')), 'text': m.get('desc'),
                                     'every': number(m.get('interval'), 0), 'bxp': number(m.get('bxp'), 0), 'rewards': [[self.shown(o), n, atlas.add(o.get('id'), self.look(o))] for o, n in prizes if o is not None]})
        gold = atlas.add('gold', Image.open(os.path.join(self.root, 'client', 'Assets', 'StreamingAssets', 'UI', 'gold_icon.png')).convert('RGBA').resize((8, 8), Image.NEAREST))
        size = save(atlas.pack(), self.path('season.webp'))
        for s in seasons:
            for p in s['passes']:
                for step in p['steps']:
                    step[2] = [[n, a, atlas.rect(gold if n == 'Gold' and i is None else i)] for n, a, i in step[2]]
        for m in missions:
            m['rewards'] = [[n, a, atlas.rect(i)] for n, a, i in m['rewards']]
        dump({'sheet': [atlas.width, atlas.height], 'seasons': seasons, 'missions': missions}, self.path('season.json'))
        self.note('season', size)


    def gear(self):
        atlas, found = Atlas(1024), {}
        for o in self.objects.values():
            slot = number(o.findtext('SlotType'), 0)
            if o.find('Item') is None or (o.findtext('Class') or '').strip() != 'Equipment' or slot in (0, 10) or o.find('Consumable') is not None:
                continue
            tier = number(o.findtext('Tier'))
            found[number(o.get('type'))] = [self.shown(o), 'UT' if tier is None else f'T{tier}', atlas.add(o.get('id'), self.look(o))]
        size = save(atlas.pack(), self.path('gear.webp'))
        dump({'sheet': [atlas.width, atlas.height], 'gear': {t: [n, tier, atlas.rect(i)] for t, (n, tier, i) in found.items()}}, self.path('gear.json'))
        self.note(f'{len(found)} worn items', size)

    def icons(self):
        folder = os.path.join(self.root, 'client', 'Assets', 'StreamingAssets', 'UI')
        sheet = Image.new('RGBA', (12 * len(ICONS), 12))
        for i, name in enumerate(ICONS):
            image = self.pixels(Image.open(os.path.join(folder, name + '.png')).convert('RGBA'))
            sheet.paste(image, (i * 12 + (12 - image.width) // 2, (12 - image.height) // 2))
        self.note('icons', save(sheet, self.path('ui.webp')))

    @staticmethod
    def pixels(image):
        left, top, right, bottom = image.getchannel('A').point(lambda a: 255 if a > 200 else 0).getbbox()
        w, h = round((right - left) / 4), round((bottom - top) / 4)
        out = Image.new('RGBA', (w, h))
        for y in range(h):
            for x in range(w):
                out.putpixel((x, y), image.getpixel((min(right - 1, left + int((x + .5) * (right - left) / w)), min(bottom - 1, top + int((y + .5) * (bottom - top) / h)))))
        return out


def write(root, roots, sprites, out):
    pages = Pages(root, roots, sprites, out)
    for part in (pages.nexus, pages.realm, pages.dungeons, pages.classes, pages.season, pages.gear, pages.icons):
        part()
    print('Site pages: ' + ', '.join(pages.notes))


def inputs(root):
    worlds = os.path.join(root, 'server', 'wServer', 'realm', 'worlds')
    here = os.path.dirname(os.path.abspath(__file__))
    return [os.path.join(worlds, f) for f in os.listdir(worlds) if f.endswith('.jm')] + \
        [os.path.join(root, 'server', 'maps', f) for f in ('realm.jm', 'realm.biomes.json')] + \
        [os.path.join(root, 'server', 'wServer', 'realm', 'WorldLimits.cs'), os.path.join(root, 'server', 'wServer', 'networking', 'handlers', 'UsePortalPacketHandler.Dungeons.cs')] + \
        [os.path.join(here, 'site_pages.py'), os.path.join(here, 'site_maps.py'), os.path.join(root, 'site', 'logo.png')]


OUTPUTS = ['nexus.json', 'preview.jpg', 'preview-winter.jpg', 'realm.json', 'dungeons.json', 'classes.json', 'season.json', 'gear.json', 'ui.webp']
# Last modified by raymond at 11:20 PM EST January 1st, 2027
