"""kada.py GAME_CONFIG_DIR PACKAGE_DIR : the slingshot's package files.

Merges xml/kada_items.xml and the starter items into the generated Config/items.xml and Config/entityclasses.xml,
converts each approved FBX into Kada/<model>.mesh (read by src/Kada/KadaModel.cs) and copies textures, sounds, icons.
"""
import shutil
import struct
import sys
import xml.etree.ElementTree as ET
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "art/Kada"
sys.path.insert(0, str(ART / "Integration"))
import starter  # noqa: E402

MODELS = {"HB_Kada": "Assets/HBKada", "HB_KadaHunter": "Tiers/Hunter", "HB_KadaTactical": "Tiers/Tactical"}
ICONS = ("hbKada", "hbKadaHunter", "hbKadaTactical", "hbAmmoIronBall", "hbAmmoSteelBall")


def fbx(data):
    """Minimal binary FBX 7.4 reader: nested (name, properties, children)."""
    if struct.unpack_from("<I", data, 23)[0] >= 7500:
        raise ValueError("FBX 7.4 expected")
    scalar = {"Y": "h", "C": "b", "I": "i", "F": "f", "D": "d", "L": "q"}

    def node(p):
        end, count, _, name_len = struct.unpack_from("<IIIB", data, p)
        p += 13
        name = data[p:p + name_len].decode()
        p += name_len
        if end == 0:
            return None, p
        props = []
        for _ in range(count):
            t = chr(data[p])
            p += 1
            if t in scalar:
                f = "<" + scalar[t]
                props.append(struct.unpack_from(f, data, p)[0])
                p += struct.calcsize(f)
            elif t in "SR":
                n = struct.unpack_from("<I", data, p)[0]
                props.append(data[p + 4:p + 4 + n])
                p += 4 + n
            else:
                n, packed, size = struct.unpack_from("<III", data, p)
                raw = data[p + 12:p + 12 + size]
                props.append(struct.unpack("<%d%s" % (n, {"l": "q", "b": "?"}.get(t, t)), zlib.decompress(raw) if packed else raw))
                p += 12 + size
        kids = []
        while p < end:
            kid, p = node(p)
            if kid is None:
                break
            kids.append(kid)
        return (name, props, kids), end

    p, top = 27, []
    while True:
        n, p = node(p)
        if n is None:
            return top
        top.append(n)


def child(node, name):
    return next(k for k in node[2] if k[0] == name)


def triples(v):
    # Blender's Z-up right-handed (x, y, z) to Unity's Y-up left-handed, fork facing forward (+Z), draw to -Z.
    return [(v[i], v[i + 2], v[i + 1]) for i in range(0, len(v), 3)]


def split(points):
    """Triangles (index triples in face order) of one planar face. A convex face is a fan; a concave one, such as
    the whole side of a fork, is cut ear by ear, or the fan would also fill the gap between the prongs."""
    n = len(points)
    normal = [sum(points[i][(a + 1) % 3] * points[(i + 1) % n][(a + 2) % 3] - points[i][(a + 2) % 3] * points[(i + 1) % n][(a + 1) % 3]
                  for i in range(n)) for a in range(3)]
    drop = max(range(3), key=lambda a: abs(normal[a]))
    x, y = (drop + 1) % 3, (drop + 2) % 3
    sign = 1 if normal[drop] >= 0 else -1

    def turn(a, b, c):
        a, b, c = points[a], points[b], points[c]
        return sign * ((b[x] - a[x]) * (c[y] - a[y]) - (b[y] - a[y]) * (c[x] - a[x]))
    left, out = list(range(n)), []
    flat = 1e-12
    if all(turn(i - 1, i, (i + 1) % n) >= -flat for i in range(n)):
        return [(0, k, k + 1) for k in range(1, n - 1)]
    while len(left) > 3:
        for i, b in enumerate(left):
            a, c = left[i - 1], left[(i + 1) % len(left)]
            if turn(a, b, c) > flat and not any(
                    turn(a, b, p) >= -flat and turn(b, c, p) >= -flat and turn(c, a, p) >= -flat
                    for p in left if points[p] not in (points[a], points[b], points[c])):
                break
        else:   # only corners on a straight line are left: drop the flattest
            i = min(range(len(left)), key=lambda k: abs(turn(left[k - 1], left[k], left[(k + 1) % len(left)])))
            a, b, c = left[i - 1], left[i], left[(i + 1) % len(left)]
        out.append((a, b, c))
        left.pop(i)
    return out + [tuple(left)]


