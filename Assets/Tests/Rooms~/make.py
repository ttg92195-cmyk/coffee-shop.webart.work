"""Makes the sample rooms of the tests in the format of VRoom, with furniture of plain boxes.

    python make.py

The rooms are described from the street: u to the right, v into the shop. No network and no real models.
"""
import json, math, os, struct

HERE = os.path.dirname(os.path.abspath(__file__))
SITE = "https://models.example/"


def glb(name, boxes):
    """boxes: (x, y, z, width, height, depth, colour). x and z are the middle, y is the bottom. Front to +z in Unity."""
    data, views, accessors, meshes, materials, nodes = b"", [], [], [], [], []

    def add(raw, target, **accessor):
        nonlocal data
        views.append({"buffer": 0, "byteOffset": len(data), "byteLength": len(raw), "target": target})
        accessors.append({"bufferView": len(views) - 1, **accessor})
        data += raw + b"\0" * (-len(raw) % 4)
        return len(accessors) - 1

    for x, y, z, w, h, d, colour in boxes:
        points, normals, corners = [], [], []
        for axis in range(3):
            for side in (-1, 1):
                a, b = [i for i in range(3) if i != axis]
                first = len(points)
                for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = [0, 0, 0]
                    p[axis], p[a], p[b] = side, s, t
                    points.append((p[0] * w / 2, p[1] * h / 2, p[2] * d / 2))
                    n = [0, 0, 0]
                    n[axis] = side
                    normals.append(n)
                quad = [0, 1, 2, 0, 2, 3]
                if (side == 1) == (axis == 1):
                    quad = quad[::-1]
                corners += [first + i for i in quad]
        flat = b"".join(struct.pack("<3f", *p) for p in points)
        position = add(flat, 34962, componentType=5126, count=24, type="VEC3", min=[-w / 2, -h / 2, -d / 2], max=[w / 2, h / 2, d / 2])
        normal = add(b"".join(struct.pack("<3f", *n) for n in normals), 34962, componentType=5126, count=24, type="VEC3")
        index = add(struct.pack("<36H", *corners), 34963, componentType=5123, count=36, type="SCALAR")
        materials.append({"pbrMetallicRoughness": {"baseColorFactor": [*colour, 1], "metallicFactor": 0, "roughnessFactor": 0.7}})
        meshes.append({"primitives": [{"attributes": {"POSITION": position, "NORMAL": normal}, "indices": index, "material": len(materials) - 1}]})
        # glTF looks the other way along x than Unity.
        nodes.append({"mesh": len(meshes) - 1, "translation": [-x, y + h / 2, z]})
    head = json.dumps({"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": list(range(len(nodes)))}], "nodes": nodes, "meshes": meshes, "materials": materials,
                       "accessors": accessors, "bufferViews": views, "buffers": [{"byteLength": len(data)}]}, separators=(",", ":")).encode()
    head += b" " * (-len(head) % 4)
    total = 12 + 8 + len(head) + 8 + len(data)
    with open(os.path.join(HERE, name + ".glb"), "wb") as file:
        file.write(struct.pack("<4sII", b"glTF", 2, total) + struct.pack("<I4s", len(head), b"JSON") + head + struct.pack("<I4s", len(data), b"BIN\0") + data)


WOOD, DARK, STEEL, CREAM, GREEN = (0.55, 0.36, 0.2), (0.08, 0.08, 0.09), (0.6, 0.62, 0.65), (0.9, 0.85, 0.75), (0.12, 0.36, 0.2)


def shelf(width, depth, height, boards, colour):
    parts = [(0, y, 0, width, 0.03, depth, colour) for y in boards]
    return parts + [(side * (width / 2 - 0.02), 0, 0, 0.04, height, depth, colour) for side in (-1, 1)]


