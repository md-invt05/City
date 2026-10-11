"""Inspect connected geometry in the public Large fan GLB (standard library only).

This is a narrow asset conversion helper, not a runtime glTF importer.
It preserves the original file and rejects transforms/unsupported formats.
"""
import json
import struct
import sys
from pathlib import Path

SOURCE = Path('Assets/Art/Interior/LargeFan/LargeFan.original.glb')


def load():
    data = SOURCE.read_bytes()
    assert data[:4] == b'glTF' and struct.unpack_from('<I', data, 4)[0] == 2
    length = struct.unpack_from('<I', data, 12)[0]
    model = json.loads(data[20:20+length])
    binary = data[28+length:]
    for node in model['nodes']:
        assert not any(key in node for key in ('matrix', 'translation', 'rotation', 'scale', 'skin'))

    def accessor(index):
        a = model['accessors'][index]
        v = model['bufferViews'][a['bufferView']]
        component = {5126: 'f', 5125: 'I', 5123: 'H', 5121: 'B'}[a['componentType']]
        dimensions = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        fmt = '<' + component * dimensions
        offset = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        stride = v.get('byteStride', struct.calcsize(fmt))
        return [struct.unpack_from(fmt, binary, offset+i*stride) for i in range(a['count'])]

    geometry = []
    for primitive in model['meshes'][0]['primitives']:
        assert primitive.get('mode', 4) == 4
        positions = accessor(primitive['attributes']['POSITION'])
        indices = [i[0] for i in accessor(primitive['indices'])]
        parent = list(range(len(positions)))

        def find(i):
            while parent[i] != i:
                parent[i] = parent[parent[i]]
                i = parent[i]
            return i

        def union(a, b):
            parent[find(a)] = find(b)

        welded = {}
        for i, point in enumerate(positions):
            key = tuple(round(c, 5) for c in point)
            if key in welded:
                union(i, welded[key])
            else:
                welded[key] = i
        for i in range(0, len(indices), 3):
            union(indices[i], indices[i+1]); union(indices[i], indices[i+2])
        groups = {}
        for i in range(0, len(indices), 3):
            triangle = indices[i:i+3]
            groups.setdefault(find(triangle[0]), []).append(triangle)
        for triangles in groups.values():
            used = sorted({i for triangle in triangles for i in triangle})
            minimum = [min(positions[i][axis] for i in used) for axis in range(3)]
            maximum = [max(positions[i][axis] for i in used) for axis in range(3)]
            geometry.append(dict(material=primitive['material'], positions=positions, triangles=triangles,
                                 minimum=minimum, maximum=maximum))
    return model, geometry


if __name__ == '__main__':
    model, geometry = load()
    for i, group in enumerate(geometry):
        print(json.dumps(dict(part=i, material=group['material'], triangles=len(group['triangles']),
                              minimum=group['minimum'], maximum=group['maximum'])))
    if '--export' in sys.argv:
        # Verified connected parts: seven separate blades (0..6), motor and housing (7..10).
        # Motor axis is original Y, through the center of part 9.
        center = [(geometry[9]['minimum'][axis]+geometry[9]['maximum'][axis])*.5 for axis in range(3)]
        center[1] = (geometry[0]['minimum'][1]+geometry[0]['maximum'][1])*.5
        scale = .8/(geometry[7]['maximum'][0]-geometry[7]['minimum'][0])
        for name, selected in [('FanRotor', range(7)), ('FanHousing', range(7, 11))]:
            lines = ['# Derived from Large fan by Poly by Google; CC BY 3.0. See ATTRIBUTION.md.', 'mtllib Fan.mtl']
            offset = 1
            for part in selected:
                group = geometry[part]
                used = sorted({i for triangle in group['triangles'] for i in triangle})
                mapping = {old: new+offset for new, old in enumerate(used)}
                lines.extend([f'o Part_{part:02}', 'usemtl '+('FanGrey' if group['material']==0 else 'FanBlack')])
                for index in used:
                    x,y,z = group['positions'][index]
                    lines.append(f'v {(x-center[0])*scale:.7f} {(z-center[2])*scale:.7f} {-(y-center[1])*scale:.7f}')
                lines.extend('f '+' '.join(str(mapping[i]) for i in triangle) for triangle in group['triangles'])
                offset += len(used)
            (SOURCE.parent/(name+'.obj')).write_text('\n'.join(lines)+'\n', encoding='utf-8')
        (SOURCE.parent/'Fan.mtl').write_text('newmtl FanGrey\nKd 0.5882 0.5882 0.5882\n\nnewmtl FanBlack\nKd 0.0588 0.0588 0.0588\n',encoding='utf-8')
