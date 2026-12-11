"""get-exalt-assets.py: fills a clone of the shared Exalted Sanctum repository with the Exalt assets it does not ship.

    python get-exalt-assets.py [--exalt "<path to RotMG Exalt_Data>"] [--check] [--only pictures,audio,data] [--verbose]

Reads your installed Realm of the Mad God Exalt client (the launcher puts it under %LOCALAPPDATA%\\RealmOfTheMadGod\\Production)
and writes, into this clone: the sprite sheets, UI pictures, GUI atlas, Arcane Styles, 3D models and font under
client\\Assets\\StreamingAssets and client\\Assets\\Resources; the sound effects and music; and the server's exalt_*.xml game
data, rebuilt from the client's own XML with this project's edits laid over it (exalt-templates\\data). It then copies the
data to the client's StreamingAssets\\Data as scripts\\sync-data.ps1 would. Run it once after cloning and again after an
Exalt update. --check writes nothing and reports what differs from the files already here.

Needs Python 3.10 or newer, FFmpeg on the PATH (for the music), and these packages, which it installs into .exalt-venv
beside itself on the first run: UnityPy, Pillow, fmod-toolkit."""
# --- section: common
"""Shared plumbing of get-exalt-assets.py, the one script a clone of the shared repository runs to take Exalt's assets
from the player's own Exalt installation and put them where the client and the server read them.

Development layout (this repository): scripts/clean-source/exalt_*.py, one module per area, which may only
`from exalt_common import *`. clean-source.ps1 concatenates the modules in section order into a single file,
get-exalt-assets.py, at the root of the shared copy, and strips those import lines; so every name must be unique across
the modules, and nothing may rely on module identity.

Two modes share one code path: `write` puts the files into the clone, `check` compares what would be written with the
files already there (how the cleaner proves the copy reproduces this repository before it removes the originals)."""
import argparse, hashlib, io, json, os, re, struct, subprocess, sys, time

EXALT_DEFAULT = os.path.expandvars(r'%LOCALAPPDATA%\RealmOfTheMadGod\Production\RotMG Exalt_Data')
TEMPLATES = 'exalt-templates'            # at the repository root: assets.json and data/*.tpl
STREAMING = os.path.join('client', 'Assets', 'StreamingAssets')
DATA_DIR = os.path.join('server', 'db', 'data')


def find_repo(start=None):
    """The clone root: the nearest folder upward holding both client/ and server/ (the script sits at that root in the
    shared copy and under scripts/clean-source here)."""
    d = os.path.abspath(start or os.path.dirname(os.path.abspath(__file__)))
    while True:
        if os.path.isdir(os.path.join(d, 'client')) and os.path.isdir(os.path.join(d, 'server')):
            return d
        parent = os.path.dirname(d)
        if parent == d:
            die('cannot find the repository root (a folder holding client/ and server/) above ' + d)
        d = parent


def find_exalt(path=None):
    """The Exalt client's *_Data folder, from --exalt, EXALT_DATA, or the launcher's default install location."""
    cands = [path, os.environ.get('EXALT_DATA'), EXALT_DEFAULT]
    for c in cands:
        if not c:
            continue
        c = os.path.abspath(os.path.expandvars(c))
        if os.path.isfile(c):                       # resources.assets itself was given
            c = os.path.dirname(c)
        if os.path.isdir(c) and os.path.isfile(os.path.join(c, 'resources.assets')):
            return c
        if os.path.isdir(os.path.join(c, 'RotMG Exalt_Data')):
            return os.path.join(c, 'RotMG Exalt_Data')
    die('no Exalt client found: install Realm of the Mad God Exalt, or pass --exalt "<path>\\RotMG Exalt_Data"')


def exalt_build(data_dir):
    """What identifies the installed client: PlayerSettings.bundleVersion, which Deca sets to the build's commit hash (62f17777a
    for the client of 3 December 2026); failing that, the size and date of resources.assets."""
    try:
        import UnityPy
        env = UnityPy.load(os.path.join(data_dir, 'globalgamemanagers'))
        for o in env.objects:
            if o.type.name == 'PlayerSettings':
                # the type tree of this Unity version reads 4 bytes short, so the size check is off; the strings come out right
                v = o.read_typetree(check_read=False).get('bundleVersion')
                if v:
                    return str(v)
    except Exception:
        pass
    try:
        st = os.stat(os.path.join(data_dir, 'resources.assets'))
        return 'resources.assets %d bytes of %s' % (st.st_size, time.strftime('%Y-%m-%d', time.localtime(st.st_mtime)))
    except OSError:
        return 'unknown'


_ENV = {}


def unity_env(data_dir, *names):
    """A UnityPy environment over the named files of the Exalt data folder (default: resources.assets), cached."""
    import UnityPy
    names = names or ('resources.assets',)
    key = (data_dir, names)
    if key not in _ENV:
        paths = [os.path.join(data_dir, n) for n in names]
        missing = [p for p in paths if not os.path.exists(p)]
        if missing:
            die('the Exalt client is missing ' + ', '.join(missing))
        _ENV[key] = UnityPy.load(*paths)
    return _ENV[key]


def unity_objects(env, type_name):
    for o in env.objects:
        if o.type.name == type_name:
            yield o


def text_asset_bytes(obj):
    """A TextAsset's content as bytes, whatever UnityPy gives back."""
    s = obj.read().m_Script
    return s.encode('utf-8', 'surrogateescape') if isinstance(s, str) else bytes(s)


def png_bytes(img):
    """A PNG from a PIL image, saved the way the pull tools did so a re-extraction reproduces the repository's bytes."""
    b = io.BytesIO()
    img.save(b, format='PNG')
    return b.getvalue()


def read_json(path, default=None):
    if default is not None and not os.path.exists(path):
        return default
    with open(path, encoding='utf-8') as f:
        return json.load(f)


def write_json(path, value):
    os.makedirs(os.path.dirname(path) or '.', exist_ok=True)
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        json.dump(value, f, indent=1, ensure_ascii=False)
        f.write('\n')


def sha1(data):
    return hashlib.sha1(data).hexdigest()


def meta_targets(root, folder, exts=None):
    """The files the clone expects under folder: every Unity .meta there without its file beside it. The shared copy keeps
    the .meta files (ours, and the GUIDs the project references), so they are the list of what to produce."""
    out = []
    base = os.path.join(root, folder)
    for dirpath, dirs, files in os.walk(base):
        dirs.sort()
        for f in sorted(files):
            if not f.endswith('.meta'):
                continue
            target = f[:-5]
            if exts and not target.lower().endswith(tuple(exts)):
                continue
            full = os.path.join(dirpath, target)
            if os.path.isdir(full):
                continue
            out.append(os.path.relpath(full, root))
    return out


class Out:
    """Where the produced files go. write: into the clone (only when the bytes differ). check: compared with the files
    already there, nothing written. Every call is recorded for the summary."""

    def __init__(self, root, mode='write', verbose=False):
        self.root, self.mode, self.verbose = root, mode, verbose
        self.same, self.changed, self.missing, self.new = [], [], [], []
        self.skipped = []

    def put(self, rel, data, compare=None):
        """data: bytes. compare: optional callable(existing_bytes, data) -> bool for files that cannot match byte for byte
        (re-encoded audio); default is byte equality."""
        full = os.path.join(self.root, rel)
        existing = None
        if os.path.exists(full):
            with open(full, 'rb') as f:
                existing = f.read()
        equal = existing is not None and (compare(existing, data) if compare else existing == data)
        if equal:
            self.same.append(rel)
            return 'same'
        if self.mode == 'check':
            (self.changed if existing is not None else self.missing).append(rel)
            if self.verbose:
                print(('  differs  ' if existing is not None else '  missing  ') + rel)
            return 'differs' if existing is not None else 'missing'
        os.makedirs(os.path.dirname(full), exist_ok=True)
        with open(full, 'wb') as f:
            f.write(data)
        (self.changed if existing is not None else self.new).append(rel)
        return 'written'

    def skip(self, rel, why):
        self.skipped.append((rel, why))
        if self.verbose:
            print('  skipped  %s: %s' % (rel, why))

    def summary(self, label):
        if self.mode == 'check':
            print('%s: %d match, %d differ, %d missing, %d skipped' % (label, len(self.same), len(self.changed), len(self.missing), len(self.skipped)))
        else:
            print('%s: %d written, %d replaced, %d already there, %d skipped' % (label, len(self.new), len(self.changed), len(self.same), len(self.skipped)))
        for rel, why in self.skipped[:20]:
            print('  skipped %s: %s' % (rel, why))
        if len(self.skipped) > 20:
            print('  ... and %d more' % (len(self.skipped) - 20))

    def ok(self):
        return not self.changed and not self.missing if self.mode == 'check' else True


def log(msg):
    print(time.strftime('%H:%M:%S ') + msg, flush=True)


def warn(msg):
    print('WARNING: ' + msg, file=sys.stderr, flush=True)


def die(msg, code=2):
    print('ERROR: ' + msg, file=sys.stderr, flush=True)
    sys.exit(code)


MAIN_PACKAGES = ['UnityPy==1.25.4', 'Pillow>=10', 'fmod-toolkit']


def main_bootstrap(venv=None):
    """Runs inside a private virtual environment with the packages installed, re-launching the invoked script there if needed.
    Standard library only: in the assembled script it runs before any section that imports a package."""
    try:
        import UnityPy, PIL  # noqa: F401
        import fmod_toolkit  # noqa: F401
        return
    except ImportError:
        pass
    if sys.version_info < (3, 10):
        die('Python 3.10 or newer is needed (this is %d.%d)' % sys.version_info[:2])
    script = os.path.abspath(sys.argv[0])
    venv = venv or os.path.join(os.path.dirname(script), '.exalt-venv')
    py = os.path.join(venv, 'Scripts', 'python.exe') if os.name == 'nt' else os.path.join(venv, 'bin', 'python')
    if os.environ.get('EXALT_ASSETS_VENV') == venv:
        die('the packages did not install into ' + venv + '; delete that folder and run again')
    if not os.path.exists(py):
        log('making a private Python environment in ' + venv)
        subprocess.check_call([sys.executable, '-m', 'venv', venv])
    log('installing ' + ', '.join(MAIN_PACKAGES))
    subprocess.check_call([py, '-m', 'pip', 'install', '--quiet', '--disable-pip-version-check'] + MAIN_PACKAGES)
    env = dict(os.environ, EXALT_ASSETS_VENV=venv)
    sys.exit(subprocess.call([py, script] + sys.argv[1:], env=env))

if __name__ == '__main__':
    main_bootstrap()


# --- section: pictures
"""The pictures taken from the Exalt client: the pulled sprite sheets (StreamingAssets/Sheets), the UI sprites (UI, UI/Menus,
UI/InfoPopupImages), the GUI atlas, the Arcane Styles effect textures, the 3D models and the ChronoType font.

pictures_make reads this repository, works out for every Exalt-derived file how it is produced from the client, proves it by
producing it, and returns the recipes; pictures_run follows those recipes in a clone. Both go through pic_produce, so what the
cleaner checked is exactly what the clone gets.

A recipe's "match" says how close the client's output comes to the file in the repository:
  bytes      identical
  text       identical but for line endings (the .obj files and the atlas index, which git checks out with CRLF)
  pixels     the same size and the same visible pixels: only the colour of fully transparent pixels differs (Exalt repacked
             its atlases since the pull and a PNG keeps that invisible colour), or another PNG encoder wrote the file
  cells      every cell the repository's sheet draws is drawn the same, and the client has new sprites in cells that were empty,
             or more rows (Exalt added art since the pull)
  geometry   the same triangles with the same texture coordinates (an old-client .obj that Exalt's prefab reproduces)
  sprites    the GUI atlas: Exalt repacked the page, but every sprite the index names has the same pixels
"""
import math

from PIL import Image, ImageChops

PIC_SHEETS = STREAMING.replace(os.sep, '/') + '/Sheets'
PIC_UI = STREAMING.replace(os.sep, '/') + '/UI'
PIC_GUI = STREAMING.replace(os.sep, '/') + '/Gui'
PIC_ARCANE = STREAMING.replace(os.sep, '/') + '/ArcaneStyles'
PIC_MODELS = STREAMING.replace(os.sep, '/') + '/Models'
PIC_FONT = 'client/Assets/Resources/ChronoType.ttf'
PIC_UI_FOLDERS = (PIC_UI, PIC_UI + '/Menus', PIC_UI + '/InfoPopupImages')
# the files the UI sprites were pulled from, in the order pull_ui.py searched them
PIC_UI_FILES = ['globalgamemanagers.assets', 'resources.assets'] + ['sharedassets%d.assets' % i for i in range(6)] + ['level%d' % i for i in range(6)]
# a UI file whose name is not its sprite's
PIC_UI_ALIASES = {'mouse_input': 'MouseInput_0'}
# our own title screen art; the client has sprites of these names too, so they must be named
PIC_UI_OURS = {'Splash', 'Logo', 'TitleBackground', 'TitleMiddleground', 'TitleForeground'}
# sheets made by hand from one Exalt texture (not by pull_sprites)
PIC_SHEET_TEXTURES = {'shiny_item_icon.png': 'shiny_item_icon', 'snowflakesEmbed_.png': 'snowflakes'}
# recoloured by tools/nexuslook from the pulled sheets and our data: not a straight pull, so they stay in the repository
PIC_SHEET_KEEP = {'sanctumNexusEmbed_.png': 'our own recolouring of Exalt pictures (tools/nexuslook/nexuslook.py build)',
                  'sanctumWinterEmbed_.png': 'our own recolouring of Exalt pictures (tools/nexuslook/winternexus.py build)'}
PIC_ATLASES = {1: 'groundTiles', 2: 'characters', 4: 'mapObjects'}
PIC_MASK_ATLAS = 'characters_masks'
PIC_PER_ROW = 16
PIC_DIRECTIONS = (0, 3, 2)      # side, front, back: the rows of a character block, as pull_sprites laid them out
PIC_MAX_CHAR_HEIGHT = 4096
PIC_ARCANE_TABLES = ('AnimatedFlipbooks', 'ScrollerEffectSprites')


# ---- the sprite index (spritesheetf, a FlatBuffer) and the atlases

