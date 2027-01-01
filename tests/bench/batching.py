"""Shows whether a game made with Unity 5.6 joins small meshes by itself: python -I batching.py <globalgamemanagers>..."""
import struct
import sys


def settings(name):
    b = open(name, 'rb').read()
    data, = struct.unpack_from('>I', b, 12)
    p = b.index(0, 20) + 6
    count, = struct.unpack_from('<i', b, p)
    p += 4
    kinds = []
    for _ in range(count):
        kinds.append(struct.unpack_from('<i', b, p)[0])
        p += 23 + (16 if kinds[-1] == 114 else 0)
    count, = struct.unpack_from('<i', b, p)
    p += 4
    for _ in range(count):
        p += -p % 4
        number, start, length, kind = struct.unpack_from('<qIIi', b, p)
        p += 20
        if kinds[kind] == 141:
            x = b[data + start:data + start + length]
    # Four lists of names stand first, then a number of 16 bytes, then the switches.
    p = 0
    for _ in range(4):
        names, = struct.unpack_from('<i', x, p)
        p += 4
        for _ in range(names):
            length, = struct.unpack_from('<i', x, p)
            p += 4 + length
            p += -p % 4
    return x[p + 16:p + 32]


for name in sys.argv[1:]:
    switches = settings(name)
    print(switches.hex(' '), 'joins small meshes' if switches[10] else 'does not join small meshes', name.split('Out')[-1])