MODELS = {
    "counter": [(0, 0, 0, 1.2, 1.0, 0.6, GREEN), (0, 1.0, 0, 1.2, 0.05, 0.7, WOOD)],
    "till": [(0, 0, 0, 0.35, 0.06, 0.3, DARK), (0, 0.06, 0.02, 0.33, 0.3, 0.04, DARK)],
    "machine": [(0, 0, 0, 0.75, 0.5, 0.45, STEEL), (0, 0.02, 0.25, 0.7, 0.05, 0.1, DARK)],
    "grinder": [(0, 0, 0, 0.2, 0.5, 0.3, DARK)],
    "display": shelf(1.2, 0.7, 1.25, (0.5, 0.8, 1.22), WOOD) + [(0, 0, 0, 1.2, 0.5, 0.68, DARK)],
    "stock": shelf(1.2, 0.5, 1.8, (0.1, 0.5, 0.9, 1.3, 1.77), WOOD),
    "worktop": [(0, 0, 0, 1.2, 0.86, 0.55, CREAM), (0, 0.86, 0, 1.2, 0.04, 0.6, WOOD)],
    "oven": [(0, 0, 0, 0.6, 0.45, 0.55, STEEL), (0, 0.08, 0.28, 0.45, 0.28, 0.02, DARK)],
    "table": [(0, 0.72, 0, 0.6, 0.03, 0.6, WOOD), (0, 0, 0, 0.08, 0.72, 0.08, DARK)],
    "seat": [(0, 0.42, 0, 0.42, 0.05, 0.42, GREEN), (0, 0.47, -0.19, 0.42, 0.4, 0.04, GREEN), (0, 0, 0, 0.3, 0.42, 0.3, WOOD)],
    "seat-2": [(0, 0, 0, 1.4, 0.44, 0.75, GREEN), (0, 0.44, -0.3, 1.4, 0.4, 0.15, GREEN)],
    "menu": [(0, 0, 0, 1.8, 0.9, 0.05, DARK)],
    "lamp": [(0, 0, 0, 0.35, 0.25, 0.35, CREAM), (0, 0.25, 0, 0.02, 0.65, 0.02, DARK)],
    "desk": [(0, 0.71, 0, 1.2, 0.04, 0.6, WOOD), (-0.55, 0, 0, 0.05, 0.71, 0.55, WOOD), (0.55, 0, 0, 0.05, 0.71, 0.55, WOOD)],
    "cleaning": shelf(0.6, 0.45, 1.5, (0.1, 0.9, 1.47), CREAM),
    "shifts": [(0, 0, 0, 0.8, 0.6, 0.04, CREAM)],
    "plant": [(0, 0, 0, 0.35, 0.35, 0.35, WOOD), (0, 0.35, 0, 0.5, 0.7, 0.5, GREEN)],
}


def typed(value):
    if isinstance(value, bool):
        return {"booleanValue": value}
    if isinstance(value, int):
        return {"integerValue": str(value)}
    if isinstance(value, float):
        return {"doubleValue": value}
    if isinstance(value, str):
        return {"stringValue": value}
    if isinstance(value, list):
        return {"arrayValue": {"values": [typed(v) for v in value]}}
    return {"mapValue": {"fields": {k: typed(v) for k, v in value.items()}}}


class Room:
    """turn: the entrance is in this outside wall, 0 to 3, so the tests see that a room is turned to the street."""

    def __init__(self, project, name, width, depth, turn, **finish):
        self.project, self.name, self.size, self.turn = project, name, (width, depth), turn
        self.parts = []
        self.put("exterior", [dict(width=float(w), height=3.0, angle=90.0) for w in self.sides()])
        self.root = dict(format=1, floors=1, closed=True, ox=0.0, oz=0.0, h0=0.0, **finish)

    def sides(self):
        w, d = self.size
        return (w, d, w, d) if self.turn % 2 == 0 else (d, w, d, w)

    def put(self, part, many, parent="vroom-apartment", name=None):
        for data in many:
            index = sum(1 for p in self.parts if p[2]["part"] == part)
            self.parts.append(("%s-%d" % (part, index), parent, dict(part=part, index=index, **data), name or part))

    def plan(self, u, v):
        """From the street to the plan of VRoom. The outside walls run around: along x, up z, back, down."""
        w, d = self.size
        return [(u, v), (d - v, u), (w - u, d - v), (v, w - u)][self.turn]

    def opening(self, side, at, width, window=False, sill=0.9, height=2.1):
        """side: 0 the street, 1 right, 2 back, 3 left; at runs along the wall as VRoom counts it."""
        wall = "exterior-%d" % ((side + self.turn) % 4)
        self.put("opening", [dict(pos=float(at), width=float(width), height=float(height), sill=float(sill if window else 0), window=window, closed=False)], wall)

    def inner(self, u1, v1, u2, v2, doors=()):
        (x1, z1), (x2, z2) = self.plan(u1, v1), self.plan(u2, v2)
        wall = "inner-%d" % sum(1 for p in self.parts if p[2]["part"] == "inner")
        self.put("inner", [dict(x1=float(x1), z1=float(z1), x2=float(x2), z2=float(z2), height=3.0, thickness=0.12)])
        for at, width in doors:
            self.put("opening", [dict(pos=float(at), width=float(width), height=2.1, sill=0.0, window=False, closed=False)], wall)

    def piece(self, model, u, v, angle, y=0.0):
        x, z = self.plan(u, v)
        self.put("piece", [dict(title=model, url=SITE + model + ".glb", x=float(x), y=float(y), z=float(z), angle=float((angle - 90 * self.turn) % 360))], name=model)

    def finish(self, u, v, **what):
        x, z = self.plan(u, v)
        self.put("finroom", [dict(x=float(x), z=float(z), **what)])

    def save(self, name):
        objects = [dict(id="vroom-apartment", name=self.name, metadata=dict(properties=dict(vroom=self.root)))]
        objects += [dict(id=i, parentId=p, name=n, metadata=dict(properties=dict(vroom=d))) for i, p, d, n in self.parts]
        scene = dict(schemaVersion="1.0.0", sceneId=self.project, objects=objects)
        fields = dict(name=self.name, ownerUid="nobody", listingId="", scene=scene, revision=7, app="vroom")
        document = dict(name="projects/vroom-8ef42/databases/(default)/documents/vroom_projects/" + self.project, fields={k: typed(v) for k, v in fields.items()})
        with open(os.path.join(HERE, name + ".json"), "w", encoding="utf-8", newline="\n") as file:
            json.dump(document, file, ensure_ascii=False, separators=(",", ":"))