def convert(data):
    """Returns (vertices[(pos, normal, uv)], indices, {shape: {vertex: delta}}, pouch, draw shift, release shift)."""
    objects = next(n for n in fbx(data) if n[0] == "Objects")
    geo = [n for n in objects[2] if n[0] == "Geometry"]
    mesh = next(n for n in geo if n[1][2] == b"Mesh")
    pos = triples(child(mesh, "Vertices")[1][0])
    nl = child(mesh, "LayerElementNormal")
    normals = triples(child(nl, "Normals")[1][0])
    nindex = child(nl, "NormalsIndex")[1][0]
    ul = child(mesh, "LayerElementUV")
    uvs = child(ul, "UV")[1][0]
    uindex = child(ul, "UVIndex")[1][0]
    if child(nl, "MappingInformationType")[1][0] != b"ByVertice" or child(ul, "MappingInformationType")[1][0] != b"ByPolygonVertex":
        raise ValueError("unexpected FBX mapping")
    seen, vertices, source, corners = {}, [], [], []
    for corner, raw in enumerate(child(mesh, "PolygonVertexIndex")[1][0]):
        v = ~raw if raw < 0 else raw
        key = (v, uindex[corner])
        if key not in seen:
            seen[key] = len(vertices)
            u = uindex[corner]
            vertices.append((pos[v], normals[nindex[v]], (uvs[2 * u], uvs[2 * u + 1])))
            source.append(v)
        corners.append((seen[key], raw < 0))
    indices, face = [], []
    for i, last in corners:
        face.append(i)
        if last:
            for a, b, c in split([vertices[i][0] for i in face]):
                indices += [face[a], face[c], face[b]]   # Unity front faces are clockwise
            face = []
    shapes, raw_shapes = {}, {}
    for n in geo:
        if n[1][2] == b"Shape":
            name = n[1][1].split(b"\0")[0].decode()
            raw = dict(zip(child(n, "Indexes")[1][0], triples(child(n, "Vertices")[1][0])))
            raw_shapes[name] = raw
            shapes[name] = {i: raw[v] for i, v in enumerate(source) if v in raw and any(abs(c) > 1e-7 for c in raw[v])}
    draw = raw_shapes["Draw"]
    far = max(-d[2] for d in draw.values())
    pouch = [v for v, d in draw.items() if -d[2] > far - .001]

    def mean(rows):
        return tuple(sum(r[a] for r in rows) / len(rows) for a in range(3))
    return (vertices, indices, shapes, mean([pos[v] for v in pouch]), mean([draw[v] for v in pouch]),
            mean([raw_shapes["Release"].get(v, (0, 0, 0)) for v in pouch]))


def write_mesh(path, mesh):
    vertices, indices, shapes, pouch, draw, release = mesh
    if len(vertices) > 65535:
        raise ValueError("too many vertices")
    out = bytearray(b"HBK1" + struct.pack("<ii9f", len(vertices), len(indices), *pouch, *draw, *release))
    for p, n, uv in vertices:
        out += struct.pack("<8f", *p, *n, *uv)
    out += struct.pack("<%dH" % len(indices), *indices)
    for name in ("Draw", "Release"):
        rows = sorted(shapes[name].items())
        out += struct.pack("<i", len(rows))
        for i, d in rows:
            out += struct.pack("<H3f", i, *d)
    path.write_bytes(out)


def merge(path, extra):
    root = ET.parse(path).getroot()
    root.extend(extra)
    ET.indent(root, "\t")
    path.write_text('<?xml version="1.0" encoding="UTF-8"?>\n' + ET.tostring(root, encoding="unicode") + "\n", encoding="utf-8")


def main(game, out):
    items = ET.parse(ROOT / "xml/kada_items.xml").getroot()
    classes = ET.parse(game / "entityclasses.xml").getroot()
    merge(out / "Config/items.xml", [items])
    merge(out / "Config/entityclasses.xml", list(starter.generate(classes, ET.parse(game / "items.xml").getroot(), items)))
    merge(out / "Config/entityclasses.xml", list(ET.parse(ROOT / "xml/backpack.xml").getroot()))
    for name in ("recipes.xml", "progression.xml", "ui_display.xml", "Localization.csv"):
        shutil.copyfile(ROOT / "xml" / name, out / "Config" / name)
    kada = out / "Kada"
    kada.mkdir()
    for name, source in MODELS.items():
        write_mesh(kada / (name + ".mesh"), convert((ART / source / "HB_Kada.fbx").read_bytes()))
        shutil.copyfile(ART / source / "HB_Kada_BaseColor.png", kada / (name + ".png"))
    for wav in sorted((ART / "Assets/HBKada/Audio").glob("*.wav")):
        shutil.copyfile(wav, kada / wav.name)
    icons = out / "UIAtlases/ItemIconAtlas"
    icons.mkdir(parents=True)
    for name in ICONS:
        shutil.copyfile(ART / f"Integration/ItemIcons/{name}-160.png", icons / (name + ".png"))


if __name__ == "__main__":
    main(Path(sys.argv[1]), Path(sys.argv[2]))