class PicFlat:
    """Just enough of a FlatBuffers reader for spritesheetf."""

    def __init__(self, data):
        self.b = data

    def u32(self, p): return struct.unpack_from('<I', self.b, p)[0]
    def i32(self, p): return struct.unpack_from('<i', self.b, p)[0]
    def u16(self, p): return struct.unpack_from('<H', self.b, p)[0]

    def fields(self, table):
        vt = table - self.i32(table)
        return [self.u16(vt + 4 + 2 * i) for i in range((self.u16(vt) - 4) // 2)]

    def table(self, p):
        return p + self.u32(p)

    def vector(self, p):
        v = p + self.u32(p)
        return [self.table(v + 4 + 4 * i) for i in range(self.u32(v))]

    def string(self, p):
        s = p + self.u32(p)
        return self.b[s + 4:s + 4 + self.u32(s)].decode()


def pic_read_sprite(f, t):
    """Fields: 0 rect, 1 mask rect, 3 index, 7 atlas id. Exalt stores a rect as x, y, height, width."""
    fs = f.fields(t)
    get = lambda i: t + fs[i] if i < len(fs) and fs[i] else None
    rect = lambda p: (lambda x, y, h, w: [int(x), int(y), int(w), int(h)])(*struct.unpack_from('<4f', f.b, p))
    sprite = {'atlas': f.i32(get(7)) if get(7) else 0, 'rect': rect(get(0))}
    if get(1):
        mask = rect(get(1))
        if mask[3] > 0:
            sprite['mask'] = mask
    return (f.i32(get(3)) if get(3) else 0), sprite


def pic_read_spritesheet(data):
    """({sheet: {index: sprite}}, {sheet: {index: [frame]}}); the first of a repeated index wins, as extract_client.py had it."""
    f = PicFlat(data)
    root = f.table(0)
    groups, anims = f.fields(root)[:2]
    sprites, animated = {}, {}
    for g in f.vector(root + groups):
        fs = f.fields(g)
        sheet = sprites.setdefault(f.string(g + fs[0]), {})
        for e in f.vector(g + fs[2]):
            index, sprite = pic_read_sprite(f, e)
            sheet.setdefault(index, sprite)
    for a in f.vector(root + anims):
        fs = f.fields(a)
        get = lambda i: f.i32(a + fs[i]) if i < len(fs) and fs[i] else 0
        sprite = pic_read_sprite(f, f.table(a + fs[5]))[1]
        animated.setdefault(f.string(a + fs[0]), {}).setdefault(get(1), []).append({'dir': get(3), 'action': get(4), **sprite})
    return sprites, animated


class PicClient:
    """What the recipes read from the client, each loaded on first use and kept: the atlases alone take seconds."""

    def __init__(self, exalt_dir):
        self.exalt_dir = exalt_dir
        self.images, self._index, self._ui, self._roots, self._arcane, self._splits = {}, None, None, None, None, {}

    @property
    def index(self):
        if self._index is None:
            wanted = set(PIC_ATLASES.values()) | {PIC_MASK_ATLAS}
            biggest, sheet = {}, None
            for o in unity_env(self.exalt_dir).objects:
                if o.type.name == 'Texture2D' and o.peek_name() in wanted:
                    t = o.read()
                    if t.m_Width > biggest.get(t.m_Name, (0,))[0]:    # the atlases exist in two sizes
                        biggest[t.m_Name] = (t.m_Width, t)
                elif o.type.name == 'TextAsset' and o.peek_name() == 'spritesheetf':
                    sheet = text_asset_bytes(o)
            missing = wanted - set(biggest)
            if missing or sheet is None:
                die('the Exalt client is missing ' + ', '.join(sorted(missing) or ['spritesheetf']))
            self.textures = {n: t for n, (_, t) in biggest.items()}
            self._index = pic_read_spritesheet(sheet)
        return self._index

    @property
    def sprites(self): return self.index[0]

    @property
    def animated(self): return self.index[1]

    def atlas(self, name):
        if name not in self.images:
            self.index  # reads the textures
            Image.MAX_IMAGE_PIXELS = None
            self.images[name] = self.textures[name].image.convert('RGBA')
        return self.images[name]

    def cut(self, sprite):
        """A sprite's pixels. Ground tiles are stored 10x10 with a repeated 1px edge, so they lose it here."""
        x, y, w, h = sprite['rect']
        if PIC_ATLASES[sprite['atlas']] == 'groundTiles' and w == 10 and h == 10:
            x, y, w, h = x + 1, y + 1, 8, 8
        return self.atlas(PIC_ATLASES[sprite['atlas']]).crop((x, y, x + w, y + h))

    @property
    def ui(self):
        """{(type, name): [objects]} for every Sprite and Texture2D of the files the UI was pulled from, in file order."""
        if self._ui is None:
            self._ui = {}
            for o in unity_env(self.exalt_dir, *PIC_UI_FILES).objects:
                if o.type.name in ('Sprite', 'Texture2D'):
                    self._ui.setdefault((o.type.name, o.peek_name()), []).append(o)
        return self._ui

    def ui_candidates(self, type_name, name):
        """The pictures of that name, the largest first (pull_ui.py kept the larger copy of a name found twice), file order among equals."""
        images = [o.read().image for o in self.ui.get((type_name, name), [])]
        return sorted(images, key=lambda im: -(im.width * im.height))

    @property
    def roots(self):
        """Prefab roots by name: GameObjects whose Transform has no parent."""
        if self._roots is None:
            self._roots = {}
            for o in unity_env(self.exalt_dir).objects:
                if o.type.name != 'GameObject':
                    continue
                go = o.read()
                for c in go.m_Components:
                    reader = getattr(c, 'component', c).deref()
                    if reader.type.name == 'Transform' and reader.read().m_Father.path_id == 0:
                        self._roots.setdefault(go.m_Name, go)
        return self._roots

    @property
    def arcane(self):
        """{table name: {entry name: Texture2D object}} from the two MonoBehaviour tables of sharedassets1, found by their
        names (their path ids moved between builds)."""
        if self._arcane is None:
            self._arcane = {}
            env = unity_env(self.exalt_dir, 'sharedassets1.assets')
            objects = {o.path_id: o for o in env.objects}
            for o in env.objects:
                if o.type.name != 'MonoBehaviour':
                    continue
                raw = o.get_raw_data()
                n = struct.unpack_from('<i', raw, 28)[0]
                table = raw[32:32 + n].decode('latin1') if 0 < n < 64 else ''
                if table in PIC_ARCANE_TABLES:
                    self._arcane[table] = {name: pic_arcane_texture(objects.get(pid))
                                           for name, pid in pic_arcane_entries(raw, table == 'AnimatedFlipbooks')}
        return self._arcane

    def split(self, source, base):
        """pic_split_parts once per sheet: it cuts every frame to measure the characters."""
        key = (source, base)
        if key not in self._splits:
            self._splits[key] = pic_split_parts(base, self.animated[source], self)
        return self._splits[key]


# ---- sheets, as pull_sprites.py built them

def pic_stand_frame(frames):
    standing = [f for f in frames if f['action'] == 0] or frames
    return next((f for f in standing if f['dir'] == 0), standing[0])


def pic_sheet_entries(name, client):
    """{index: sprite} for a still sheet. Still sprites win where a name has both kinds."""
    frames = {i: pic_stand_frame(f) for i, f in client.animated.get(name, {}).items()}
    return {**frames, **client.sprites.get(name, {})}


def pic_build_sheet(entries, client, cell=0, over=0, bottom=False):
    """A grid 16 to a row, as big as its biggest sprite or of the given cell (leaving out what does not fit, and with over,
    what fits in that: the Big sheets hold the sprites too big for the main one)."""
    images = {i: client.cut(s) for i, s in entries.items()}
    if over:
        images = {i: im for i, im in images.items() if im.width > over or im.height > over}
    if cell:
        images = {i: im for i, im in images.items() if im.width <= cell and im.height <= cell}
    if not images:
        return None
    cell_w, cell_h = (cell, cell) if cell else (max(i.width for i in images.values()), max(i.height for i in images.values()))
    rows = math.ceil((max(images) + 1) / PIC_PER_ROW)
    sheet = Image.new('RGBA', (PIC_PER_ROW * cell_w, rows * cell_h), (0, 0, 0, 0))
    for index, im in images.items():
        sheet.paste(im, ((index % PIC_PER_ROW) * cell_w + (cell_w - im.width) // 2,
                         (index // PIC_PER_ROW) * cell_h + (cell_h - im.height) // (1 if bottom else 2)))
    return sheet


def pic_padded(image):
    """A 2:1 frame with nothing in its right half: a body padded to its swing's width."""
    return image.width == image.height * 2 and image.crop((image.width // 2, 0, image.width, image.height)).getbbox() is None


def pic_body_width(frame, client):
    """How wide a character's body is, from its standing frame."""
    image = client.cut(frame)
    return image.width // 2 if pic_padded(image) else image.width


def pic_cut_frame(frame, client, reach=False, mask=False, body=None, swing_rule=None):
    """A swing: the body in the left half, the weapon's reach in the right. The sheets pulled before #2245 call every frame twice as
    wide as tall one; swing_rule 'body' is pull_sprites.cut_frame's rule since then (#2257): a frame twice as wide as the body is
    one, and without a body a 2:1 frame is one unless it is a standing frame drawn in its right half (OT Marlin's bill, the 16x8
    sheets' bodies)."""
    if mask:
        if 'mask' not in frame:
            return None
        x, y, w, h = frame['mask']
        image = client.atlas(PIC_MASK_ATLAS).crop((x, y, x + w, y + h))
    else:
        image = client.cut(frame)
    if swing_rule != 'body':
        swing = image.width == image.height * 2
        half = image.height
    else:
        if body:
            swing = frame['rect'][2] == 2 * body
        else:
            swing = image.width == image.height * 2 and (frame['action'] != 0 or pic_padded(client.cut(frame)))
        half = image.width // 2
    if swing:
        left = half if reach else 0
        image = image.crop((left, 0, left + half, image.height))
    elif reach:
        return None
    return image


def pic_same(a, b, colour=False):
    """Two frames alike. The sheets pulled before #2245 compared the alpha channel only (a bare getbbox on a difference);
    colour compares as pull_sprites.same does now."""
    if a.size != b.size:
        return False
    if not colour:
        return not ImageChops.difference(a, b).getbbox()
    shown = lambda i: Image.composite(i.convert('RGBA'), Image.new('RGBA', i.size, (0, 0, 0, 0)),
                                      i.convert('RGBA').getchannel('A').point(lambda v: 255 if v else 0))
    return not ImageChops.difference(shown(a), shown(b)).getbbox(alpha_only=False)


def pic_char_cells(frames, client, mask=False, swing_rule=None):
    """The seven cells of each direction: stand, three walk frames, attack 1, attack 2 and its reach. A walk that starts with
    the standing frame loses it, as pull_sprites did (the client puts it back). swing_rule: see pic_cut_frame."""
    rows = []
    body_rule = swing_rule == 'body'
    for direction in PIC_DIRECTIONS:
        row = [f for f in frames if f['dir'] == direction]
        if not row:
            continue
        pick = lambda action: [f for f in row if f['action'] == action]
        stand, walk, attack = pick(0), pick(1), pick(2)
        if stand and len(walk) > 2 and pic_same(client.cut(stand[0]), client.cut(walk[0]), body_rule):
            walk = walk[1:]
        walk = (walk + [None] * 3)[:3]
        body = pic_body_width(stand[0], client) if stand and body_rule else None
        cut = lambda f, reach=False: pic_cut_frame(f, client, reach, mask, body, swing_rule)
        cells = [cut(f) if f else None for f in [stand[0] if stand else None] + walk]
        cells.append(cut(attack[0]) if attack else None)
        cells += [cut(attack[1]), cut(attack[1], True)] if len(attack) > 1 else [None, None]
        rows.append(cells)
    return rows


def pic_char_size(frames, client):
    return max(max(c.size) for row in pic_char_cells(frames, client) for c in row if c)


def pic_split_parts(base, frames_by_index, client):
    """[(sheet name, cell, {Exalt index: index on that sheet})]: a sheet whose characters differ in size, one sheet per size.
    The usual size keeps the name and the indices; the others go on BASEBigN / BASESmallN packed from 0."""
    groups = {}
    for i, f in frames_by_index.items():
        groups.setdefault(pic_char_size(f, client), []).append(i)
    main = max(groups, key=lambda s: len(groups[s]))
    parts = []
    for size, indices in sorted(groups.items()):
        if size == main:
            parts.append((base, size, {i: i for i in indices}))
        else:
            parts.append((f'{base}{"Big" if size > main else "Small"}{size}', size, {i: n for n, i in enumerate(sorted(indices))}))
    return parts


def pic_build_char_sheet(frames_by_index, client, mask=False, cell=0, centre=False, swing_rule=None):
    """One block of 7 cells x directions per character, blocks side by side once a column would be too tall. A frame stands
    bottom-centre in its cell; the sheets pulled before #565 centred it (centre). A mask sheet gets its colour sheet's cell."""
    characters = {i: pic_char_cells(f, client, mask, swing_rule) for i, f in frames_by_index.items()}
    if cell:
        # a few mask rects are bigger than their frame: cut to the cell
        characters = {i: [[c.crop((0, 0, cell, cell)) if c and max(c.size) > cell else c for c in row] for row in rows]
                      for i, rows in characters.items()}
    else:
        cell = max(max(c.size) for rows in characters.values() for row in rows for c in row if c)
    height = max(len(rows) for rows in characters.values())
    per_row = math.ceil((max(characters) + 1) * height * cell / PIC_MAX_CHAR_HEIGHT)
    sheet = Image.new('RGBA', (per_row * 7 * cell, math.ceil((max(characters) + 1) / per_row) * height * cell), (0, 0, 0, 0))
    for index, rows in characters.items():
        left, top = (index % per_row) * 7 * cell, (index // per_row) * height * cell
        for r, row in enumerate(rows):
            for c, image in enumerate(row):
                if image:
                    sheet.paste(image, (left + c * cell + (cell - image.width) // 2,
                                        top + r * cell + ((cell - image.height) // 2 if centre else cell - image.height)))
    return sheet, cell


def pic_char_sheets(client, recipe):
    """(colour sheet, mask sheet or None, cell) of a chars recipe."""
    source, part = recipe['source'], recipe.get('part')
    frames = client.animated[source]
    if part:
        for name, size, places in client.split(source, part[0]):
            if name == part[1]:
                frames = {places[i]: frames[i] for i in places}
                break
        else:
            return None, None, 0
    sheet, cell = pic_build_char_sheet(frames, client, centre=recipe.get('centre', False), swing_rule=recipe.get('swing'))
    mask = None
    if any('mask' in f for fs in frames.values() for f in fs):
        mask = pic_build_char_sheet(frames, client, True, cell, recipe.get('centre', False), recipe.get('swing'))[0]
    return sheet, mask, cell


# ---- comparisons for what cannot be byte-identical

def pic_image(data):
    return Image.open(io.BytesIO(data)).convert('RGBA')


def pic_visible(img):
    """The picture with the colour of its fully transparent pixels zeroed, so two that draw the same compare equal."""
    r, g, b, a = img.split()
    mask = a.point(lambda v: 255 if v else 0)
    black = Image.new('L', img.size, 0)
    return Image.merge('RGBA', (Image.composite(r, black, mask), Image.composite(g, black, mask), Image.composite(b, black, mask), a))


def pic_pixels_equal(existing, data):
    a, b = pic_image(existing), pic_image(data)
    return a.size == b.size and ImageChops.difference(pic_visible(a), pic_visible(b)).getbbox(alpha_only=False) is None


def pic_cells_equal(grid):
    """compare(existing, data) for a sheet: the same width, at least as many rows, and every cell the existing sheet draws
    drawn the same; a cell it left empty may hold new art."""
    cw, ch = grid

    def compare(existing, data):
        a, b = pic_image(existing), pic_image(data)
        if a.width != b.width or b.height < a.height:
            return False
        a, b = pic_visible(a), pic_visible(b)
        for cy in range(0, a.height, ch):
            for cx in range(0, a.width, cw):
                box = (cx, cy, cx + cw, cy + ch)
                old = a.crop(box)
                if old.getbbox() is not None and ImageChops.difference(old, b.crop(box)).getbbox(alpha_only=False) is not None:
                    return False
        return True
    return compare


def pic_text_equal(existing, data):
    return existing.replace(b'\r\n', b'\n') == data.replace(b'\r\n', b'\n')


def pic_obj_triangles(text):
    """The triangles of an .obj as a set: corners (position, uv) rounded, the smallest corner first so winding still counts.
    No uv reads as (0, 0), which is what Exalt's meshes hold for the untextured shapes."""
    vs, vts, tris = [], [], set()
    for line in text.splitlines():
        p = line.split()
        if not p:
            continue
        if p[0] == 'v':
            vs.append(tuple(round(float(x), 4) + 0.0 for x in p[1:4]))
        elif p[0] == 'vt':
            vts.append(tuple(round(float(x), 4) + 0.0 for x in p[1:3]))
        elif p[0] == 'f':
            corners = []
            for c in p[1:]:
                idx = c.split('/')
                ti = int(idx[1]) if len(idx) > 1 and idx[1] else 0
                corners.append((vs[int(idx[0]) - 1], vts[ti - 1] if ti else (0.0, 0.0)))
            for i in range(1, len(corners) - 1):
                tri = (corners[0], corners[i], corners[i + 1])
                k = min(range(3), key=lambda j: tri[j])
                tris.add(tri[k:] + tri[:k])
    return tris


def pic_geometry_equal(existing, data):
    return pic_obj_triangles(existing.decode('utf-8', 'replace')) == pic_obj_triangles(data.decode('utf-8', 'replace'))


def pic_gui_rows(text):
    """{name: (x, y, w, h, the rest of the row)} of an ExaltGuiAtlas.txt."""
    rows = {}
    for line in text.splitlines():
        if line.startswith('#') or not line.strip():
            continue
        p = line.split('\t')
        rows[p[0]] = (tuple(int(float(v)) for v in p[1:5]), p[5:])
    return rows


def pic_gui_sprites_equal(old_png, old_txt, new_png, new_txt):
    """Every sprite the old index names is on the new page with the same pixels, border, pivot and pixels per unit."""
    old, new = pic_gui_rows(old_txt), pic_gui_rows(new_txt)
    a, b = pic_image(old_png), pic_image(new_png)
    for name, ((x, y, w, h), rest) in old.items():
        if name not in new or new[name][1] != rest:
            return False
        (nx, ny, nw, nh), _ = new[name]
        if (nw, nh) != (w, h):
            return False
        # y counts from the bottom, as Unity does
        cut_a = a.crop((x, a.height - y - h, x + w, a.height - y))
        cut_b = b.crop((nx, b.height - ny - nh, nx + nw, b.height - ny))
        if ImageChops.difference(cut_a, cut_b).getbbox(alpha_only=False) is not None:
            return False
    return True


# ---- the other kinds

def pic_gui_atlas(exalt_dir, atlas_name):
    """(page PNG bytes, index text) of a SpriteAtlas: name, rect (y from the bottom), 9-slice border, pivot, pixels per unit,
    as export_gui_atlas.py wrote them."""
    def key(k):
        if isinstance(k, dict):
            return tuple(key(v) for v in k.values())
        if isinstance(k, (list, tuple)):
            return tuple(key(v) for v in k)
        return k
    env = unity_env(exalt_dir)
    atlas = next((o for o in env.objects if o.type.name == 'SpriteAtlas' and o.peek_name() == atlas_name), None)
    if atlas is None:
        die('the Exalt client has no SpriteAtlas called ' + atlas_name)
    data = atlas.read_typetree()
    # a packed sprite's own render data is empty: the atlas holds it, keyed by the sprite's render data key
    render = {key(k): v for k, v in data['m_RenderDataMap']}
    page, lines = None, []
    for ptr in data['m_PackedSprites']:
        if ptr['m_FileID'] != 0:
            continue
        sprite = atlas.assets_file.objects[ptr['m_PathID']].read_typetree()
        rd = render[key(sprite['m_RenderDataKey'])]
        if page is None:
            page = rd['texture']['m_PathID']
        elif rd['texture']['m_PathID'] != page:
            continue
        r, b, pivot = rd['textureRect'], sprite['m_Border'], sprite['m_Pivot']
        row = [sprite['m_Name']] + ['%g' % v for v in (r['x'], r['y'], r['width'], r['height'], b['x'], b['y'], b['z'], b['w'])]
        row += ['%.4f' % pivot['x'], '%.4f' % pivot['y'], '%g' % sprite['m_PixelsToUnits']]
        lines.append('\t'.join(row))
    image = atlas.assets_file.objects[page].read().image
    lines.sort(key=str.lower)
    text = '# name\tx\ty\tw\th\tborderL\tborderB\tborderR\tborderT\tpivotX\tpivotY\tppu  (Exalt GUI Atlas, %dx%d)\n' % image.size
    return png_bytes(image), text + '\n'.join(lines) + '\n'


def pic_arcane_entries(raw, frames):
    """(name, texture or sprite path id) of each entry of an AnimatedFlipbooks / ScrollerEffectSprites MonoBehaviour: a
    string, a PPtr and, for flipbooks, a frame count. Read raw because the build has no type tree for its scripts."""
    p = 28
    n = struct.unpack_from('<i', raw, p)[0]
    p += 4 + ((n + 3) & ~3)
    count = struct.unpack_from('<i', raw, p)[0]
    p += 4
    for _ in range(count):
        n = struct.unpack_from('<i', raw, p)[0]
        name = raw[p + 4:p + 4 + n].decode()
        p += 4 + ((n + 3) & ~3)
        _, pid = struct.unpack_from('<iq', raw, p)
        p += 12
        if frames:
            p += 4
        yield name, pid


def pic_arcane_texture(obj):
    """The Texture2D an entry points at, directly or through its Sprite."""
    if obj is None:
        return None
    if obj.type.name == 'Sprite':
        ptr = obj.read().m_RD.texture
        return ptr.read() if ptr.path_id else None
    return obj.read() if obj.type.name == 'Texture2D' else None


def pic_matrix(t):
    """A Transform's local matrix as rows of a 3x4 (rotation and scale, then position)."""
    q = t.m_LocalRotation
    x, y, z, w = q.x, q.y, q.z, q.w
    r = [[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
         [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
         [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]
    s = (t.m_LocalScale.x, t.m_LocalScale.y, t.m_LocalScale.z)
    p = (t.m_LocalPosition.x, t.m_LocalPosition.y, t.m_LocalPosition.z)
    return [[r[i][0] * s[0], r[i][1] * s[1], r[i][2] * s[2], p[i]] for i in range(3)]


def pic_combine(a, b):
    return [[sum(b[i][k] * a[k][j] for k in range(3)) + (b[i][3] if j == 3 else 0) for j in range(4)] for i in range(3)]


def pic_det(m):
    return (m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1]) - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
            + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0]))


def pic_model_parts(game_object, to_root=None):
    """(name, mesh, matrix to prefab space) for every active mesh under the object. The root's own transform is left out:
    the game replaces it when it places the object; the children's (usually a mirror in x) give the old .obj back."""
    found, transform, mesh = [], None, None
    for c in game_object.m_Components:
        reader = getattr(c, 'component', c).deref()
        if reader.type.name == 'Transform':
            transform = reader.read()
        elif reader.type.name == 'MeshFilter':
            mesh = reader.read().m_Mesh
    m = [[1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 1, 0]] if to_root is None else pic_combine(pic_matrix(transform), to_root)
    if mesh is not None and mesh.path_id and game_object.m_IsActive:
        found.append((game_object.m_Name, mesh.read(), m))
    for child in transform.m_Children:
        found.extend(pic_model_parts(child.read().m_GameObject.read(), m))
    return found


def pic_model_obj(name, found):
    from UnityPy.helpers.MeshHelper import MeshHandler
    lines, base = [f'# {name}: Exalt prefab, child transforms applied (export_models.py)\n'], 0
    for part, mesh, m in found:
        handler = MeshHandler(mesh)
        handler.process()
        verts = handler.m_Vertices or []
        uvs = handler.m_UV0 or [(0.0, 0.0)] * len(verts)
        lines.append(f'g {part}\n')
        for v in verts:
            p = [m[i][0] * v[0] + m[i][1] * v[1] + m[i][2] * v[2] + m[i][3] for i in range(3)]
            lines.append('v {:.9G} {:.9G} {:.9G}\n'.format(*p))
        for uv in uvs:
            lines.append('vt {:.9G} {:.9G}\n'.format(uv[0], uv[1]))
        flip = pic_det(m) < 0  # a mirror turns the faces inside out, so their corners go the other way round
        for tris in handler.get_triangles():
            for a, b, c in tris:
                if flip:
                    a, c = c, a
                lines.append('f {0}/{0} {1}/{1} {2}/{2}\n'.format(a + 1 + base, b + 1 + base, c + 1 + base))
        base += len(verts)
    return ''.join(lines).encode()


# ---- producing a file from its recipe (shared by make and run)

PIC_COMPARES = {'bytes': None, 'text': pic_text_equal, 'pixels': pic_pixels_equal, 'geometry': pic_geometry_equal}


def pic_compare(recipe):
    match = recipe.get('match', 'bytes')
    return pic_cells_equal(recipe['grid']) if match == 'cells' else PIC_COMPARES[match]


def pic_produce(client, recipe):
    """The file's bytes, or None when the client lacks what the recipe names. A chars recipe gives (sheet, mask) bytes."""
    kind = recipe['kind']
    if kind == 'sheet':
        entries = pic_sheet_entries(recipe['source'], client)
        sheet = pic_build_sheet(entries, client, recipe['cell'], recipe['over'], recipe['bottom']) if entries else None
        return png_bytes(sheet) if sheet else None
    if kind == 'chars':
        if recipe['source'] not in client.animated:
            return None
        sheet, mask, _ = pic_char_sheets(client, recipe)
        return (png_bytes(sheet), png_bytes(mask) if mask else None) if sheet else None
    if kind in ('sprite', 'texture'):
        images = client.ui_candidates('Sprite' if kind == 'sprite' else 'Texture2D', recipe['name'])
        return png_bytes(images[0]) if images else None
    if kind == 'arcane':
        texture = client.arcane.get(recipe['table'], {}).get(recipe['name'])
        return png_bytes(texture.image) if texture else None
    if kind == 'model':
        root = client.roots.get(recipe['name'])
        found = pic_model_parts(root) if root else None
        return pic_model_obj(recipe['name'], found) if found else None
    if kind == 'font':
        for o in unity_env(client.exalt_dir).objects:
            if o.type.name == 'Font' and o.peek_name() == recipe['name']:
                return bytes(o.read().m_FontData)
        return None
    die('unknown picture recipe kind ' + kind)


# ---- make: work the recipes out from this repository

def pic_repo_bytes(repo, rel):
    path = os.path.join(repo, rel)
    if not os.path.exists(path):
        return None
    with open(path, 'rb') as f:
        return f.read()


def pic_grade(want, data, compare_kinds):
    """The closest match of data to the repository's bytes among the kinds offered, or None."""
    if want == data:
        return 'bytes'
    for kind in compare_kinds:
        if (pic_cells_equal(kind[1]) if isinstance(kind, tuple) else PIC_COMPARES[kind])(want, data):
            return kind[0] if isinstance(kind, tuple) else kind
    return None


def pic_make_sheets(repo, client, files, keep, notes):
    sheets_dir = os.path.join(repo, PIC_SHEETS)
    by_file = {}
    for e in read_json(os.path.join(sheets_dir, 'sheets.json')):
        by_file.setdefault(e['file'], []).append(e)
    renames = {}
    with open(os.path.join(repo, 'tools', 'PcapDecode', 'pulled-renames.txt'), encoding='utf-8') as f:
        for line in f:
            parts = line.split()
            if len(parts) >= 2:
                renames[parts[0]] = (parts[1], parts[2] if len(parts) > 2 else '')
    with open(os.path.join(repo, 'tools', 'PcapDecode', 'pulled-sheets.txt'), encoding='utf-8') as f:
        pulled = f.read().split()
    counts = {}
    for name in pulled:
        rel = PIC_SHEETS + '/' + name + 'Embed_.png'
        want = pic_repo_bytes(repo, rel)
        entry = by_file.get(name + 'Embed_.png', [None])[0]
        if want is None or entry is None:
            notes.append('%s: listed in pulled-sheets.txt but %s' % (name, 'not in the repository' if want is None else 'not in sheets.json'))
            continue
        source, flag = renames.get(name, (name, ''))
        if source == name and name.startswith('exalt') and name not in client.sprites and name not in client.animated:
            source = name[5].lower() + name[6:]    # exaltLofiEnvironment3 has no line in pulled-renames.txt
        grid = [entry['cellW'], entry['cellH']]
        found = None
        if entry['kind'] == 'char':
            if source not in client.animated:
                keep.append(rel)
                notes.append('%s: the client (build %s) has no animated sheet %s' % (rel, exalt_build(client.exalt_dir), source))
                continue
            part = [re.sub(r'(Big|Small)\d+$', '', name), name] if flag.startswith('size:') else None
            mask_rel = PIC_SHEETS + '/' + name + 'MaskEmbed_.png'
            mask_want = pic_repo_bytes(repo, mask_rel)
            # the sheets pulled before #2245 halve every 2:1 frame; the ones pulled since cut a swing by the body's width (#2257)
            for centre, swing in ((False, None), (True, None), (False, 'body'), (True, 'body')):
                recipe = {'kind': 'chars', 'source': source, 'part': part, 'centre': centre, 'grid': grid}
                if swing:
                    recipe['swing'] = swing
                made = pic_produce(client, recipe)
                if made is None:
                    break
                sheet, mask = made
                g = pic_grade(want, sheet, ['pixels', ('cells', grid)])
                if g:
                    recipe['match'] = g
                    if mask is not None and mask_want is not None:
                        mg = pic_grade(mask_want, mask, ['pixels', ('cells', grid)])
                        if mg:
                            recipe['mask'] = mask_rel
                            recipe['maskMatch'] = mg
                            counts['mask ' + mg] = counts.get('mask ' + mg, 0) + 1
                        else:
                            keep.append(mask_rel)
                            notes.append(mask_rel + ': the mask sheet the client gives differs')
                    found = recipe
                    break
        else:
            entries = pic_sheet_entries(source, client)
            if not entries:
                keep.append(rel)
                notes.append('%s: the client (build %s) has no sheet %s' % (rel, exalt_build(client.exalt_dir), source))
                continue
            cell = entry['cellW']
            over = int(flag[4:]) if flag.startswith('big:') else 0
            # the flags were never recorded: a sheet is cut at its cell or at its biggest sprite, centred or on the bottom edge
            combos = [(cell, False), (cell, True)] if over else [(cell, False), (0, False), (cell, True), (0, True)]
            for c, bottom in combos:
                recipe = {'kind': 'sheet', 'source': source, 'cell': c, 'over': over, 'bottom': bottom, 'grid': grid}
                data = pic_produce(client, recipe)
                g = pic_grade(want, data, ['pixels', ('cells', grid)]) if data else None
                if g:
                    recipe['match'] = g
                    found = recipe
                    break
        if found:
            found['sha1'] = sha1(want)
            files[rel] = found
            counts[found['match']] = counts.get(found['match'], 0) + 1
        else:
            keep.append(rel)
            notes.append('%s: the client (build %s) draws %s differently from the pull' % (rel, exalt_build(client.exalt_dir), source))
    for file, texture in PIC_SHEET_TEXTURES.items():
        pic_make_ui_file(repo, client, PIC_SHEETS + '/' + file, texture, files, keep, notes, counts)
    for file, why in PIC_SHEET_KEEP.items():
        if os.path.exists(os.path.join(repo, PIC_SHEETS, file)):
            keep.append(PIC_SHEETS + '/' + file)
            notes.append(PIC_SHEETS + '/' + file + ': ' + why)
    return counts


def pic_make_ui_file(repo, client, rel, name, files, keep, notes, counts):
    """A recipe for one picture that is an Exalt Sprite or Texture2D of that name, or nothing when the client has none."""
    want = pic_repo_bytes(repo, rel)
    if want is None:
        return False
    best = None
    for kind, type_name in (('sprite', 'Sprite'), ('texture', 'Texture2D')):
        images = client.ui_candidates(type_name, name)
        g = pic_grade(want, png_bytes(images[0]), ['pixels']) if images else None
        if g and (best is None or g == 'bytes'):
            best = {'kind': kind, 'name': name, 'match': g, 'sha1': sha1(want)}
        if g == 'bytes':
            break
    if best:
        files[rel] = best
        counts[best['match']] = counts.get(best['match'], 0) + 1
        return True
    if client.ui.get(('Sprite', name)) or client.ui.get(('Texture2D', name)):
        keep.append(rel)
        notes.append('%s: the client has %s but draws it differently' % (rel, name))
        return True
    return False


def pic_make_ui(repo, client, files, keep, notes):
    counts = {}
    ours = []
    for folder in PIC_UI_FOLDERS:
        base = os.path.normpath(os.path.join(repo, folder))
        for rel in meta_targets(repo, folder, ('.png',)):
            if os.path.dirname(os.path.normpath(os.path.join(repo, rel))) != base:    # Menus and InfoPopupImages are their own folders
                continue
            rel = rel.replace(os.sep, '/')
            name = os.path.splitext(os.path.basename(rel))[0]
            if name in PIC_UI_OURS or not pic_make_ui_file(repo, client, rel, PIC_UI_ALIASES.get(name, name), files, keep, notes, counts):
                ours.append(os.path.basename(rel))
    if ours:
        notes.append('UI pictures that are ours (named so, or no Exalt asset of their name), left alone: ' + ', '.join(sorted(ours)))
    return counts


def pic_make_gui(repo, client, files, keep, notes):
    png_rel, txt_rel = PIC_GUI + '/ExaltGuiAtlas.png', PIC_GUI + '/ExaltGuiAtlas.txt'
    want_png, want_txt = pic_repo_bytes(repo, png_rel), pic_repo_bytes(repo, txt_rel)
    if want_png is None or want_txt is None:
        return {}
    png, txt = pic_gui_atlas(client.exalt_dir, 'GUI Atlas')
    if png == want_png and pic_text_equal(want_txt, txt.encode()):
        match = 'bytes'
    elif pic_gui_sprites_equal(want_png, want_txt.decode('utf-8', 'replace'), png, txt):
        match = 'sprites'
        notes.append('%s: Exalt repacked its GUI Atlas since the export (now %s, %d sprites); every sprite the index names is the same, '
                     'so the page and its index are both made again' % (png_rel, '%dx%d' % pic_image(png).size, txt.count('\n') - 1))
    else:
        keep += [png_rel, txt_rel]
        notes.append(png_rel + ': the client\'s GUI Atlas no longer holds every sprite of the index unchanged')
        return {'kept': 2}
    files[png_rel] = {'kind': 'gui', 'atlas': 'GUI Atlas', 'index': txt_rel, 'match': match, 'sha1': sha1(want_png)}
    return {match: 1}


def pic_make_arcane(repo, client, files, keep, notes):
    counts = {}
    tables = {name: table for table, entries in client.arcane.items() for name in entries}
    for rel in meta_targets(repo, PIC_ARCANE, ('.png',)):
        rel = rel.replace(os.sep, '/')
        name = os.path.splitext(os.path.basename(rel))[0]
        want = pic_repo_bytes(repo, rel)
        if want is None:
            continue
        if name not in tables:
            keep.append(rel)
            notes.append(rel + ': neither Arcane Styles table of the client names it')
            continue
        recipe = {'kind': 'arcane', 'table': tables[name], 'name': name}
        g = pic_grade(want, pic_produce(client, recipe) or b'', ['pixels'])
        if g:
            recipe.update(match=g, sha1=sha1(want))
            files[rel] = recipe
            counts[g] = counts.get(g, 0) + 1
        else:
            keep.append(rel)
            notes.append(rel + ': the client\'s texture differs')
    return counts


def pic_make_models(repo, client, files, keep, notes):
    counts = {}
    for rel in meta_targets(repo, PIC_MODELS, ('.obj',)):
        rel = rel.replace(os.sep, '/')
        name = os.path.splitext(os.path.basename(rel))[0]
        want = pic_repo_bytes(repo, rel)
        if want is None:
            continue
        recipe = {'kind': 'model', 'name': name}
        data = pic_produce(client, recipe)
        g = pic_grade(want, data, ['text', 'geometry']) if data else None
        if g:
            recipe.update(match=g, sha1=sha1(want))
            files[rel] = recipe
            counts[g] = counts.get(g, 0) + 1
        else:
            keep.append(rel)
            notes.append(rel + (': the client has no prefab of that name' if data is None else ': Exalt\'s mesh differs from the .obj'))
    return counts


def pic_make_font(repo, client, files, keep, notes):
    want = pic_repo_bytes(repo, PIC_FONT)
    if want is None:
        return {}
    recipe = {'kind': 'font', 'name': 'ChronoType'}
    if pic_produce(client, recipe) == want:
        recipe.update(match='bytes', sha1=sha1(want))
        files[PIC_FONT] = recipe
        return {'bytes': 1}
    keep.append(PIC_FONT)
    notes.append(PIC_FONT + ': the client\'s ChronoType font data differs')
    return {'kept': 1}


def pictures_make(repo, exalt_dir):
    """The pictures section: {"files": {rel: recipe}, "keep": [rel], "notes": [...]}, every recipe proven against this
    repository's file."""
    client = PicClient(exalt_dir)
    files, keep, notes = {}, [], []
    for label, make in (('sheets', pic_make_sheets), ('ui', pic_make_ui), ('gui atlas', pic_make_gui), ('arcane styles', pic_make_arcane),
                        ('models', pic_make_models), ('font', pic_make_font)):
        counts = make(repo, client, files, keep, notes)
        log('pictures: %s %s' % (label, ', '.join('%d %s' % (n, k) for k, n in sorted(counts.items()))))
    return {'files': files, 'keep': keep, 'notes': notes}


# ---- run: follow the recipes in a clone

def pictures_run(repo, exalt_dir, section, out):
    client = PicClient(exalt_dir)
    files = section.get('files', {})
    for rel, recipe in files.items():
        if recipe['kind'] == 'gui':
            png, txt = pic_gui_atlas(exalt_dir, recipe['atlas'])
            if recipe.get('match') == 'sprites':
                # the page is a new packing: compare the sprites through the two indexes, and the index by its sprites
                old_txt = pic_repo_bytes(repo, recipe['index']) or b''
                out.put(rel, png, lambda old, new, t=old_txt: pic_gui_sprites_equal(old, t.decode('utf-8', 'replace'), new, txt))
                out.put(recipe['index'], txt.encode(), lambda old, new: pic_gui_rows(old.decode('utf-8', 'replace')).keys() <= pic_gui_rows(new.decode()).keys())
            else:
                out.put(rel, png)
                out.put(recipe['index'], txt.encode(), pic_text_equal)
            continue
        made = pic_produce(client, recipe)
        if made is None:
            out.skip(rel, 'the Exalt client (build %s) has no %s %s' % (exalt_build(exalt_dir), recipe['kind'], recipe.get('name') or recipe.get('source')))
            continue
        if recipe['kind'] == 'chars':
            sheet, mask = made
            out.put(rel, sheet, pic_compare(recipe))
            if recipe.get('mask') and mask is not None:
                out.put(recipe['mask'], mask, pic_compare({'match': recipe['maskMatch'], 'grid': recipe['grid']}))
            continue
        out.put(rel, made, pic_compare(recipe))
    # what the clone expects (its .meta files) that nothing here makes and that is not there
    known = set(files) | set(section.get('keep', [])) | {r['index'] for r in files.values() if r['kind'] == 'gui'}
    known |= {r['mask'] for r in files.values() if r.get('mask')}
    for folder, exts in ((PIC_SHEETS, ('.png',)), (PIC_UI, ('.png',)), (PIC_GUI, ('.png', '.txt')), (PIC_ARCANE, ('.png',)), (PIC_MODELS, ('.obj',))):
        for rel in meta_targets(repo, folder, exts):
            rel = rel.replace(os.sep, '/')
            if rel not in known and not os.path.exists(os.path.join(repo, rel)):
                out.skip(rel, 'no recipe: not one of Exalt\'s pictures')

# --- section: audio
"""Exalt's sound: the 197 PCM effects under client/Assets/StreamingAssets/Audio/sfx come out of the client's AudioClips byte
for byte (the same 44-byte RIFF header the first pull wrote), the Vorbis clips (the music and eight effects) are decoded by FMOD
and re-encoded with ffmpeg, so those compare by duration. The clip is found by the file's name; the Unity .meta files in the
clone say which files to make and in which folder (docs/reference/exalt-client/audio/README.md)."""
import concurrent.futures, shutil

AUDIO_DIR = 'client/Assets/StreamingAssets/Audio'
AUDIO_OGG_ARGS = ['-c:a', 'libvorbis', '-q:a', '3']   # about 112 kbit/s; Exalt's own streams sit near 96
AUDIO_TOLERANCE = 0.01                               # a re-encoded track may differ this much in length
_AUDIO_CLIPS = {}


def audio_clips(exalt_dir):
    """Every AudioClip of resources.assets by name, path id order (Cadaver and Matriarchy are stored twice)."""
    if exalt_dir not in _AUDIO_CLIPS:
        env = unity_env(exalt_dir)
        by_name = {}
        for o in sorted(unity_objects(env, 'AudioClip'), key=lambda o: o.path_id):
            by_name.setdefault(o.read().m_Name, []).append(o)
        _AUDIO_CLIPS[exalt_dir] = by_name
    return _AUDIO_CLIPS[exalt_dir]


def audio_folders(exalt_dir):
    """Clip name -> folder from the SoundsListData "SoundsData" MonoBehaviour (rows of int type, string folder, string name,
    int voices), found by content since its path id moves between builds. Only informs the notes: the .meta files decide."""
    env = unity_env(exalt_dir)
    raw = None
    for o in unity_objects(env, 'MonoBehaviour'):
        d = bytes(o.get_raw_data())
        if b'Sounds/Music/' in d and b'Sounds/Sounds/' in d:
            raw = d
            break
    if raw is None:
        return {}

    def rd_str(p):
        n = struct.unpack_from('<i', raw, p)[0]
        p += 4
        return raw[p:p + n].decode('utf-8', 'replace'), (p + n + 3) & ~3

    folders = {}
    try:
        name, p = rd_str(0x1c)                        # m_Name, then the row count
        count = struct.unpack_from('<i', raw, p)[0]
        p += 4
        for _ in range(count):
            p += 4                                    # type: 0 music, 1 effect
            folder, p = rd_str(p)
            name, p = rd_str(p)
            p += 4                                    # voices
            folders[name.rsplit('/', 1)[-1]] = folder
    except (struct.error, IndexError):
        pass
    return folders


def audio_raw(exalt_dir, obj):
    """The clip's FSB bytes, read straight from the file m_Resource names (resources.resource beside resources.assets).
    UnityPy's own lookup also accepts <name>.assets.resS, so once a Texture2D has registered that stream in the shared
    environment an AudioClip of the same assets file reads pixels and FMOD fails with FORMAT."""
    clip = obj.read()
    if clip.m_AudioData:
        return bytes(clip.m_AudioData)
    res = clip.m_Resource
    path = os.path.join(exalt_dir, os.path.basename(res.m_Source.replace('/', os.sep).replace('\\', os.sep)))
    with open(path, 'rb') as f:
        f.seek(res.m_Offset)
        data = f.read(res.m_Size)
    if len(data) != res.m_Size:
        raise ValueError('%s: %d of %d bytes in %s' % (clip.m_Name, len(data), res.m_Size, path))
    return data


def audio_wav(exalt_dir, obj):
    """The clip decoded to 16-bit PCM WAV by FMOD (fmod_toolkit, the way UnityPy's AudioClip.samples does it). Not
    thread-safe: UnityPy's readers are shared, so decode in one thread and only encode in parallel."""
    import fmod_toolkit
    clip = obj.read()
    data = audio_raw(exalt_dir, obj)
    if data[:4] == b'RIFF':
        return data
    samples = fmod_toolkit.raw_to_wav(data, clip.m_Name, clip.m_Channels or 2, clip.m_Frequency or 44100)
    if len(samples) != 1:
        raise ValueError('%d streams in AudioClip %s' % (len(samples), clip.m_Name))
    return next(iter(samples.values()))


def audio_wav_info(data):
    """(channels, rate, bits, pcm bytes) of a RIFF WAVE, walking its chunks."""
    if data[:4] != b'RIFF' or data[8:12] != b'WAVE':
        return None
    fmt, pcm, p = None, None, 12
    while p + 8 <= len(data):
        cid, size = data[p:p + 4], struct.unpack_from('<I', data, p + 4)[0]
        body = data[p + 8:p + 8 + size]
        if cid == b'fmt ':
            fmt = struct.unpack_from('<HHIIHH', body, 0)
        elif cid == b'data':
            pcm = body
        p += 8 + size + (size & 1)
    if fmt is None or pcm is None:
        return None
    return fmt[1], fmt[2], fmt[5], pcm


def audio_ogg_info(data):
    """(channels, rate, seconds) of a complete Ogg Vorbis file: the identification header and the last page's granule
    position; None for anything truncated or not Ogg."""
    if data[:4] != b'OggS':
        return None
    ch = rate = None
    granule = 0
    p = 0
    while p + 27 <= len(data) and data[p:p + 4] == b'OggS':
        g = struct.unpack_from('<q', data, p + 6)[0]
        nseg = data[p + 26]
        body = p + 27 + nseg
        size = sum(data[p + 27:body])
        if g != -1:
            granule = g
        if ch is None and data[body:body + 7] == b'\x01vorbis':
            ch = data[body + 11]
            rate = struct.unpack_from('<I', data, body + 12)[0]
        p = body + size
    if not rate or p != len(data):                   # a page walk that does not end at the file's end: truncated
        return None
    return ch, rate, granule / rate


def audio_compare_pcm(existing, data):
    """Equal samples: the same channels, rate and bit depth and the same PCM bytes, whatever the header says around them."""
    a, b = audio_wav_info(existing), audio_wav_info(data)
    return a is not None and b is not None and a == b


def audio_compare_ogg(existing, data):
    """Two encodings of one track: the same channels and rate, and a length within AUDIO_TOLERANCE."""
    a, b = audio_ogg_info(existing), audio_ogg_info(data)
    return (a is not None and b is not None and a[:2] == b[:2]
            and abs(a[2] - b[2]) <= AUDIO_TOLERANCE * max(a[2], b[2]))


def audio_ffmpeg():
    """ffmpeg from the FFMPEG variable (the exe or its folder) or PATH; None when there is none."""
    env = os.environ.get('FFMPEG')
    if env:
        env = os.path.expandvars(env)
        if os.path.isdir(env):
            env = os.path.join(env, 'ffmpeg.exe' if os.name == 'nt' else 'ffmpeg')
        if os.path.isfile(env):
            return env
    return shutil.which('ffmpeg')


def audio_encode_ogg(ffmpeg, wav):
    """WAV bytes -> Ogg Vorbis bytes through ffmpeg's pipes (nothing touches the disk); the result must be a complete
    stream of the WAV's channels, rate and length, else it is an error rather than a file."""
    info = audio_wav_info(wav)
    seconds = len(info[3]) / (info[0] * info[2] // 8 * info[1])
    cmd = [ffmpeg, '-hide_banner', '-nostdin', '-loglevel', 'error', '-f', 'wav', '-i', 'pipe:0'] + AUDIO_OGG_ARGS + ['-f', 'ogg', 'pipe:1']
    p = subprocess.run(cmd, input=wav, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if p.returncode != 0:
        raise RuntimeError('ffmpeg failed: ' + p.stderr.decode('utf-8', 'replace').strip()[:300])
    got = audio_ogg_info(p.stdout)
    if got is None or got[:2] != (info[0], info[1]) or abs(got[2] - seconds) > AUDIO_TOLERANCE * seconds:
        raise RuntimeError('ffmpeg gave %s for %d ch %d Hz %.3f s' % (got and '%d ch %d Hz %.3f s' % got, info[0], info[1], seconds))
    return p.stdout


def audio_pick(clips, name, seconds=None):
    """The clip for a file: by name, and among same-named copies the one closest to the expected length."""
    cands = clips.get(name)
    if not cands:
        return None
    if len(cands) == 1 or seconds is None:
        return cands[0]
    return min(cands, key=lambda o: abs(o.read().m_Length - seconds))


def audio_make(repo, exalt_dir):
    """Run here by the cleaner: which clip each of our audio files is, and whether the client reproduces it."""
    clips = audio_clips(exalt_dir)
    folders = audio_folders(exalt_dir)
    files, keep, notes = {}, [], []
    identical = pcm_only = 0
    for rel in meta_targets(repo, AUDIO_DIR, ('.wav', '.ogg')):
        rel_s = rel.replace('\\', '/')
        name = os.path.splitext(os.path.basename(rel))[0]
        with open(os.path.join(repo, rel), 'rb') as f:
            ours = f.read()
        is_wav = rel_s.lower().endswith('.wav')
        want = audio_wav_info(ours) if is_wav else audio_ogg_info(ours)
        if want is None:
            keep.append(rel_s)
            notes.append(rel_s + ': not a WAV/Ogg file we can read')
            continue
        want_seconds = len(want[3]) / (want[0] * want[2] // 8 * want[1]) if is_wav else want[2]
        obj = audio_pick(clips, name, want_seconds)
        if obj is None:
            keep.append(rel_s)
            notes.append(rel_s + ': no AudioClip named ' + name + ' in the client')
            continue
        wav = audio_wav(exalt_dir, obj)
        got = audio_wav_info(wav)
        entry = {'clip': name, 'format': 'wav' if is_wav else 'ogg', 'channels': got[0], 'rate': got[1],
                 'seconds': round(len(got[3]) / (got[0] * got[2] // 8 * got[1]), 3), 'sha1': None}
        folder = folders.get(name)
        if folder:
            entry['folder'] = folder
        if is_wav:
            if wav == ours:
                identical += 1
                entry['sha1'] = sha1(wav)
            elif audio_compare_pcm(ours, wav):
                pcm_only += 1
                entry['sha1'] = sha1(wav)
                notes.append(rel_s + ': same samples, different WAV header')
            else:
                keep.append(rel_s)
                notes.append(rel_s + ': the client\'s samples differ from ours')
                continue
        else:
            ok = (got[0], got[1]) == (want[0], want[1]) and abs(entry['seconds'] - want[2]) <= AUDIO_TOLERANCE * max(want[2], 0.001)
            if not ok:
                keep.append(rel_s)
                notes.append('%s: ours is %d ch %d Hz %.3f s, the clip %d ch %d Hz %.3f s' % (rel_s, want[0], want[1], want[2], got[0], got[1], entry['seconds']))
                continue
        files[rel_s] = entry
    oggs = sum(1 for e in files.values() if e['format'] == 'ogg')
    notes.insert(0, '%d WAV files byte-identical, %d with the same samples only, %d Ogg files re-encoded (%s); %d kept'
                 % (identical, pcm_only, oggs, ' '.join(AUDIO_OGG_ARGS), len(keep)))
    return {'files': files, 'keep': keep, 'notes': notes}


def audio_run(repo, exalt_dir, section, out):
    """Run in a clone: decodes every audio file the .meta files ask for and hands it to out."""
    clips = audio_clips(exalt_dir)
    info = section.get('files', {})
    keep = set(section.get('keep', []))
    targets = [t for t in meta_targets(repo, AUDIO_DIR, ('.wav', '.ogg')) if t.replace('\\', '/') not in keep]
    wavs = [t for t in targets if t.lower().endswith('.wav')]
    oggs = [t for t in targets if not t.lower().endswith('.wav')]
    log('audio: %d effects, %d Vorbis files to re-encode' % (len(wavs), len(oggs)))
    ffmpeg = audio_ffmpeg() if oggs else None
    if oggs and not ffmpeg:
        # a hard stop, not a skip: a check would otherwise pass with the music missing
        die('ffmpeg is needed to make the %d music tracks and %d Ogg sound effects, and it was not found. Install ffmpeg '
            '(https://ffmpeg.org/download.html; any build with libvorbis), then either put its bin folder on PATH or set the '
            'FFMPEG variable to ffmpeg.exe or its folder, and run this script again.'
            % (sum(1 for o in oggs if '/music/' in o.replace(os.sep, '/')), sum(1 for o in oggs if '/sfx/' in o.replace(os.sep, '/'))))

    def clip_for(rel):
        entry = info.get(rel.replace('\\', '/'), {})
        return audio_pick(clips, entry.get('clip') or os.path.splitext(os.path.basename(rel))[0], entry.get('seconds'))

    for rel in wavs:
        obj = clip_for(rel)
        if obj is None:
            out.skip(rel, 'no such AudioClip in the client')
            continue
        out.put(rel, audio_wav(exalt_dir, obj), compare=audio_compare_pcm)

    if not oggs:
        return

    def encode(wav):
        try:
            return audio_encode_ogg(ffmpeg, wav), None
        except RuntimeError as e:
            try:                                      # once more: a pipe hiccup, not a broken clip
                return audio_encode_ogg(ffmpeg, wav), None
            except RuntimeError as e2:
                return None, str(e2)

    # the decode reads through UnityPy and FMOD in this thread (neither is safe to share); only ffmpeg runs in parallel,
    # a few at a time, and the results are taken in order, so repeated runs give the same files in the same order
    workers = min(4, os.cpu_count() or 1)
    with concurrent.futures.ThreadPoolExecutor(max_workers=workers) as pool:
        pending = []

        def finish(rel, fut):
            data, why = fut.result()
            if data is None:
                out.skip(rel, why)
            else:
                out.put(rel, data, compare=audio_compare_ogg)

        for rel in oggs:
            obj = clip_for(rel)
            if obj is None:
                out.skip(rel, 'no such AudioClip in the client')
                continue
            pending.append((rel, pool.submit(encode, audio_wav(exalt_dir, obj))))
            if len(pending) > workers:
                finish(*pending.pop(0))
        for rel, fut in pending:
            finish(rel, fut)

# --- section: data
"""The game data: server/db/data/exalt_*.xml rebuilt from the Exalt client's XML TextAssets.

The exporters (tools/PcapDecode/export_*.py) took each <Object> and <Ground> out of the client's XML with ElementTree,
dropped a few elements and attributes, pointed the sprite sheets at the names our pulls gave them, and wrote the element back
indented two more spaces; the user then edited some entries. So a template (exalt-templates/data/NAME.xml.tpl) is the file's
exact text with every entry the client reproduces replaced by a one-line marker, and rules.json holds the exporters'
systematic transform: named profiles (which elements to drop, which attributes to keep), the sheet renames, the Big halves
of the split sheets, where our pulls put the odd-sized skins, and which profile, layout and renaming each file uses. An
entry that still differs stays verbatim in the template: it is the user's edit over Deca's text.

The tables the other exporters derived from the client (equipment sets, item extras, enchantments and their slots and dust,
the forge, player stats, arcane styles, entrances, the wardrobe, realm scores) get the same treatment through the builder modules
exalt_data_*.py: each entry tag has an indexer that files its sources from the client's XML and a builder that writes the entry as
the exporter did; a marker then stands for it too."""
import copy, glob
import xml.etree.ElementTree as ET


DATA_TPL_DIR = os.path.join(TEMPLATES, 'data')
DATA_MARK_RE = re.compile(r'<!--@exalt (\w+) ([^\n]*?) -->')
DATA_ATTR_RE = re.compile(r'(\w+)="([^"]*)"')
# derived entries: tags other than Object and Ground whose text an exporter built from the client's XML (an equipment set
# as it is, an item's feed power and forge costs on one line, an enchantment group with its levels side by side ...). A
# builder module (exalt_data_*.py) registers an indexer, fn(client, asset, root), that files the sources it needs with
# client.add(tag, id, type, asset, source) for every XML asset of the client, and a builder, DATA_BUILDERS[tag](client, ours,
# name, source, id, type, first_indent, eol), that gives the entry's text as the exporter wrote it into the file called name,
# or None when this source is not it. DATA_KEYS names the attributes that identify a tag's entries when they are not id and
# type. ours is the rest of our data (DataOurs), for the exporters that read it too.
DATA_BUILDERS = {}
DATA_INDEXERS = []
DATA_KEYS = {}
DATA_BASE_TAGS = ('Object', 'Ground')
_DATA_ENTRY_RE = None


def data_entry_re():
    """The entries of a file: Object, Ground and every registered derived tag, each with its text to the closing tag."""
    global _DATA_ENTRY_RE
    if _DATA_ENTRY_RE is None:
        tags = list(DATA_BASE_TAGS) + sorted(DATA_BUILDERS)
        # the head may hold a > inside an attribute value (conditions="MonsterKills>=100"); a comment that names a tag
        # ("One <Enchantment> per group") is matched first and skipped, so it cannot swallow the entry after it
        _DATA_ENTRY_RE = re.compile(r'<!--.*?-->|<(' + '|'.join(tags) + r')\b((?:[^>"]|"[^"]*")*?)(?:/>|>.*?</\1>)', re.S)
    return _DATA_ENTRY_RE


def data_register(tag, builder, indexer=None, keys=None):
    """A builder module's one call: the tag it renders, how, where its sources come from, and what identifies an entry."""
    global _DATA_ENTRY_RE
    DATA_BUILDERS[tag] = builder
    if indexer is not None and indexer not in DATA_INDEXERS:
        DATA_INDEXERS.append(indexer)
    if keys:
        DATA_KEYS[tag] = keys
    _DATA_ENTRY_RE = None


def data_hexint(text):
    text = (text or '0').strip()
    return int(text, 16) if text.lower().startswith('0x') else int(text)


def data_esc(s):
    """The exporters' own attribute and text escaping (not ElementTree's: > stays)."""
    return (s or '').replace('&', '&amp;').replace('"', '&quot;').replace('<', '&lt;')


class DataOurs:
    """What the exporters read from our own data besides the client: the files as they stand ({name: text}; in the clone the
    Object and Ground entries are filled in first, the derived ones built from the result)."""

    def __init__(self, texts):
        self.texts = texts
        self._object_ids = self._items = self._damages = None

    def text(self, name):
        return self.texts.get(name, '')

    @property
    def object_ids(self):
        """Every object id in our data."""
        if self._object_ids is None:
            self._object_ids = set()
            for t in self.texts.values():
                self._object_ids.update(re.findall(r'<Object\s[^>]*id="([^"]+)"', t))
        return self._object_ids

    @property
    def items(self):
        """{type: id} of every item (an Object with <Item />) in our data, the exporters' our_items()."""
        if self._items is None:
            self._items = {}
            for t in self.texts.values():
                for m in re.finditer(r'<Object\s+([^>]*)>(.*?)</Object>', t, re.S):
                    attrs = dict(DATA_ATTR_RE.findall(m.group(1)))
                    if attrs.get('type') and re.search(r'<Item\s*/>', m.group(2)):
                        self._items[data_hexint(attrs['type'])] = attrs.get('id')
        return self._items

    @property
    def bullet_damage(self):
        """{object type: its first projectile's Damage, '' with MinDamage and MaxDamage}, export_enchantments.py's bullet_damage()."""
        if self._damages is None:
            self._damages = {}
            for t in self.texts.values():
                for m in re.finditer(r'<Object\s+type="([^"]+)"[^>]*>(.*?)</Object>', t, re.S):
                    p = re.search(r'<Projectile[^>]*>(.*?)</Projectile>', m.group(2), re.S)
                    if p:
                        d = re.search(r'<Damage>(\d+)</Damage>', p.group(1))
                        self._damages.setdefault(int(m.group(1), 16), d.group(1) if d else '')
        return self._damages
DATA_VERSION_RE = re.compile(rb'\b\d+\.\d+\.\d+\.\d+\.\d+\b')
DATA_SAMPLE = 60                         # entries a file's profile is chosen on before the full pass
DATA_ITEM_DROP = ['EnchantmentSlots', 'UniqueID', 'feedPower', 'Track', 'DropTradable', 'Rarity']

# the exporters' systematic changes, one profile per exporter family. drop: elements removed; attrs: the entry's own
# attributes kept (null: all); key_display: a DisplayId that is a string-table key ({dyes.X}) is removed; dye_bit: a cloth
# with AnimatedDye gets 0x800000 or'ed into Tex1/Tex2; parts: a sprite too big for its sheet's cells is pointed at the Big
# half our pull put it on; types: Deca's typos the exporter corrected; class: the Class every entry was given. The layout
# (tails keeps the client's own line breaks between children plus two spaces, indent lays the element out afresh two spaces
# a level) and whether the sheets are renamed are chosen per file as well.
DATA_PROFILES = {
    'data': {'drop': [], 'attrs': None, 'key_display': True, 'dye_bit': True, 'parts': False},
    'items': {'drop': DATA_ITEM_DROP, 'attrs': ['type', 'id'], 'key_display': True, 'dye_bit': True, 'parts': True},
    'items_rarity': {'drop': DATA_ITEM_DROP[:-1], 'attrs': ['type', 'id'], 'key_display': True, 'dye_bit': True, 'parts': True},
    'pets': {'drop': ['EnchantmentSlots', 'UniqueID', 'Track', 'DropTradable'], 'attrs': ['type', 'id'], 'key_display': True,
             'dye_bit': False, 'parts': False, 'types': {'0xC6136': '0xC616'}},
    'gravestone': {'drop': ['Gravestone', 'SecretGravestone', 'ItemTier', 'ThemeName', 'Description'], 'attrs': None,
                   'key_display': False, 'dye_bit': False, 'parts': False, 'class': 'GameObject'},
    'emote': {'drop': [], 'attrs': None, 'key_display': False, 'dye_bit': False, 'parts': True, 'builder': 'emote'},
    'raw': {'drop': [], 'attrs': None, 'key_display': False, 'dye_bit': False, 'parts': False},
}
DATA_LAYOUTS = ('tails', 'indent')


def data_version(exalt_dir):
    """The game version the client reports to its server (7.3.0.1.0): the one five-part version in the il2cpp string table.
    exalt_build identifies the install; this names the build for a reader of rules.json and the warnings."""
    try:
        with open(os.path.join(exalt_dir, 'il2cpp_data', 'Metadata', 'global-metadata.dat'), 'rb') as f:
            found = [x.decode() for x in DATA_VERSION_RE.findall(f.read()) if not x.startswith(b'6000.')]
    except OSError:
        return 'unknown'
    return max(set(found), key=found.count) if found else 'unknown'


class DataFlat:
    """Just enough of a FlatBuffers reader for the client's spritesheetf, where every sprite's rect lives."""

    def __init__(self, data):
        self.b = data

    def u32(self, p):
        return struct.unpack_from('<I', self.b, p)[0]

    def i32(self, p):
        return struct.unpack_from('<i', self.b, p)[0]

    def u16(self, p):
        return struct.unpack_from('<H', self.b, p)[0]

    def fields(self, table):
        vt = table - self.i32(table)
        return [self.u16(vt + 4 + 2 * i) for i in range((self.u16(vt) - 4) // 2)]

    def table(self, p):
        return p + self.u32(p)

    def vector(self, p):
        v = p + self.u32(p)
        return [self.table(v + 4 + 4 * i) for i in range(self.u32(v))]

    def string(self, p):
        s = p + self.u32(p)
        return self.b[s + 4:s + 4 + self.u32(s)].decode()


def data_sprite_sizes(data):
    """{sheet: {index: size}} of the still sprites: the longer side of each rect (Exalt stores x, y, height, width)."""
    f = DataFlat(data)
    root = f.table(0)
    sizes = {}
    for g in f.vector(root + f.fields(root)[0]):
        fs = f.fields(g)
        sheet = sizes.setdefault(f.string(g + fs[0]), {})
        for t in f.vector(g + fs[2]):
            tf = f.fields(t)
            if not tf[0]:
                continue
            x, y, h, w = struct.unpack_from('<4f', f.b, t + tf[0])
            index = f.i32(t + tf[3]) if len(tf) > 3 and tf[3] else 0
            sheet.setdefault(index, int(max(w, h)))
    return sizes


class DataClient:
    """The client's XML TextAssets parsed once: every <Object>/<Ground> by (tag, id) and by (tag, type), with the asset
    it came from, and the sprite sizes when a profile needs them. A newer build may hold an id under another type or in
    another asset; the lookups allow for both."""

    def __init__(self, exalt_dir):
        self.build, self.version = exalt_build(exalt_dir), data_version(exalt_dir)
        self.by_id, self.by_type, self.assets, self._sizes, self._sheet = {}, {}, [], None, None
        env = unity_env(exalt_dir)
        for o in unity_objects(env, 'TextAsset'):
            b = text_asset_bytes(o)
            name = o.read().m_Name
            if name == 'spritesheetf':
                self._sheet = b
                continue
            # every XML asset: the object files and the tables the derived entries are built from (equipmentsets, enchantments,
            # forgeProperties ...)
            if not b.lstrip(b'\xef\xbb\xbf \r\n\t').startswith(b'<'):
                continue
            try:
                root = ET.fromstring(b)
            except ET.ParseError as e:
                warn('%s: unreadable XML (%s), skipped' % (name, e))
                continue
            self.assets.append(name)
            if root.tag in ('Objects', 'GroundTypes'):
                for e in root:
                    if e.tag not in DATA_BASE_TAGS or e.get('id') is None:
                        continue
                    self.add(e.tag, e.get('id'), e.get('type'), name, e)
            for indexer in DATA_INDEXERS:
                indexer(self, name, root)

    def add(self, tag, ident, kind, asset, source):
        """File a source for an entry of a tag: by id, and by type when it has one."""
        self.by_id.setdefault((tag, ident), []).append((asset, source))
        if kind:
            self.by_type.setdefault((tag, kind.lower()), []).append((asset, source))

    def candidates(self, tag, ident, kind, asset):
        """The client's elements that may be our entry, the likeliest first: same id (from the asset the marker names
        before any other), then the same type number."""
        found = list(self.by_id.get((tag, ident), ()))
        found += [c for c in self.by_type.get((tag, (kind or '').lower()), ()) if c not in found]
        same_type = lambda s: hasattr(s, 'get') and (s.get('type') or '').lower() == (kind or '').lower()
        found.sort(key=lambda c: (c[0] != asset, not same_type(c[1])))
        return found

    @property
    def sizes(self):
        if self._sizes is None:
            self._sizes = data_sprite_sizes(self._sheet) if self._sheet else {}
            if not self._sizes:
                warn('the client has no spritesheetf: sprites cannot be placed on the Big halves')
        return self._sizes


def data_number(text):
    text = (text or '0').strip()
    return int(text, 16) if text.lower().startswith('0x') else int(text)


def data_sheet_for(sheet, index, rules, client):
    """Where our pull holds a sprite: the sheet renamed, or the Big half its size sent it to (rules['parts'] lists a split
    sheet's parts as [largest sprite that fits, name], ascending)."""
    parts = rules['parts'].get(sheet)
    if parts:
        size = client.sizes.get(sheet, {}).get(index)
        if size is not None:
            for limit, name in parts:
                if size <= limit:
                    return name
            return parts[-1][1]
    return rules['sheets'].get(sheet, sheet)


DATA_TEX_RE = re.compile(r'<File>([^<]*)</File>(\s*)<Index>([^<]*)</Index>')


def data_places_seen(ours, rendered, plain, places):
    """Collect where our pull put a sprite of a split character sheet (pull_sprites --split: the odd sizes go on NAMEBigN or
    NAMESmallN, numbered from 0), from an entry that differs from the client only in such File/Index pairs. rendered is the
    client's entry under the file's rules, plain the same without the renames (the Exalt names the places are keyed on)."""
    if DATA_TEX_RE.sub('<T>', ours) != DATA_TEX_RE.sub('<T>', rendered):
        return
    pairs = list(zip(DATA_TEX_RE.findall(plain), DATA_TEX_RE.findall(rendered), DATA_TEX_RE.findall(ours)))
    if len(pairs) != len(DATA_TEX_RE.findall(ours)):
        return
    for (sheet, _, index), (named, _, _), (part, _, at) in pairs:
        if (named, index) == (part, at):
            continue
        if not re.fullmatch(re.escape(named) + r'(Big|Small)\d+', part):
            return                            # another sheet altogether: an edit, not a placement
    for (sheet, _, index), (named, _, _), (part, _, at) in pairs:
        if (named, index) != (part, at):
            places.setdefault(sheet, {}).setdefault(str(data_number(index)), set()).add((part, at))


def data_render(elem, profile, layout, rename, rules, client, first_indent, eol):
    """One client element as the exporter wrote it: a deep copy with the profile applied, serialised by ElementTree, trailing
    blanks cut. The first line's own indentation is the template's; under the tails layout the lines after it get the same
    two spaces on top of the client's, under indent they are laid out from that indentation two spaces a level."""
    if profile.get('builder') == 'emote':
        return data_render_emote(elem, rules, client, eol)
    e = copy.deepcopy(elem)
    for tag in profile['drop']:
        for d in e.findall(tag):
            e.remove(d)
    if profile['key_display']:
        for d in e.findall('DisplayId'):
            if (d.text or '').startswith('{'):
                e.remove(d)
    if profile['dye_bit'] and e.find('AnimatedDye') is not None:
        for tx in ('Tex1', 'Tex2'):
            if e.findtext(tx):
                e.find(tx).text = '0x%x' % (int(e.findtext(tx), 16) | 0x800000)
    if profile['attrs'] is not None:
        for attr in list(e.attrib):
            if attr not in profile['attrs']:
                del e.attrib[attr]
    if e.get('type') in profile.get('types', {}):
        e.set('type', profile['types'][e.get('type')])
    if profile.get('class') and e.find('Class') is not None:
        e.find('Class').text = profile['class']
    if rename:
        for t in e.iter():
            f = t.find('File')
            if f is None or not f.text:
                continue
            index = t.find('Index')
            place = rules.get('places', {}).get(f.text, {}).get(str(data_number(index.text)) if index is not None else None)
            if place:
                f.text, index.text = place
            elif profile['parts'] and index is not None:
                f.text = data_sheet_for(f.text, data_number(index.text), rules, client)
            else:
                f.text = rules['sheets'].get(f.text, f.text)
    if layout == 'indent':
        for t in e.iter():
            t.tail = None
        ET.indent(e, space='  ', level=len(first_indent) // 2)
    text = ET.tostring(e, encoding='unicode').strip()
    lines = [line.rstrip() for line in text.splitlines()]
    return (eol + (first_indent if layout == 'tails' else '')).join(lines)


def data_render_emote(o, rules, client, eol):
    """An emote as export_emotes.py built it by hand: the item parts in a fixed order, the picture from EmoteTexture on the
    sheet its size belongs to; only a Class Emote object renders."""
    if o.findtext('Class') != 'Emote':
        return None
    tex = o.find('EmoteTexture') if o.find('EmoteTexture') is not None else o.find('Texture')
    if tex is None or not tex.findtext('File') or not tex.findtext('Index'):
        return None

    def texture_xml(sheet, index, indent):
        sheet = data_sheet_for(sheet, index, rules, client)
        return '%s<Texture>\n%s  <File>%s</File>\n%s  <Index>%d</Index>\n%s</Texture>' % (indent, indent, sheet, indent, index, indent)
    name = o.findtext('DisplayId') or o.get('id')
    desc = (o.findtext('Description') or '').replace('&', '&amp;').replace('<', '&lt;')
    lines = ['<Object type="0x%04x" id="%s">' % (int(o.get('type'), 16), o.get('id')), '    <Class>Emote</Class>', '    <Item />',
             '    <SlotType>%s</SlotType>' % (o.findtext('SlotType') or 10), '    <DisplayId>%s</DisplayId>' % name.replace('&', '&amp;')]
    if desc:
        lines.append('    <Description>%s</Description>' % desc)
    lines += ['    <Consumable />', texture_xml(tex.findtext('File'), int(tex.findtext('Index'), 0), '    '),
              '    <BagType>%s</BagType>' % (o.findtext('BagType') or 2), '    <Soulbound />',
              '    <feedPower>%s</feedPower>' % (o.findtext('feedPower') or 1000), '    <Activate>Emote</Activate>',
              '    <Labels>%s</Labels>' % (o.findtext('Labels') or 'MISC_EMOTE')]
    if o.find('SecretEmote') is not None:
        lines.append('    <SecretEmote />')
    anim = o.find('EmoteAnimation')
    if anim is not None:
        lines.append('    <EmoteAnimation prob="%s" period="%s">' % (anim.get('prob', '1'), anim.get('period', '0')))
        for fr in anim.iter('Frame'):
            lines.append('      <Frame time="%s">\n%s\n      </Frame>' % (fr.get('time'), texture_xml(fr.findtext('Texture/File'), int(fr.findtext('Texture/Index'), 0), '        ')))
        lines.append('    </EmoteAnimation>')
    lines.append('  </Object>')
    return '\n'.join(lines).replace('\n', eol)


def data_entry_key(tag, head):
    attrs = dict(DATA_ATTR_RE.findall(head))
    id_key, type_key = DATA_KEYS.get(tag, ('id', 'type'))
    return attrs.get(id_key), attrs.get(type_key) if type_key else None


def data_file_eol(data):
    return '\r\n' if b'\r\n' in data else '\n'


def data_entries(text):
    """(match, tag, id, type, the first line's indentation) for every entry of a file; the indentation precedes the match
    and stays in the template."""
    for m in data_entry_re().finditer(text):
        if m.group(1) is None:
            continue                             # a comment
        ident, kind = data_entry_key(m.group(1), m.group(2))
        line_start = text.rfind('\n', 0, m.start()) + 1
        yield m, m.group(1), ident, kind, text[line_start:m.start()]


def data_render_any(client, ours, name, tag, source, ident, kind, rules, choice, first_indent, eol):
    """A client source as our entry: an Object or Ground under the file's profile, a derived tag by its builder."""
    if tag in DATA_BASE_TAGS:
        return data_render(source, rules['profiles'][choice['profile']], choice['layout'], choice['rename'], rules, client, first_indent, eol)
    return DATA_BUILDERS[tag](client, ours, name, source, ident, kind, first_indent, eol)


def data_reproduce(client, ours, name, rules, tag, ident, kind, raw, first_indent, eol, choice):
    """The asset whose source renders as our entry under the choice (profile, layout, rename), or None."""
    if ident is None or '--' in ident or first_indent.strip():
        return None
    for asset, source in client.candidates(tag, ident, kind, None):
        if data_render_any(client, ours, name, tag, source, ident, kind, rules, choice, first_indent, eol) == raw:
            return asset
    return None


def data_choose(text, client, ours, name, rules, eol):
    """The profile, layout and renaming that reproduce the most of a sample of the file's Object and Ground entries the client
    knows, spread over the file (a file may start with entries of another exporter's); the derived tags render the same under
    every choice."""
    known = [(tag, ident, kind, m.group(0), first_indent) for m, tag, ident, kind, first_indent in data_entries(text)
             if tag in DATA_BASE_TAGS and client.candidates(tag, ident, kind, None)]
    sample = known[::max(1, len(known) // DATA_SAMPLE)]
    best, best_n = {'profile': 'data', 'layout': 'tails', 'rename': True}, -1
    for pname in rules['profiles']:
        for layout in DATA_LAYOUTS:
            for rename in (True, False):
                choice = {'profile': pname, 'layout': layout, 'rename': rename}
                n = sum(1 for tag, ident, kind, raw, fi in sample if data_reproduce(client, ours, name, rules, tag, ident, kind, raw, fi, eol, choice))
                if n > best_n:
                    best, best_n = choice, n
    return best


def data_template(text, client, ours, name, rules, eol, choice, places=None):
    """The template text for one file, with the counts of entries (and their lines) taken from the client and left verbatim.
    With places, a dict to collect the split-sheet placements the misses show instead."""
    out, pos = [], 0
    n_ok = n_bad = l_ok = l_bad = 0
    profile = rules['profiles'][choice['profile']]
    for m, tag, ident, kind, first_indent in data_entries(text):
        raw = m.group(0)
        lines = raw.count('\n') + 1
        hit = data_reproduce(client, ours, name, rules, tag, ident, kind, raw, first_indent, eol, choice)
        out.append(text[pos:m.start()])
        if hit is None:
            cands = client.candidates(tag, ident, kind, None) if places is not None and choice['rename'] and tag in DATA_BASE_TAGS else []
            if cands and not profile.get('builder'):
                rendered = data_render(cands[0][1], profile, choice['layout'], True, rules, client, first_indent, eol)
                plain = data_render(cands[0][1], profile, choice['layout'], False, rules, client, first_indent, eol)
                data_places_seen(raw, rendered, plain, places)
            out.append(raw)
            n_bad += 1
            l_bad += lines
        else:
            out.append('<!--@exalt %s id="%s" type="%s" from="%s" sha="%s" -->' % (tag, ident, kind or '', hit, sha1(raw.encode('utf-8', 'surrogateescape'))[:8]))
            n_ok += 1
            l_ok += lines
        pos = m.end()
    out.append(text[pos:])
    return ''.join(out), n_ok, n_bad, l_ok, l_bad


DATA_PULLS = os.path.join('tools', 'PcapDecode', 'pulled-renames.txt')   # our pulls: 'our name  Exalt sheet  [size:N|big:N]'


def data_pull_lines(repo):
    path = os.path.join(repo, DATA_PULLS)
    if not os.path.exists(path):
        return []
    with open(path, encoding='utf-8') as f:
        return [line.split() for line in f if line.strip()]


def data_sheet_renames(repo, client):
    """{Exalt sheet: our sheet} for the sheets our pulls hold under another name: exalt + a capital where sheets.json has it,
    and the whole-sheet renames pulled-renames.txt lists (entranceEffectsIcons for entranceEffectsObjects)."""
    path = os.path.join(repo, STREAMING, 'Sheets', 'sheets.json')
    names = set()
    if os.path.exists(path):
        with open(path, encoding='utf-8') as f:
            names = set(re.findall(r'"name":\s*"([^"]+)"', f.read()))
    out = {}
    for (tag, _), cands in client.by_id.items():
        if tag not in DATA_BASE_TAGS:
            continue
        for _, e in cands:
            for t in e.iter('File'):
                s = t.text or ''
                target = 'exalt' + s[:1].upper() + s[1:]
                if s and target in names and s not in out:
                    out[s] = target
    for w in data_pull_lines(repo):
        if len(w) == 2 and w[0] != w[1] and w[1] not in out and not re.search(r'(Big|Small)\d+$', w[0]):
            out[w[1]] = w[0]
    return dict(sorted(out.items()))


def data_sheet_parts(repo, renames):
    """{Exalt sheet: [[largest sprite that fits, our sheet], ...]} for the sheets pulled in small cells with the bigger sprites
    on a Big half (pull_sprites --big), from tools/PcapDecode/pulled-renames.txt: 'exaltLofiObjBig16 lofiObj big:8' is the
    half for sprites over 8 on lofiObj, whose own cells take up to 8."""
    halves = {}
    for w in data_pull_lines(repo):
        if len(w) == 3 and w[2].startswith('big:'):
            halves.setdefault(w[1], []).append((int(w[2][4:]), w[0]))
    parts = {}
    for sheet, big in halves.items():
        big.sort()
        rows = [[big[0][0], renames.get(sheet, sheet)]]
        for n, (over, name) in enumerate(big):
            m = re.search(r'(\d+)$', name)
            rows.append([big[n + 1][0] if n + 1 < len(big) else int(m.group(1)) if m else over * 2, name])
        parts[sheet] = rows
    return parts


def data_make(repo, exalt_dir, out_root, data_root=None):
    """Templates for every server/db/data/exalt_*.xml: each entry the client reproduces under the file's profile becomes a
    marker; the rest stays as the file has it. data_root is where those files are read from when it is not the repository: the
    cleaner strips the comments out of the copy's xml and stamps it, and the templates must give back the copy's bytes."""
    client = DataClient(exalt_dir)
    renames = data_sheet_renames(repo, client)
    rules = {'build': client.build, 'version': client.version, 'profiles': DATA_PROFILES, 'sheets': renames, 'parts': data_sheet_parts(repo, renames),
             'places': {}, 'files': {}}
    files, stats = [], {'entries': 0, 'from_client': 0, 'overrides': 0, 'lines_from_client': 0, 'lines_override': 0}
    sources, seen, texts = {}, {}, {}
    if not data_root or not os.path.isdir(os.path.join(data_root, DATA_DIR)):
        data_root = repo                         # a trial run into an empty folder reads the repository's own files
    for path in sorted(glob.glob(os.path.join(data_root, DATA_DIR, '*.xml'))):
        with open(path, 'rb') as f:
            data = f.read()
        text = data.decode('utf-8', 'surrogateescape')
        texts[os.path.basename(path)] = text     # every data file is ours to read; only the exalt_ files get templates
        if os.path.basename(path).startswith('exalt_'):
            sources[path] = (text, data_file_eol(data))
    ours = DataOurs(texts)
    for path, (text, eol) in sources.items():
        name = os.path.basename(path)
        choice = data_choose(text, client, ours, name, rules, eol)
        sources[path] = (text, eol, choice)
        data_template(text, client, ours, name, rules, eol, choice, seen)
    # a placement counts when every entry that shows the sprite agrees on where it went
    for sheet, by_index in seen.items():
        for index, targets in by_index.items():
            if len(targets) == 1:
                rules['places'].setdefault(sheet, {})[index] = list(targets.pop())
    for path, (text, eol, choice) in sources.items():
        name = os.path.basename(path)
        tpl, n_ok, n_bad, l_ok, l_bad = data_template(text, client, ours, name, rules, eol, choice)
        if n_ok:
            rules['files'][name] = choice
        rel = os.path.join(DATA_TPL_DIR, name + '.tpl')
        os.makedirs(os.path.join(out_root, DATA_TPL_DIR), exist_ok=True)
        with open(os.path.join(out_root, rel), 'wb') as f:
            f.write(tpl.encode('utf-8', 'surrogateescape'))
        files.append({'name': name, 'profile': '%s/%s%s' % (choice['profile'], choice['layout'], '' if choice['rename'] else '/norename'),
                      'entries': n_ok + n_bad, 'from_client': n_ok, 'overrides': n_bad, 'lines_from_client': l_ok, 'lines_override': l_bad})
        stats['entries'] += n_ok + n_bad
        stats['from_client'] += n_ok
        stats['overrides'] += n_bad
        stats['lines_from_client'] += l_ok
        stats['lines_override'] += l_bad
    write_json(os.path.join(out_root, DATA_TPL_DIR, 'rules.json'), rules)
    return dict(stats, files=files, build=client.build, version=client.version)


def data_fill(text, name, client, ours, rules, eol, tags, missing, changed):
    """One template's markers of the given tags (None: every tag) replaced by the entries the client gives; a marker nobody
    renders is listed in missing (the file is then not written), one the client has changed since counts in changed[0]."""
    choice = rules['files'].get(name, {'profile': 'data', 'layout': 'tails', 'rename': True})
    out_text, pos = [], 0
    for m in DATA_MARK_RE.finditer(text):
        tag, attrs = m.group(1), dict(DATA_ATTR_RE.findall(m.group(2)))
        if tags is not None and tag not in tags:
            continue
        line_start = text.rfind('\n', 0, m.start()) + 1
        first_indent = text[line_start:m.start()]
        cands = client.candidates(tag, attrs['id'], attrs.get('type'), attrs.get('from'))
        if not cands:
            missing.append('%s: %s %s (%s)' % (name, tag, attrs['id'], attrs.get('type')))
            continue
        render = lambda source: data_render_any(client, ours, name, tag, source, attrs['id'], attrs.get('type'), rules, choice, first_indent, eol)
        rendered = None
        for asset, source in cands:
            r = render(source)
            if r is not None and sha1(r.encode('utf-8', 'surrogateescape'))[:8] == attrs.get('sha'):
                rendered = r
                break
        if rendered is None:
            # Deca changed the entry since the templates were made: take it as this build has it
            changed[0] += 1
            rendered = next((r for r in (render(s) for _, s in cands) if r is not None), None)
            if rendered is None:
                missing.append('%s: %s %s (%s) no longer renders' % (name, tag, attrs['id'], attrs.get('type')))
                continue
        out_text.append(text[pos:m.start()])
        out_text.append(rendered)
        pos = m.end()
    out_text.append(text[pos:])
    return ''.join(out_text)


def data_run(repo, exalt_dir, section, out):
    """Fill every template from the player's client and put the files under server/db/data."""
    tpl_dir = os.path.join(repo, DATA_TPL_DIR)
    rules = read_json(os.path.join(tpl_dir, 'rules.json'))
    client = DataClient(exalt_dir)
    if client.build != rules['build']:
        warn('the data templates were made from Exalt build %s (%s), this client is %s (%s): entries Deca changed since come out as this build has them'
             % (rules['build'], rules.get('version'), client.build, client.version))
    missing, changed = [], [0]
    texts, eols = {}, {}
    for tpl_path in sorted(glob.glob(os.path.join(tpl_dir, 'exalt_*.xml.tpl'))):
        name = os.path.basename(tpl_path)[:-4]
        with open(tpl_path, 'rb') as f:
            data = f.read()
        texts[name] = data.decode('utf-8', 'surrogateescape')
        eols[name] = data_file_eol(data)
    # the clone's other data files ship as they are; the exporters read them too (an enemy only dat31.xml defines)
    others = {}
    for path in glob.glob(os.path.join(repo, DATA_DIR, '*.xml')):
        if not os.path.basename(path).startswith('exalt_'):
            with open(path, 'rb') as f:
                others[os.path.basename(path)] = f.read().decode('utf-8', 'surrogateescape')
    # the Object and Ground entries first, in every file; the derived entries are built from our data as it then stands
    ours = DataOurs(dict(others))
    for pass_tags in (DATA_BASE_TAGS, None):
        for name in sorted(texts):
            texts[name] = data_fill(texts[name], name, client, ours, rules, eols[name], pass_tags, missing, changed)
        ours = DataOurs(dict(others, **texts))
    lost_files = {m.split(':', 1)[0] for m in missing}
    for name in sorted(texts):
        if name not in lost_files:
            out.put(os.path.join(DATA_DIR, name), texts[name].encode('utf-8', 'surrogateescape'))
    changed = changed[0]
    if changed:
        warn('%d data entries differ from Exalt build %s (%s), which the templates were made from; they are as this client has them' % (changed, rules['build'], rules.get('version')))
    if missing:
        die('the Exalt client is missing %d entries the data needs; their files were not written:\n  ' % len(missing) + '\n  '.join(missing[:50]) + ('\n  ...' if len(missing) > 50 else ''))

# --- section: data_sets
"""Derived entries the small exporters wrote straight from the client's tables (tools/PcapDecode/export_item_extras.py,
export_enchantments.py's slots and soulbound rows, export_realmscore.py, enemy_audit.py --exp, and the HelperDialog cards copied
by hand): an equipment set as Exalt has it, an item's feed power, collection badge and forge dismantle yield on one line, an item's
enchantment slots, a boss's soulbound dust, an enemy's realm score or XP, an object's helper card."""
from xml.sax.saxutils import quoteattr


SETS_RARITIES = ('common', 'rare', 'legendary', 'mythical')
SETS_DUST = {'greenDust': 'green', 'redDust': 'red', 'purpleDust': 'purple'}
SETS_DEFAULT_POOL = 'Default Enchantment Pool'
SETS_OLD_RE = re.compile(r'^(old|legacy)', re.I)


def sets_lines(lines, eol):
    return eol.join(lines)


# --- EquipmentSet: the client's equipmentsets table, each set laid out afresh (ET.indent at level 1), as it is

def sets_index_equipment(client, asset, root):
    if root.tag == 'EquipmentSets':
        for e in root.findall('EquipmentSet'):
            if e.get('id') is not None:
                client.add('EquipmentSet', e.get('id'), e.get('type'), asset, e)


def sets_equipment_set(client, ours, name, source, ident, kind, first_indent, eol):
    e = copy.deepcopy(source)
    ET.indent(e, '  ', level=1)
    return ET.tostring(e, encoding='unicode').rstrip().replace('\n', eol)


# --- ItemExtra: collectionIcon and <feedPower> off the item's objects (every file but the test ones; equip*.xml after the rest,
# equip.xml last, so the live item wins) and the forge's DismantleRequirements of forgeProperties.xml

def sets_asset_rank(asset):
    """export_item_extras.py's file order: the other files, then equip* and equip.xml last; a later file's values win."""
    return (asset.startswith('equip'), asset == 'equip', asset)


def sets_index_extras(client, asset, root):
    extras = client.__dict__.setdefault('sets_extras', {})      # type: [(rank, collectionIcon or None, feedPower or None)]
    dismantle = client.__dict__.setdefault('sets_dismantle', {})
    if root.tag == 'Objects':
        if not (asset.startswith('equip') or 'test' not in asset.lower()):
            return
        for o in root.iter('Object'):
            if not o.get('type'):
                continue
            fp = o.find('feedPower')
            if o.get('collectionIcon') or fp is not None:
                try:
                    t = data_hexint(o.get('type'))
                except ValueError:
                    continue
                extras.setdefault(t, []).append((sets_asset_rank(asset), o.get('collectionIcon'), (fp.text or '').strip() if fp is not None else None))
                client.add('ItemExtra', o.get('id'), o.get('type'), asset, t)
        for fp in root.iter('ForgeProperties'):
            req = fp.find('DismantleRequirements')
            if not fp.get('type') or fp.find('CanDismantle') is None or req is None:
                continue
            try:
                t = data_hexint(fp.get('type'))
            except ValueError:
                continue
            for r in SETS_RARITIES:
                if int(req.get(r, '0')) > 0:
                    dismantle.setdefault(t, {})['dismantle' + r.capitalize()] = req.get(r)
            client.add('ItemExtra', fp.get('id'), fp.get('type'), asset, t)


def sets_item_extra(client, ours, name, source, ident, kind, first_indent, eol):
    t = source
    attrs = {}
    for rank, icon, fp in sorted(client.__dict__.get('sets_extras', {}).get(t, []), key=lambda x: x[0]):
        if icon:
            attrs['collectionIcon'] = icon
        if fp is not None:
            attrs['feedPower'] = fp
    attrs.update(client.__dict__.get('sets_dismantle', {}).get(t, {}))
    if not attrs:
        return None
    return '<ItemExtra type="0x%04x" id=%s%s />' % (t, quoteattr(ident), ''.join(' %s="%s"' % kv for kv in attrs.items()))


# --- SoulboundDust: a boss's <SoulboundDust> lines (one per dust kind), under our id; an old-Realm enemy of ours takes Exalt's
# "New X" dust when Exalt's X has none (export_enchantments.py soulbound())

def sets_index_dust(client, asset, root):
    if root.tag == 'Objects':
        for o in root.iter('Object'):
            if o.get('id') and o.findall('SoulboundDust'):
                client.add('SoulboundDust', o.get('id'), None, asset, o)
                if o.get('id').startswith('New '):
                    client.add('SoulboundDust', o.get('id')[4:], None, asset, o)


def sets_soulbound_dust(client, ours, name, source, ident, kind, first_indent, eol):
    if source.get('id') != ident and any(s.get('id') == ident for _, s in client.by_id.get(('SoulboundDust', ident), ())):
        return None                              # Exalt's X has dust itself: "New X" does not stand in for it
    for e in source.findall('SoulboundDust'):
        if SETS_DUST.get((e.text or '').strip(), 'green') != kind:
            continue
        attrs = ''.join(' %s="%s"' % (k, e.get(k)) for k in ('threshold', 'prob', 'dustMin', 'dustMax', 'seasonalBonus') if e.get(k) is not None)
        return '<SoulboundDust id="%s" dust="%s"%s />' % (data_esc(ident), kind, attrs)
    return None


# --- EnchantmentSlots: Exalt's <EnchantmentSlots> line of the item with our id, with its defaults filled in and the pool checked
# against enchantmentLists (export_enchantments.py slots())

def sets_index_slots(client, asset, root):
    if root.tag == 'EnchantmentLists':
        client.__dict__.setdefault('sets_pools', set()).update(l.get('id') for l in root.iter('EnchantmentList'))
    elif root.tag == 'Objects':
        for o in root.iter('Object'):
            if o.get('id') and o.find('EnchantmentSlots') is not None:
                client.add('EnchantmentSlots', o.get('id'), None, asset, o)


def sets_enchantment_slots(client, ours, name, source, ident, kind, first_indent, eol):
    a = dict(source.find('EnchantmentSlots').attrib)
    if 'maxNumber' in a:
        # the six Void weapons keep the 2023 line (maxNumber, dropMin): no dustType, and a pool enchantmentLists lacks. The dust is
        # the wiki's T13-T14 purple, the pool the default, the only one Exalt's client could resolve
        labels = [w.strip() for w in (source.findtext('Labels') or '').split(',') if w.strip()]
        if 'dustType' not in a and ('T13' in labels or 'T14' in labels):
            a['dustType'] = 'purpleDust'
        if a.get('enchantmentList') not in client.__dict__.get('sets_pools', set()):
            a['enchantmentList'] = SETS_DEFAULT_POOL
    dust = SETS_DUST.get(a.get('dustType'), 'green')
    return ('<EnchantmentSlots type="0x%04x" id="%s" slotChance="%s" forgeSlotMod="%s" seasonalSlotMod="%s" dust="%s" dustAmounts="%s" list="%s" />'
            % (data_hexint(kind), data_esc(ident), a.get('slotChance', '0.5,0.375,0.25,0.125'), a.get('forgeSlotMod', '0.8'),
               a.get('seasonalSlotMod', '1.05'), dust, a.get('dustAmounts', '50,65,80,100'), data_esc(a.get('enchantmentList', SETS_DEFAULT_POOL))))


# --- HelperDialog: the object's card, keyed by our (and Exalt's) object id, its attributes and text as Exalt has them

def sets_index_helper(client, asset, root):
    if root.tag == 'Objects':
        for o in root.iter('Object'):
            if o.get('id') and o.find('HelperDialog') is not None:
                client.add('HelperDialog', o.get('id'), None, asset, o)


def sets_helper_dialog(client, ours, name, source, ident, kind, first_indent, eol):
    h = source.find('HelperDialog')
    attrs = ''.join(' %s="%s"' % (k, data_esc(v)) for k, v in h.attrib.items())
    return '<HelperDialog id="%s"%s>%s</HelperDialog>' % (data_esc(ident), attrs, data_esc((h.text or '').strip()))


# --- Enemy: one tag, several files. exalt_enemy_realmscore.xml: Exalt's <RealmScore> and its biome, by our id or Exalt's "New X",
# the first current (not old*/legacy*) definition kept; exalt_enemy_exp.xml: Exalt's <Exp> the same way. The player-stat and
# shot-start files' Enemy lines register their own builders in SETS_ENEMY by file name.

SETS_ENEMY = {}


def sets_index_enemy(client, asset, root):
    if root.tag != 'Objects' or SETS_OLD_RE.match(asset):
        return
    score = client.__dict__.setdefault('sets_realmscore', {})
    exp = client.__dict__.setdefault('sets_exp', {})
    for e in root.iter('Object'):
        if e.get('id') is None or e.find('Enemy') is None:
            continue
        enc = e.find('Encounter')
        if enc is not None and enc.get('oldRealmOnly'):
            continue
        rs = e.find('RealmScore')
        if rs is not None:
            score.setdefault(e.get('id'), (rs.text, rs.get('biome')))
        x = e.find('Exp')
        if x is not None and (x.text or '').strip():
            exp.setdefault(e.get('id'), (x.text or '').strip())
        for ident in {e.get('id'), e.get('id')[4:] if e.get('id').startswith('New ') else e.get('id')}:
            client.add('Enemy', ident, None, asset, e)


def sets_enemy(client, ours, name, source, ident, kind, first_indent, eol):
    if name in SETS_ENEMY:
        return SETS_ENEMY[name](client, ours, name, source, ident, kind, first_indent, eol)
    if name == 'exalt_enemy_realmscore.xml':
        table = client.__dict__.get('sets_realmscore', {})
        v = table.get('New ' + ident) or table.get(ident)
        if v is None:
            return None
        return '<Enemy type="%s" id=%s score="%s"%s />' % (kind, quoteattr(ident), v[0], ' biome="%s"' % v[1] if v[1] else '')
    if name == 'exalt_enemy_exp.xml':
        table = client.__dict__.get('sets_exp', {})
        v = table.get('New ' + ident) or table.get(ident)
        if v is None:
            return None
        try:
            v = str(int(v)) if float(v).is_integer() else v
        except ValueError:
            pass
        return '<Enemy type="%s" id=%s exp="%s" />' % (kind, quoteattr(ident), v)
    return None


data_register('EquipmentSet', sets_equipment_set, sets_index_equipment)
data_register('ItemExtra', sets_item_extra, sets_index_extras)
data_register('SoulboundDust', sets_soulbound_dust, sets_index_dust, ('id', 'dust'))
data_register('EnchantmentSlots', sets_enchantment_slots, sets_index_slots)
data_register('HelperDialog', sets_helper_dialog, sets_index_helper)
data_register('Enemy', sets_enemy, sets_index_enemy)

# --- section: data_enchant
"""Derived entries of exalt_enchantments.xml (tools/PcapDecode/export_enchantments.py): one <Enchantment> per Exalt group from the
client's enchantments table, its levels side by side and its Mutators turned into our effect kinds, and the pools of
enchantmentLists as they are, each row also given our type. The types are ours: the marker keeps them, nothing computes them."""

ENCHANT_STATS = ['MAXHP', 'MAXMP', 'ATT', 'DEF', 'SPD', 'VIT', 'WIS', 'DEX']
# the triggered tags the server runs from an enchantment, and the effects it runs (export_enchantments.py's PROC_* sets)
ENCHANT_PROC_FAMILIES = {'AddOnPlayerShootActivate': 'OnPlayerShootActivate', 'AddOnPlayerHitActivate': 'OnPlayerHitActivate',
                         'AddOnPlayerAbilityActivate': 'OnPlayerAbilityActivate', 'AddOnEnemyHitActivate': 'OnEnemyHitActivate'}
ENCHANT_PROC_EFFECTS = {'StatBoostSelf', 'Heal', 'Magic', 'ConditionEffectSelf', 'BulletCreate'}
ENCHANT_PROC_EFFECTS_READ = {'Lightning', 'PoisonGrenade', 'DamageMultAura', 'BulletNova', 'SpawnCreep', 'Pet'}
ENCHANT_ACTIVATE_ATTRS = {'aoeActivationCount', 'aoeArmorPierce', 'decrDamage', 'statModPerTarget', 'statModRadius', 'wisDamageBase',
                          'damageBoost', 'statModDamageBoost', 'statModImpactDamage'}
ENCHANT_PROC_ATTRS = {'amount', 'aoeDamage', 'aoeMaxTargets', 'aoeRange', 'aoeTime', 'arcDegrees', 'arcGap', 'attackType', 'color',
                      'condDuration', 'condEffect', 'cooldown', 'damage', 'damageThreshold', 'duration', 'effect', 'gapAngle', 'gapTiles',
                      'impactDamage', 'maxDistance', 'maxTargets', 'minDistance', 'mult', 'numShots', 'offsetAngle', 'proc', 'radius',
                      'range', 'scalingStat', 'statModDamage', 'statModNumShots', 'statModScalingMin', 'targetMouse', 'targetMouseRange',
                      'throwTime', 'totalDamage', 'type', 'hpMinRelative', 'objectId', 'lifeTime', 'maxSpawnDistance', 'summonCost',
                      'posJitter'}
ENCHANT_ROMAN = r'\s+(I|II|III|IV)$'
ENCHANT_MARK_RE = re.compile(r'<!--@exalt Enchantment id="([^"]*)" type="([^"]*)"')
ENCHANT_ENTRY_RE = re.compile(r'<Enchantment\s([^>]*)>')


def enchant_num(x):
    """1.0500000000000003 -> '1.05': the per-level amounts as Exalt writes them."""
    return f'{round(float(x), 6):g}'


def enchant_words(text):
    return [w.strip() for w in (text or '').split(',') if w.strip()]


def enchant_per_level(values):
    return values[0] if len(set(values)) == 1 else ','.join(values)


def enchant_effect(els, damages, object_ids):
    """export_enchantments.py effect(): one Mutator at every level as our <Effect>, (attributes, child element or None)."""
    first = els[0]
    tag, what = first.tag, (first.text or '').strip()
    num, per_level = enchant_num, enchant_per_level
    a = lambda k: [num(e.get(k, '0')) for e in els]
    if tag == 'ActivateOnEquip':
        stat = first.get('stat', '')
        if what == 'IncrementStat' and stat in ENCHANT_STATS:
            return dict(kind='Stat', stat=stat, amounts=','.join(a('amount'))), None
        if what == 'IncrementStat' and stat == 'SUMMONPOWER':
            return dict(kind='SummonPower', amounts=','.join(a('amount'))), None
        if what == 'BonusStatRelative' and stat in ENCHANT_STATS and first.get('statRelativeTo') in ENCHANT_STATS:
            of = first.get('statRelativeTo')
            if of == stat:
                return dict(kind='Relative', stat=stat, amounts=','.join(a('amount'))), None
            return dict(kind='Conversion', stat=stat, of=of, amounts=','.join(a('amount'))), None
        simple = {'LootBonus': 'LootBonus', 'XPBonus': 'XpBonus', 'DustBonus': 'DustBonus'}
        if what in simple:
            return dict(kind=simple[what], amounts=','.join(a('amount'))), None
        if what == 'FlatRegen' and stat in ('HP', 'MP'):
            return dict(kind='LifeRegen' if stat == 'HP' else 'ManaRegen', amounts=','.join(a('amount'))), None
        if what == 'PercentageRegen' and stat in ('HP', 'MP'):
            return dict(kind='LifeRegenPercent' if stat == 'HP' else 'ManaRegenPercent', amounts=','.join(num(float(x) * 100) for x in a('amount'))), None
        if what == 'StatModMult':
            return dict(kind='StatModMult', amounts=','.join(num((float(x) - 1) * 100) for x in a('amount'))), None
        if what == 'DamageMultSelf':
            return dict(kind='DamageResistance', amounts=','.join(num((1 - float(x)) * 100) for x in a('mult'))), None
    mults = {'MultiplyMinDamage': 'WeaponDamage', 'MultiplyRateOfFire': 'FireRate', 'MultiplyLifetimeMS': 'ProjectileLifetime',
             'MultiplySpeed': 'ProjectileSpeed'}
    whole = first.get('projectileId', '-1') == '-1' and first.get('subAttackIndex', '-1') == '-1'
    if tag in mults and whole:
        return dict(kind=mults[tag], amounts=','.join(num((float(e.text) - 1) * 100) for e in els)), None
    if tag == 'MultiplyMPCost':
        return dict(kind='MpCost', amounts=','.join(num((1 - float(e.text)) * 100) for e in els)), None
    if tag in ('SetSubAttack', 'AddSubAttack'):
        child = ET.Element(tag, {k: per_level([e.get(k, '') for e in els]) for k in first.attrib})
        child.text = per_level([(e.text or '').strip() for e in els])
        return dict(kind='SubAttack'), child
    if tag in ('MultiplySize', 'MultiplyLifetimeMS'):
        child = ET.Element(tag, {k: per_level([e.get(k, '') for e in els]) for k in first.attrib})
        child.text = per_level([(e.text or '').strip() for e in els])
        return dict(kind='ShotSize' if tag == 'MultiplySize' else 'ShotLifetime',
                    amounts=','.join(num((float(e.text) - 1) * 100) for e in els)), child
    # a shot or summon our data lacks waits under kind "Exalt", so the effect depends on our other files, not the client alone
    shot_known = what not in ('BulletCreate', 'BulletNova') or all(int(e.get('type', '0'), 0) in damages for e in els)
    shot_known &= what not in ('SpawnCreep', 'Pet') or all(e.get('objectId') in object_ids for e in els)
    inert = lambda v: v.strip().lower() in ('0', '0.0', 'false', '') or (re.match(r'^[\d.]+$', v.strip()) and float(v) >= 99999)
    known = lambda k: k in ENCHANT_PROC_ATTRS or (what in ('Lightning', 'PoisonGrenade') and k in ENCHANT_ACTIVATE_ATTRS)
    read = what in ENCHANT_PROC_EFFECTS or (what in ENCHANT_PROC_EFFECTS_READ and all(known(k) or inert(v) for e in els for k, v in e.attrib.items()))
    if tag in ENCHANT_PROC_FAMILIES and read and shot_known:
        attrs = {k: per_level([e.get(k, '') for e in els]) for k in first.attrib}
        fixed = [damages.get(int(e.get('type', '0'), 0), '') for e in els] if what == 'BulletCreate' else []
        if what == 'BulletCreate' and 'damage' not in attrs and all(fixed):
            attrs['damage'] = per_level(fixed)
        amounts = [e.get('amount') or num(float(e.get('proc', '1')) * 100) for e in els]
        child = ET.Element(ENCHANT_PROC_FAMILIES[tag], attrs)
        child.text = what
        return dict(kind='Proc', amounts=','.join(num(x) for x in amounts)), child
    child = ET.Element(tag, {k: per_level([e.get(k, '') for e in els]) for k in first.attrib})
    child.text = per_level([(e.text or '').strip() for e in els]) if what else None
    return dict(kind='Exalt'), child


# --- Enchantment: a group of Exalt ids (Attack_Bonus_1 to _4; a group of one is level 1), keyed by the group id and our type

def enchant_index(client, asset, root):
    if root.tag != 'Enchantments':
        return
    groups = {}
    for e in root.iter('Enchantment'):
        m = re.match(r'^(.*)_([1-4])$', e.get('id', ''))
        g, level = (m.group(1), int(m.group(2))) if m else (e.get('id', ''), 1)
        groups.setdefault(g, {})[level] = e
    for g, levels in groups.items():
        client.add('Enchantment', g, None, asset, levels)


def enchant_enchantment(client, ours, name, source, ident, kind, first_indent, eol):
    if not isinstance(source, dict) or not kind:
        return None
    els = [source[k] for k in sorted(source)]
    names = [re.sub(ENCHANT_ROMAN, '', (e.findtext('DisplayId') or '').strip()) if len(els) > 1 else (e.findtext('DisplayId') or '').strip() for e in els]
    title = max(set(names), key=names.count)
    labels = []
    for e in els:
        for w in enchant_words(e.findtext('EnchantmentLabels')):
            if not re.match(r'^TIER\d$', w) and w not in labels:
                labels.append(w)
    attrs = dict(type=kind, id=title, exaltId=ident, labels=','.join(labels),
                 incompatible=els[0].findtext('IncompatibleWithEnchantmentLabels') or '',
                 items=els[0].findtext('CompatibleWithItemLabels') or '')
    if els[0].findtext('IncompatibleWithItemLabels'):
        attrs['itemsNot'] = els[0].findtext('IncompatibleWithItemLabels')
    if els[0].findtext('IncompatibleWithItemIds'):
        attrs['itemIdsNot'] = els[0].findtext('IncompatibleWithItemIds')
    attrs['weights'] = ','.join(enchant_num(e.findtext('Weight') or '0') for e in els)
    add = [enchant_num(e.findtext('PowerLevelAdd') or '0') for e in els]
    mult = [enchant_num(e.findtext('PowerLevelMult') or '1') for e in els]
    if any(x != '0' for x in add):
        attrs['powerAdd'] = ','.join(add)
    if any(x != '1' for x in mult):
        attrs['powerMult'] = ','.join(mult)
    sheets = {e.findtext('Texture/File') for e in els}
    if len(sheets) == 1 and None not in sheets:
        attrs['iconSheet'] = sheets.pop()
        attrs['icons'] = ','.join(str(int(e.findtext('Texture/Index'), 0)) for e in els)
    attr_text = lambda d: ' '.join(f'{k}="{data_esc(v)}"' for k, v in d.items())
    lines = ['<Enchantment ' + attr_text(attrs) + '>']
    muts = [list(e.find('Mutators') if e.find('Mutators') is not None else []) for e in els]
    damages, object_ids = ours.bullet_damage, ours.object_ids
    seen_damage = False
    for j in range(min(len(m) for m in muts)):
        col = [m[j] for m in muts]
        if col[0].tag == 'MultiplyMaxDamage' and seen_damage:
            continue                             # the Min and Max pair with one factor: a single WeaponDamage
        seen_damage |= col[0].tag == 'MultiplyMinDamage'
        eattrs, child = enchant_effect(col, damages, object_ids)
        if child is None:
            lines.append(f'    <Effect {attr_text(eattrs)} />')
        else:
            inner = attr_text(child.attrib)
            text = child.text if child.text is not None else ''
            lines.append(f'    <Effect {attr_text(eattrs)}>')
            lines.append(f'      <{child.tag}' + (' ' + inner if inner else '') + (f'>{data_esc(text)}</{child.tag}>' if text else ' />'))
            lines.append('    </Effect>')
    for k, e in enumerate(els, 1):
        lines.append(f'    <Description level="{k}">{data_esc((e.findtext("Description") or "").strip())}</Description>')
    lines.append('  </Enchantment>')
    return '\n'.join(lines).replace('\n', eol)    # the exporter wrote with newline='\r\n': a line break in Deca's text too


# --- EnchantmentList: a pool as Exalt has it, each row's group id also given as our type (read from the Enchantment entries, filled
# or still markers in the clone); a row whose group has no type of ours is left out, as the exporter did

def enchant_index_lists(client, asset, root):
    if root.tag == 'EnchantmentLists':
        for lst in root.iter('EnchantmentList'):
            if lst.get('id') is not None:
                client.add('EnchantmentList', lst.get('id'), None, asset, lst)


def enchant_types(ours):
    text = ours.text('exalt_enchantments.xml')
    by_id = {g: t for g, t in ENCHANT_MARK_RE.findall(text)}
    for head in ENCHANT_ENTRY_RE.findall(text):
        attrs = dict(DATA_ATTR_RE.findall(head))
        if attrs.get('exaltId') and attrs.get('type'):
            by_id.setdefault(attrs['exaltId'], attrs['type'])
    return by_id


def enchant_list(client, ours, name, source, ident, kind, first_indent, eol):
    if getattr(source, 'tag', None) != 'EnchantmentList':
        return None
    by_id = enchant_types(ours)
    lines = [f'<EnchantmentList id="{data_esc(source.get("id"))}">']
    for r in source:
        a = dict(r.attrib)
        if 'id' in a:
            if a['id'] not in by_id:
                continue
            a['enchantment'] = by_id[a['id']]
        lines.append(f'    <{r.tag} ' + ' '.join(f'{k}="{data_esc(v)}"' for k, v in a.items()) + ' />')
    lines.append('  </EnchantmentList>')
    return '\n'.join(lines).replace('\n', eol)


data_register('Enchantment', enchant_enchantment, enchant_index, ('exaltId', 'type'))
data_register('EnchantmentList', enchant_list, enchant_index_lists, ('id', None))

# --- section: data_forge
"""Derived entries of the forge and the player stats (tools/PcapDecode/export_forge.py, export_player_stats.py): an item's forge
recipe on one line from forgeProperties, the client's PlayerStat counters with each dungeon's portal, the KillStat counters and
last-boss flag of every enemy our data has, and the FameBonus rows the death fame is computed from."""
from xml.sax.saxutils import quoteattr


FORGE_MATERIALS = ('common', 'rare', 'legendary', 'mythical')


# --- Recipe: one ForgeProperties under our item's id; the first entry for a number wins, as in Exalt's client

def forge_index(client, asset, root):
    first = client.__dict__.setdefault('forge_first', {})
    for fp in root.iter('ForgeProperties'):
        try:
            kind = data_hexint(fp.get('type'))
        except ValueError:
            continue
        first.setdefault(kind, fp)
        client.add('Recipe', fp.get('id'), '0x%04x' % kind, asset, fp)


def forge_amounts(e):
    """'c,r,l,m' of a requirement element, or '' when all are 0."""
    if e is None:
        return ''
    v = [int(e.get(m) or 0) for m in FORGE_MATERIALS]
    return ','.join(map(str, v)) if any(v) else ''


def forge_recipe(client, ours, name, source, ident, kind, first_indent, eol):
    fp = source
    k = data_hexint(fp.get('type'))
    if client.__dict__.get('forge_first', {}).get(k) is not fp or ours.items.get(k) is None:
        return None
    attrs = [('type', '0x%04x' % k), ('id', ours.items[k])]
    flags = [f for f, tag in (('dismantle', 'CanDismantle'), ('craft', 'CanCraft'), ('blueprint', 'BlueprintRequired'),
                              ('ingredient', 'Ingredient')) if fp.find(tag) is not None]
    if flags:
        attrs.append(('can', ','.join(flags)))
    for key, tag in (('gives', 'DismantleRequirements'), ('costs', 'CraftRequirements')):
        v = forge_amounts(fp.find(tag))
        if v:
            attrs.append((key, v))
    for key, tag in (('forgefire', 'ForgefireCost'), ('dismantleForgefire', 'ForgefireDismantle')):
        fire = int(fp.findtext(tag) or 0)
        if fire:
            attrs.append((key, str(fire)))
    tab = fp.findtext('ForgeTab')
    if tab is not None:
        attrs.append(('tab', tab))
    labels = ['%s:%s' % (e.text.strip(), e.get('amount') or 1) for e in fp.findall('RequireDismantleWithLabel') if e.text]
    if labels:
        attrs.append(('labels', ';'.join(labels)))
    items = ['%s:%s' % (e.text.strip(), e.get('quantity') or 1) for e in fp.findall('RequiredItem') if e.text]
    if items:
        attrs.append(('items', ';'.join(items)))
    hide = fp.findtext('HideItemsWithLabels')
    if hide:
        attrs.append(('hide', hide.strip()))
    desc = next((d.text for d in fp.findall('Description') if d.text), None)
    if desc:
        attrs.append(('desc', desc.strip()))
    return '<Recipe ' + ' '.join('%s=%s' % (k, quoteattr(v)) for k, v in attrs) + ' />'


# --- PlayerStat, FameBonus and the player-stat Enemy lines: the exporter read the client's xml files in name order, so each
# asset's share is filed here and the tables are put together on first use

def pstats_index(client, asset, root):
    files = client.__dict__.setdefault('pstats_files', [])
    stats, portals, enemies = [], [], []
    for stat in root.iter('PlayerStat'):
        stats.append(stat)
        client.add('PlayerStat', stat.get('id'), None, asset, stat)
    for obj in root.iter('Object'):
        oid = obj.get('id') or ''
        dungeon = (obj.findtext('DungeonName') or '').strip().lower()
        if obj.findtext('Class') == 'Portal' and dungeon:
            portals.append((dungeon, oid, (obj.findtext('DisplayId') or oid).strip()))
        if oid and (obj.find('.//KillStat') is not None or obj.find('EventChestBoss') is not None):
            enemies.append(obj)
            client.add('Enemy', oid, None, asset, obj)
    for b in root.iter('FameBonus'):
        if b.get('id'):
            client.add('FameBonus', b.get('id').strip(), None, asset, b)
    if stats or portals or enemies:
        files.append((asset + '.xml', stats, portals, enemies))
    client.__dict__.pop('pstats_tables', None)


def pstats_tables(client):
    """(names {lower id: id}, portals {dungeon: (id, name)}, enemies [Exalt object in the exporter's order])."""
    t = client.__dict__.get('pstats_tables')
    if t is None:
        names, portals, enemies = {}, {}, []
        for _, stats, ports, objs in sorted(client.__dict__.get('pstats_files', []), key=lambda f: f[0]):
            for s in stats:
                names[s.get('id').lower()] = s.get('id')
            for dungeon, oid, display in ports:
                portals.setdefault(dungeon, (oid, display))
            enemies += objs
        t = client.__dict__['pstats_tables'] = (names, portals, enemies)
    return t


def pstats_stat(client, ours, name, source, ident, kind, first_indent, eol):
    s = source
    attrs = ' '.join('%s="%s"' % (k, data_esc(s.get(k) or '')) for k in ('id', 'index', 'displayName', 'displayOnDeath', 'dungeonId'))
    portal = pstats_tables(client)[1].get((s.get('dungeonId') or '').strip().lower())
    if portal:
        attrs += ' portal="%s" portalName="%s"' % (data_esc(portal[0]), data_esc(portal[1]))
    return '<PlayerStat %s />' % attrs


def pstats_enemy(client, ours, name, source, ident, kind, first_indent, eol):
    names, _, enemies = pstats_tables(client)
    oid = (source.get('id') or '').lower()
    known = client.__dict__.get('pstats_ours')
    if known is None or known[0] is not ours:
        # our object ids, but for this file's own lines (the exporter read every file but its own)
        known = client.__dict__['pstats_ours'] = (ours, {i.lower() for i in ours.object_ids})
    if oid not in known[1]:
        return None
    # the first definition in the exporter's order with a KillStat or EventChestBoss is the one written
    first = next((o for o in enemies if (o.get('id') or '').lower() == oid), None)
    if first is not source:
        return None
    kills = [names[k.get('stat').lower()] for k in source.iter('KillStat') if (k.get('stat') or '').lower() in names]
    extra = ' dungeonBoss="true"' if source.find('EventChestBoss') is not None else ''
    return '<Enemy id="%s" killStats="%s"%s />' % (data_esc(source.get('id')), ','.join(dict.fromkeys(kills)), extra)


def pstats_bonus(client, ours, name, source, ident, kind, first_indent, eol):
    b, names = source, pstats_tables(client)[0]
    conds = []
    for c in b.findall('Condition'):
        if c.text == 'StatValue':
            stat = names.get((c.get('stat') or '').lower())
            if stat is None:
                return None
            conds.append('%s>=%s' % (stat, c.get('threshold')))
        elif c.text == 'MaxedStat':
            conds.append('max:%s' % c.get('stat'))
        else:
            conds.append(c.text)
    repeat = b.findtext('MaxRepeatCount') if b.findtext('Repeatable') == 'true' else ''
    fields = [('id', b.get('id')), ('group', b.findtext('DisplayGroup')), ('category', b.findtext('DisplayCategory')),
              ('name', b.findtext('DisplayName')), ('absolute', b.findtext('AbsoluteBonus')),
              ('relative', b.findtext('RelativeBonus') or ''), ('repeat', repeat or ''),
              ('desc', b.findtext('Description') or ''), ('conditions', ','.join(conds))]
    fields = [(k, (v or '').strip()) for k, v in fields]      # Exalt has an id with a stray carriage return
    return '<FameBonus %s />' % ' '.join('%s="%s"' % (k, data_esc(v)) for k, v in fields if v != '' or k in ('id', 'conditions'))


data_register('Recipe', forge_recipe, forge_index)
data_register('PlayerStat', pstats_stat, pstats_index)
data_register('FameBonus', pstats_bonus)
SETS_ENEMY['exalt_player_stats.xml'] = pstats_enemy

# --- section: data_styles
"""Derived entries: exalt_arcane_styles.xml's <Style> lines, Exalt's Arcane Styles as its shaders.xml has them (the style items,
Activate Shader): the item's type and id, the Customize Character category its effects make, its icon on our exaltLofiObj3 sheet
and its effect elements as they are."""

STYLES_EFFECTS = ('Pulse', 'InnerGlow', 'Hologram', 'Flipbook', 'Scroller')
STYLES_SHEETS = {'lofiObj3': 'exaltLofiObj3'}


def styles_category(effects):
    """Exalt's filter enum from the effects: a Pulse with an InnerGlow is Pulse and Glow."""
    tags = [e.tag for e in effects]
    if 'Pulse' in tags and 'InnerGlow' in tags:
        return 'Pulse and Glow'
    return {'InnerGlow': 'Inner Glow'}.get(tags[0], tags[0])


def styles_index(client, asset, root):
    if root.tag == 'Objects':
        for o in root.iter('Object'):
            if o.get('id') and (o.findtext('Activate') or '').strip() == 'Shader':
                client.add('Style', o.get('id'), o.get('type'), asset, o)


def styles_style(client, ours, name, source, ident, kind, first_indent, eol):
    effects = [e for e in source if e.tag in STYLES_EFFECTS]
    if source.get('id') != ident or not effects:
        return None
    sheet = (source.findtext('Texture/File') or '').strip()
    lines = ['<Style type="%s" id="%s" category="%s">' % (source.get('type'), data_esc(ident), styles_category(effects)),
             '    <Texture><File>%s</File><Index>%s</Index></Texture>' % (STYLES_SHEETS.get(sheet, sheet), (source.findtext('Texture/Index') or '').strip())]
    for e in effects:
        attrs = ''.join(' %s="%s"' % (k, data_esc(v)) for k, v in e.attrib.items())
        lines.append('    <%s%s>%s</%s>' % (e.tag, attrs, data_esc((e.text or '').strip()), e.tag))
    lines.append('  </Style>')
    return eol.join(lines)


data_register('Style', styles_style, styles_index)

# --- section: data_wardrobe
"""Derived entries of the Wardrobe's lists, written from the client's own tables: an entrance animation as
tools/PcapDecode/export_entrances.py laid it out from entrances.xml (its icon, beam, animation and explosion, with the sprites'
sizes from spritesheetf), and a title or gravestone line as export_wardrobe.py wrote it from titles.xml and gravestones.xml."""
from xml.sax.saxutils import quoteattr


# Exalt's gold prices (#735), not in its entrances.xml: export_entrances.py's PRICES, from the user's video and the RealmEye wiki
WARDROBE_PRICES = {'Lightning Strike Entrance': 3000, 'Dragon Strike Entrance': 4200, 'Heart Explosion Entrance': 2400, 'Red Beam Entrance': 800,
                   'Orange Beam Entrance': 800, 'Yellow Beam Entrance': 800, 'Blue Beam Entrance': 800, 'Indigo Beam Entrance': 800,
                   'Violet Beam Entrance': 800, 'Pink Beam Entrance': 800, 'Leprechaun Magic Entrance': 3000,
                   'Green Beam Entrance': 800, "A Scholar's Entrance": 800, 'Pencil of Descension': 800, 'Swords Of Teleporting Light': 800,
                   "Magician's Flare Entrance": 3000, 'Galactic Invader Entrance': 3000, 'Eggstraterrestrial Invader': 3000,
                   'Arcane Convergence': 2400, 'Crimson Descent': 2400}
WARDROBE_RENAME = {'lofiObj': 'exaltLofiObj'}       # export_wardrobe.py's sheet renames


def wardrobe_key(name):
    """A name as our file's attribute holds it (quoteattr's escaping), the key our entries are found by."""
    return quoteattr(name)[1:-1]


# --- Entrance: one <Entrance> block per object of the client's entrances table, keyed by name (DisplayId, else id) and type

def wardrobe_rects(client):
    """{sheet: {index: (width, height)}} of the still sprites, from spritesheetf (Exalt stores x, y, height, width)."""
    rects = client.__dict__.get('wardrobe_rects')
    if rects is None:
        rects = client.__dict__['wardrobe_rects'] = {}
        if client._sheet:
            f = DataFlat(client._sheet)
            root = f.table(0)
            for g in f.vector(root + f.fields(root)[0]):
                fs = f.fields(g)
                sheet = rects.setdefault(f.string(g + fs[0]), {})
                for t in f.vector(g + fs[2]):
                    tf = f.fields(t)
                    if not tf[0]:
                        continue
                    x, y, h, w = struct.unpack_from('<4f', f.b, t + tf[0])
                    sheet.setdefault(f.i32(t + tf[3]) if len(tf) > 3 and tf[3] else 0, (int(w), int(h)))
    return rects


def wardrobe_sheet(rects, file, index):
    """Our name for Exalt's sheet: lofiObj is exaltLofiObj, and its 16x16 sprites are on exaltLofiObjBig16."""
    if file != 'lofiObj':
        return file
    w, h = rects.get('lofiObj', {}).get(index, (8, 8))
    return 'exaltLofiObjBig16' if w > 8 or h > 8 else 'exaltLofiObj'


def wardrobe_frames(e, rects):
    """(sheet, "cell:time ...", width, height) of an element's Animation, or of its single Texture (time 0: shown throughout)."""
    pairs, sheet, size = [], '', (0, 0)
    textures = [(f.find('Texture'), f.get('time')) for f in e.iter('Frame')] or [(e.find('Texture'), '0')]
    for t, time in textures:
        if t is None:
            continue
        file, index = t.findtext('File').strip(), int(t.findtext('Index').strip(), 0)
        sheet = wardrobe_sheet(rects, file, index)
        rect = rects.get(file, {}).get(index)
        if rect:
            size = (max(size[0], rect[0]), max(size[1], rect[1]))
        pairs.append('%d:%s' % (index, time))
    return sheet, ' '.join(pairs), size


def wardrobe_index_entrances(client, asset, root):
    if asset == 'entrances' and root.tag == 'Objects':
        for o in root.findall('Object'):
            client.add('Entrance', wardrobe_key((o.findtext('DisplayId') or o.get('id') or '').strip()), o.get('type'), asset, o)


def wardrobe_entrance(client, ours, name, o, ident, kind, first_indent, eol):
    rects = wardrobe_rects(client)
    d = (o.findtext('Description') or '').strip()
    d = '' if d == 'Desc' else d
    title = (o.findtext('DisplayId') or o.get('id')).strip()
    extra = (' price="%d"' % WARDROBE_PRICES[title] if title in WARDROBE_PRICES else '') + ('' if d else ' wardrobe="false"')
    lines = ['<Entrance type=%s name=%s description=%s%s>' % (quoteattr(o.get('type')), quoteattr(title), quoteattr(d), extra)]
    t = o.find('Texture')
    if t is not None:
        file, index = t.findtext('File').strip(), int(t.findtext('Index').strip(), 0)
        w, h = rects.get(file, {}).get(index, (8, 8))
        lines.append('    <Icon sheet=%s width="%d" height="%d" frames="%d:0" />' % (quoteattr(wardrobe_sheet(rects, file, index)), w, h, index))
    b = o.find('BeamEntrance')
    if b is not None:
        lines.append('    <Beam color=%s kind=%s />' % (quoteattr(b.get('color', '#FFFFFF')), quoteattr(b.get('type', 'Fall'))))
    a = o.find('AnimatedEntrance')
    if a is not None:
        sheet, pairs, (w, h) = wardrobe_frames(a, rects)
        lines.append('    <Animated sheet=%s width="%d" height="%d" intensity=%s bottomOffset=%s frames=%s />' % (
            quoteattr(sheet), w, h, quoteattr(a.get('intensity', '1')), quoteattr(a.get('bottomOffset', '0')), quoteattr(pairs)))
    x = o.find('ExplosionEntrance')
    if x is not None:
        sheet, pairs, (w, h) = wardrobe_frames(x, rects)
        lines.append('    <Explosion sheet=%s width="%d" height="%d" count=%s distance=%s speed=%s frames=%s />' % (
            quoteattr(sheet), w, h, quoteattr(x.get('count', '1')), quoteattr(x.get('distance', '1')), quoteattr(x.get('speed', '0')),
            quoteattr(pairs)))
    lines.append('  </Entrance>')
    return eol.join(lines)


# --- WardrobeTitle, WardrobeGravestone: one line per object of titles.xml (the named ones) and gravestones.xml, keyed by name and
# type; the WardrobeHiddenTitles count stays as the file has it

def wardrobe_text(o, tag):
    v = o.findtext(tag)
    return '' if v is None or v.strip() == 'None' else v.strip()


def wardrobe_index(client, asset, root):
    if root.tag != 'Objects':
        return
    tag = {'titles': 'WardrobeTitle', 'gravestones': 'WardrobeGravestone'}.get(asset)
    if tag is None:
        return
    for o in root.findall('Object'):
        if tag == 'WardrobeGravestone' or wardrobe_text(o, 'DisplayId'):
            client.add(tag, wardrobe_key(wardrobe_text(o, 'DisplayId')), o.get('type'), asset, o)


def wardrobe_title(client, ours, name, o, ident, kind, first_indent, eol):
    req = wardrobe_text(o, 'UnlockRequirement')
    if not wardrobe_text(o, 'DisplayId'):
        return None
    secret = o.find('SecretTitle') is not None
    # "Complete Oryx's Chamber {0}{1}50{2} times": {0}{1} open a colour, {2} closes it; the coloured part is the amount
    unlock = re.sub(r'\{\d\}', '', req)
    if secret and not unlock:
        unlock = 'Unlocked by /title or an unlocker'
    rule = o.find('UnlockStatRequirement')
    stat = ' stat=%s' % quoteattr(rule.get('stat')) if rule is not None and rule.get('stat') else ''
    needs = ','.join('%s:%s' % (r.get('stat'), r.get('amount')) for r in o.findall('UnlockStatRequirement') if r.get('stat') and r.get('amount'))
    needs = ' needs=%s' % quoteattr(needs) if needs else ''
    m = re.search(r'\{1\}(.*?)\{2\}', req)
    amount = ' amount=%s' % quoteattr(m.group(1)) if m else ''
    return '<WardrobeTitle type=%s name=%s kind=%s tier=%s%s%s%s%s unlock=%s />' % (
        quoteattr(o.get('type')), quoteattr(wardrobe_text(o, 'DisplayId')), quoteattr(wardrobe_text(o, 'TitleType')),
        quoteattr(wardrobe_text(o, 'TitleTier') or '1'), ' secret="1"' if secret else '', stat, needs, amount, quoteattr(unlock))


def wardrobe_gravestone(client, ours, name, o, ident, kind, first_indent, eol):
    t = o.find('Texture')
    tex = ''
    if t is not None:
        f = t.findtext('File').strip()
        tex = ' file=%s index=%s' % (quoteattr(WARDROBE_RENAME.get(f, f)), quoteattr(t.findtext('Index').strip()))
    return '<WardrobeGravestone type=%s name=%s theme=%s tier=%s description=%s%s />' % (
        quoteattr(o.get('type')), quoteattr(wardrobe_text(o, 'DisplayId')), quoteattr(wardrobe_text(o, 'ThemeName')),
        quoteattr(wardrobe_text(o, 'ItemTier') or '0'), quoteattr(wardrobe_text(o, 'Description')), tex)


data_register('Entrance', wardrobe_entrance, wardrobe_index_entrances, ('name', 'type'))
data_register('WardrobeTitle', wardrobe_title, wardrobe_index, ('name', 'type'))
data_register('WardrobeGravestone', wardrobe_gravestone, wardrobe_index, ('name', 'type'))

# --- section: main
MAIN_AREAS = ['pictures', 'audio', 'data']


def main_sync_data(repo, out):
    """What scripts/sync-data.ps1 does: the server's data to the client's StreamingAssets, and to a built server if there is one."""
    src = os.path.join(repo, DATA_DIR)
    targets = [os.path.join(repo, STREAMING, 'Data')]
    if os.path.isdir(os.path.join(repo, 'server', 'bin', 'Release')):
        targets.append(os.path.join(repo, 'server', 'bin', 'Release', 'data'))
    for t in targets:
        for name in sorted(os.listdir(src)):
            if not name.lower().endswith('.xml'):
                continue
            with open(os.path.join(src, name), 'rb') as f:
                out.put(os.path.relpath(os.path.join(t, name), repo), f.read())


def main(argv=None):
    ap = argparse.ArgumentParser(description='Fill this clone with the Exalt assets it does not ship, from your installed Exalt client.')
    ap.add_argument('--exalt', metavar='PATH', help='the client\'s "RotMG Exalt_Data" folder (default: the launcher\'s Production install)')
    ap.add_argument('--check', action='store_true', help='write nothing; report what would differ from the files here')
    ap.add_argument('--only', metavar='AREAS', help='comma list of ' + ','.join(MAIN_AREAS))
    ap.add_argument('--verbose', action='store_true')
    args = ap.parse_args(argv)
    areas = args.only.split(',') if args.only else MAIN_AREAS
    bad = [a for a in areas if a not in MAIN_AREAS]
    if bad:
        die('unknown area ' + ', '.join(bad))

    repo = find_repo()
    exalt = find_exalt(args.exalt)
    manifest_path = os.path.join(repo, TEMPLATES, 'assets.json')
    if not os.path.exists(manifest_path):
        die('this clone has no ' + os.path.join(TEMPLATES, 'assets.json') + '; nothing to extract')
    manifest = read_json(manifest_path)
    build = exalt_build(exalt)
    log('Exalt client %s at %s' % (build, exalt))
    if manifest.get('build') and build != manifest['build']:
        warn('the files here were made from Exalt %s; a different build can change sprites, sounds and data. Check the game after.' % manifest['build'])

    mode = 'check' if args.check else 'write'
    failed = False
    for area in areas:
        out = Out(repo, mode, args.verbose)
        log('%s...' % area)
        run = {'pictures': pictures_run, 'audio': audio_run, 'data': data_run}[area]
        run(repo, exalt, manifest.get(area) or {}, out)
        out.summary(area)
        failed |= not out.ok()
        if area == 'data':
            sync = Out(repo, mode, args.verbose)
            main_sync_data(repo, sync)
            sync.summary('data copies')
            failed |= not sync.ok()
    if mode == 'check':
        print('CHECK ' + ('PASSED' if not failed else 'FAILED'))
        return 1 if failed else 0
    log('done. Next: scripts\\build-server.ps1 and scripts\\build-client.ps1 (README.md)')
    return 0


if __name__ == '__main__':
    main_bootstrap()     # in the assembled script it has run already, right after the common section, before any third-party import
    sys.exit(main())