def chairs(room, u, v, both=True):
    room.piece("table", u, v, 0)
    room.piece("seat", u - 0.56, v, 90)
    if both:
        room.piece("seat", u + 0.56, v, 270)


def small(name, project, till=True, turn=1):
    room = Room(project, "Мала кав'ярня" if till else "Без каси", 5.5, 7.0, turn, finFloor="f-lam-oak", finWall="w-p-milk")
    room.opening(0, 1.2, 1.0)
    room.opening(0, 3.7, 1.8, True, 0.8, 1.6)
    room.opening(1, 2.0, 1.4, True)
    room.piece("display", 2.2, 4.9, 180)
    for u in (3.4, 4.6):
        room.piece("counter", u, 4.9, 180)
    if till:
        room.piece("till", 3.1, 4.9, 0, 1.05)
        room.piece("machine", 4.6, 4.9, 0, 1.05)
        room.piece("grinder", 3.75, 4.9, 0, 1.05)
    room.piece("stock", 1.2, 6.58, 180)
    for u in (2.9, 4.1):
        room.piece("worktop", u, 6.54, 180)
    room.piece("oven", 4.35, 6.54, 180, 0.9)
    room.piece("menu", 3.0, 6.82, 180, 1.9)
    for u, v in ((3.0, 1.3), (4.55, 0.95), (4.5, 2.6)):
        chairs(room, u, v)
        room.piece("lamp", u, v, 0, 2.1)
    room.piece("plant", 0.5, 0.45, 0)
    room.piece("plant", 0.45, 3.0, 0)
    room.save(name)


def big(name, project):
    room = Room(project, "Велика кав'ярня", 14.0, 10.0, 0, finFloor="f-lam-oak", finWall="w-p-milk", finCeiling="c-p-white")
    room.opening(0, 7.0, 1.4)
    for u in (3.0, 11.0):
        room.opening(0, u, 2.0, True, 0.8, 1.6)
    # The office and the kitchen are behind an inner wall with two doors.
    room.inner(0.15, 7.2, 13.85, 7.2, ((2.2, 0.9), (9.2, 1.0)))
    room.inner(5.0, 7.2, 5.0, 9.85)
    for u in (6.4, 7.6, 8.8):
        room.piece("counter", u, 5.2, 180)
    room.piece("display", 5.2, 5.2, 180)
    room.piece("till", 6.4, 5.2, 0, 1.05)
    room.piece("till", 7.4, 5.2, 0, 1.05)
    room.piece("machine", 8.9, 5.2, 0, 1.05)
    room.piece("grinder", 8.3, 5.2, 0, 1.05)
    for u in (1.0, 2.6):
        room.piece("desk", u, 9.5, 180)
    room.piece("desk", 4.2, 8.6, 270)
    room.piece("stock", 6.0, 9.58, 180)
    for u in (8.0, 9.2, 10.4):
        room.piece("worktop", u, 9.54, 180)
    room.piece("oven", 10.6, 9.54, 180, 0.9)
    room.piece("cleaning", 13.5, 8.6, 270)
    room.piece("shifts", 11.5, 7.12, 180, 1.4)
    room.piece("menu", 7.4, 7.11, 180, 1.9)
    room.piece("seat-2", 0.6, 2.0, 90)
    room.piece("table", 1.6, 2.0, 0)
    for u, v in ((3.4, 1.3), (3.4, 3.2), (10.4, 1.3), (10.4, 3.2), (12.4, 1.3), (12.4, 3.2), (12.4, 5.0)):
        chairs(room, u, v)
    for u, v in ((3.4, 2.2), (10.4, 2.2), (12.4, 2.2), (7.2, 4.6)):
        room.piece("lamp", u, v, 0, 2.1)
    for u, v in ((0.5, 0.5), (13.5, 0.5), (0.5, 6.7)):
        room.piece("plant", u, v, 0)
    room.finish(8.0, 8.5, floor="f-tile-white", wall="w-p-white")
    room.finish(2.0, 8.5, wall="w-p-green")
    room.save(name)


def catalog():
    rows = []
    for name in MODELS:
        fields = dict(slug=name, title=name, model=SITE + name + ".glb", modelLow="", tags=["VRoom"] + ([] if name == "plant" else ["coffee:" + name]))
        rows.append(dict(document=dict(fields={k: typed(v) for k, v in fields.items()})))
    with open(os.path.join(HERE, "catalog.json"), "w", encoding="utf-8", newline="\n") as file:
        json.dump(rows, file, separators=(",", ":"))


for title, boxes in MODELS.items():
    glb(title, boxes)
small("small", "0" * 31 + "1")
big("big", "0" * 31 + "2")
small("empty", "0" * 31 + "3", till=False, turn=2)
catalog()
