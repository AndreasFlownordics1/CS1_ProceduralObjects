# Finds the assets of old cities in the Workshop folder and writes where their shapes and pictures are, so the bench can show them without the game.
#   python -I packages.py <list of assets> <file to write>
# The list has a line for each asset with its kind, a tab and its name. The packages are only read, and the pictures stay in them.
import glob, os, struct, sys

WORKSHOP = 'C:/Program Files (x86)/Steam/steamapps/workshop/content/255710/'
PREFAB, MATERIAL, PICTURE, MESH = 1, 2, 3, 4


class Reader:
    def __init__(self, data, at=0): self.data, self.at = data, at

    def take(self, form):
        v = struct.unpack_from('<' + form, self.data, self.at)
        self.at += struct.calcsize('<' + form)
        return v if len(v) > 1 else v[0]

    def bytes(self, n):
        v = self.data[self.at:self.at + n]
        self.at += n
        return v

    def text(self):
        n = shift = 0
        while True:
            c = self.take('B')
            n |= (c & 127) << shift
            shift += 7
            if c < 128: return self.bytes(n).decode('utf8', 'replace')


class Package:
    def __init__(self, path):
        self.path = path
        self.data = open(path, 'rb').read()
        r = Reader(self.data)
        if r.bytes(4) != b'CRAP': raise ValueError(path)
        self.version = r.take('H')
        r.text(); r.text(); r.take('i'); r.text()
        count, start = r.take('i'), r.take('q')
        self.assets = []
        for _ in range(count):
            name, key, kind, at, size = r.text(), r.text(), r.take('i'), r.take('q'), r.take('q')
            self.assets.append((name, key, kind, at + start, size))
        self.by_key = {a[1]: a for a in self.assets}

    def named_in(self, asset):
        """Everything whose key stands in the bytes of an asset, in that order."""
        data = self.data[asset[3]:asset[3] + asset[4]]
        found = []
        for key, other in self.by_key.items():
            at = data.find(bytes([len(key)]) + key.encode()) if len(key) < 128 else -1
            if at >= 0 and other is not asset: found.append((at, other))
        return [o for _, o in sorted(found, key=lambda f: f[0])]

    def parts(self, prefab):
        """The first material and the first mesh of a prefab. The ones after that are for the distance."""
        material = mesh = None
        seen, todo = set(), [prefab]
        while todo and (material is None or mesh is None):
            for other in self.named_in(todo.pop(0)):
                if other[1] in seen: continue
                seen.add(other[1])
                if other[2] == MATERIAL and material is None: material = other
                elif other[2] == MESH and mesh is None: mesh = other
                elif other[2] == PREFAB: todo.append(other)
        return material, mesh

    def material(self, asset):
        r = Reader(self.data, asset[3])
        r.take('B'); r.text(); name, shader, values = r.text(), r.text(), []
        for _ in range(r.take('i')):
            kind, key = r.take('i'), r.text()
            if kind in (0, 1): values.append((key, 0, r.take('4f')))
            elif kind == 2: values.append((key, 1, r.take('f')))
            elif r.take('B'): values.append((key, 2, None))
            else: values.append((key, 2, r.text()))
        return name, shader, values

    def picture(self, key):
        """Where the bytes of a picture are, and what they are."""
        asset = self.by_key.get(key)
        if asset is None: return None
        r = Reader(self.data, asset[3])
        r.take('B'); r.text(); r.text()
        linear = r.take('B')
        if self.version >= 6: r.take('i')
        size = r.take('i')
        head = self.data[r.at:r.at + 128]
        if head[:4] == b'DDS ':
            height, width = struct.unpack_from('<II', head, 12)
            return head[84:88].decode('latin1'), linear, width, height, struct.unpack_from('<I', head, 28)[0], r.at + 128, size - 128
        return 'PNG', linear, 0, 0, 0, r.at, size


def find(packs, name):
    """The prefab an asset comes from, and the shader it gets when another mod has made it from something else."""
    number, _, want = name.partition('.')
    if not number.isdigit(): return None
    if number not in packs: packs[number] = [Package(p) for p in sorted(glob.glob(WORKSHOP + number + '/**/*.crp', recursive=True))]
    names = [(want, None)]
    for end in (' NTCP_Data', ' Prop_Data'):
        if want.endswith(end): names.append((want[:-len(end)] + '_Data', 'Custom/Props/Prop/Default'))
    for w, shader in names:
        for p in packs[number]:
            for a in p.assets:
                if a[2] == PREFAB and a[0] == w: return p, a, shader
    return None


def text(out, s):
    b = s.encode('utf8')
    out.write(struct.pack('<i', len(b)) + b)


def main(names, target):
    packs, lost = {}, []
    with open(target + '.part', 'wb') as out:
        for line in open(names, encoding='utf8'):
            kind, _, name = line.rstrip('\r\n').partition('\t')
            hit = find(packs, name)
            material, mesh = hit[0].parts(hit[1]) if hit else (None, None)
            if material is None or mesh is None:
                lost.append(name)
                continue
            package, _, shader = hit
            title, own, values = package.material(material)
            out.write(b'\1')
            text(out, name); text(out, package.path); text(out, shader or own); text(out, title)
            out.write(struct.pack('<?', kind == 'BUILDING'))
            out.write(struct.pack('<i', len(values)))
            for key, sort, value in values:
                text(out, key)
                if sort == 2:
                    found = package.picture(value) if value else None
                    out.write(struct.pack('<B', 2 if found else 3))
                    if found:
                        text(out, value); text(out, found[0])
                        out.write(struct.pack('<?iiiqi', bool(found[1]), *found[2:]))
                else: out.write(struct.pack('<B', sort) + struct.pack('<4f' if sort == 0 else '<f', *(value if sort == 0 else (value,))))
            out.write(struct.pack('<q', mesh[3]))
        out.write(b'\0')
    os.replace(target + '.part', target)
    print('Assets that are not here: %d' % len(lost))
    for n in lost: print('  ' + n)


main(sys.argv[1], sys.argv[2])
