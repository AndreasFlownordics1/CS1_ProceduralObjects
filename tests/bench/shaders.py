"""Puts the shaders of the installed game into one file that the Unity 5.6.7 editor can load, so the bench draws with the real ones.
The file is made from the game on this computer, for tests on it, and stays in bin.

    python -I shaders.py <resources.assets> <file to write> <a bundle made with Unity 5.6.7>
"""
import lzma
import struct
import sys

SHADER, BUNDLE = 48, 142
AFTER = 100  # Unity wants the list of a bundle to be object 1, so everything else moves up.


def table(b):
    """The types and objects of one of Unity's own files, version 17 without type trees."""
    meta, size, version, data = struct.unpack_from('>IIII', b, 0)
    if version != 17:
        raise SystemExit('This file has version %d, and only 17 is known.' % version)
    p = b.index(0, 20) + 1
    platform, tree = struct.unpack_from('<iB', b, p)
    if tree:
        raise SystemExit('Expected a file from a finished game.')
    p += 5
    count, = struct.unpack_from('<i', b, p)
    p += 4
    types = []
    for _ in range(count):
        kind, = struct.unpack_from('<i', b, p)
        p += 7 + (16 if kind == 114 else 0)
        types.append((kind, b[p:p + 16]))
        p += 16
    count, = struct.unpack_from('<i', b, p)
    p += 4
    found = []
    for _ in range(count):
        p += -p % 4
        number, start, length, kind = struct.unpack_from('<qIIi', b, p)
        p += 20
        found.append((number, types[kind], b[data + start:data + start + length]))
    return platform, found


def unpacked(b):
    """The file inside a bundle of ours. Unity wants to know how the parts of a shader are laid out, and that stands in there."""
    p = b.index(0) + 5
    for _ in range(2):
        p = b.index(0, p) + 1
    size, packed, plain, flags = struct.unpack_from('>qIII', b, p)
    p += 20
    info = plainly(b[p:p + packed], plain, flags & 63)
    p += packed
    count, = struct.unpack_from('>i', info, 16)
    out = b''
    for i in range(count):
        plain, packed, how = struct.unpack_from('>IIH', info, 20 + i * 10)
        out += plainly(b[p:p + packed], plain, how & 63)
        p += packed
    return out


def plainly(b, size, how):
    if how == 0:
        return b
    if how == 1:
        first, letters = b[0], struct.unpack_from('<I', b, 1)[0]
        way = {'id': lzma.FILTER_LZMA1, 'dict_size': letters, 'lc': first % 9, 'lp': first // 9 % 5, 'pb': first // 45}
        return lzma.LZMADecompressor(lzma.FORMAT_RAW, filters=[way]).decompress(b[5:], size)
    return lz4(b, size)


def lz4(b, size):
    out, i = bytearray(), 0

    def more(n):
        nonlocal i
        if n == 15:
            while True:
                i += 1
                n += b[i - 1]
                if b[i - 1] != 255:
                    break
        return n
    while i < len(b):
        token = b[i]
        i += 1
        n = more(token >> 4)
        out += b[i:i + n]
        i += n
        if i >= len(b):
            break
        back = b[i] | b[i + 1] << 8
        i += 2
        for _ in range(more(token & 15) + 4):
            out.append(out[-back])
    if len(out) != size:
        raise SystemExit('A bundle could not be unpacked.')
    return bytes(out)


def layouts(b):
    """How Unity 5.6.7 lays out each type in a bundle, as the bytes that stand in front of the objects."""
    p = b.index(0, 20) + 1
    platform, tree, count = struct.unpack_from('<iBi', b, p)
    if not tree:
        raise SystemExit('The bundle does not say how its types are laid out.')
    p += 9
    found = {}
    for _ in range(count):
        start = p
        kind, = struct.unpack_from('<i', b, p)
        p += 7 + (16 if kind == 114 else 0) + 16
        nodes, letters = struct.unpack_from('<ii', b, p)
        p += 8 + nodes * 24 + letters
        found[kind] = b[start:p]
    return found


def text(s):
    s = s.encode('utf8')
    return struct.pack('<i', len(s)) + s + bytes(-len(s) % 4)


def alone(raw, numbers):
    """Shaders point to others they fall back to. Those that are not in this file are left out."""
    # The list stands at the very end: a count, then file and number of each, then one flag that fills four bytes.
    for count in range(8):
        at = len(raw) - 4 - count * 12 - 4
        if at > 0 and struct.unpack_from('<i', raw, at)[0] == count:
            out = bytearray(raw)
            for i in range(count):
                file, number = struct.unpack_from('<iq', raw, at + 4 + i * 12)
                struct.pack_into('<iq', out, at + 4 + i * 12, 0, number + AFTER if file == 0 and number in numbers else 0)
            return bytes(out)
    raise SystemExit('The end of a shader is not understood.')


def name(raw):
    """The name stands in the part after the passes, so it is searched for. It is only used to list the shaders."""
    for start in (b'Custom/', b'Hidden/', b'UI/', b'Unlit/', b'TexGen/'):
        at = raw.find(start)
        while at >= 4:
            length, = struct.unpack_from('<i', raw, at - 4)
            if 0 < length < 200 and at + length <= len(raw) and all(31 < c < 127 for c in raw[at:at + length]):
                return raw[at:at + length].decode()
            at = raw.find(start, at + 1)
    return ''


def main(source, target, example):
    known = layouts(unpacked(open(example, 'rb').read()))
    platform, found = table(open(source, 'rb').read())
    shaders = [(number, kind, raw) for number, kind, raw in found if kind[0] == SHADER]
    numbers = {s[0] for s in shaders}
    objects, names = [], []
    for number, kind, raw in shaders:
        objects.append((number + AFTER, 0, alone(raw, numbers)))
        names.append(('%04d %s' % (number, name(raw)), number + AFTER))
    # The list of what is in the bundle, as Unity 5.6 writes it.
    listing = text('gameshaders')
    listing += struct.pack('<i', len(shaders)) + b''.join(struct.pack('<iq', 0, s[0] + AFTER) for s in shaders)
    listing += struct.pack('<i', len(names))
    for n, number in sorted(names):
        listing += text(n) + struct.pack('<iiiq', 0, len(shaders), 0, number)
    listing += struct.pack('<iiiq', 0, 0, 0, 0) + struct.pack('<I', 1) + text('gameshaders') + struct.pack('<i', 0) + bytes(4)
    objects.append((1, 1, listing))
    objects.sort()

    if known[SHADER][7:23] != shaders[0][1][1]:
        raise SystemExit('The shaders of the game are laid out in another way than those of Unity 5.6.7.')
    head = b'5.6.7f1\0' + struct.pack('<iB', platform, 1) + struct.pack('<i', 2) + known[SHADER] + known[BUNDLE]
    head += struct.pack('<i', len(objects))
    body = b''
    for number, kind, raw in objects:
        body += bytes(-len(body) % 8)
        head += bytes(-(len(head) + 20) % 4)
        head += struct.pack('<qIIi', number, len(body), len(raw), kind)
        body += raw
    head += struct.pack('<ii', 0, 0) + b'\0'
    start = 20 + len(head)
    start += -start % 16
    file = struct.pack('>IIII', len(head), start + len(body), 17, start) + bytes(4) + head
    file += bytes(start - len(file)) + body

    info = bytes(16) + struct.pack('>i', 1) + struct.pack('>IIH', len(file), len(file), 0)
    info += struct.pack('>i', 1) + struct.pack('>qqi', 0, len(file), 4) + b'CAB-gameshaders\0'
    front = b'UnityFS\0' + struct.pack('>i', 6) + b'5.x.x\0' + b'5.6.7f1\0'
    size = len(front) + 20 + len(info) + len(file)
    with open(target, 'wb') as f:
        f.write(front + struct.pack('>qIII', size, len(info), len(info), 0x40) + info + file)
    print('%d shaders, %.1f MB' % (len(shaders), size / 1e6))


main(sys.argv[1], sys.argv[2], sys.argv[3])
